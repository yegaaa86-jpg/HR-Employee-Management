using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Domain.Entities;
using EmployeeAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeAccounting.Infrastructure.Repositories;

public sealed class EfLookupRepository : ILookupRepository
{
    private readonly AppDbContext _dbContext;

    public EfLookupRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Departments
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Positions
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
        => await _dbContext.Localities
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task<bool> LocalityExistsAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Localities.AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> PositionExistsAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Positions.AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> DepartmentExistsAsync(int id, CancellationToken cancellationToken = default)
        => _dbContext.Departments.AnyAsync(x => x.Id == id, cancellationToken);
}
