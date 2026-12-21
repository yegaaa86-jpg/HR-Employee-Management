using Npgsql;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Фабрика подключений к целевой и системной базам данных PostgreSQL.
/// </summary>
public interface IDbConnectionFactory
{
    DatabaseSettings Settings { get; }

    Task<NpgsqlConnection> OpenTargetConnectionAsync(CancellationToken cancellationToken = default);

    Task<NpgsqlConnection> OpenAdminConnectionAsync(CancellationToken cancellationToken = default);
}
