using EmployeeAccounting.Application.DTOs;

namespace EmployeeAccounting.Application.Validation;

public interface IEmployeeValidator
{
    ValidationResult Validate(EmployeeUpsertRequestDto dto);
}
