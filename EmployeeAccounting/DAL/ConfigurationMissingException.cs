namespace EmployeeAccounting.DAL;

/// <summary>
/// Исключение, возникающее при отсутствии или некорректности файла конфигурации appsettings.json.
/// </summary>
public sealed class ConfigurationMissingException : Exception
{
    public ConfigurationMissingException(string message)
        : base(message)
    {
    }

    public ConfigurationMissingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
