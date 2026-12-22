namespace EmployeeAccounting.Application.DTOs;

/// <summary>
/// Полные сведения карточки работника, передаваемые по REST API.
/// </summary>
public sealed class EmployeeDetailDto
{
    public int Id { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();

    public DateTime BirthDate { get; set; }

    public int BirthPlaceId { get; set; }

    public string? BirthPlaceName { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public int? PositionId { get; set; }

    public string? PositionName { get; set; }

    public int? DepartmentId { get; set; }

    public string? DepartmentName { get; set; }

    public decimal? Salary { get; set; }

    public string? Notes { get; set; }

    public byte[]? Photo { get; set; }
}
