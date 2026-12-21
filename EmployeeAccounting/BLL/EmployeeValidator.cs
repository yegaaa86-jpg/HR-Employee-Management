using System.Net.Mail;
using System.Text.RegularExpressions;
using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.BLL;

/// <summary>
/// Валидатор карточки работника: обязательные поля, контакты (телефон и email), дата рождения, зарплата и фото.
/// </summary>
public sealed partial class EmployeeValidator : IEmployeeValidator
{
    private readonly IPhotoValidator _photoValidator;

    public EmployeeValidator(IPhotoValidator photoValidator)
    {
        _photoValidator = photoValidator ?? throw new ArgumentNullException(nameof(photoValidator));
    }

    [GeneratedRegex(@"^\+?[\d\s\(\)\-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneCharactersRegex();

    [GeneratedRegex(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailFormatRegex();

    public ValidationResult Validate(EmployeeEditDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var result = new ValidationResult();

        ValidateRequiredName(dto.LastName, nameof(dto.LastName), "Фамилия", result);
        ValidateRequiredName(dto.FirstName, nameof(dto.FirstName), "Имя", result);
        ValidateRequiredName(dto.MiddleName, nameof(dto.MiddleName), "Отчество", result);
        ValidateBirthDate(dto.BirthDate, result);
        ValidateBirthPlace(dto.BirthPlaceId, result);
        ValidatePhone(dto.Phone, result);
        ValidateEmail(dto.Email, result);
        ValidateAddress(dto.Address, result);
        ValidateSalary(dto.Salary, result);

        var photoResult = _photoValidator.Validate(dto.Photo, dto.PhotoFileName);
        foreach (var error in photoResult.Errors)
        {
            result.AddError(error.FieldName, error.Message);
        }

        return result;
    }

    private static void ValidateRequiredName(
        string? value,
        string fieldName,
        string displayName,
        ValidationResult result)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            result.AddError(fieldName, $"Поле «{displayName}» обязательно для заполнения.");
            return;
        }

        if (trimmed.Length > ValidationConstants.MaxNameLength)
        {
            result.AddError(
                fieldName,
                $"Поле «{displayName}» не должно превышать {ValidationConstants.MaxNameLength} символов.");
        }
    }

    private static void ValidateBirthDate(DateTime? birthDate, ValidationResult result)
    {
        if (!birthDate.HasValue)
        {
            result.AddError(nameof(EmployeeEditDto.BirthDate), "Поле «Дата рождения» обязательно для заполнения.");
            return;
        }

        var date = birthDate.Value.Date;
        if (date > DateTime.Today)
        {
            result.AddError(
                nameof(EmployeeEditDto.BirthDate),
                "Дата рождения не может быть позже сегодняшней даты.");
        }
        else if (date < ValidationConstants.MinBirthDate)
        {
            result.AddError(
                nameof(EmployeeEditDto.BirthDate),
                $"Дата рождения не может быть раньше {ValidationConstants.MinBirthDate:dd.MM.yyyy}.");
        }
    }

    private static void ValidateBirthPlace(int? birthPlaceId, ValidationResult result)
    {
        if (!birthPlaceId.HasValue || birthPlaceId.Value <= 0)
        {
            result.AddError(
                nameof(EmployeeEditDto.BirthPlaceId),
                "Поле «Место рождения» обязательно для заполнения. Выберите населённый пункт из списка.");
        }
    }

    private static void ValidatePhone(string? phone, ValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return;
        }

        var trimmed = phone.Trim();
        if (trimmed.Length > ValidationConstants.MaxPhoneLength)
        {
            result.AddError(
                nameof(EmployeeEditDto.Phone),
                $"Телефонный номер не должен превышать {ValidationConstants.MaxPhoneLength} символов.");
            return;
        }

        if (!PhoneCharactersRegex().IsMatch(trimmed) || !HasBalancedParentheses(trimmed))
        {
            result.AddError(
                nameof(EmployeeEditDto.Phone),
                "Некорректный формат телефонного номера. Допускаются цифры, ведущий «+», пробелы, скобки и дефисы (например, +7 (999) 123-45-67).");
            return;
        }

        var digitCount = trimmed.Count(char.IsDigit);
        var minDigits = trimmed.StartsWith('+') ? 10 : 7;
        if (digitCount < minDigits || digitCount > 15)
        {
            result.AddError(
                nameof(EmployeeEditDto.Phone),
                $"Телефонный номер должен содержать от {minDigits} до 15 цифр (сейчас: {digitCount}).");
        }
    }

    private static void ValidateEmail(string? email, ValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        var trimmed = email.Trim();
        if (trimmed.Length > ValidationConstants.MaxEmailLength)
        {
            result.AddError(
                nameof(EmployeeEditDto.Email),
                $"Email не должен превышать {ValidationConstants.MaxEmailLength} символов.");
            return;
        }

        if (trimmed.Contains("..", StringComparison.Ordinal) ||
            !EmailFormatRegex().IsMatch(trimmed) ||
            !MailAddress.TryCreate(trimmed, out var parsedAddress) ||
            !parsedAddress.Address.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
        {
            result.AddError(
                nameof(EmployeeEditDto.Email),
                "Некорректный формат электронной почты (пример: ivanov@company.ru).");
        }
    }

    private static void ValidateAddress(string? address, ValidationResult result)
    {
        if (!string.IsNullOrWhiteSpace(address) &&
            address.Trim().Length > ValidationConstants.MaxAddressLength)
        {
            result.AddError(
                nameof(EmployeeEditDto.Address),
                $"Адрес проживания не должен превышать {ValidationConstants.MaxAddressLength} символов.");
        }
    }

    private static void ValidateSalary(decimal? salary, ValidationResult result)
    {
        if (!salary.HasValue)
        {
            return;
        }

        if (salary.Value < 0)
        {
            result.AddError(
                nameof(EmployeeEditDto.Salary),
                "Текущая зарплата не может быть отрицательной.");
        }
        else if (salary.Value > ValidationConstants.MaxSalary)
        {
            result.AddError(
                nameof(EmployeeEditDto.Salary),
                "Указано слишком большое значение зарплаты.");
        }
    }

    private static bool HasBalancedParentheses(string value)
    {
        int balance = 0;
        foreach (var ch in value)
        {
            if (ch == '(')
            {
                balance++;
                if (balance > 1)
                {
                    return false;
                }
            }
            else if (ch == ')')
            {
                balance--;
                if (balance < 0)
                {
                    return false;
                }
            }
        }

        return balance == 0;
    }
}
