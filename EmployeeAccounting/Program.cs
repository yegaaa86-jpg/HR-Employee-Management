using EmployeeAccounting.ApiClient;
using EmployeeAccounting.UI;

namespace EmployeeAccounting;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        ApplicationConfiguration.Initialize();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, eventArgs) =>
            UiErrorHelper.ShowError(null, "Непредвиденная ошибка приложения", eventArgs.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
        {
            if (eventArgs.ExceptionObject is Exception ex)
            {
                UiErrorHelper.ShowError(null, "Критическая ошибка приложения", ex);
            }
        };

        ApiClientSettings settings;
        try
        {
            settings = ApiConfigurationLoader.Load();
        }
        catch (ClientConfigurationException ex)
        {
            MessageBox.Show(
                ex.Message,
                "Ошибка конфигурации клиента",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return 1;
        }

        using IEmployeeApiClient apiClient = new EmployeeApiClient(settings);
        using var mainForm = new EmployeeListForm(apiClient, settings);
        Application.Run(mainForm);
        return 0;
    }
}
