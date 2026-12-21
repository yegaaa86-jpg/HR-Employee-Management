using EmployeeAccounting.BLL;
using EmployeeAccounting.DAL;
using EmployeeAccounting.UI;

namespace EmployeeAccounting;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) =>
            UiErrorHelper.ShowError(null, "Непредвиденная ошибка приложения", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                UiErrorHelper.ShowError(null, "Критическая ошибка приложения", ex);
            }
        };

        DatabaseSettings settings;
        try
        {
            settings = DatabaseConfigurationLoader.Load();
        }
        catch (ConfigurationMissingException ex)
        {
            MessageBox.Show(
                ex.Message,
                "Отсутствует конфигурация подключения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        IDbConnectionFactory connectionFactory = new NpgsqlConnectionFactory(settings);
        IDatabaseInitializer databaseInitializer = new DatabaseInitializer(connectionFactory);

        try
        {
            Task.Run(() => databaseInitializer.InitializeAsync()).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(
                null,
                "Ошибка инициализации базы данных PostgreSQL",
                ex,
                settings);
            return;
        }

        ILookupRepository lookupRepository = new LookupRepository(connectionFactory);
        IEmployeeRepository employeeRepository = new EmployeeRepository(connectionFactory);
        IPhotoValidator photoValidator = new PhotoValidator();
        IEmployeeValidator employeeValidator = new EmployeeValidator(photoValidator);
        ILookupService lookupService = new LookupService(lookupRepository);
        IEmployeeService employeeService = new EmployeeService(employeeRepository, employeeValidator, photoValidator);

        using var mainForm = new EmployeeListForm(employeeService, lookupService, settings);
        Application.Run(mainForm);
    }
}
