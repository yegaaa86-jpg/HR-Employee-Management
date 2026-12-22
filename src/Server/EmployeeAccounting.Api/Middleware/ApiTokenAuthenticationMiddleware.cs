using System.Security.Cryptography;
using System.Text;

namespace EmployeeAccounting.Api.Middleware;

/// <summary>
/// Middleware аутентификации по статическому токену из конфигурации сервера для всех обращений к endpoint'ам API.
/// Поддерживает заголовки X-Api-Token и Authorization: Bearer &lt;token&gt;.
/// </summary>
public sealed class ApiTokenAuthenticationMiddleware
{
    public const string TokenHeaderName = "X-Api-Token";
    private const string BearerPrefix = "Bearer ";

    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ApiTokenAuthenticationMiddleware> _logger;

    public ApiTokenAuthenticationMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<ApiTokenAuthenticationMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Разрешаем загрузку веб-страницы документации Swagger UI без токена,
        // при этом вызовы любых API endpoint'ов требуют валидный токен.
        if (IsSwaggerDocumentPath(path))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var configuredToken = _configuration["Authentication:ApiToken"];
        if (string.IsNullOrWhiteSpace(configuredToken))
        {
            _logger.LogError("На сервере не настроен Authentication:ApiToken.");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Ошибка конфигурации сервера: не задан токен аутентификации API."
            }).ConfigureAwait(false);
            return;
        }

        var providedToken = ExtractToken(context.Request);
        if (string.IsNullOrEmpty(providedToken) || !TokensEqualConstantTime(providedToken, configuredToken))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await context.Response.WriteAsJsonAsync(new
            {
                message = "Доступ запрещён: отсутствует или указан недействительный токен аутентификации."
            }).ConfigureAwait(false);
            return;
        }

        await _next(context).ConfigureAwait(false);
    }

    private static bool IsSwaggerDocumentPath(string path)
    {
        return path.Equals("/", StringComparison.Ordinal) ||
               path.Equals("/swagger", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWith("/swagger/", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWith("/openapi/", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ExtractToken(HttpRequest request)
    {
        if (request.Headers.TryGetValue(TokenHeaderName, out var customHeader) &&
            !string.IsNullOrWhiteSpace(customHeader))
        {
            return customHeader.ToString().Trim();
        }

        if (request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var raw = authHeader.ToString().Trim();
            if (raw.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return raw[BearerPrefix.Length..].Trim();
            }
        }

        return null;
    }

    private static bool TokensEqualConstantTime(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
