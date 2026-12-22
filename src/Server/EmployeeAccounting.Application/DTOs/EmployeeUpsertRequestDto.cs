namespace EmployeeAccounting.Application.DTOs;

/// <summary>
/// Запрос создания или обновления карточки работника.
/// </summary>
public sealed class EmployeeUpsertRequestDto
{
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

    public string? PhotoFileName { get; set; }
}
