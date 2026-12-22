using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeAccounting.Api.Controllers;

/// <summary>
/// Получение справочных данных организации (подразделения, должности, населённые пункты).
/// </summary>
[ApiController]
[Route("api/lookups")]
[Produces("application/json")]
public sealed class LookupsController : ControllerBase
{
    private readonly ILookupService _lookupService;

    public LookupsController(ILookupService lookupService)
    {
        _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
    }

    /// <summary>
    /// Возвращает список подразделений организации.
    /// </summary>
    [HttpGet("departments")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetDepartments(CancellationToken cancellationToken)
    {
        var items = await _lookupService.GetDepartmentsAsync(cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }

    /// <summary>
    /// Возвращает список должностей организации.
    /// </summary>
    [HttpGet("positions")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetPositions(CancellationToken cancellationToken)
    {
        var items = await _lookupService.GetPositionsAsync(cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }

    /// <summary>
    /// Возвращает список населённых пунктов (мест рождения).
    /// </summary>
    [HttpGet("localities")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetLocalities(CancellationToken cancellationToken)
    {
        var items = await _lookupService.GetLocalitiesAsync(cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }
}
