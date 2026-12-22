using System.Drawing;
using System.Globalization;
using Aspose.Words;
using Aspose.Words.Drawing;
using Aspose.Words.Markup;
using EmployeeAccounting.Application.Interfaces;
using EmployeeAccounting.Domain.Entities;

namespace EmployeeAccounting.Infrastructure.Reporting;

/// <summary>
/// Сервис формирования .docx документа по карточке работника с использованием Aspose.Words
/// на основе бинарного шаблона из БД с элементами управления содержимым (StructuredDocumentTag).
/// </summary>
public sealed class AsposeWordReportGenerator : IEmployeeReportGenerator
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    public byte[] GenerateEmployeeCardDocx(Employee employee, byte[] templateBytes)
    {
        ArgumentNullException.ThrowIfNull(employee);
        ArgumentNullException.ThrowIfNull(templateBytes);

        using var templateStream = new MemoryStream(templateBytes, writable: false);
        var document = new Document(templateStream);

        var values = BuildFieldMap(employee);

        var tags = document
            .GetChildNodes(NodeType.StructuredDocumentTag, isDeep: true)
            .Cast<StructuredDocumentTag>()
            .ToList();

        foreach (var sdt in tags)
        {
            if (string.IsNullOrWhiteSpace(sdt.Tag))
            {
                continue;
            }

            if (sdt.Tag.Equals("Photo", StringComparison.OrdinalIgnoreCase))
            {
                PopulatePhotoControl(document, sdt, employee.Photo);
            }
            else if (values.TryGetValue(sdt.Tag, out var fieldValue))
            {
                PopulateTextControl(document, sdt, fieldValue);
            }
        }

        using var outputStream = new MemoryStream();
        document.Save(outputStream, SaveFormat.Docx);
        return outputStream.ToArray();
    }

    private static Dictionary<string, string> BuildFieldMap(Employee employee)
    {
        const string notSpecified = "Не указано";

        var salaryFormatted = employee.Salary.HasValue
            ? $"{employee.Salary.Value.ToString("N2", RuCulture)} руб."
            : notSpecified;

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["EmployeeId"] = employee.Id.ToString(CultureInfo.InvariantCulture),
            ["GeneratedAt"] = DateTime.Now.ToString("dd.MM.yyyy HH:mm", RuCulture),
            ["FullName"] = employee.FullName,
            ["LastName"] = employee.LastName,
            ["FirstName"] = employee.FirstName,
            ["MiddleName"] = employee.MiddleName,
            ["BirthDate"] = employee.BirthDate.ToString("dd.MM.yyyy", RuCulture),
            ["BirthPlace"] = ValueOrFallback(employee.BirthPlace?.Name, notSpecified),
            ["Position"] = ValueOrFallback(employee.Position?.Name, notSpecified),
            ["Department"] = ValueOrFallback(employee.Department?.Name, notSpecified),
            ["Salary"] = salaryFormatted,
            ["Phone"] = ValueOrFallback(employee.Phone, notSpecified),
            ["Email"] = ValueOrFallback(employee.Email, notSpecified),
            ["Address"] = ValueOrFallback(employee.Address, notSpecified),
            ["Notes"] = ValueOrFallback(employee.Notes, "—")
        };
    }

    private static void PopulateTextControl(Document document, StructuredDocumentTag sdt, string text)
    {
        var templateRun = sdt.GetChildNodes(NodeType.Run, isDeep: true).Cast<Run>().FirstOrDefault();
        var fontName = templateRun?.Font.Name ?? "DejaVu Sans";
        var fontSize = templateRun?.Font.Size ?? 10.0;
        var fontBold = templateRun?.Font.Bold ?? false;
        var fontColor = templateRun?.Font.Color ?? Color.FromArgb(15, 23, 42);

        sdt.IsShowingPlaceholderText = false;
        sdt.RemoveAllChildren();

        var run = new Run(document, text);
        run.Font.Name = fontName;
        run.Font.Size = fontSize;
        run.Font.Bold = fontBold;
        run.Font.Color = fontColor;

        if (sdt.Level == MarkupLevel.Inline)
        {
            sdt.AppendChild(run);
        }
        else if (sdt.Level == MarkupLevel.Block)
        {
            var paragraph = new Paragraph(document);
            paragraph.AppendChild(run);
            sdt.AppendChild(paragraph);
        }
    }

    private static void PopulatePhotoControl(Document document, StructuredDocumentTag sdt, byte[]? photoBytes)
    {
        sdt.IsShowingPlaceholderText = false;
        sdt.RemoveAllChildren();

        var paragraph = new Paragraph(document);
        paragraph.ParagraphFormat.Alignment = ParagraphAlignment.Center;
        paragraph.ParagraphFormat.SpaceAfter = 0;

        if (sdt.Level == MarkupLevel.Block)
        {
            sdt.AppendChild(paragraph);
        }

        if (photoBytes is { Length: > 0 })
        {
            var builder = new DocumentBuilder(document);
            if (sdt.Level == MarkupLevel.Block)
            {
                builder.MoveTo(paragraph);
            }
            else
            {
                var placeholderRun = new Run(document, string.Empty);
                sdt.AppendChild(placeholderRun);
                builder.MoveTo(placeholderRun);
            }

            var shape = builder.InsertImage(photoBytes);
            ScaleShapeProportionally(shape, maxWidthPt: 120, maxHeightPt: 140);
            shape.WrapType = WrapType.Inline;
        }
        else
        {
            var emptyRun = new Run(document, "Фотография отсутствует");
            emptyRun.Font.Name = "DejaVu Sans";
            emptyRun.Font.Size = 9.5;
            emptyRun.Font.Italic = true;
            emptyRun.Font.Color = Color.FromArgb(100, 116, 139);

            if (sdt.Level == MarkupLevel.Block)
            {
                paragraph.AppendChild(emptyRun);
            }
            else
            {
                sdt.AppendChild(emptyRun);
            }
        }
    }

    private static void ScaleShapeProportionally(Shape shape, double maxWidthPt, double maxHeightPt)
    {
        if (shape.Width <= 0 || shape.Height <= 0)
        {
            shape.Width = maxWidthPt;
            shape.Height = maxHeightPt;
            return;
        }

        var ratio = Math.Min(maxWidthPt / shape.Width, maxHeightPt / shape.Height);
        shape.AspectRatioLocked = true;
        shape.Width *= ratio;
    }

    private static string ValueOrFallback(string? value, string fallback)
        => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
