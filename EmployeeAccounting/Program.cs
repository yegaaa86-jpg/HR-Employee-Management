using EmployeeAccounting.UI;

namespace EmployeeAccounting;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new StartupPlaceholderForm());
    }
}
