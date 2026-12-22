using System.Drawing;
using Aspose.Words;
using Aspose.Words.Markup;
using Aspose.Words.Tables;

namespace EmployeeAccounting.Infrastructure.Reporting;

/// <summary>
/// Построитель эталонного шаблона документа Word (.docx) с расставленными элементами управления содержимым (StructuredDocumentTag / Content Controls).
/// </summary>
public static class EmployeeCardTemplateBuilder
{
    public static byte[] CreateDefaultTemplateBytes()
    {
        var doc = new Document();
        var builder = new DocumentBuilder(doc);

        var pageSetup = builder.PageSetup;
        pageSetup.PaperSize = PaperSize.A4;
        pageSetup.TopMargin = 42;
        pageSetup.BottomMargin = 42;
        pageSetup.LeftMargin = 48;
        pageSetup.RightMargin = 48;

        // Заголовок документа
        builder.ParagraphFormat.Alignment = ParagraphAlignment.Center;
        builder.ParagraphFormat.SpaceAfter = 4;
        builder.Font.Name = "DejaVu Sans";
        builder.Font.Size = 16;
        builder.Font.Bold = true;
        builder.Font.Color = Color.FromArgb(25, 65, 133);
        builder.Writeln("КАРТОЧКА РАБОТНИКА ОРГАНИЗАЦИИ");

        builder.Font.Size = 10;
        builder.Font.Bold = false;
        builder.Font.Color = Color.FromArgb(100, 116, 139);
        builder.Write("Табельный номер (ID): ");
        InsertInlineTextContentControl(doc, builder, "EmployeeId", "Табельный номер", "[ID]");
        builder.Write("   |   Дата формирования: ");
        InsertInlineTextContentControl(doc, builder, "GeneratedAt", "Дата формирования", "[Дата]");
        builder.Writeln();
        builder.ParagraphFormat.SpaceAfter = 12;
        builder.Writeln();

        // Верхний блок: ФИО и фотография сотрудника
        var headerTable = builder.StartTable();

        builder.InsertCell();
        builder.CellFormat.Width = 340;
        builder.CellFormat.VerticalAlignment = CellVerticalAlignment.Top;
        builder.CellFormat.TopPadding = 8;
        builder.CellFormat.BottomPadding = 8;
        builder.CellFormat.LeftPadding = 10;
        builder.CellFormat.RightPadding = 10;
        SetSubtleBorders(builder.CellFormat.Borders);

        builder.ParagraphFormat.Alignment = ParagraphAlignment.Left;
        builder.ParagraphFormat.SpaceAfter = 6;
        builder.Font.Size = 13;
        builder.Font.Bold = true;
        builder.Font.Color = Color.FromArgb(15, 23, 42);
        InsertInlineTextContentControl(doc, builder, "FullName", "ФИО работника", "[Фамилия Имя Отчество]");
        builder.Writeln();

        builder.Font.Size = 10.5;
        builder.Font.Bold = true;
        builder.Font.Color = Color.FromArgb(51, 65, 85);
        builder.Write("Должность: ");
        builder.Font.Bold = false;
        InsertInlineTextContentControl(doc, builder, "Position", "Должность", "[Должность]");
        builder.Writeln();

        builder.Font.Bold = true;
        builder.Write("Подразделение: ");
        builder.Font.Bold = false;
        InsertInlineTextContentControl(doc, builder, "Department", "Подразделение", "[Подразделение]");
        builder.Writeln();

        builder.Font.Bold = true;
        builder.Write("Текущая зарплата: ");
        builder.Font.Bold = false;
        InsertInlineTextContentControl(doc, builder, "Salary", "Текущая зарплата", "[Зарплата]");

        // Ячейка с элементом управления для фотографии
        builder.InsertCell();
        builder.CellFormat.Width = 155;
        builder.CellFormat.VerticalAlignment = CellVerticalAlignment.Center;
        builder.CellFormat.TopPadding = 6;
        builder.CellFormat.BottomPadding = 6;
        builder.CellFormat.LeftPadding = 6;
        builder.CellFormat.RightPadding = 6;
        SetSubtleBorders(builder.CellFormat.Borders);

        var photoCell = (Cell)builder.CurrentParagraph.GetAncestor(NodeType.Cell);
        photoCell.RemoveAllChildren();
        var photoSdt = new StructuredDocumentTag(doc, SdtType.RichText, MarkupLevel.Block)
        {
            Tag = "Photo",
            Title = "Фотография работника",
            IsShowingPlaceholderText = false
        };
        photoSdt.RemoveAllChildren();
        var photoPlaceholderPara = new Paragraph(doc);
        photoPlaceholderPara.ParagraphFormat.Alignment = ParagraphAlignment.Center;
        var photoRun = new Run(doc, "[Фотография работника]");
        photoRun.Font.Name = "DejaVu Sans";
        photoRun.Font.Size = 9;
        photoRun.Font.Color = Color.Gray;
        photoPlaceholderPara.AppendChild(photoRun);
        photoSdt.AppendChild(photoPlaceholderPara);
        photoCell.AppendChild(photoSdt);

        builder.MoveTo(photoPlaceholderPara);
        builder.EndRow();
        builder.EndTable();
        headerTable.PreferredWidth = PreferredWidth.FromPercent(100);

        builder.ParagraphFormat.Alignment = ParagraphAlignment.Left;
        builder.ParagraphFormat.SpaceBefore = 14;
        builder.ParagraphFormat.SpaceAfter = 6;
        builder.Font.Name = "DejaVu Sans";
        builder.Font.Size = 12;
        builder.Font.Bold = true;
        builder.Font.Color = Color.FromArgb(25, 65, 133);
        builder.Writeln("1. Основные анкетные и контактные сведения");

        builder.ParagraphFormat.SpaceBefore = 0;
        var detailsTable = builder.StartTable();

        AddDetailRow(doc, builder, "Фамилия", "LastName", "[Фамилия]");
        AddDetailRow(doc, builder, "Имя", "FirstName", "[Имя]");
        AddDetailRow(doc, builder, "Отчество", "MiddleName", "[Отчество]");
        AddDetailRow(doc, builder, "Дата рождения", "BirthDate", "[дд.мм.гггг]");
        AddDetailRow(doc, builder, "Место рождения", "BirthPlace", "[Населённый пункт]");
        AddDetailRow(doc, builder, "Телефонный номер", "Phone", "[Телефон]");
        AddDetailRow(doc, builder, "Электронная почта (Email)", "Email", "[Email]");
        AddDetailRow(doc, builder, "Адрес проживания", "Address", "[Адрес проживания]");
        AddDetailRow(doc, builder, "Примечание", "Notes", "[Примечание]");

        builder.EndTable();
        detailsTable.PreferredWidth = PreferredWidth.FromPercent(100);

        using var ms = new MemoryStream();
        doc.Save(ms, SaveFormat.Docx);
        return ms.ToArray();
    }

