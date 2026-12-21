using EmployeeAccounting.BLL;
using EmployeeAccounting.DAL;
using EmployeeAccounting.DTOs;
using EmployeeAccounting.Models;
using EmployeeAccounting.UI;

namespace EmployeeAccounting.Tests;

public sealed class PostgresAndUiIntegrationTests
{
    private sealed class StubLookupService : ILookupService
    {
        public Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Department>>(
            [
                new Department { Id = 1, Name = "Руководство" },
                new Department { Id = 2, Name = "Отдел разработки" }
            ]);

        public Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Position>>(
            [
                new Position { Id = 1, Name = "Директор" },
                new Position { Id = 2, Name = "Инженер-программист" }
            ]);

        public Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Locality>>(
            [
                new Locality { Id = 1, Name = "Москва" },
                new Locality { Id = 2, Name = "Казань" }
            ]);
    }

    private sealed class StubEmployeeService : IEmployeeService
    {
        private readonly EmployeeValidator _validator = new(new PhotoValidator());
        private readonly PhotoValidator _photoValidator = new();

        public Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
            EmployeeFilterDto filter,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EmployeeListItemDto>>(
            [
                new EmployeeListItemDto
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

        public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult<Employee?>(new Employee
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
                Photo = DemoEmployeeSeeder.CreateAvatarPng("ИИ", Color.RoyalBlue)
            });

        public ValidationResult Validate(EmployeeEditDto dto) => _validator.Validate(dto);

        public ValidationResult ValidatePhoto(byte[]? photoBytes, string? fileName)
            => _photoValidator.Validate(photoBytes, fileName);

        public Task<(ValidationResult Validation, int? EmployeeId)> SaveAsync(
            EmployeeEditDto dto,
            CancellationToken cancellationToken = default)
        {
            var val = _validator.Validate(dto);
            return Task.FromResult((val, val.IsValid ? (int?)(dto.Id ?? 10) : null));
        }

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }

