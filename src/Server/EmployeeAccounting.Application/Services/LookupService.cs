using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Interfaces;

namespace EmployeeAccounting.Application.Services;

public sealed class LookupService : ILookupService
{
    private readonly ILookupRepository _lookupRepository;

    public LookupService(ILookupRepository lookupRepository)
    {
        _lookupRepository = lookupRepository ?? throw new ArgumentNullException(nameof(lookupRepository));
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _lookupRepository.GetDepartmentsAsync(cancellationToken).ConfigureAwait(false);
        return items.Select(d => new LookupItemDto(d.Id, d.Name)).ToList();
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetPositionsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _lookupRepository.GetPositionsAsync(cancellationToken).ConfigureAwait(false);
        return items.Select(p => new LookupItemDto(p.Id, p.Name)).ToList();
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
    {
        var items = await _lookupRepository.GetLocalitiesAsync(cancellationToken).ConfigureAwait(false);
        return items.Select(l => new LookupItemDto(l.Id, l.Name)).ToList();
    }
}
