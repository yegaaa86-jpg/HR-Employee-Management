using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Application.Validation;
using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Application.Services;

public sealed class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IDocumentTemplateRepository _documentTemplateRepository;
    private readonly IEmployeeReportGenerator _reportGenerator;
    private readonly IEmployeeValidator _employeeValidator;

    public EmployeeService(
        IEmployeeRepository employeeRepository,
        ILookupRepository lookupRepository,
        IDocumentTemplateRepository documentTemplateRepository,
        IEmployeeReportGenerator reportGenerator,
        IEmployeeValidator employeeValidator)
    {
        _employeeRepository = employeeRepository ?? throw new ArgumentNullException(nameof(employeeRepository));
        _lookupRepository = lookupRepository ?? throw new ArgumentNullException(nameof(lookupRepository));
        _documentTemplateRepository = documentTemplateRepository ?? throw new ArgumentNullException(nameof(documentTemplateRepository));
        _reportGenerator = reportGenerator ?? throw new ArgumentNullException(nameof(reportGenerator));
        _employeeValidator = employeeValidator ?? throw new ArgumentNullException(nameof(employeeValidator));
    }

    public Task<IReadOnlyList<EmployeeListItemDto>> SearchAsync(
        EmployeeFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.BirthDateFrom.HasValue &&
            filter.BirthDateTo.HasValue &&
            filter.BirthDateFrom.Value.Date > filter.BirthDateTo.Value.Date)
        {
            throw new ArgumentException("Дата рождения «С» не может быть позже даты рождения «ПО».", nameof(filter));
        }

        var normalized = new EmployeeFilterDto
        {
            FullNameQuery = string.IsNullOrWhiteSpace(filter.FullNameQuery) ? null : filter.FullNameQuery.Trim(),
            DepartmentId = filter.DepartmentId is > 0 ? filter.DepartmentId : null,
            BirthDateFrom = filter.BirthDateFrom.HasValue
                ? DateTime.SpecifyKind(filter.BirthDateFrom.Value.Date, DateTimeKind.Unspecified)
                : null,
            BirthDateTo = filter.BirthDateTo.HasValue
                ? DateTime.SpecifyKind(filter.BirthDateTo.Value.Date, DateTimeKind.Unspecified)
                : null
        };

        return _employeeRepository.SearchAsync(normalized, cancellationToken);
    }

    public async Task<EmployeeDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        var entity = await _employeeRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return entity is null ? null : MapToDetailDto(entity);
    }

    public async Task<(ValidationResult Validation, int? EmployeeId)> CreateAsync(
        EmployeeUpsertRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var validation = await ValidateWithForeignKeysAsync(dto, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return (validation, null);
        }

        var entity = MapToEntity(id: 0, dto);
        var createdId = await _employeeRepository.CreateAsync(entity, cancellationToken).ConfigureAwait(false);
        return (validation, createdId);
    }

    public async Task<(ValidationResult Validation, bool Found)> UpdateAsync(
        int id,
        EmployeeUpsertRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var validation = await ValidateWithForeignKeysAsync(dto, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return (validation, true);
        }

        var entity = MapToEntity(id, dto);
        var updated = await _employeeRepository.UpdateAsync(entity, cancellationToken).ConfigureAwait(false);
        return (validation, updated);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return Task.FromResult(false);
        }

        return _employeeRepository.DeleteAsync(id, cancellationToken);
    }

    public async Task<GeneratedDocumentDto?> GenerateDocumentAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        var employee = await _employeeRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (employee is null)
        {
            return null;
        }

        var template = await _documentTemplateRepository
            .GetByCodeAsync(DocumentTemplate.EmployeeCardCode, cancellationToken)
            .ConfigureAwait(false);

        if (template is null || template.Content.Length == 0)
        {
            throw new InvalidOperationException("Шаблон документа работника не найден в базе данных.");
        }

        var docxBytes = _reportGenerator.GenerateEmployeeCardDocx(employee, template.Content);
        var safeLastName = SanitizeFileNamePart(employee.LastName);
        var fileName = $"EmployeeCard_{employee.Id}_{safeLastName}.docx";

        return new GeneratedDocumentDto(docxBytes, fileName);
    }

    private static string SanitizeFileNamePart(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Where(ch => !invalid.Contains(ch) && !char.IsWhiteSpace(ch)).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "Employee" : cleaned;
    }

    private async Task<ValidationResult> ValidateWithForeignKeysAsync(
        EmployeeUpsertRequestDto dto,
        CancellationToken cancellationToken)
    {
        var validation = _employeeValidator.Validate(dto);
        if (!validation.IsValid)
        {
            return validation;
        }

        if (dto.BirthPlaceId is > 0 &&
            !await _lookupRepository.LocalityExistsAsync(dto.BirthPlaceId.Value, cancellationToken).ConfigureAwait(false))
        {
            validation.AddError(nameof(dto.BirthPlaceId), "Выбранный населённый пункт отсутствует в справочнике.");
        }

        if (dto.PositionId is > 0 &&
            !await _lookupRepository.PositionExistsAsync(dto.PositionId.Value, cancellationToken).ConfigureAwait(false))
        {
            validation.AddError(nameof(dto.PositionId), "Выбранная должность отсутствует в справочнике.");
        }

        if (dto.DepartmentId is > 0 &&
            !await _lookupRepository.DepartmentExistsAsync(dto.DepartmentId.Value, cancellationToken).ConfigureAwait(false))
        {
            validation.AddError(nameof(dto.DepartmentId), "Выбранное подразделение отсутствует в справочнике.");
        }

        return validation;
    }

    private static Employee MapToEntity(int id, EmployeeUpsertRequestDto dto)
    {
        return new Employee
        {
            Id = id,
            LastName = dto.LastName.Trim(),
            FirstName = dto.FirstName.Trim(),
            MiddleName = dto.MiddleName.Trim(),
            BirthDate = DateTime.SpecifyKind(dto.BirthDate!.Value.Date, DateTimeKind.Unspecified),
            BirthPlaceId = dto.BirthPlaceId!.Value,
            Phone = NormalizeOptional(dto.Phone),
            Email = NormalizeOptional(dto.Email),
            Address = NormalizeOptional(dto.Address),
            PositionId = dto.PositionId is > 0 ? dto.PositionId : null,
            DepartmentId = dto.DepartmentId is > 0 ? dto.DepartmentId : null,
            Salary = dto.Salary.HasValue ? Math.Round(dto.Salary.Value, 2, MidpointRounding.AwayFromZero) : null,
            Notes = NormalizeOptional(dto.Notes),
            Photo = dto.Photo
        };
    }

    private static EmployeeDetailDto MapToDetailDto(Employee entity)
    {
        return new EmployeeDetailDto
        {
            Id = entity.Id,
            LastName = entity.LastName,
            FirstName = entity.FirstName,
            MiddleName = entity.MiddleName,
            BirthDate = entity.BirthDate.Date,
            BirthPlaceId = entity.BirthPlaceId,
            BirthPlaceName = entity.BirthPlace?.Name,
            Phone = entity.Phone,
            Email = entity.Email,
            Address = entity.Address,
            PositionId = entity.PositionId,
            PositionName = entity.Position?.Name,
            DepartmentId = entity.DepartmentId,
            DepartmentName = entity.Department?.Name,
            Salary = entity.Salary,
            Notes = entity.Notes,
            Photo = entity.Photo
        };
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
