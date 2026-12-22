using EmployeeAccounting.Api.Contracts;
using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Services;
using EmployeeAccounting.Application.Validation;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeAccounting.Api.Controllers;

/// <summary>
/// Управление учётными карточками работников организации.
/// </summary>
[ApiController]
[Route("api/employees")]
[Produces("application/json")]
public sealed class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
    }

    /// <summary>
    /// Поиск и фильтрация списка работников по ФИО, подразделению и периоду даты рождения.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<EmployeeListItemDto>>> Search(
        [FromQuery] string? fullName,
        [FromQuery] int? departmentId,
        [FromQuery] DateTime? birthDateFrom,
        [FromQuery] DateTime? birthDateTo,
        CancellationToken cancellationToken)
    {
        try
        {
            var filter = new EmployeeFilterDto
            {
                FullNameQuery = fullName,
                DepartmentId = departmentId,
                BirthDateFrom = birthDateFrom,
                BirthDateTo = birthDateTo
            };

            var items = await _employeeService.SearchAsync(filter, cancellationToken).ConfigureAwait(false);
            return Ok(items);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ApiValidationErrorResponse
            {
                Message = ex.Message,
                Errors = [new ValidationError("BirthDateRange", ex.Message)]
            });
        }
    }

    /// <summary>
    /// Возвращает полную карточку работника по идентификатору (включая фотографию).
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EmployeeDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (employee is null)
        {
            return NotFound(new { message = $"Работник с идентификатором {id} не найден." });
        }

        return Ok(employee);
    }

    /// <summary>
    /// Создаёт новую учётную карточку работника.
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [ProducesResponseType(typeof(CreatedEntityResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreatedEntityResponse>> Create(
        [FromBody] EmployeeUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var (validation, employeeId) = await _employeeService.CreateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid || !employeeId.HasValue)
        {
            return BadRequest(ToValidationErrorResponse(validation));
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = employeeId.Value },
            new CreatedEntityResponse(employeeId.Value));
    }

    /// <summary>
    /// Обновляет существующую карточку работника.
    /// </summary>
    [HttpPut("{id:int}")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] EmployeeUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var (validation, found) = await _employeeService.UpdateAsync(id, request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationErrorResponse(validation));
        }

        if (!found)
        {
            return NotFound(new { message = $"Работник с идентификатором {id} не найден." });
        }

        return Ok(new { id });
    }

    /// <summary>
    /// Удаляет запись работника по идентификатору.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _employeeService.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        if (!deleted)
        {
            return NotFound(new { message = $"Работник с идентификатором {id} не найден." });
        }

        return NoContent();
    }

    /// <summary>
    /// Генерирует карточку работника в формате Word (.docx) на основе бинарного шаблона из БД (включая фотографию).
    /// </summary>
    [HttpGet("{id:int}/document")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadDocument(int id, CancellationToken cancellationToken)
    {
        var document = await _employeeService.GenerateDocumentAsync(id, cancellationToken).ConfigureAwait(false);
        if (document is null)
        {
            return NotFound(new { message = $"Работник с идентификатором {id} не найден." });
        }

        return File(document.Content, document.ContentType, document.FileName);
    }

    private static ApiValidationErrorResponse ToValidationErrorResponse(ValidationResult validation)
    {
        return new ApiValidationErrorResponse
        {
            Message = validation.ToSummaryMessage(),
            Errors = validation.Errors
        };
    }
}
