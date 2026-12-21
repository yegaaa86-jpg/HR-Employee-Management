namespace EmployeeAccounting.DAL;

/// <summary>
/// Параметры подключения к PostgreSQL, загружаемые из appsettings.json.
/// </summary>
public sealed class DatabaseSettings
{
    public const string SectionName = "Database";

    public string Host { get; set; } = "127.0.0.1";

    public int Port { get; set; } = 5432;

    public string DatabaseName { get; set; } = "hr_employees";

    public string Username { get; set; } = "hr_admin";

    public string Password { get; set; } = string.Empty;

    public string AdminDatabase { get; set; } = "postgres";

    public int ConnectTimeoutSeconds { get; set; } = 10;

    public int CommandTimeoutSeconds { get; set; } = 30;
}
