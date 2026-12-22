using EmployeeAccounting.Application.Validation;

namespace EmployeeAccounting.Api.Contracts;

/// <summary>
/// Единый формат ответа REST API при ошибках бизнес-валидации (HTTP 400).
/// </summary>
public sealed class ApiValidationErrorResponse
{
    public string Message { get; set; } = string.Empty;

    public IReadOnlyList<ValidationError> Errors { get; set; } = [];
}

/// <summary>
/// Ответ при успешном создании записи работника (HTTP 201).
/// </summary>
public sealed record CreatedEntityResponse(int Id);
