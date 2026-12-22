namespace EmployeeAccounting.DTOs;

/// <summary>
/// Элемент списка работников для отображения в таблице.
/// </summary>
public sealed class EmployeeListItemDto
{
    public int Id { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();

    public DateTime BirthDate { get; set; }

    public string BirthPlaceName { get; set; } = string.Empty;

    public string? PositionName { get; set; }

    public string? DepartmentName { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public decimal? Salary { get; set; }
}
