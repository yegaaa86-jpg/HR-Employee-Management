namespace EmployeeAccounting.DTOs;

/// <summary>
/// Элемент справочника, получаемый с веб-сервера.
/// </summary>
public sealed record LookupItemDto(int Id, string Name);
