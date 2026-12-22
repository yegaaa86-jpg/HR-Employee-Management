using EmployeeAccounting.Models;

namespace EmployeeAccounting.BLL;

/// <summary>
/// Сервис бизнес-логики для работы со справочниками.
/// </summary>
public interface ILookupService
{
    Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default);
}
