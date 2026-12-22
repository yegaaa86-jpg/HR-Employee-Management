namespace EmployeeAccounting.Api.Middleware;

/// <summary>
/// Middleware строгого запрета обслуживания незашифрованного HTTP с автоматическим редиректом (307) на HTTPS.
/// </summary>
public sealed class HttpsEnforcementMiddleware
{
    private readonly RequestDelegate _next;
    private readonly int _httpsPort;

    public HttpsEnforcementMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _httpsPort = configuration.GetValue("KestrelPorts:HttpsPort", 8443);
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (context.Request.IsHttps)
        {
            return _next(context);
        }

        var hostName = context.Request.Host.Host;
        if (string.IsNullOrWhiteSpace(hostName))
        {
            hostName = "localhost";
        }

        var httpsHost = _httpsPort == 443
            ? new HostString(hostName)
            : new HostString(hostName, _httpsPort);

        var targetUrl = $"https://{httpsHost}{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";
        context.Response.StatusCode = StatusCodes.Status307TemporaryRedirect;
        context.Response.Headers.Location = targetUrl;
        return Task.CompletedTask;
    }
}