    [Fact]
    public void WinFormsUi_ListAndDetailForms_InstantiateAndEnforceReadOnlyAndTitlesOnStaThread()
    {
        Exception? threadError = null;

        var staThread = new Thread(() =>
        {
            try
            {
                var settings = new DatabaseSettings { Host = "127.0.0.1", DatabaseName = "hr_employees" };
                var empService = new StubEmployeeService();
                var lookupService = new StubLookupService();

                using var listForm = new EmployeeListForm(empService, lookupService, settings);
                Assert.Equal("Список работников организации", listForm.Text);
                _ = listForm.Handle; // Force handle creation & layout

                var grids = FindControls<DataGridView>(listForm);
                var grid = Assert.Single(grids);
                Assert.True(grid.ReadOnly);
                Assert.False(grid.AllowUserToAddRows);
                Assert.False(grid.AllowUserToDeleteRows);
                Assert.Equal(DataGridViewEditMode.EditProgrammatically, grid.EditMode);
                Assert.Equal(DataGridViewSelectionMode.FullRowSelect, grid.SelectionMode);
                Assert.Equal(8, grid.Columns.Count);

                var listButtons = FindControls<Button>(listForm);
                Assert.Equal(6, listButtons.Count);
                Assert.All(listButtons, btn => Assert.NotNull(btn.Image));

                using var createDetailForm = new EmployeeDetailForm(empService, lookupService, settings, employeeId: null);
                Assert.Equal("Карточка работника — создание", createDetailForm.Text);
                _ = createDetailForm.Handle;

                var detailButtons = FindControls<Button>(createDetailForm);
                Assert.Equal(5, detailButtons.Count);
                Assert.All(detailButtons, btn => Assert.NotNull(btn.Image));

                using var editDetailForm = new EmployeeDetailForm(empService, lookupService, settings, employeeId: 1);
                _ = editDetailForm.Handle;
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

    [Fact]
    public async Task LivePostgresEndToEnd_WhenTestEnvConfigured_VerifiesAutoDbInitCsvSeedingCrudFiltersAndByteaPhoto()
    {
        var portRaw = Environment.GetEnvironmentVariable("HR_TEST_PG_PORT");
        var password = Environment.GetEnvironmentVariable("HR_TEST_PG_PASSWORD");
        if (string.IsNullOrWhiteSpace(portRaw) || !int.TryParse(portRaw, out var port))
        {
            // Тест автоматически пропускается, если временный тестовый сервер PostgreSQL не запущен.
            return;
        }

        var dbName = $"hr_test_{Guid.NewGuid():N}"[..24];
        var settings = new DatabaseSettings
        {
            Host = "127.0.0.1",
            Port = port,
            DatabaseName = dbName,
            Username = Environment.GetEnvironmentVariable("HR_TEST_PG_USER") ?? "hr_admin",
            Password = password ?? string.Empty,
            AdminDatabase = "postgres"
        };

        var seedDir = FindRepoSeedDir();
        var factory = new NpgsqlConnectionFactory(settings);
        var initializer = new DatabaseInitializer(factory, seedDir);

        // 1. Двукратный запуск инициализатора для проверки автосоздания БД и идемпотентности CSV
        await initializer.InitializeAsync();
        await initializer.InitializeAsync();

        var lookupRepo = new LookupRepository(factory);
        var employeeRepo = new EmployeeRepository(factory);
        var photoValidator = new PhotoValidator();
        var employeeValidator = new EmployeeValidator(photoValidator);
        var lookupService = new LookupService(lookupRepo);
        var employeeService = new EmployeeService(employeeRepo, employeeValidator, photoValidator);

        var departments = await lookupService.GetDepartmentsAsync();
        var positions = await lookupService.GetPositionsAsync();
        var localities = await lookupService.GetLocalitiesAsync();

        Assert.Equal(5, departments.Count);
        Assert.Equal(8, positions.Count);
        Assert.Equal(10, localities.Count);

        // 2. Наполнение демо-сотрудниками с PNG-фотографиями в BYTEA (и проверка идемпотентности сидера)
        var seededFirst = await DemoEmployeeSeeder.SeedIfEmptyAsync(employeeService, lookupService);
        var seededSecond = await DemoEmployeeSeeder.SeedIfEmptyAsync(employeeService, lookupService);
        Assert.Equal(5, seededFirst);
        Assert.Equal(0, seededSecond);

        // 3. Проверка поиска без фильтров
        var all = await employeeService.SearchAsync(new EmployeeFilterDto());
        Assert.Equal(5, all.Count);

        // 4. Поиск по ФИО без учёта регистра и нескольким словам
        var byName = await employeeService.SearchAsync(new EmployeeFilterDto { FullNameQuery = "ковалёв дмитрий" });
        var kovalevItem = Assert.Single(byName);
        Assert.Equal("Ковалёв", kovalevItem.LastName);

        // 5. Поиск по подразделению
        var devDept = departments.First(d => d.Name == "Отдел разработки");
        var byDept = await employeeService.SearchAsync(new EmployeeFilterDto { DepartmentId = devDept.Id });
        Assert.Single(byDept);

        // 6. Поиск по периоду даты рождения: только С, только ПО, оба
        var onlyFrom = await employeeService.SearchAsync(new EmployeeFilterDto
        {
            BirthDateFrom = new DateTime(1990, 1, 1)
        });
        Assert.Equal(2, onlyFrom.Count); // 1994 и 1997

        var onlyTo = await employeeService.SearchAsync(new EmployeeFilterDto
        {
            BirthDateTo = new DateTime(1986, 12, 31)
        });
        Assert.Equal(2, onlyTo.Count); // 1981 и 1985

        var rangeBoth = await employeeService.SearchAsync(new EmployeeFilterDto
        {
            BirthDateFrom = new DateTime(1985, 1, 1),
            BirthDateTo = new DateTime(1990, 1, 1)
        });
        Assert.Equal(2, rangeBoth.Count); // 1985 и 1987

        // 7. Полное чтение карточки (включая BYTEA-фото) и обновление
        var fullCard = await employeeService.GetByIdAsync(kovalevItem.Id);
        Assert.NotNull(fullCard);
        Assert.NotNull(fullCard!.Photo);
        Assert.True(fullCard.Photo!.Length > 100);

        var newAvatar = DemoEmployeeSeeder.CreateAvatarPng("КД+", Color.DarkGreen);
        var updateDto = new EmployeeEditDto
        {
            Id = fullCard.Id,
            LastName = fullCard.LastName,
            FirstName = fullCard.FirstName,
            MiddleName = fullCard.MiddleName,
            BirthDate = fullCard.BirthDate,
            BirthPlaceId = fullCard.BirthPlaceId,
            Phone = "+7 (999) 000-11-22",
            Email = "kovalev.updated@enterprise.ru",
            Address = "Обновлённый адрес",
            PositionId = fullCard.PositionId,
            DepartmentId = fullCard.DepartmentId,
            Salary = 240000.55m,
            Notes = "Повышение",
            Photo = newAvatar,
            PhotoFileName = "updated.png"
        };

        var (updVal, updId) = await employeeService.SaveAsync(updateDto);
        Assert.True(updVal.IsValid);
        Assert.Equal(fullCard.Id, updId);

        var reloaded = await employeeService.GetByIdAsync(fullCard.Id);
        Assert.NotNull(reloaded);
        Assert.Equal("+7 (999) 000-11-22", reloaded!.Phone);
        Assert.Equal(240000.55m, reloaded.Salary);
        Assert.Equal(newAvatar, reloaded.Photo);

        // 8. Удаление записи
        var deleted = await employeeService.DeleteAsync(fullCard.Id);
        Assert.True(deleted);
        Assert.Null(await employeeService.GetByIdAsync(fullCard.Id));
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

    private static string FindRepoSeedDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EmployeeAccounting.sln")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir!.FullName, "EmployeeAccounting", "SeedData");
    }
}
