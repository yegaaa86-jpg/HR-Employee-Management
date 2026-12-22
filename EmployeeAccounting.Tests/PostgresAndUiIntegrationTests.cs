using System.Net;
using EmployeeAccounting.ApiClient;
using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Domain.Entities;
using EmployeeAccounting.Infrastructure.Seeding;
using EmployeeAccounting.UI;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EmployeeAccounting.Tests;

public sealed class ApiSecurityAndUiTests
{
    private const string TestApiToken = "Test_Stage2_Secret_Token_2026";

    private sealed class StubApiClient : IEmployeeApiClient
    {
        public Task<IReadOnlyList<EmployeeAccounting.DTOs.LookupItemDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeAccounting.DTOs.LookupItemDto>>(
            [
                new(1, "Руководство"),
                new(2, "Отдел разработки")
            ]);

        public Task<IReadOnlyList<EmployeeAccounting.DTOs.LookupItemDto>> GetPositionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeAccounting.DTOs.LookupItemDto>>(
            [
                new(1, "Директор"),
                new(2, "Инженер-программист")
            ]);

        public Task<IReadOnlyList<EmployeeAccounting.DTOs.LookupItemDto>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeAccounting.DTOs.LookupItemDto>>(
            [
                new(1, "Москва"),
                new(2, "Казань")
            ]);

