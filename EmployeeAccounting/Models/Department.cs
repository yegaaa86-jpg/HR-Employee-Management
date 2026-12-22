namespace EmployeeAccounting.Models;

/// <summary>
/// Подразделение организации.
/// </summary>
public sealed class Department
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public override string ToString() => Name;
}
