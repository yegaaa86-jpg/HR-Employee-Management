using EmployeeAccounting.DTOs;
using EmployeeAccounting.Models;

namespace EmployeeAccounting.BLL;

/// <summary>
/// Сервис бизнес-логики учёта работников.
/// </summary>
public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    ValidationResult Validate(EmployeeEditDto dto);

    ValidationResult ValidatePhoto(byte[]? photoBytes, string? fileName);

    Task<(ValidationResult Validation, int? EmployeeId)> SaveAsync(
        EmployeeEditDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
