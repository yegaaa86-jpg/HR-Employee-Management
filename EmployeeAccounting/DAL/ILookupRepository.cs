using EmployeeAccounting.Models;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Репозиторий чтения справочников (подразделения, должности, населённые пункты).
/// </summary>
public interface ILookupRepository
{
    Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default);
}
