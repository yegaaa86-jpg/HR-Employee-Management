namespace EmployeeAccounting.BLL;

/// <summary>
/// Контракт валидации загружаемой фотографии работника.
/// </summary>
public interface IPhotoValidator
{
    ValidationResult Validate(byte[]? photoBytes, string? fileName = null);
}
