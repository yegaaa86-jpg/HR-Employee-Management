using EmployeeAccounting.BLL;
using EmployeeAccounting.DAL;
using EmployeeAccounting.UI;

namespace EmployeeAccounting;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var seedDemo = args.Any(a => a.Equals("--seed-demo", StringComparison.OrdinalIgnoreCase));
        var launchAfterSeed = args.Any(a => a.Equals("--launch", StringComparison.OrdinalIgnoreCase));
        var headlessSeedOnly = seedDemo && !launchAfterSeed;

        if (!headlessSeedOnly)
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
        }

        DatabaseSettings settings;
        try
        {
            settings = DatabaseConfigurationLoader.Load();
        }
        catch (ConfigurationMissingException ex)
        {
            if (headlessSeedOnly)
            {
                Console.Error.WriteLine(ex.Message);
            }
            else
            {
                MessageBox.Show(
                    ex.Message,
                    "Отсутствует конфигурация подключения",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return 1;
        }

        IDbConnectionFactory connectionFactory = new NpgsqlConnectionFactory(settings);
        IDatabaseInitializer databaseInitializer = new DatabaseInitializer(connectionFactory);

        try
        {
            Task.Run(() => databaseInitializer.InitializeAsync()).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            if (headlessSeedOnly)
            {
                Console.Error.WriteLine(UiErrorHelper.FormatError(ex, settings));
            }
            else
            {
                UiErrorHelper.ShowError(
                    null,
                    "Ошибка инициализации базы данных PostgreSQL",
                    ex,
                    settings);
            }

            return 2;
        }

        ILookupRepository lookupRepository = new LookupRepository(connectionFactory);
        IEmployeeRepository employeeRepository = new EmployeeRepository(connectionFactory);
        IPhotoValidator photoValidator = new PhotoValidator();
        IEmployeeValidator employeeValidator = new EmployeeValidator(photoValidator);
        ILookupService lookupService = new LookupService(lookupRepository);
        IEmployeeService employeeService = new EmployeeService(employeeRepository, employeeValidator, photoValidator);

        if (seedDemo)
        {
            try
            {
                var count = Task.Run(() => DemoEmployeeSeeder.SeedIfEmptyAsync(employeeService, lookupService))
                    .GetAwaiter()
                    .GetResult();
                Console.WriteLine($"DEMO_SEEDED_COUNT={count}");
            }
            catch (Exception ex)
            {
                if (headlessSeedOnly)
                {
                    Console.Error.WriteLine(UiErrorHelper.FormatError(ex, settings));
                    return 3;
                }

                UiErrorHelper.ShowError(null, "Ошибка загрузки демо-данных", ex, settings);
            }

            if (headlessSeedOnly)
            {
                return 0;
            }
        }

        using var mainForm = new EmployeeListForm(employeeService, lookupService, settings);
        Application.Run(mainForm);
        return 0;
    }
}
