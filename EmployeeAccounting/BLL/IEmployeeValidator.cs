using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.BLL;

/// <summary>
/// Контракт валидации данных карточки работника.
/// </summary>
public interface IEmployeeValidator
{
    ValidationResult Validate(EmployeeEditDto dto);
}