        public Task<IReadOnlyList<EmployeeAccounting.DTOs.EmployeeListItemDto>> SearchEmployeesAsync(
            EmployeeAccounting.DTOs.EmployeeFilterDto filter,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeAccounting.DTOs.EmployeeListItemDto>>(
            [
                new EmployeeAccounting.DTOs.EmployeeListItemDto
                {
                    Id = 1,
                    LastName = "Иванов",
                    FirstName = "Иван",
                    MiddleName = "Иванович",
                    BirthDate = new DateTime(1990, 5, 10),
                    BirthPlaceName = "Москва",
                    PositionName = "Инженер-программист",
                    DepartmentName = "Отдел разработки",
                    Phone = "+7 (999) 123-45-67",
                    Email = "ivanov@company.ru",
                    Salary = 180000m
                }
            ]);

        public Task<EmployeeAccounting.DTOs.EmployeeDetailDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult<EmployeeAccounting.DTOs.EmployeeDetailDto?>(new EmployeeAccounting.DTOs.EmployeeDetailDto
            {
                Id = id,
                LastName = "Иванов",
                FirstName = "Иван",
                MiddleName = "Иванович",
                BirthDate = new DateTime(1990, 5, 10),
                BirthPlaceId = 1,
                BirthPlaceName = "Москва",
                PositionId = 2,
                DepartmentId = 2,
                Phone = "+7 (999) 123-45-67",
                Email = "ivanov@company.ru",
                Salary = 180000m,
                Photo = PortableAvatarPngGenerator.CreateAvatarPng(25, 103, 210)
            });

        public Task<int> CreateEmployeeAsync(EmployeeAccounting.DTOs.EmployeeEditDto dto, CancellationToken cancellationToken = default)
            => Task.FromResult(10);

        public Task<bool> UpdateEmployeeAsync(int id, EmployeeAccounting.DTOs.EmployeeEditDto dto, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<bool> DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<(byte[] Content, string FileName)?> DownloadEmployeeDocumentAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult<(byte[] Content, string FileName)?>(new([1, 2, 3], "card.docx"));

        public void Dispose()
        {
        }
    }

    private sealed class InMemoryLookupRepo : ILookupRepository
    {
        public Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Department>>([new Department { Id = 1, Name = "Руководство" }]);

        public Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Position>>([new Position { Id = 1, Name = "Директор" }]);

        public Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Locality>>([new Locality { Id = 1, Name = "Москва" }]);

        public Task<bool> LocalityExistsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(id == 1);
        public Task<bool> PositionExistsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(id == 1);
        public Task<bool> DepartmentExistsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(id == 1);
    }

    private sealed class InMemoryEmployeeRepo : IEmployeeRepository
    {
        public Task<IReadOnlyList<EmployeeAccounting.Application.DTOs.EmployeeListItemDto>> SearchAsync(
            EmployeeAccounting.Application.DTOs.EmployeeFilterDto filter,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeAccounting.Application.DTOs.EmployeeListItemDto>>([]);

        public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult<Employee?>(id == 1
                ? new Employee
                {
                    Id = 1,
                    LastName = "Иванов",
                    FirstName = "Иван",
                    MiddleName = "Иванович",
                    BirthDate = new DateTime(1990, 5, 10),
                    BirthPlaceId = 1,
                    BirthPlace = new Locality { Id = 1, Name = "Москва" },
                    Position = new Position { Id = 1, Name = "Директор" },
                    Department = new Department { Id = 1, Name = "Руководство" },
                    Photo = PortableAvatarPngGenerator.CreateAvatarPng(25, 103, 210)
                }
                : null);

        public Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken = default)
            => Task.FromResult(1);

        public Task<bool> UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }

    private sealed class InMemoryTemplateRepo : IDocumentTemplateRepository
    {
        private readonly byte[] _bytes = EmployeeAccounting.Infrastructure.Reporting.EmployeeCardTemplateBuilder.CreateDefaultTemplateBytes();

        public Task<DocumentTemplate?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
            => Task.FromResult<DocumentTemplate?>(new DocumentTemplate
            {
                Id = 1,
                Code = code,
                FileName = "employee_card_template.docx",
                Content = _bytes,
                UpdatedAtUtc = DateTime.UtcNow
            });
    }

    private sealed class NoOpDbInitializer : IDatabaseInitializer
    {
        public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class CustomWebAppFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EmployeeAccounting.sln")))
            {
                dir = dir.Parent;
            }

            builder.UseContentRoot(Path.Combine(dir!.FullName, "src", "Server", "EmployeeAccounting.Api"));
            builder.UseSetting("KestrelPorts:Enabled", "false");
            builder.UseSetting("KestrelPorts:HttpsPort", "8443");
            builder.UseSetting("Database:AutoInitializeOnStartup", "false");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=unused_in_test;Username=u;Password=p");
            builder.UseSetting("Authentication:ApiToken", TestApiToken);

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["KestrelPorts:Enabled"] = "false",
                    ["KestrelPorts:HttpsPort"] = "8443",
                    ["Database:AutoInitializeOnStartup"] = "false",
                    ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=unused_in_test;Username=u;Password=p",
                    ["Authentication:ApiToken"] = TestApiToken
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDatabaseInitializer>();
                services.RemoveAll<ILookupRepository>();
                services.RemoveAll<IEmployeeRepository>();
                services.RemoveAll<IDocumentTemplateRepository>();

                services.AddScoped<IDatabaseInitializer, NoOpDbInitializer>();
                services.AddScoped<ILookupRepository, InMemoryLookupRepo>();
                services.AddScoped<IEmployeeRepository, InMemoryEmployeeRepo>();
                services.AddScoped<IDocumentTemplateRepository, InMemoryTemplateRepo>();
            });
        }
    }

    [Fact]
    public async Task ApiPipeline_EnforcesHttpsRedirectTokenMiddlewareAndExposesSwagger()
    {
        using var factory = new CustomWebAppFactory();
        using var httpClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost:8080"),
            AllowAutoRedirect = false
        });

        // 1. Незащищённый HTTP-запрос обязан перенаправляться на HTTPS (307)
        using var plainHttpResp = await httpClient.GetAsync("/api/employees");
        Assert.Equal(HttpStatusCode.TemporaryRedirect, plainHttpResp.StatusCode);
        Assert.StartsWith("https://localhost:8443/api/employees", plainHttpResp.Headers.Location?.ToString());

        using var httpsClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:8443"),
            AllowAutoRedirect = false
        });

        // 2. Swagger спецификация доступна по HTTPS
        using var swaggerResp = await httpsClient.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, swaggerResp.StatusCode);

        // 3. Обращение к API без токена отклоняется (401)
        using var noTokenResp = await httpsClient.GetAsync("/api/employees");
        Assert.Equal(HttpStatusCode.Unauthorized, noTokenResp.StatusCode);

        // 4. Обращение с неверным токеном отклоняется (401)
        using var badReq = new HttpRequestMessage(HttpMethod.Get, "/api/lookups/departments");
        badReq.Headers.Add("X-Api-Token", "wrong_token");
        using var badTokenResp = await httpsClient.SendAsync(badReq);
        Assert.Equal(HttpStatusCode.Unauthorized, badTokenResp.StatusCode);

        // 5. Обращение с валидным токеном проходит успешно (200) + работает через EmployeeApiClient
        httpsClient.DefaultRequestHeaders.Add("X-Api-Token", TestApiToken);
        using var apiWrapper = new EmployeeApiClient(httpsClient, disposeClient: false);

        var depts = await apiWrapper.GetDepartmentsAsync();
        Assert.Single(depts);
        Assert.Equal("Руководство", depts[0].Name);

        // 5b. Скачивание сформированного .docx документа работника по REST API
        var docResult = await apiWrapper.DownloadEmployeeDocumentAsync(1);
        Assert.NotNull(docResult);
        Assert.NotEmpty(docResult!.Value.Content);
        Assert.EndsWith(".docx", docResult.Value.FileName, StringComparison.OrdinalIgnoreCase);

        // 6. Серверная валидация возвращает структурированные ошибки в EmployeeApiClient (400 -> ApiValidationException)
        var valEx = await Assert.ThrowsAsync<ApiValidationException>(() =>
            apiWrapper.CreateEmployeeAsync(new EmployeeAccounting.DTOs.EmployeeEditDto
            {
                LastName = "",
                FirstName = "",
                MiddleName = "",
                BirthDate = null,
                BirthPlaceId = null
            }));
        Assert.True(valEx.Errors.Count >= 5);
    }

    [Fact]
    public void WinFormsUi_ListAndDetailForms_InstantiateAndEnforceReadOnlyAndTitlesOnStaThread()
    {
        Exception? threadError = null;

        var staThread = new Thread(() =>
        {
            try
            {
                var settings = new ApiClientSettings
                {
                    BaseUrl = "https://localhost:8443",
                    ApiToken = TestApiToken
                };
                using var stubClient = new StubApiClient();

                using var listForm = new EmployeeListForm(stubClient, settings);
                Assert.Equal("Список работников организации", listForm.Text);
                _ = listForm.Handle;

                var grids = FindControls<DataGridView>(listForm);
                var grid = Assert.Single(grids);
                Assert.True(grid.ReadOnly);
                Assert.False(grid.AllowUserToAddRows);
                Assert.False(grid.AllowUserToDeleteRows);
                Assert.Equal(DataGridViewEditMode.EditProgrammatically, grid.EditMode);
                Assert.Equal(DataGridViewSelectionMode.FullRowSelect, grid.SelectionMode);
                Assert.Equal(8, grid.Columns.Count);

                var listButtons = FindControls<Button>(listForm);
                Assert.Equal(7, listButtons.Count);
                Assert.All(listButtons, btn => Assert.NotNull(btn.Image));

                using var createDetailForm = new EmployeeDetailForm(stubClient, employeeId: null);
                Assert.Equal("Карточка работника — создание", createDetailForm.Text);
                _ = createDetailForm.Handle;

                var detailButtons = FindControls<Button>(createDetailForm);
                Assert.Equal(6, detailButtons.Count);
                Assert.All(detailButtons, btn => Assert.NotNull(btn.Image));
            }
            catch (Exception ex)
            {
                threadError = ex;
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join();

        if (threadError is not null)
        {
            throw new InvalidOperationException("Ошибка STA-теста WinForms UI", threadError);
        }
    }

    private static List<T> FindControls<T>(Control root) where T : Control
    {
        var list = new List<T>();
        foreach (Control child in root.Controls)
        {
            if (child is T match)
            {
                list.Add(match);
            }

            list.AddRange(FindControls<T>(child));
        }

        return list;
    }
}
