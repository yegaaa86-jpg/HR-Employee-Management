using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.ApiClient;

/// <summary>
/// Клиент взаимодействия с REST API веб-сервера учёта работников.
/// </summary>
public interface IEmployeeApiClient : IDisposable
{
    Task<IReadOnlyList<LookupItemDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LookupItemDto>> GetPositionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LookupItemDto>> GetLocalitiesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeListItemDto>> SearchEmployeesAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<EmployeeDetailDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CreateEmployeeAsync(EmployeeEditDto dto, CancellationToken cancellationToken = default);

    Task<bool> UpdateEmployeeAsync(int id, EmployeeEditDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default);

    Task<(byte[] Content, string FileName)?> DownloadEmployeeDocumentAsync(int id, CancellationToken cancellationToken = default);
}
