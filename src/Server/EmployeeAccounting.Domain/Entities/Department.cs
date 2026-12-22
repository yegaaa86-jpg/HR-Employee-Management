namespace EmployeeAccounting.Domain.Entities;

/// <summary>
/// Доменная сущность подразделения организации.
/// </summary>
public sealed class Department
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
