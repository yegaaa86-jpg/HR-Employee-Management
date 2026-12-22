using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Application.Interfaces;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CreateAsync(Employee employee, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Employee employee, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
