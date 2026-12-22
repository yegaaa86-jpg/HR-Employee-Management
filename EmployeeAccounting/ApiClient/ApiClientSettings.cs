namespace EmployeeAccounting.ApiClient;

/// <summary>
/// Настройки подключения Desktop-клиента к HTTPS REST API веб-сервера.
/// </summary>
public sealed class ApiClientSettings
{
    public const string SectionName = "Api";

    public string BaseUrl { get; set; } = "https://localhost:8443";

    public string ApiToken { get; set; } = string.Empty;

    public bool AllowSelfSignedCertificate { get; set; } = true;

    public string? PinnedCertificateThumbprint { get; set; }

    public int TimeoutSeconds { get; set; } = 30;
}
