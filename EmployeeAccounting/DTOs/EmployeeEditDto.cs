namespace EmployeeAccounting.DTOs;

/// <summary>
/// Данные работника для создания или редактирования карточки.
/// </summary>
public sealed class EmployeeEditDto
{
    public int? Id { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    public DateTime? BirthDate { get; set; }

    public int? BirthPlaceId { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public int? PositionId { get; set; }

    public int? DepartmentId { get; set; }

    public decimal? Salary { get; set; }

    public string? Notes { get; set; }

    public byte[]? Photo { get; set; }

    /// <summary>
    /// Исходное имя файла фотографии (если загружалась пользователем) для проверки расширения.
    /// </summary>
    public string? PhotoFileName { get; set; }
}
