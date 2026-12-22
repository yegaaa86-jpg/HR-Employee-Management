namespace EmployeeAccounting.Domain.Entities;

/// <summary>
/// Доменная сущность должности работника.
/// </summary>
public sealed class Position
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
