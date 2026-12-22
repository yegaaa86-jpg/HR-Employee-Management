namespace EmployeeAccounting.Application.Validation;

public interface IPhotoValidator
{
    ValidationResult Validate(byte[]? photoBytes, string? fileName = null);
}
