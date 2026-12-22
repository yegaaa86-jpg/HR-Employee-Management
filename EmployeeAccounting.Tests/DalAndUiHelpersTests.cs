using EmployeeAccounting.DAL;
using EmployeeAccounting.UI;

namespace EmployeeAccounting.Tests;

public sealed class DalAndUiHelpersTests
{
    private static string GetRepoSeedDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EmployeeAccounting.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "EmployeeAccounting", "SeedData");
    }

    [Fact]
    public async Task SeedDataCsvFiles_ContainAllRequiredDepartmentsPositionsAndLocalities()
    {
        var seedDir = GetRepoSeedDirectory();

        var departments = await CsvSeedReader.ReadNamesAsync(Path.Combine(seedDir, "departments.csv"));
        Assert.Contains(departments, d => d.Equals("Руководство", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(departments, d => d.Equals("Отдел обеспечения производства", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(departments, d => d.Equals("Отдел разработки", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(departments, d => d.Equals("Отдел маркетинга", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(departments, d => d.Equals("Производственный цех", StringComparison.OrdinalIgnoreCase));

        var positions = await CsvSeedReader.ReadNamesAsync(Path.Combine(seedDir, "positions.csv"));
        Assert.True(positions.Count >= 8);
        Assert.Contains(positions, p => p.Equals("Директор", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(positions, p => p.Equals("Заместитель директора", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(positions, p => p.Equals("Специалист по управлению", StringComparison.OrdinalIgnoreCase));

        var localities = await CsvSeedReader.ReadNamesAsync(Path.Combine(seedDir, "localities.csv"));
        Assert.Equal(10, localities.Count);
    }

    [Fact]
    public void DatabaseConfigurationLoader_MissingFile_ThrowsConfigurationMissingException()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"hr_cfg_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var prevDir = Directory.GetCurrentDirectory();
            Directory.SetCurrentDirectory(tempDir);
            try
            {
                var ex = Assert.Throws<ConfigurationMissingException>(
                    () => DatabaseConfigurationLoader.Load(tempDir));
                Assert.Contains("appsettings.example.json", ex.Message, StringComparison.Ordinal);
            }
            finally
            {
                Directory.SetCurrentDirectory(prevDir);
            }
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ButtonIconFactory_GeneratesAllIconsAndPlaceholdersCleanly()
    {
        foreach (var kind in Enum.GetValues<AppIconKind>())
        {
            using var icon = ButtonIconFactory.CreateButtonIcon(kind);
            Assert.Equal(18, icon.Width);
            Assert.Equal(18, icon.Height);
        }

        using var placeholder = ButtonIconFactory.CreateEmptyPhotoPlaceholder();
        Assert.True(placeholder.Width > 100);

        using var appIcon = ButtonIconFactory.CreateApplicationIcon();
        Assert.True(appIcon.Width > 0);
    }
}
