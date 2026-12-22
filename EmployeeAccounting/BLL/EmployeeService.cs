using EmployeeAccounting.DAL;
using EmployeeAccounting.DTOs;
using EmployeeAccounting.Models;

namespace EmployeeAccounting.BLL;

/// <summary>
/// Сервис бизнес-логики для поиска, валидации, сохранения и удаления работников.
/// </summary>
public sealed class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IEmployeeValidator _employeeValidator;
    private readonly IPhotoValidator _photoValidator;

    public EmployeeService(
        IEmployeeRepository employeeRepository,
        IEmployeeValidator employeeValidator,
        IPhotoValidator photoValidator)
    {
        _employeeRepository = employeeRepository ?? throw new ArgumentNullException(nameof(employeeRepository));
        _employeeValidator = employeeValidator ?? throw new ArgumentNullException(nameof(employeeValidator));
        _photoValidator = photoValidator ?? throw new ArgumentNullException(nameof(photoValidator));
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
            throw new ArgumentException(
                "Дата рождения «С» не может быть позже даты рождения «ПО».",
                nameof(filter));
        }

        var normalizedFilter = new EmployeeFilterDto
        {
            FullNameQuery = string.IsNullOrWhiteSpace(filter.FullNameQuery) ? null : filter.FullNameQuery.Trim(),
            DepartmentId = filter.DepartmentId is > 0 ? filter.DepartmentId : null,
            BirthDateFrom = filter.BirthDateFrom?.Date,
            BirthDateTo = filter.BirthDateTo?.Date
        };

        return _employeeRepository.SearchAsync(normalizedFilter, cancellationToken);
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Идентификатор работника должен быть положительным числом.");
        }

        return _employeeRepository.GetByIdAsync(id, cancellationToken);
    }

    public ValidationResult Validate(EmployeeEditDto dto)
        => _employeeValidator.Validate(dto);

    public ValidationResult ValidatePhoto(byte[]? photoBytes, string? fileName)
        => _photoValidator.Validate(photoBytes, fileName);

    public async Task<(ValidationResult Validation, int? EmployeeId)> SaveAsync(
        EmployeeEditDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var validation = _employeeValidator.Validate(dto);
        if (!validation.IsValid)
        {
            return (validation, null);
        }

        var employee = MapToEntity(dto);

        if (dto.Id.HasValue && dto.Id.Value > 0)
        {
            employee.Id = dto.Id.Value;
            var updated = await _employeeRepository
                .UpdateAsync(employee, cancellationToken)
                .ConfigureAwait(false);

            if (!updated)
            {
                validation.AddError(
                    string.Empty,
                    "Запись работника не найдена в базе данных. Возможно, она была удалена другим пользователем.");
                return (validation, null);
            }

            return (validation, employee.Id);
        }

        var createdId = await _employeeRepository
            .CreateAsync(employee, cancellationToken)
            .ConfigureAwait(false);

        return (validation, createdId);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Идентификатор работника должен быть положительным числом.");
        }

        return _employeeRepository.DeleteAsync(id, cancellationToken);
    }

    private static Employee MapToEntity(EmployeeEditDto dto)
    {
        return new Employee
        {
            Id = dto.Id ?? 0,
            LastName = dto.LastName.Trim(),
            FirstName = dto.FirstName.Trim(),
            MiddleName = dto.MiddleName.Trim(),
            BirthDate = dto.BirthDate!.Value.Date,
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

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
