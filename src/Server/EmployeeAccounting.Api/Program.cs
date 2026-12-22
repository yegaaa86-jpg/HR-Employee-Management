using System.Reflection;
using EmployeeAccounting.Api.Middleware;
using EmployeeAccounting.Api.Security;
using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Application.Services;
using EmployeeAccounting.Application.Validation;
using EmployeeAccounting.Infrastructure;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var useCustomKestrelPorts = builder.Configuration.GetValue("KestrelPorts:Enabled", true);
if (useCustomKestrelPorts)
{
    var httpPort = builder.Configuration.GetValue("KestrelPorts:HttpPort", 8080);
    var httpsPort = builder.Configuration.GetValue("KestrelPorts:HttpsPort", 8443);
    var certPath = builder.Configuration["Tls:CertificatePath"]
                   ?? Path.Combine(AppContext.BaseDirectory, "certs", "server-https.pfx");
    var certPassword = builder.Configuration["Tls:CertificatePassword"];
    var extraSan = builder.Configuration["Tls:ExtraSubjectAlternativeName"];

    var certificate = SelfSignedCertificateProvider.LoadOrCreate(certPath, certPassword, extraSan);

    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Limits.MaxRequestBodySize = 25 * 1024 * 1024;
        options.ListenAnyIP(httpPort);
        options.ListenAnyIP(httpsPort, listenOptions =>
        {
            listenOptions.UseHttps(certificate);
        });
    });
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:DefaultConnection.");

var seedDemoEmployees = builder.Configuration.GetValue("Database:SeedDemoEmployees", true);
var seedDirectory = builder.Configuration["Database:SeedDataDirectory"]
    ?? Path.Combine(AppContext.BaseDirectory, "SeedData");

builder.Services.AddInfrastructure(connectionString, seedDirectory, seedDemoEmployees);

builder.Services.AddScoped<IPhotoValidator, PhotoValidator>();
builder.Services.AddScoped<IEmployeeValidator, EmployeeValidator>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "HR Employee Management API",
        Version = "v1",
        Description = "REST API сервера учёта работников организации (HTTPS + Token Authentication + EF Core PostgreSQL)."
    });

    options.AddSecurityDefinition("ApiToken", new OpenApiSecurityScheme
    {
        Name = ApiTokenAuthenticationMiddleware.TokenHeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Введите статический токен доступа из конфигурации сервера (заголовок X-Api-Token)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("ApiToken", document)] = []
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

if (app.Configuration.GetValue("Database:AutoInitializeOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await initializer.InitializeAsync();
}

// 1. Строгий редирект любого незашифрованного HTTP-трафика на HTTPS
app.UseMiddleware<HttpsEnforcementMiddleware>();

// 2. Страница документации всех endpoint'ов (Swagger UI)
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "HR Employee Management API v1");
    options.DocumentTitle = "HR Employee Management API — Документация";
});

app.MapGet("/", () => Results.Redirect("/swagger"));

// 3. Проверка токена аутентификации при обращении к любому из endpoint'ов API
app.UseMiddleware<ApiTokenAuthenticationMiddleware>();

app.MapControllers();

app.Run();

public partial class Program;
