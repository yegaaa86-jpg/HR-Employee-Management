using Aspose.Words;
using Aspose.Words.Drawing;
using Aspose.Words.Markup;
using EmployeeAccounting.Domain.Entities;
using EmployeeAccounting.Infrastructure.Reporting;
using EmployeeAccounting.Infrastructure.Seeding;

namespace EmployeeAccounting.Tests;

public sealed class AsposeReportTests
{
    [Fact]
    public void TemplateBuilder_CreatesValidDocxWithAllRequiredContentControls()
    {
        var templateBytes = EmployeeCardTemplateBuilder.CreateDefaultTemplateBytes();
        Assert.NotEmpty(templateBytes);

        using var ms = new MemoryStream(templateBytes);
        var doc = new Document(ms);

        var tags = doc.GetChildNodes(NodeType.StructuredDocumentTag, isDeep: true)
            .Cast<StructuredDocumentTag>()
            .Select(x => x.Tag)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        string[] expectedTags =
        [
            "EmployeeId", "GeneratedAt", "FullName", "Position", "Department",
            "Salary", "Photo", "LastName", "FirstName", "MiddleName",
            "BirthDate", "BirthPlace", "Phone", "Email", "Address", "Notes"
        ];

        foreach (var expected in expectedTags)
        {
            Assert.Contains(expected, tags);
        }
    }

    [Fact]
    public void AsposeWordReportGenerator_PopulatesAllEmployeeFieldsAndEmbedsPhoto()
    {
        var templateBytes = EmployeeCardTemplateBuilder.CreateDefaultTemplateBytes();
        var generator = new AsposeWordReportGenerator();

        var employee = new Employee
        {
            Id = 42,
            LastName = "Ковалёв",
            FirstName = "Дмитрий",
            MiddleName = "Андреевич",
            BirthDate = new DateTime(1994, 2, 8),
            BirthPlaceId = 3,
            BirthPlace = new Locality { Id = 3, Name = "Новосибирск" },
            PositionId = 5,
            Position = new Position { Id = 5, Name = "Старший разработчик" },
            DepartmentId = 3,
            Department = new Department { Id = 3, Name = "Отдел разработки" },
            Phone = "+7 (916) 884-63-15",
            Email = "d.kovalev@enterprise.ru",
            Address = "г. Москва, Варшавское ш., д. 87, кв. 51",
            Salary = 215000.00m,
            Notes = "Ключевой специалист отдела разработки.",
            Photo = PortableAvatarPngGenerator.CreateAvatarPng(13, 148, 136)
        };

        var resultBytes = generator.GenerateEmployeeCardDocx(employee, templateBytes);
        Assert.NotEmpty(resultBytes);

        using var ms = new MemoryStream(resultBytes);
        var generatedDoc = new Document(ms);
        var fullText = generatedDoc.GetText();

        Assert.Contains("Ковалёв Дмитрий Андреевич", fullText, StringComparison.Ordinal);
        Assert.Contains("08.02.1994", fullText, StringComparison.Ordinal);
        Assert.Contains("Новосибирск", fullText, StringComparison.Ordinal);
        Assert.Contains("Старший разработчик", fullText, StringComparison.Ordinal);
        Assert.Contains("Отдел разработки", fullText, StringComparison.Ordinal);
        Assert.Contains("+7 (916) 884-63-15", fullText, StringComparison.Ordinal);
        Assert.Contains("d.kovalev@enterprise.ru", fullText, StringComparison.Ordinal);
        Assert.Contains("Ключевой специалист отдела разработки.", fullText, StringComparison.Ordinal);

        var photoSdt = generatedDoc.GetChildNodes(NodeType.StructuredDocumentTag, isDeep: true)
            .Cast<StructuredDocumentTag>()
            .FirstOrDefault(s => string.Equals(s.Tag, "Photo", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(photoSdt);

        var photoShapes = photoSdt!.GetChildNodes(NodeType.Shape, isDeep: true)
            .Cast<Shape>()
            .Where(s => s.HasImage)
            .ToList();
        Assert.Single(photoShapes);
    }

    [Fact]
    public void EnsureSeedTemplateFileExistsOnDisk_MatchesContentControlsSchema()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EmployeeAccounting.sln")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var templatePath = Path.Combine(
            dir!.FullName,
            "src",
            "Server",
            "EmployeeAccounting.Api",
            "SeedData",
            EfDatabaseInitializer.DefaultTemplateFileName);

        if (!File.Exists(templatePath))
        {
            File.WriteAllBytes(templatePath, EmployeeCardTemplateBuilder.CreateDefaultTemplateBytes());
        }

        var diskBytes = File.ReadAllBytes(templatePath);
        using var ms = new MemoryStream(diskBytes);
        var doc = new Document(ms);
        var sdtCount = doc.GetChildNodes(NodeType.StructuredDocumentTag, isDeep: true).Count;
        Assert.True(sdtCount >= 16);
    }
}
