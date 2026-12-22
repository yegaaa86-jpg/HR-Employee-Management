namespace EmployeeAccounting.Domain.Entities;

/// <summary>
/// Доменная сущность населённого пункта (место рождения).
/// </summary>
public sealed class Locality
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
