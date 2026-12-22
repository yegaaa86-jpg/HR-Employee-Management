namespace EmployeeAccounting.Application.DTOs;

/// <summary>
/// Элемент справочника (подразделение, должность, населённый пункт).
/// </summary>
public sealed record LookupItemDto(int Id, string Name);
