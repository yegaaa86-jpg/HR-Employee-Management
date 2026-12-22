using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Application.Interfaces;

public interface ILookupRepository
{
    Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default);

    Task<bool> LocalityExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> PositionExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> DepartmentExistsAsync(int id, CancellationToken cancellationToken = default);
}
