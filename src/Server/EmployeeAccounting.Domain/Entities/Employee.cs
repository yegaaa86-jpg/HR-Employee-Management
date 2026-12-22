namespace EmployeeAccounting.Domain.Entities;

/// <summary>
/// Доменная сущность работника организации.
/// </summary>
public sealed class Employee
{
    public int Id { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    public DateTime BirthDate { get; set; }

    public int BirthPlaceId { get; set; }

    public Locality? BirthPlace { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public int? PositionId { get; set; }

    public Position? Position { get; set; }

    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public decimal? Salary { get; set; }

    public string? Notes { get; set; }

    public byte[]? Photo { get; set; }

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}
