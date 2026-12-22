namespace EmployeeAccounting.DAL;

/// <summary>
/// Контракт инициализации базы данных, таблиц и справочников из CSV.
/// </summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
