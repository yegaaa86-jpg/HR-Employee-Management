using System.Net.Mail;
using System.Text.RegularExpressions;
using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Domain.Constants;

namespace EmployeeAccounting.Application.Validation;

/// <summary>
/// Серверный валидатор карточки работника (обязательные поля, телефон, email, дата рождения, зарплата, фото).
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

    public ValidationResult Validate(EmployeeUpsertRequestDto dto)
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

    private static void ValidateRequiredName(string? value, string fieldName, string displayName, ValidationResult result)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            result.AddError(fieldName, $"Поле «{displayName}» обязательно для заполнения.");
            return;
        }

        if (trimmed.Length > DomainValidationConstants.MaxNameLength)
        {
            result.AddError(fieldName, $"Поле «{displayName}» не должно превышать {DomainValidationConstants.MaxNameLength} символов.");
        }
    }

    private static void ValidateBirthDate(DateTime? birthDate, ValidationResult result)
    {
        if (!birthDate.HasValue)
        {
            result.AddError(nameof(EmployeeUpsertRequestDto.BirthDate), "Поле «Дата рождения» обязательно для заполнения.");
            return;
        }

        var date = birthDate.Value.Date;
        if (date > DateTime.Today)
        {
            result.AddError(nameof(EmployeeUpsertRequestDto.BirthDate), "Дата рождения не может быть позже сегодняшней даты.");
        }
        else if (date < DomainValidationConstants.MinBirthDate)
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.BirthDate),
                $"Дата рождения не может быть раньше {DomainValidationConstants.MinBirthDate:dd.MM.yyyy}.");
        }
    }

    private static void ValidateBirthPlace(int? birthPlaceId, ValidationResult result)
    {
        if (!birthPlaceId.HasValue || birthPlaceId.Value <= 0)
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.BirthPlaceId),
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
        if (trimmed.Length > DomainValidationConstants.MaxPhoneLength)
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.Phone),
                $"Телефонный номер не должен превышать {DomainValidationConstants.MaxPhoneLength} символов.");
            return;
        }

        if (!PhoneCharactersRegex().IsMatch(trimmed) || !HasBalancedParentheses(trimmed))
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.Phone),
                "Некорректный формат телефонного номера. Допускаются цифры, ведущий «+», пробелы, скобки и дефисы (например, +7 (999) 123-45-67).");
            return;
        }

        var digitCount = trimmed.Count(char.IsDigit);
        var minDigits = trimmed.StartsWith('+') ? 10 : 7;
        if (digitCount < minDigits || digitCount > 15)
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.Phone),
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
        if (trimmed.Length > DomainValidationConstants.MaxEmailLength)
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.Email),
                $"Email не должен превышать {DomainValidationConstants.MaxEmailLength} символов.");
            return;
        }

        if (trimmed.Contains("..", StringComparison.Ordinal) ||
            !EmailFormatRegex().IsMatch(trimmed) ||
            !MailAddress.TryCreate(trimmed, out var parsedAddress) ||
            !parsedAddress.Address.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.Email),
                "Некорректный формат электронной почты (пример: ivanov@company.ru).");
        }
    }

    private static void ValidateAddress(string? address, ValidationResult result)
    {
        if (!string.IsNullOrWhiteSpace(address) &&
            address.Trim().Length > DomainValidationConstants.MaxAddressLength)
        {
            result.AddError(
                nameof(EmployeeUpsertRequestDto.Address),
                $"Адрес проживания не должен превышать {DomainValidationConstants.MaxAddressLength} символов.");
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
            result.AddError(nameof(EmployeeUpsertRequestDto.Salary), "Текущая зарплата не может быть отрицательной.");
        }
        else if (salary.Value > DomainValidationConstants.MaxSalary)
        {
            result.AddError(nameof(EmployeeUpsertRequestDto.Salary), "Указано слишком большое значение зарплаты.");
        }
    }

    private static bool HasBalancedParentheses(string value)
    {
        var balance = 0;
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
