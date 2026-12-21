namespace EmployeeAccounting.BLL;

/// <summary>
/// Результат проверки корректности данных сущности.
/// </summary>
public sealed class ValidationResult
{
    private readonly List<ValidationError> _errors = [];

    public bool IsValid => _errors.Count == 0;

    public IReadOnlyList<ValidationError> Errors => _errors;

    public void AddError(string fieldName, string message)
    {
        _errors.Add(new ValidationError(fieldName, message));
    }

    public string ToSummaryMessage()
    {
        return string.Join(Environment.NewLine, _errors.Select(e => $"• {e.Message}"));
    }
}

/// <summary>
/// Отдельная ошибка валидации поля.
/// </summary>
public sealed record ValidationError(string FieldName, string Message);
