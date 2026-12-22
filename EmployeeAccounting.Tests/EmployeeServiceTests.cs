using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Application.Services;
using EmployeeAccounting.Application.Validation;
using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Tests;

public sealed class EmployeeServiceTests
{
    private sealed class FakeLookupRepository : ILookupRepository
    {
        public Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Department>>([new Department { Id = 1, Name = "Отдел разработки" }]);

        public Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Position>>([new Position { Id = 1, Name = "Инженер-программист" }]);

        public Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Locality>>([new Locality { Id = 1, Name = "Москва" }, new Locality { Id = 2, Name = "Казань" }]);

        public Task<bool> LocalityExistsAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(id is 1 or 2);

        public Task<bool> PositionExistsAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(id == 1);

        public Task<bool> DepartmentExistsAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(id == 1);
    }

    private sealed class FakeEmployeeRepository : IEmployeeRepository
    {
        public List<Employee> Store { get; } = [];
        public EmployeeFilterDto? LastFilter { get; private set; }
        private int _nextId = 1;

        public Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
            EmployeeFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            LastFilter = filter;
            IReadOnlyList<EmployeeListItemDto> items = Store
                .Select(e => new EmployeeListItemDto
                {
                    Id = e.Id,
                    LastName = e.LastName,
                    FirstName = e.FirstName,
                    MiddleName = e.MiddleName,
                    BirthDate = e.BirthDate,
                    BirthPlaceName = "Москва",
                    Salary = e.Salary
                })
                .ToList();
            return Task.FromResult(items);
        }

        public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Store.FirstOrDefault(x => x.Id == id));

        public Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken = default)
        {
            employee.Id = _nextId++;
            Store.Add(employee);
            return Task.FromResult(employee.Id);
        }

        public Task<bool> UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
        {
            var idx = Store.FindIndex(x => x.Id == employee.Id);
            if (idx < 0)
            {
                return Task.FromResult(false);
            }

            Store[idx] = employee;
            return Task.FromResult(true);
        }

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Store.RemoveAll(x => x.Id == id) > 0);
    }

    private sealed class FakeDocumentTemplateRepository : IDocumentTemplateRepository
    {
        private readonly byte[] _template = EmployeeAccounting.Infrastructure.Reporting.EmployeeCardTemplateBuilder.CreateDefaultTemplateBytes();

        public Task<DocumentTemplate?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
            => Task.FromResult<DocumentTemplate?>(new DocumentTemplate
            {
                Id = 1,
                Code = code,
                FileName = "employee_card_template.docx",
                Content = _template,
                UpdatedAtUtc = DateTime.UtcNow
            });
    }

    private static EmployeeService CreateService(FakeEmployeeRepository repo)
    {
        var photoValidator = new PhotoValidator();
        var employeeValidator = new EmployeeValidator(photoValidator);
        return new EmployeeService(
            repo,
            new FakeLookupRepository(),
            new FakeDocumentTemplateRepository(),
            new EmployeeAccounting.Infrastructure.Reporting.AsposeWordReportGenerator(),
            employeeValidator);
    }

    [Fact]
    public async Task CreateAsync_ValidEmployee_NormalizesFieldsAndPersists()
    {
        var repo = new FakeEmployeeRepository();
        var service = CreateService(repo);

        var dto = new EmployeeUpsertRequestDto
        {
            LastName = "  Петров ",
            FirstName = " Пётр ",
            MiddleName = " Петрович ",
            BirthDate = new DateTime(1988, 3, 20, 14, 30, 0),
            BirthPlaceId = 2,
            Phone = "   ",
            Email = "  petrov@company.ru ",
            Salary = 98765.436m
        };

        var (validation, id) = await service.CreateAsync(dto);

        Assert.True(validation.IsValid);
        Assert.Equal(1, id);
        var saved = Assert.Single(repo.Store);
        Assert.Equal("Петров", saved.LastName);
        Assert.Equal("Пётр", saved.FirstName);
        Assert.Equal("Петрович", saved.MiddleName);
        Assert.Equal(new DateTime(1988, 3, 20), saved.BirthDate);
        Assert.Null(saved.Phone);
        Assert.Equal("petrov@company.ru", saved.Email);
        Assert.Equal(98765.44m, saved.Salary);
    }

    [Fact]
    public async Task UpdateAsync_MissingRecord_ReturnsFoundFalse()
    {
        var repo = new FakeEmployeeRepository();
        var service = CreateService(repo);

        var dto = new EmployeeUpsertRequestDto
        {
            LastName = "Сидоров",
            FirstName = "Сидор",
            MiddleName = "Сидорович",
            BirthDate = new DateTime(1990, 1, 10),
            BirthPlaceId = 1
        };

        var (validation, found) = await service.UpdateAsync(999, dto);

        Assert.True(validation.IsValid);
        Assert.False(found);
    }

    [Fact]
    public async Task SearchAsync_BirthDateFromAfterBirthDateTo_ThrowsArgumentException()
    {
        var repo = new FakeEmployeeRepository();
        var service = CreateService(repo);

        var invalidFilter = new EmployeeFilterDto
        {
            BirthDateFrom = new DateTime(2000, 12, 31),
            BirthDateTo = new DateTime(2000, 1, 1)
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.SearchAsync(invalidFilter));
    }

    [Fact]
    public async Task SearchAsync_PartialDatePeriod_NormalizesAndDelegatesToRepository()
    {
        var repo = new FakeEmployeeRepository();
        var service = CreateService(repo);

        await service.SearchAsync(new EmployeeFilterDto
        {
            FullNameQuery = "  Иванов  ",
            DepartmentId = 0,
            BirthDateFrom = new DateTime(1990, 5, 1, 18, 45, 0),
            BirthDateTo = null
        });

        Assert.NotNull(repo.LastFilter);
        Assert.Equal("Иванов", repo.LastFilter!.FullNameQuery);
        Assert.Null(repo.LastFilter.DepartmentId);
        Assert.Equal(new DateTime(1990, 5, 1), repo.LastFilter.BirthDateFrom);
        Assert.Null(repo.LastFilter.BirthDateTo);
    }
}
