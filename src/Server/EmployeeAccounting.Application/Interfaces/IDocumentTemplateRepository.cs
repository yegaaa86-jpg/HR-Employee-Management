using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Application.Interfaces;

public interface IDocumentTemplateRepository
{
    Task<DocumentTemplate?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
