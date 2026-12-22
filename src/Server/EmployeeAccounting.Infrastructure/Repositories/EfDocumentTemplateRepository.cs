using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Domain.Entities;
using EmployeeAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmployeeAccounting.Infrastructure.Repositories;

public sealed class EfDocumentTemplateRepository : IDocumentTemplateRepository
{
    private readonly AppDbContext _dbContext;

    public EfDocumentTemplateRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public Task<DocumentTemplate?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return _dbContext.DocumentTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code == code, cancellationToken);
    }
}
