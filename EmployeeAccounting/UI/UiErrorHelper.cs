using EmployeeAccounting.ApiClient;

namespace EmployeeAccounting.UI;

/// <summary>
/// Форматирование ошибок взаимодействия с HTTPS REST API веб-сервера.
/// </summary>
public static class UiErrorHelper
{
    public static string FormatError(Exception exception)
    {
        return exception switch
        {
            ClientConfigurationException or ApiAuthenticationException or ApiConnectionException or ApiValidationException
                => exception.Message,
            _ => $"Произошла ошибка: {exception.Message}"
        };
    }

    public static void ShowError(IWin32Window? owner, string title, Exception exception)
    {
        var message = FormatError(exception);
        MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
