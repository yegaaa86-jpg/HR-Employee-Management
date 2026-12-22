namespace EmployeeAccounting.Models;

/// <summary>
/// Населённый пункт (место рождения).
/// </summary>
public sealed class Locality
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public override string ToString() => Name;
}
