namespace EmployeeAccounting.Application.DTOs;

/// <summary>
/// Сформированный сервером файл документа для скачивания клиентом.
/// </summary>
public sealed record GeneratedDocumentDto(
    byte[] Content,
    string FileName,
    string ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
