namespace EmployeeAccounting.DTOs;

/// <summary>
/// Параметры поиска и фильтрации работников.
/// </summary>
public sealed class EmployeeFilterDto
{
    /// <summary>
    /// Подстрока для поиска по ФИО (без учёта регистра).
    /// </summary>
    public string? FullNameQuery { get; set; }

    /// <summary>
    /// Идентификатор подразделения (null — все подразделения).
    /// </summary>
    public int? DepartmentId { get; set; }

    /// <summary>
    /// Нижняя граница даты рождения (включительно).
    /// </summary>
    public DateTime? BirthDateFrom { get; set; }

    /// <summary>
    /// Верхняя граница даты рождения (включительно).
    /// </summary>
    public DateTime? BirthDateTo { get; set; }
}
