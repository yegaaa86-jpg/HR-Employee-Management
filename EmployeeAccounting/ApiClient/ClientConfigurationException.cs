namespace EmployeeAccounting.ApiClient;

/// <summary>
/// Ошибка отсутствия или некорректного заполнения клиентского appsettings.json.
/// </summary>
public sealed class ClientConfigurationException : Exception
{
    public ClientConfigurationException(string message)
        : base(message)
    {
    }

    public ClientConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
