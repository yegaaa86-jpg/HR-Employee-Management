using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Validation;

namespace EmployeeAccounting.Application.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<EmployeeDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<(ValidationResult Validation, int? EmployeeId)> CreateAsync(
        EmployeeUpsertRequestDto dto,
        CancellationToken cancellationToken = default);

    Task<(ValidationResult Validation, bool Found)> UpdateAsync(
        int id,
        EmployeeUpsertRequestDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<GeneratedDocumentDto?> GenerateDocumentAsync(int id, CancellationToken cancellationToken = default);
}
