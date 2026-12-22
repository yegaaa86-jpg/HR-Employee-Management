using EmployeeAccounting.ApiClient;
using EmployeeAccounting.Application.Validation;
using EmployeeAccounting.Infrastructure.Seeding;
using EmployeeAccounting.UI;

namespace EmployeeAccounting.Tests;

public sealed class DalAndUiHelpersTests
{
    private static string GetServerSeedDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EmployeeAccounting.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Server", "EmployeeAccounting.Api", "SeedData");
    }

    [Fact]
    public async Task SeedDataCsvFiles_ContainAllRequiredDepartmentsPositionsAndLocalities()
    {
        var seedDir = GetServerSeedDirectory();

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
    public void PortableAvatarPngGenerator_ProducesValidPngSignatureAcceptedByPhotoValidator()
    {
        var png = PortableAvatarPngGenerator.CreateAvatarPng(25, 103, 210);
        var validator = new PhotoValidator();

        Assert.True(png.Length > 100);
        Assert.True(validator.Validate(png, "avatar.png").IsValid);
    }

    [Fact]
    public void ApiConfigurationLoader_MissingFileOrHttpUrl_ThrowsClientConfigurationException()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"hr_client_cfg_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var prevDir = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(tempDir);

            var missingEx = Assert.Throws<ClientConfigurationException>(() => ApiConfigurationLoader.Load(tempDir));
            Assert.Contains("appsettings.example.json", missingEx.Message, StringComparison.Ordinal);

            File.WriteAllText(
                Path.Combine(tempDir, "appsettings.json"),
                """{"Api":{"BaseUrl":"http://192.168.1.10:8080","ApiToken":"secret"}}""");

            var httpEx = Assert.Throws<ClientConfigurationException>(() => ApiConfigurationLoader.Load(tempDir));
            Assert.Contains("HTTPS", httpEx.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.SetCurrentDirectory(prevDir);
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
