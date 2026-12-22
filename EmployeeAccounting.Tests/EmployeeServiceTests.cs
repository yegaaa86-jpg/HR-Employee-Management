using EmployeeAccounting.BLL;
using EmployeeAccounting.DAL;
using EmployeeAccounting.DTOs;
using EmployeeAccounting.Models;

namespace EmployeeAccounting.Tests;

public sealed class EmployeeServiceTests
{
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
        {
            var removed = Store.RemoveAll(x => x.Id == id) > 0;
            return Task.FromResult(removed);
        }
    }

    private static EmployeeService CreateService(FakeEmployeeRepository repo)
    {
        var photoValidator = new PhotoValidator();
        var employeeValidator = new EmployeeValidator(photoValidator);
        return new EmployeeService(repo, employeeValidator, photoValidator);
    }

    [Fact]
    public async Task SaveAsync_CreateNewEmployee_NormalizesFieldsAndPersists()
    {
        var repo = new FakeEmployeeRepository();
        var service = CreateService(repo);

        var dto = new EmployeeEditDto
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

        var (validation, id) = await service.SaveAsync(dto);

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
    public async Task SaveAsync_UpdateMissingRecord_ReturnsValidationError()
    {
        var repo = new FakeEmployeeRepository();
        var service = CreateService(repo);

        var dto = new EmployeeEditDto
        {
            Id = 999,
            LastName = "Сидоров",
            FirstName = "Сидор",
            MiddleName = "Сидорович",
            BirthDate = new DateTime(1990, 1, 10),
            BirthPlaceId = 1
        };

        var (validation, id) = await service.SaveAsync(dto);

        Assert.False(validation.IsValid);
        Assert.Null(id);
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
