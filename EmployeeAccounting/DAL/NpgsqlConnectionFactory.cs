using Npgsql;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Безопасная фабрика подключений Npgsql на основе DatabaseSettings.
/// </summary>
public sealed class NpgsqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _targetConnectionString;
    private readonly string _adminConnectionString;

    public NpgsqlConnectionFactory(DatabaseSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;

        _targetConnectionString = BuildConnectionString(settings, settings.DatabaseName);
        _adminConnectionString = BuildConnectionString(
            settings,
            string.IsNullOrWhiteSpace(settings.AdminDatabase) ? "postgres" : settings.AdminDatabase);
    }

    public DatabaseSettings Settings { get; }

    public async Task<NpgsqlConnection> OpenTargetConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new NpgsqlConnection(_targetConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public async Task<NpgsqlConnection> OpenAdminConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new NpgsqlConnection(_adminConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static string BuildConnectionString(DatabaseSettings settings, string databaseName)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = settings.Host,
            Port = settings.Port,
            Database = databaseName,
            Username = settings.Username,
            Password = settings.Password,
            Timeout = Math.Clamp(settings.ConnectTimeoutSeconds, 1, 120),
            CommandTimeout = Math.Clamp(settings.CommandTimeoutSeconds, 1, 300),
            ApplicationName = "EmployeeAccounting"
        };

        return builder.ConnectionString;
    }
}
