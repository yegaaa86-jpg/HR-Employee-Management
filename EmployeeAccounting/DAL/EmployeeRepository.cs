using System.Text;
using EmployeeAccounting.DTOs;
using EmployeeAccounting.Models;
using Npgsql;
using NpgsqlTypes;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Репозиторий CRUD-операций и параметризованного поиска работников в PostgreSQL.
/// </summary>
public sealed class EmployeeRepository : IEmployeeRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public EmployeeRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public async Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var sql = new StringBuilder("""
            SELECT
                e.id,
                e.last_name,
                e.first_name,
                e.middle_name,
                e.birth_date,
                l.name AS birth_place_name,
                p.name AS position_name,
                d.name AS department_name,
                e.phone,
                e.email,
                e.salary
            FROM employees e
            INNER JOIN localities l ON l.id = e.birth_place_id
            LEFT JOIN positions p ON p.id = e.position_id
            LEFT JOIN departments d ON d.id = e.department_id
            WHERE 1 = 1
            """);

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand { Connection = connection };

        if (!string.IsNullOrWhiteSpace(filter.FullNameQuery))
        {
            var tokens = filter.FullNameQuery
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            for (var i = 0; i < tokens.Length; i++)
            {
                var paramName = $"@nameToken{i}";
                var escaped = EscapeLikePattern(tokens[i]);

                sql.Append(
                    $" AND (e.last_name ILIKE {paramName} ESCAPE '\\' " +
                    $"OR e.first_name ILIKE {paramName} ESCAPE '\\' " +
                    $"OR e.middle_name ILIKE {paramName} ESCAPE '\\')");

                cmd.Parameters.Add(new NpgsqlParameter(paramName, NpgsqlDbType.Varchar)
                {
                    Value = $"%{escaped}%"
                });
            }
        }

        if (filter.DepartmentId.HasValue)
        {
            sql.Append(" AND e.department_id = @departmentId");
            cmd.Parameters.Add(new NpgsqlParameter("@departmentId", NpgsqlDbType.Integer)
            {
                Value = filter.DepartmentId.Value
            });
        }

        if (filter.BirthDateFrom.HasValue)
        {
            sql.Append(" AND e.birth_date >= @birthDateFrom");
            cmd.Parameters.Add(new NpgsqlParameter("@birthDateFrom", NpgsqlDbType.Date)
            {
                Value = filter.BirthDateFrom.Value.Date
            });
        }

        if (filter.BirthDateTo.HasValue)
        {
            sql.Append(" AND e.birth_date <= @birthDateTo");
            cmd.Parameters.Add(new NpgsqlParameter("@birthDateTo", NpgsqlDbType.Date)
            {
                Value = filter.BirthDateTo.Value.Date
            });
        }

        sql.Append(" ORDER BY e.last_name, e.first_name, e.middle_name, e.id;");
        cmd.CommandText = sql.ToString();

        var results = new List<EmployeeListItemDto>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            results.Add(new EmployeeListItemDto
            {
                Id = reader.GetInt32(0),
                LastName = reader.GetString(1),
                FirstName = reader.GetString(2),
                MiddleName = reader.GetString(3),
                BirthDate = reader.GetDateTime(4).Date,
                BirthPlaceName = reader.GetString(5),
                PositionName = reader.IsDBNull(6) ? null : reader.GetString(6),
                DepartmentName = reader.IsDBNull(7) ? null : reader.GetString(7),
                Phone = reader.IsDBNull(8) ? null : reader.GetString(8),
                Email = reader.IsDBNull(9) ? null : reader.GetString(9),
                Salary = reader.IsDBNull(10) ? null : reader.GetDecimal(10)
            });
        }

        return results;
    }

    public async Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                e.id,
                e.last_name,
                e.first_name,
                e.middle_name,
                e.birth_date,
                e.birth_place_id,
                l.name AS birth_place_name,
                e.phone,
                e.email,
                e.address,
                e.position_id,
                p.name AS position_name,
                e.department_id,
                d.name AS department_name,
                e.salary,
                e.notes,
                e.photo
            FROM employees e
            INNER JOIN localities l ON l.id = e.birth_place_id
            LEFT JOIN positions p ON p.id = e.position_id
            LEFT JOIN departments d ON d.id = e.department_id
            WHERE e.id = @id;
            """;

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        cmd.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Integer) { Value = id });

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return new Employee
        {
            Id = reader.GetInt32(0),
            LastName = reader.GetString(1),
            FirstName = reader.GetString(2),
            MiddleName = reader.GetString(3),
            BirthDate = reader.GetDateTime(4).Date,
            BirthPlaceId = reader.GetInt32(5),
            BirthPlaceName = reader.GetString(6),
            Phone = reader.IsDBNull(7) ? null : reader.GetString(7),
            Email = reader.IsDBNull(8) ? null : reader.GetString(8),
            Address = reader.IsDBNull(9) ? null : reader.GetString(9),
            PositionId = reader.IsDBNull(10) ? null : reader.GetInt32(10),
            PositionName = reader.IsDBNull(11) ? null : reader.GetString(11),
            DepartmentId = reader.IsDBNull(12) ? null : reader.GetInt32(12),
            DepartmentName = reader.IsDBNull(13) ? null : reader.GetString(13),
            Salary = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
            Notes = reader.IsDBNull(15) ? null : reader.GetString(15),
            Photo = reader.IsDBNull(16) ? null : reader.GetFieldValue<byte[]>(16)
        };
    }

    public async Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employee);

        const string sql = """
            INSERT INTO employees (
                last_name,
                first_name,
                middle_name,
                birth_date,
                birth_place_id,
                phone,
                email,
                address,
                position_id,
                department_id,
                salary,
                notes,
                photo
            )
            VALUES (
                @lastName,
                @firstName,
                @middleName,
                @birthDate,
                @birthPlaceId,
                @phone,
                @email,
                @address,
                @positionId,
                @departmentId,
                @salary,
                @notes,
                @photo
            )
            RETURNING id;
            """;

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        AddEmployeeParameters(cmd, employee);

        var scalar = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(scalar);
    }

    public async Task<bool> UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employee);

        const string sql = """
            UPDATE employees
            SET
                last_name = @lastName,
                first_name = @firstName,
                middle_name = @middleName,
                birth_date = @birthDate,
                birth_place_id = @birthPlaceId,
                phone = @phone,
                email = @email,
                address = @address,
                position_id = @positionId,
                department_id = @departmentId,
                salary = @salary,
                notes = @notes,
                photo = @photo
            WHERE id = @id;
            """;

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        cmd.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Integer) { Value = employee.Id });
        AddEmployeeParameters(cmd, employee);

        var affectedRows = await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM employees WHERE id = @id;";

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        cmd.Parameters.Add(new NpgsqlParameter("@id", NpgsqlDbType.Integer) { Value = id });

        var affectedRows = await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows > 0;
    }

    private static void AddEmployeeParameters(NpgsqlCommand cmd, Employee employee)
    {
        cmd.Parameters.Add(new NpgsqlParameter("@lastName", NpgsqlDbType.Varchar) { Value = employee.LastName });
        cmd.Parameters.Add(new NpgsqlParameter("@firstName", NpgsqlDbType.Varchar) { Value = employee.FirstName });
        cmd.Parameters.Add(new NpgsqlParameter("@middleName", NpgsqlDbType.Varchar) { Value = employee.MiddleName });
        cmd.Parameters.Add(new NpgsqlParameter("@birthDate", NpgsqlDbType.Date) { Value = employee.BirthDate.Date });
        cmd.Parameters.Add(new NpgsqlParameter("@birthPlaceId", NpgsqlDbType.Integer) { Value = employee.BirthPlaceId });
        cmd.Parameters.Add(new NpgsqlParameter("@phone", NpgsqlDbType.Varchar) { Value = ToDbValue(employee.Phone) });
        cmd.Parameters.Add(new NpgsqlParameter("@email", NpgsqlDbType.Varchar) { Value = ToDbValue(employee.Email) });
        cmd.Parameters.Add(new NpgsqlParameter("@address", NpgsqlDbType.Varchar) { Value = ToDbValue(employee.Address) });
        cmd.Parameters.Add(new NpgsqlParameter("@positionId", NpgsqlDbType.Integer) { Value = ToDbValue(employee.PositionId) });
        cmd.Parameters.Add(new NpgsqlParameter("@departmentId", NpgsqlDbType.Integer) { Value = ToDbValue(employee.DepartmentId) });
        cmd.Parameters.Add(new NpgsqlParameter("@salary", NpgsqlDbType.Numeric) { Value = ToDbValue(employee.Salary) });
        cmd.Parameters.Add(new NpgsqlParameter("@notes", NpgsqlDbType.Text) { Value = ToDbValue(employee.Notes) });
        cmd.Parameters.Add(new NpgsqlParameter("@photo", NpgsqlDbType.Bytea) { Value = ToDbValue(employee.Photo) });
    }

    private static object ToDbValue<T>(T? value) => value is null ? DBNull.Value : value;

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }
}
