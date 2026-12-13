namespace MaintenX.Api.Models;

public record Machine(int MachineId, string Name, string Location, string MachineType, string Status);
public record CreateMachineRequest(string Name, string Location, string MachineType);
public record SensorReading(long ReadingId, int MachineId, decimal Temperature, decimal Vibration, decimal Pressure, DateTime RecordedAt);
public record CreateReadingRequest(int MachineId, decimal Temperature, decimal Vibration, decimal Pressure);
public record MaintenanceAlert(long AlertId, int MachineId, string MachineName, string Severity, string Message, bool IsResolved, DateTime CreatedAt);
public record DashboardSummary(int TotalMachines, int OperationalMachines, int ActiveAlerts, int CriticalAlerts);