    private static void AddDetailRow(
        Document doc,
        DocumentBuilder builder,
        string label,
        string tag,
        string placeholder)
    {
        builder.InsertCell();
        builder.CellFormat.Width = 175;
        builder.CellFormat.Shading.BackgroundPatternColor = Color.FromArgb(241, 245, 249);
        builder.CellFormat.VerticalAlignment = CellVerticalAlignment.Center;
        builder.CellFormat.TopPadding = 6;
        builder.CellFormat.BottomPadding = 6;
        builder.CellFormat.LeftPadding = 8;
        builder.CellFormat.RightPadding = 8;
        SetSubtleBorders(builder.CellFormat.Borders);

        builder.ParagraphFormat.Alignment = ParagraphAlignment.Left;
        builder.ParagraphFormat.SpaceAfter = 0;
        builder.Font.Name = "DejaVu Sans";
        builder.Font.Size = 10;
        builder.Font.Bold = true;
        builder.Font.Color = Color.FromArgb(51, 65, 85);
        builder.Write(label);

        builder.InsertCell();
        builder.CellFormat.Width = 320;
        builder.CellFormat.Shading.BackgroundPatternColor = Color.White;
        builder.CellFormat.VerticalAlignment = CellVerticalAlignment.Center;
        builder.CellFormat.TopPadding = 6;
        builder.CellFormat.BottomPadding = 6;
        builder.CellFormat.LeftPadding = 8;
        builder.CellFormat.RightPadding = 8;
        SetSubtleBorders(builder.CellFormat.Borders);

        builder.Font.Bold = false;
        builder.Font.Color = Color.FromArgb(15, 23, 42);
        InsertInlineTextContentControl(doc, builder, tag, label, placeholder);

        builder.EndRow();
    }

    private static void InsertInlineTextContentControl(
        Document doc,
        DocumentBuilder builder,
        string tag,
        string title,
        string placeholder)
    {
        var sdt = new StructuredDocumentTag(doc, SdtType.PlainText, MarkupLevel.Inline)
        {
            Tag = tag,
            Title = title,
            IsShowingPlaceholderText = false
        };
        sdt.RemoveAllChildren();

        var run = new Run(doc, placeholder);
        run.Font.Name = builder.Font.Name;
        run.Font.Size = builder.Font.Size;
        run.Font.Bold = builder.Font.Bold;
        run.Font.Color = builder.Font.Color;
        sdt.AppendChild(run);

        builder.InsertNode(sdt);
    }

    private static void SetSubtleBorders(BorderCollection borders)
    {
        borders.LineStyle = LineStyle.Single;
        borders.LineWidth = 0.75;
        borders.Color = Color.FromArgb(203, 213, 225);
    }
}
