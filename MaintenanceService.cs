using System.Data;
using MaintenX.Api.Hubs;
using MaintenX.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;

namespace MaintenX.Api.Data;

public sealed class MaintenanceService(SqlData data, IHubContext<MaintenanceHub> hub)
{
    public async Task<List<Machine>> GetMachines()
    {
        const string sql = "SELECT MachineId, Name, Location, MachineType, Status FROM dbo.Machines ORDER BY MachineId";
        var result = new List<Machine>();
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            result.Add(new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4)));
        return result;
    }

    public async Task<int> AddMachine(CreateMachineRequest request)
    {
        const string sql = @"INSERT dbo.Machines(Name, Location, MachineType) VALUES(@name,@location,@type);
                             SELECT CAST(SCOPE_IDENTITY() AS int);";
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = request.Name;
        cmd.Parameters.Add("@location", SqlDbType.NVarChar, 100).Value = request.Location;
        cmd.Parameters.Add("@type", SqlDbType.NVarChar, 80).Value = request.MachineType;
        return (int)(await cmd.ExecuteScalarAsync() ?? 0);
    }

    public async Task<List<SensorReading>> GetReadings(int? machineId)
    {
        const string sql = @"SELECT TOP 100 ReadingId, MachineId, Temperature, Vibration, Pressure, RecordedAt
                             FROM dbo.SensorReadings WHERE (@id IS NULL OR MachineId=@id) ORDER BY RecordedAt DESC";
        var result = new List<SensorReading>();
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = (object?)machineId ?? DBNull.Value;
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            result.Add(new(r.GetInt64(0), r.GetInt32(1), r.GetDecimal(2), r.GetDecimal(3), r.GetDecimal(4), r.GetDateTime(5)));
        return result;
    }

    public async Task<long> AddReading(CreateReadingRequest request)
    {
        if (request.Temperature < 0 || request.Temperature > 300 ||
            request.Vibration < 0 || request.Vibration > 100 ||
            request.Pressure < 0 || request.Pressure > 1000)
            throw new ArgumentException("Sensor values are outside the accepted demo range.");

        const string insert = @"INSERT dbo.SensorReadings(MachineId,Temperature,Vibration,Pressure)
                                VALUES(@id,@temp,@vib,@pressure); SELECT CAST(SCOPE_IDENTITY() AS bigint);";
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();
        long readingId;
        await using (var cmd = new SqlCommand(insert, con, tx))
        {
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = request.MachineId;
            cmd.Parameters.Add("@temp", SqlDbType.Decimal).Value = request.Temperature;
            cmd.Parameters.Add("@vib", SqlDbType.Decimal).Value = request.Vibration;
            cmd.Parameters.Add("@pressure", SqlDbType.Decimal).Value = request.Pressure;
            readingId = (long)(await cmd.ExecuteScalarAsync() ?? 0L);
        }

        var issues = new List<(string severity, string message)>();
        if (request.Temperature >= 90) issues.Add(("Critical", $"High temperature: {request.Temperature} °C"));
        else if (request.Temperature >= 80) issues.Add(("Warning", $"Temperature is elevated: {request.Temperature} °C"));
        if (request.Vibration >= 8) issues.Add(("Critical", $"High vibration: {request.Vibration} mm/s"));
        else if (request.Vibration >= 6) issues.Add(("Warning", $"Vibration is elevated: {request.Vibration} mm/s"));
        if (request.Pressure < 2 || request.Pressure > 8) issues.Add(("Warning", $"Pressure outside demo range: {request.Pressure} bar"));

        foreach (var issue in issues)
        {
            const string alertSql = @"INSERT dbo.MaintenanceAlerts(MachineId,Severity,Message) VALUES(@id,@severity,@message)";
            await using var alert = new SqlCommand(alertSql, con, tx);
            alert.Parameters.Add("@id", SqlDbType.Int).Value = request.MachineId;
            alert.Parameters.Add("@severity", SqlDbType.NVarChar, 20).Value = issue.severity;
            alert.Parameters.Add("@message", SqlDbType.NVarChar, 300).Value = issue.message;
            await alert.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();

        await hub.Clients.All.SendAsync("ReadingAdded", new { request.MachineId, request.Temperature, request.Vibration, request.Pressure, readingId });
        if (issues.Count > 0)
            await hub.Clients.All.SendAsync("AlertCreated", new { request.MachineId, issues });
        return readingId;
    }

    public async Task<List<MaintenanceAlert>> GetAlerts(bool activeOnly)
    {
        const string sql = @"SELECT TOP 100 a.AlertId,a.MachineId,m.Name,a.Severity,a.Message,a.IsResolved,a.CreatedAt
                             FROM dbo.MaintenanceAlerts a JOIN dbo.Machines m ON m.MachineId=a.MachineId
                             WHERE (@active=0 OR a.IsResolved=0) ORDER BY a.CreatedAt DESC";
        var result = new List<MaintenanceAlert>();
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add("@active", SqlDbType.Bit).Value = activeOnly;
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            result.Add(new(r.GetInt64(0), r.GetInt32(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetBoolean(5), r.GetDateTime(6)));
        return result;
    }

    public async Task<bool> ResolveAlert(long id)
    {
        const string sql = "UPDATE dbo.MaintenanceAlerts SET IsResolved=1, ResolvedAt=SYSUTCDATETIME() WHERE AlertId=@id AND IsResolved=0";
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.Add("@id", SqlDbType.BigInt).Value = id;
        var changed = await cmd.ExecuteNonQueryAsync();
        if (changed > 0) await hub.Clients.All.SendAsync("AlertResolved", new { alertId = id });
        return changed > 0;
    }

    public async Task<DashboardSummary> GetSummary()
    {
        const string sql = @"SELECT (SELECT COUNT(*) FROM dbo.Machines),
          (SELECT COUNT(*) FROM dbo.Machines WHERE Status='Operational'),
          (SELECT COUNT(*) FROM dbo.MaintenanceAlerts WHERE IsResolved=0),
          (SELECT COUNT(*) FROM dbo.MaintenanceAlerts WHERE IsResolved=0 AND Severity='Critical')";
        await using var con = data.CreateConnection();
        await con.OpenAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return new(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3));
    }
}
