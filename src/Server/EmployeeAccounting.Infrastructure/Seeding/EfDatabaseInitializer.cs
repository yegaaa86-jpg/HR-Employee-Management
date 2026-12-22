using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Domain.Entities;
using EmployeeAccounting.Infrastructure.Persistence;
using EmployeeAccounting.Infrastructure.Reporting;
using Microsoft.EntityFrameworkCore;

namespace EmployeeAccounting.Infrastructure.Seeding;

/// <summary>
/// Инициализатор БД на базе EF Core: автоматически создаёт БД, применяет миграции,
/// загружает справочники из CSV-файлов и сохраняет бинарный .docx шаблон с Content Controls в БД.
/// </summary>
public sealed class EfDatabaseInitializer : IDatabaseInitializer
{
    public const string DefaultTemplateFileName = "employee_card_template.docx";

    private readonly AppDbContext _dbContext;
    private readonly string _seedDataDirectory;
    private readonly bool _seedDemoEmployees;

    public EfDatabaseInitializer(
        AppDbContext dbContext,
        string? seedDataDirectory = null,
        bool seedDemoEmployees = true)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _seedDataDirectory = seedDataDirectory ?? Path.Combine(AppContext.BaseDirectory, "SeedData");
        _seedDemoEmployees = seedDemoEmployees;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_dbContext.Database.IsRelational())
        {
            await _dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _dbContext.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);
        }

        await SeedLookupsFromCsvAsync(cancellationToken).ConfigureAwait(false);
        await SeedDocumentTemplateAsync(cancellationToken).ConfigureAwait(false);

        if (_seedDemoEmployees)
        {
            await SeedDemoEmployeesIfEmptyAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task SeedDocumentTemplateAsync(CancellationToken cancellationToken)
    {
        var exists = await _dbContext.DocumentTemplates
            .AnyAsync(x => x.Code == DocumentTemplate.EmployeeCardCode, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            return;
        }

        var templatePath = Path.Combine(_seedDataDirectory, DefaultTemplateFileName);
        var templateBytes = File.Exists(templatePath)
            ? await File.ReadAllBytesAsync(templatePath, cancellationToken).ConfigureAwait(false)
            : EmployeeCardTemplateBuilder.CreateDefaultTemplateBytes();

        _dbContext.DocumentTemplates.Add(new DocumentTemplate
        {
            Code = DocumentTemplate.EmployeeCardCode,
            FileName = DefaultTemplateFileName,
            Content = templateBytes,
            UpdatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedLookupsFromCsvAsync(CancellationToken cancellationToken)
    {
        var departmentNames = await CsvSeedReader
            .ReadNamesAsync(Path.Combine(_seedDataDirectory, "departments.csv"), cancellationToken)
            .ConfigureAwait(false);

        var positionNames = await CsvSeedReader
            .ReadNamesAsync(Path.Combine(_seedDataDirectory, "positions.csv"), cancellationToken)
            .ConfigureAwait(false);

        var localityNames = await CsvSeedReader
            .ReadNamesAsync(Path.Combine(_seedDataDirectory, "localities.csv"), cancellationToken)
            .ConfigureAwait(false);

        var existingDepts = await _dbContext.Departments
            .Select(x => x.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var deptSet = new HashSet<string>(existingDepts, StringComparer.OrdinalIgnoreCase);

        foreach (var name in departmentNames)
        {
            if (deptSet.Add(name))
            {
                _dbContext.Departments.Add(new Department { Name = name });
            }
        }

        var existingPositions = await _dbContext.Positions
            .Select(x => x.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var posSet = new HashSet<string>(existingPositions, StringComparer.OrdinalIgnoreCase);

        foreach (var name in positionNames)
        {
            if (posSet.Add(name))
            {
                _dbContext.Positions.Add(new Position { Name = name });
            }
        }

        var existingLocalities = await _dbContext.Localities
            .Select(x => x.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var locSet = new HashSet<string>(existingLocalities, StringComparer.OrdinalIgnoreCase);

        foreach (var name in localityNames)
        {
            if (locSet.Add(name))
            {
                _dbContext.Localities.Add(new Locality { Name = name });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedDemoEmployeesIfEmptyAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.Employees.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var departments = await _dbContext.Departments.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var positions = await _dbContext.Positions.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var localities = await _dbContext.Localities.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);

        if (localities.Count == 0)
        {
            return;
        }

        int? FindDept(string name) =>
            departments.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id
            ?? departments.FirstOrDefault()?.Id;

        int? FindPos(string name) =>
            positions.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id
            ?? positions.FirstOrDefault()?.Id;

        int FindCity(string name) =>
            localities.FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id
            ?? localities[0].Id;

        var demoEmployees = new[]
        {
            new Employee
            {
                LastName = "Соколов",
                FirstName = "Алексей",
                MiddleName = "Викторович",
                BirthDate = DateTime.SpecifyKind(new DateTime(1981, 4, 12), DateTimeKind.Unspecified),
                BirthPlaceId = FindCity("Москва"),
                Phone = "+7 (495) 710-20-30",
                Email = "a.sokolov@enterprise.ru",
                Address = "г. Москва, Ленинский пр-т, д. 42, кв. 18",
                PositionId = FindPos("Директор"),
                DepartmentId = FindDept("Руководство"),
                Salary = 320000.00m,
                Notes = "Генеральный директор организации.",
                Photo = PortableAvatarPngGenerator.CreateAvatarPng(25, 103, 210)
            },
            new Employee
            {
                LastName = "Морозова",
                FirstName = "Елена",
                MiddleName = "Сергеевна",
                BirthDate = DateTime.SpecifyKind(new DateTime(1987, 9, 24), DateTimeKind.Unspecified),
                BirthPlaceId = FindCity("Санкт-Петербург"),
                Phone = "+7 (921) 540-18-77",
                Email = "e.morozova@enterprise.ru",
                Address = "г. Москва, ул. Профсоюзная, д. 19, кв. 104",
                PositionId = FindPos("Заместитель директора"),
                DepartmentId = FindDept("Руководство"),
                Salary = 250000.00m,
                Notes = "Курирует операционное управление и развитие персонала.",
                Photo = PortableAvatarPngGenerator.CreateAvatarPng(124, 58, 237)
            },
            new Employee
            {
                LastName = "Ковалёв",
                FirstName = "Дмитрий",
                MiddleName = "Андреевич",
                BirthDate = DateTime.SpecifyKind(new DateTime(1994, 2, 8), DateTimeKind.Unspecified),
                BirthPlaceId = FindCity("Новосибирск"),
                Phone = "+7 (916) 884-63-15",
                Email = "d.kovalev@enterprise.ru",
                Address = "г. Москва, Варшавское ш., д. 87, кв. 51",
                PositionId = FindPos("Старший разработчик"),
                DepartmentId = FindDept("Отдел разработки"),
                Salary = 215000.00m,
                Notes = "Ведущий разработчик внутренних корпоративных систем (.NET / PostgreSQL).",
                Photo = PortableAvatarPngGenerator.CreateAvatarPng(13, 148, 136)
            },
            new Employee
            {
                LastName = "Волкова",
                FirstName = "Анна",
                MiddleName = "Игоревна",
                BirthDate = DateTime.SpecifyKind(new DateTime(1997, 11, 3), DateTimeKind.Unspecified),
                BirthPlaceId = FindCity("Казань"),
                Phone = "+7 (903) 312-49-90",
                Email = "a.volkova@enterprise.ru",
                Address = "г. Москва, ул. Вавилова, д. 14, кв. 29",
                PositionId = FindPos("Специалист по маркетингу"),
                DepartmentId = FindDept("Отдел маркетинга"),
                Salary = 135000.00m,
                Notes = "Отвечает за аналитику рынка и продвижение продукции.",
                Photo = PortableAvatarPngGenerator.CreateAvatarPng(219, 39, 119)
            },
            new Employee
            {
                LastName = "Кузнецов",
                FirstName = "Илья",
                MiddleName = "Николаевич",
                BirthDate = DateTime.SpecifyKind(new DateTime(1985, 7, 19), DateTimeKind.Unspecified),
                BirthPlaceId = FindCity("Екатеринбург"),
                Phone = "+7 (985) 607-41-22",
                Email = "i.kuznetsov@enterprise.ru",
                Address = "г. Подольск, ул. Кирова, д. 31, кв. 7",
                PositionId = FindPos("Мастер производственного цеха"),
                DepartmentId = FindDept("Производственный цех"),
                Salary = 148000.00m,
                Notes = "Руководит сменой и контролем качества на производственной линии.",
                Photo = PortableAvatarPngGenerator.CreateAvatarPng(217, 119, 6)
            }
        };

        _dbContext.Employees.AddRange(demoEmployees);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
