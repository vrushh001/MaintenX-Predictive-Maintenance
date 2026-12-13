using Microsoft.Data.SqlClient;

namespace MaintenX.Api.Data;

public sealed class SqlData(IConfiguration configuration)
{
    private readonly string _connectionString =
        configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is missing.");

    public SqlConnection CreateConnection() => new(_connectionString);
}
