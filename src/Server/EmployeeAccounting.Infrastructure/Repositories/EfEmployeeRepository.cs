using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Domain.Entities;
using EmployeeAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeAccounting.Infrastructure.Repositories;

public sealed class EfEmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _dbContext;

    public EfEmployeeRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        IQueryable<Employee> query = _dbContext.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.FullNameQuery))
        {
            var tokens = filter.FullNameQuery
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var token in tokens)
            {
                var pattern = $"%{EscapeLikePattern(token)}%";
                query = query.Where(e =>
                    EF.Functions.ILike(e.LastName, pattern, "\\") ||
                    EF.Functions.ILike(e.FirstName, pattern, "\\") ||
                    EF.Functions.ILike(e.MiddleName, pattern, "\\"));
            }
        }

        if (filter.DepartmentId.HasValue)
        {
            var deptId = filter.DepartmentId.Value;
            query = query.Where(e => e.DepartmentId == deptId);
        }

        if (filter.BirthDateFrom.HasValue)
        {
            var fromDate = DateTime.SpecifyKind(filter.BirthDateFrom.Value.Date, DateTimeKind.Unspecified);
            query = query.Where(e => e.BirthDate >= fromDate);
        }

        if (filter.BirthDateTo.HasValue)
        {
            var toDate = DateTime.SpecifyKind(filter.BirthDateTo.Value.Date, DateTimeKind.Unspecified);
            query = query.Where(e => e.BirthDate <= toDate);
        }

        return await query
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ThenBy(e => e.MiddleName)
            .ThenBy(e => e.Id)
            .Select(e => new EmployeeListItemDto
            {
                Id = e.Id,
                LastName = e.LastName,
                FirstName = e.FirstName,
                MiddleName = e.MiddleName,
                BirthDate = e.BirthDate,
                BirthPlaceName = e.BirthPlace != null ? e.BirthPlace.Name : string.Empty,
                PositionName = e.Position != null ? e.Position.Name : null,
                DepartmentName = e.Department != null ? e.Department.Name : null,
                Phone = e.Phone,
                Email = e.Email,
                Salary = e.Salary
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Employees
            .AsNoTracking()
            .Include(e => e.BirthPlace)
            .Include(e => e.Position)
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employee);

        _dbContext.Employees.Add(employee);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return employee.Id;
    }

    public async Task<bool> UpdateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employee);

        var existing = await _dbContext.Employees
            .FirstOrDefaultAsync(x => x.Id == employee.Id, cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            return false;
        }

        existing.LastName = employee.LastName;
        existing.FirstName = employee.FirstName;
        existing.MiddleName = employee.MiddleName;
        existing.BirthDate = DateTime.SpecifyKind(employee.BirthDate.Date, DateTimeKind.Unspecified);
        existing.BirthPlaceId = employee.BirthPlaceId;
        existing.Phone = employee.Phone;
        existing.Email = employee.Email;
        existing.Address = employee.Address;
        existing.PositionId = employee.PositionId;
        existing.DepartmentId = employee.DepartmentId;
        existing.Salary = employee.Salary;
        existing.Notes = employee.Notes;
        existing.Photo = employee.Photo;

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Employees
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            return false;
        }

        _dbContext.Employees.Remove(existing);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }
}
