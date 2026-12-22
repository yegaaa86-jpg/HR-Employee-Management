namespace EmployeeAccounting.Models;

/// <summary>
/// Должность работника.
/// </summary>
public sealed class Position
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public override string ToString() => Name;
}
