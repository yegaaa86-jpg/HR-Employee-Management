using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.ApiClient;

/// <summary>
/// HTTPS-клиент для обращения к REST API сервера с поддержкой самоподписанного SSL-сертификата и аутентификации по токену.
/// </summary>
public sealed class EmployeeApiClient : IEmployeeApiClient
{
    private const string TokenHeaderName = "X-Api-Token";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly bool _disposeClient;

    public EmployeeApiClient(ApiClientSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var handler = CreateHttpHandler(settings);
        _httpClient = new HttpClient(handler, disposeHandler: true)
        {
            BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(Math.Clamp(settings.TimeoutSeconds, 5, 300))
        };

        var token = settings.ApiToken.Trim();
        _httpClient.DefaultRequestHeaders.Add(TokenHeaderName, token);
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        _disposeClient = true;
    }

    public EmployeeApiClient(HttpClient httpClient, bool disposeClient = false)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _disposeClient = disposeClient;
    }

    public Task<IReadOnlyList<LookupItemDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
        => GetListAsync<LookupItemDto>("api/lookups/departments", cancellationToken);

    public Task<IReadOnlyList<LookupItemDto>> GetPositionsAsync(CancellationToken cancellationToken = default)
        => GetListAsync<LookupItemDto>("api/lookups/positions", cancellationToken);

    public Task<IReadOnlyList<LookupItemDto>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
        => GetListAsync<LookupItemDto>("api/lookups/localities", cancellationToken);

    public Task<IReadOnlyList<EmployeeListItemDto>> SearchEmployeesAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var queryParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(filter.FullNameQuery))
        {
            queryParts.Add($"fullName={Uri.EscapeDataString(filter.FullNameQuery.Trim())}");
        }

        if (filter.DepartmentId is > 0)
        {
            queryParts.Add($"departmentId={filter.DepartmentId.Value}");
        }

        if (filter.BirthDateFrom.HasValue)
        {
            queryParts.Add($"birthDateFrom={Uri.EscapeDataString(filter.BirthDateFrom.Value.ToString("yyyy-MM-dd"))}");
        }

        if (filter.BirthDateTo.HasValue)
        {
            queryParts.Add($"birthDateTo={Uri.EscapeDataString(filter.BirthDateTo.Value.ToString("yyyy-MM-dd"))}");
        }

        var url = queryParts.Count > 0
            ? $"api/employees?{string.Join("&", queryParts)}"
            : "api/employees";

        return GetListAsync<EmployeeListItemDto>(url, cancellationToken);
    }

    public async Task<EmployeeDetailDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await SendSafeAsync(
            () => _httpClient.GetAsync($"api/employees/{id}", cancellationToken))
            .ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return await response.Content
            .ReadFromJsonAsync<EmployeeDetailDto>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<int> CreateEmployeeAsync(EmployeeEditDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        using var response = await SendSafeAsync(
            () => _httpClient.PostAsJsonAsync("api/employees", dto, JsonOptions, cancellationToken))
            .ConfigureAwait(false);

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        var created = await response.Content
            .ReadFromJsonAsync<CreatedIdPayload>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        return created?.Id ?? throw new ApiConnectionException("Веб-сервер не вернул идентификатор созданного работника.");
    }

    public async Task<bool> UpdateEmployeeAsync(int id, EmployeeEditDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        using var response = await SendSafeAsync(
            () => _httpClient.PutAsJsonAsync($"api/employees/{id}", dto, JsonOptions, cancellationToken))
            .ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<bool> DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await SendSafeAsync(
            () => _httpClient.DeleteAsync($"api/employees/{id}", cancellationToken))
            .ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<(byte[] Content, string FileName)?> DownloadEmployeeDocumentAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendSafeAsync(
            () => _httpClient.GetAsync($"api/employees/{id}/document", cancellationToken))
            .ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        var serverFileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"EmployeeCard_{id}.docx";

        return (bytes, serverFileName);
    }

    public void Dispose()
    {
        if (_disposeClient)
        {
            _httpClient.Dispose();
        }
    }

    private async Task<IReadOnlyList<T>> GetListAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var response = await SendSafeAsync(
            () => _httpClient.GetAsync(relativeUrl, cancellationToken))
            .ConfigureAwait(false);

        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        var list = await response.Content
            .ReadFromJsonAsync<List<T>>(JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        return list ?? [];
    }

    private async Task<HttpResponseMessage> SendSafeAsync(Func<Task<HttpResponseMessage>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ApiConnectionException(
                $"Не удалось выполнить HTTPS-запрос к веб-серверу ({_httpClient.BaseAddress}).\n" +
                "Проверьте, что Docker-контейнер веб-сервера запущен, порт HTTPS открыт и сертификат разрешён в настройках.",
                ex);
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new ApiAuthenticationException(
                "Веб-сервер отклонил запрос (HTTP 401 Unauthorized).\n" +
                "Проверьте, что токен Api:ApiToken в клиентском appsettings.json совпадает с токеном сервера (API_AUTH_TOKEN).");
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            ValidationErrorPayload? payload = null;
            try
            {
                payload = await response.Content
                    .ReadFromJsonAsync<ValidationErrorPayload>(JsonOptions, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch
            {
                // Fallback ниже, если тело ответа не соответствует схеме валидации.
            }

            if (payload is not null && (payload.Errors?.Count > 0 || !string.IsNullOrWhiteSpace(payload.Message)))
            {
                var errors = payload.Errors ?? [];
                var summary = !string.IsNullOrWhiteSpace(payload.Message)
                    ? payload.Message
                    : string.Join(Environment.NewLine, errors.Select(e => $"• {e.Message}"));
                throw new ApiValidationException(summary, errors);
            }
        }

        var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        throw new ApiConnectionException(
            $"Веб-сервер вернул ошибку HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).\n{rawBody}");
    }

    private static HttpClientHandler CreateHttpHandler(ApiClientSettings settings)
    {
        var handler = new HttpClientHandler();
        var pinnedThumbprint = NormalizeThumbprint(settings.PinnedCertificateThumbprint);

        if (!string.IsNullOrEmpty(pinnedThumbprint) || settings.AllowSelfSignedCertificate)
        {
            handler.ServerCertificateCustomValidationCallback = (_, cert, _, sslErrors) =>
            {
                if (sslErrors == SslPolicyErrors.None)
                {
                    return true;
                }

                if (cert is null)
                {
                    return false;
                }

                if (!string.IsNullOrEmpty(pinnedThumbprint))
                {
                    using var x509 = new X509Certificate2(cert);
                    var actualSha256 = NormalizeThumbprint(x509.GetCertHashString(HashAlgorithmName.SHA256));
                    var actualSha1 = NormalizeThumbprint(x509.Thumbprint);
                    return string.Equals(actualSha256, pinnedThumbprint, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(actualSha1, pinnedThumbprint, StringComparison.OrdinalIgnoreCase);
                }

                return settings.AllowSelfSignedCertificate;
            };
        }

        return handler;
    }

    private static string NormalizeThumbprint(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Replace(":", string.Empty, StringComparison.Ordinal)
                    .Replace(" ", string.Empty, StringComparison.Ordinal)
                    .Trim();
    }

    private sealed record CreatedIdPayload(int Id);

    private sealed class ValidationErrorPayload
    {
        public string? Message { get; set; }

        public List<ClientValidationError>? Errors { get; set; }
    }
}
