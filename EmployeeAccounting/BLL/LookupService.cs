using EmployeeAccounting.DAL;
using EmployeeAccounting.Models;

namespace EmployeeAccounting.BLL;

/// <summary>
/// Сервис бизнес-логики для получения справочников подразделений, должностей и населённых пунктов.
/// </summary>
public sealed class LookupService : ILookupService
{
    private readonly ILookupRepository _lookupRepository;

    public LookupService(ILookupRepository lookupRepository)
    {
        _lookupRepository = lookupRepository ?? throw new ArgumentNullException(nameof(lookupRepository));
    }

    public Task<IReadOnlyList<Department>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
        => _lookupRepository.GetDepartmentsAsync(cancellationToken);

    public Task<IReadOnlyList<Position>> GetPositionsAsync(CancellationToken cancellationToken = default)
        => _lookupRepository.GetPositionsAsync(cancellationToken);

    public Task<IReadOnlyList<Locality>> GetLocalitiesAsync(CancellationToken cancellationToken = default)
        => _lookupRepository.GetLocalitiesAsync(cancellationToken);
}
