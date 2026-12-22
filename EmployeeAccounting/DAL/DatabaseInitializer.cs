using System.Text.RegularExpressions;
using Npgsql;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Инициализатор базы данных PostgreSQL:
/// создаёт целевую БД при отсутствии, разворачивает таблицы/связи и идемпотентно загружает справочники из CSV.
/// </summary>
public sealed partial class DatabaseInitializer : IDatabaseInitializer
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly string _seedDataDirectory;

    public DatabaseInitializer(IDbConnectionFactory connectionFactory, string? seedDataDirectory = null)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _seedDataDirectory = seedDataDirectory ?? Path.Combine(AppContext.BaseDirectory, "SeedData");
    }

    [GeneratedRegex("^[a-zA-Z_][a-zA-Z0-9_]{0,62}$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeIdentifierRegex();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await EnsureDatabaseExistsAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAndSeedDataAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureDatabaseExistsAsync(CancellationToken cancellationToken)
    {
        var dbName = _connectionFactory.Settings.DatabaseName.Trim();
        if (!SafeIdentifierRegex().IsMatch(dbName))
        {
            throw new InvalidOperationException(
                $"Недопустимое имя базы данных \"{dbName}\". " +
                "Используйте только латинские буквы, цифры и символ подчёркивания (начиная с буквы или '_').");
        }

        await using var adminConnection = await _connectionFactory
            .OpenAdminConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string checkSql = "SELECT 1 FROM pg_database WHERE datname = @dbName;";
        await using (var checkCmd = new NpgsqlCommand(checkSql, adminConnection))
        {
            checkCmd.Parameters.AddWithValue("@dbName", dbName);
            var exists = await checkCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (exists is not null)
            {
                return;
            }
        }

        var createDbSql = $"CREATE DATABASE \"{dbName}\" WITH ENCODING = 'UTF8';";
        try
        {
            await using var createCmd = new NpgsqlCommand(createDbSql, adminConnection);
            await createCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateDatabase)
        {
            // БД могла быть создана параллельно другим экземпляром приложения.
        }
    }

    private async Task EnsureSchemaAndSeedDataAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await CreateTablesAsync(connection, cancellationToken).ConfigureAwait(false);
        await SeedLookupsAsync(connection, cancellationToken).ConfigureAwait(false);
    }

    private static async Task CreateTablesAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string schemaSql = """
            CREATE TABLE IF NOT EXISTS departments (
                id SERIAL PRIMARY KEY,
                name VARCHAR(200) NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS positions (
                id SERIAL PRIMARY KEY,
                name VARCHAR(200) NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS localities (
                id SERIAL PRIMARY KEY,
                name VARCHAR(200) NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS employees (
                id SERIAL PRIMARY KEY,
                last_name VARCHAR(100) NOT NULL,
                first_name VARCHAR(100) NOT NULL,
                middle_name VARCHAR(100) NOT NULL,
                birth_date DATE NOT NULL,
                birth_place_id INTEGER NOT NULL REFERENCES localities(id) ON DELETE RESTRICT,
                phone VARCHAR(50) NULL,
                email VARCHAR(255) NULL,
                address VARCHAR(500) NULL,
                position_id INTEGER NULL REFERENCES positions(id) ON DELETE SET NULL,
                department_id INTEGER NULL REFERENCES departments(id) ON DELETE SET NULL,
                salary NUMERIC(18, 2) NULL CHECK (salary IS NULL OR salary >= 0),
                notes TEXT NULL,
                photo BYTEA NULL
            );

            CREATE INDEX IF NOT EXISTS idx_employees_department_id ON employees (department_id);
            CREATE INDEX IF NOT EXISTS idx_employees_birth_date ON employees (birth_date);
            CREATE INDEX IF NOT EXISTS idx_employees_last_name ON employees (last_name);
            """;

        await using var cmd = new NpgsqlCommand(schemaSql, connection);
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedLookupsAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var departments = await CsvSeedReader
            .ReadNamesAsync(Path.Combine(_seedDataDirectory, "departments.csv"), cancellationToken)
            .ConfigureAwait(false);

        var positions = await CsvSeedReader
            .ReadNamesAsync(Path.Combine(_seedDataDirectory, "positions.csv"), cancellationToken)
            .ConfigureAwait(false);

        var localities = await CsvSeedReader
            .ReadNamesAsync(Path.Combine(_seedDataDirectory, "localities.csv"), cancellationToken)
            .ConfigureAwait(false);

        await using var transaction = await connection
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await SeedTableAsync(
                connection,
                transaction,
                "INSERT INTO departments (name) VALUES (@name) ON CONFLICT (name) DO NOTHING;",
                departments,
                cancellationToken).ConfigureAwait(false);

            await SeedTableAsync(
                connection,
                transaction,
                "INSERT INTO positions (name) VALUES (@name) ON CONFLICT (name) DO NOTHING;",
                positions,
                cancellationToken).ConfigureAwait(false);

            await SeedTableAsync(
                connection,
                transaction,
                "INSERT INTO localities (name) VALUES (@name) ON CONFLICT (name) DO NOTHING;",
                localities,
                cancellationToken).ConfigureAwait(false);

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    private static async Task SeedTableAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string insertSql,
        IReadOnlyList<string> values,
        CancellationToken cancellationToken)
    {
        if (values.Count == 0)
        {
            return;
        }

        await using var cmd = new NpgsqlCommand(insertSql, connection, transaction);
        var nameParam = cmd.Parameters.Add("@name", NpgsqlTypes.NpgsqlDbType.Varchar);

        foreach (var value in values)
        {
            nameParam.Value = value;
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
