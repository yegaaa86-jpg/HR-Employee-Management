using EmployeeAccounting.Models;
using Npgsql;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Репозиторий чтения справочников подразделений, должностей и населённых пунктов.
/// </summary>
public sealed class LookupRepository : ILookupRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public LookupRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public async Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT id, name FROM departments ORDER BY name;";
        var items = new List<Department>();

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new Department
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return items;
    }

    public async Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT id, name FROM positions ORDER BY name;";
        var items = new List<Position>();

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new Position
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return items;
    }

    public async Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT id, name FROM localities ORDER BY name;";
        var items = new List<Locality>();

        await using var connection = await _connectionFactory
            .OpenTargetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cmd = new NpgsqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new Locality
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return items;
    }
}
