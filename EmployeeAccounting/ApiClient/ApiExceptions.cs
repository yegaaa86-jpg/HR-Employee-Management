namespace EmployeeAccounting.ApiClient;

/// <summary>
/// Ошибка валидации отдельного поля, возвращённая веб-сервером (HTTP 400).
/// </summary>
public sealed record ClientValidationError(string FieldName, string Message);

/// <summary>
/// Исключение ошибок валидации бизнес-правил на стороне веб-сервера.
/// </summary>
public sealed class ApiValidationException : Exception
{
    public ApiValidationException(string message, IReadOnlyList<ClientValidationError> errors)
        : base(message)
    {
        Errors = errors ?? [];
    }

    public IReadOnlyList<ClientValidationError> Errors { get; }
}

/// <summary>
/// Исключение ошибки аутентификации по токену (HTTP 401).
/// </summary>
public sealed class ApiAuthenticationException : Exception
{
    public ApiAuthenticationException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Исключение сетевого взаимодействия с HTTPS REST API.
/// </summary>
public sealed class ApiConnectionException : Exception
{
    public ApiConnectionException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
