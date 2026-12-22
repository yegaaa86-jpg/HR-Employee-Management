using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Application.Interfaces;

/// <summary>
/// Генератор карточки работника в формате Word (.docx) на основе бинарного шаблона с Content Controls.
/// </summary>
public interface IEmployeeReportGenerator
{
    byte[] GenerateEmployeeCardDocx(Employee employee, byte[] templateBytes);
}
