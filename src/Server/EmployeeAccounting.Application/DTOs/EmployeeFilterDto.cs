namespace EmployeeAccounting.Application.DTOs;

/// <summary>
/// Параметры фильтрации списка работников.
/// </summary>
public sealed class EmployeeFilterDto
{
    public string? FullNameQuery { get; set; }

    public int? DepartmentId { get; set; }

    public DateTime? BirthDateFrom { get; set; }

    public DateTime? BirthDateTo { get; set; }
}
