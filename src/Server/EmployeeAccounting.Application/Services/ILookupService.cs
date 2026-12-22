using EmployeeAccounting.Application.DTOs;

namespace EmployeeAccounting.Application.Services;

public interface ILookupService
{
    Task<IReadOnlyList<LookupItemDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LookupItemDto>> GetPositionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LookupItemDto>> GetLocalitiesAsync(CancellationToken cancellationToken = default);
}
