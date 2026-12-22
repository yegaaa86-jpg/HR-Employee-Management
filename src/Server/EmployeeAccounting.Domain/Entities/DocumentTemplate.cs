namespace EmployeeAccounting.Domain.Entities;

/// <summary>
/// Шаблон документа Word (.docx) с элементами управления содержимым, хранимый в БД в бинарном виде.
/// </summary>
public sealed class DocumentTemplate
{
    public const string EmployeeCardCode = "employee_card";

    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public byte[] Content { get; set; } = [];

    public DateTime UpdatedAtUtc { get; set; }
}
