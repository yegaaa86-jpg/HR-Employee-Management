using System.Drawing.Drawing2D;

namespace EmployeeAccounting.UI;

/// <summary>
/// Набор типов иконок для кнопок и окон приложения.
/// </summary>
public enum AppIconKind
{
    Search,
    Reset,
    Create,
    Edit,
    Delete,
    Refresh,
    Save,
    Close,
    UploadPhoto,
    RemovePhoto,
    ExportDocx
}

/// <summary>
/// Программная генерация чётких векторных GDI+ иконок без внешних графических файлов.
/// </summary>
public static class ButtonIconFactory
{
    public static Bitmap CreateButtonIcon(AppIconKind kind, int size = 18)
    {
        var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        var scale = size / 18f;
        g.ScaleTransform(scale, scale);

        switch (kind)
        {
            case AppIconKind.Search:
                DrawSearch(g);
                break;
            case AppIconKind.Reset:
                DrawReset(g);
                break;
            case AppIconKind.Create:
                DrawCreate(g);
                break;
            case AppIconKind.Edit:
                DrawEdit(g);
                break;
            case AppIconKind.Delete:
                DrawDelete(g);
                break;
            case AppIconKind.Refresh:
                DrawRefresh(g);
                break;
            case AppIconKind.Save:
                DrawSave(g);
                break;
            case AppIconKind.Close:
                DrawClose(g);
                break;
            case AppIconKind.UploadPhoto:
                DrawUploadPhoto(g);
                break;
            case AppIconKind.RemovePhoto:
                DrawRemovePhoto(g);
                break;
            case AppIconKind.ExportDocx:
                DrawExportDocx(g);
                break;
        }

        return bitmap;
    }

    public static Bitmap CreateEmptyPhotoPlaceholder(int width = 220, int height = 240)
    {
        var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(246, 248, 250));

        var centerX = width / 2f;
        var headRadius = 26f;
        var headTop = height * 0.24f;

        using var silhouetteBrush = new SolidBrush(Color.FromArgb(203, 213, 225));
        g.FillEllipse(silhouetteBrush, centerX - headRadius, headTop, headRadius * 2, headRadius * 2);

        using var bodyPath = new GraphicsPath();
        bodyPath.AddArc(centerX - 48f, headTop + headRadius * 2 + 8f, 96f, 84f, 180f, 180f);
        bodyPath.CloseFigure();
        g.FillPath(silhouetteBrush, bodyPath);

        using var font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        using var textBrush = new SolidBrush(Color.FromArgb(100, 116, 139));
        var text = "Фотография не загружена";
        var textSize = g.MeasureString(text, font);
        g.DrawString(text, font, textBrush, (width - textSize.Width) / 2f, height - 34f);

        return bmp;
    }

    public static Icon CreateApplicationIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var bgBrush = new SolidBrush(Color.FromArgb(25, 103, 210));
        using var bgPath = CreateRoundedRect(new RectangleF(1, 1, 30, 30), 6f);
        g.FillPath(bgBrush, bgPath);

        using var whiteBrush = new SolidBrush(Color.White);
        g.FillEllipse(whiteBrush, 11f, 6f, 10f, 10f);

        using var shoulders = new GraphicsPath();
        shoulders.AddArc(6f, 17f, 20f, 16f, 180f, 180f);
        shoulders.CloseFigure();
        g.FillPath(whiteBrush, shoulders);

        var hIcon = bmp.GetHicon();
        try
        {
            using var tempIcon = Icon.FromHandle(hIcon);
            return (Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    private static void DrawSearch(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(25, 103, 210), 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawEllipse(pen, 2.5f, 2.5f, 9.5f, 9.5f);
        g.DrawLine(pen, 10.8f, 10.8f, 15.5f, 15.5f);
    }

    private static void DrawReset(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(90, 101, 119), 1.9f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawArc(pen, 3f, 3f, 12f, 12f, -45f, 285f);
        g.DrawLine(pen, 3.5f, 2.5f, 3.5f, 7f);
        g.DrawLine(pen, 3.5f, 7f, 8f, 7f);
    }

    private static void DrawCreate(Graphics g)
    {
        using var circleBrush = new SolidBrush(Color.FromArgb(30, 142, 62));
        g.FillEllipse(circleBrush, 1.5f, 1.5f, 15f, 15f);

        using var plusPen = new Pen(Color.White, 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(plusPen, 9f, 5f, 9f, 13f);
        g.DrawLine(plusPen, 5f, 9f, 13f, 9f);
    }

    private static void DrawEdit(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(25, 103, 210), 1.7f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        var pencil = new[]
        {
            new PointF(3f, 15f),
            new PointF(4.2f, 11.2f),
            new PointF(12.2f, 3.2f),
            new PointF(14.8f, 5.8f),
            new PointF(6.8f, 13.8f)
        };
        g.DrawPolygon(pen, pencil);
        g.DrawLine(pen, 10.5f, 4.9f, 13.1f, 7.5f);
    }

    private static void DrawDelete(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(197, 34, 31), 1.7f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(pen, 3f, 4.5f, 15f, 4.5f);
        g.DrawLine(pen, 6.5f, 2.5f, 11.5f, 2.5f);
        g.DrawRectangle(pen, 4.5f, 4.5f, 9f, 11f);
        g.DrawLine(pen, 7.5f, 7.5f, 7.5f, 12.8f);
        g.DrawLine(pen, 10.5f, 7.5f, 10.5f, 12.8f);
    }

    private static void DrawRefresh(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(11, 114, 133), 1.9f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawArc(pen, 2.5f, 2.5f, 13f, 13f, -155f, 145f);
        g.DrawLine(pen, 15f, 3.2f, 15.2f, 7.5f);
        g.DrawLine(pen, 11f, 7.2f, 15.2f, 7.5f);

        g.DrawArc(pen, 2.5f, 2.5f, 13f, 13f, 25f, 145f);
        g.DrawLine(pen, 3f, 14.8f, 2.8f, 10.5f);
        g.DrawLine(pen, 7f, 10.8f, 2.8f, 10.5f);
    }

    private static void DrawSave(Graphics g)
    {
        using var fill = new SolidBrush(Color.FromArgb(30, 142, 62));
        using var path = CreateRoundedRect(new RectangleF(2f, 2f, 14f, 14f), 2.5f);
        g.FillPath(fill, path);

        using var whiteBrush = new SolidBrush(Color.White);
        g.FillRectangle(whiteBrush, 5f, 2.5f, 7f, 4.5f);
        g.FillRectangle(whiteBrush, 4.5f, 10f, 9f, 5f);

        using var accent = new SolidBrush(Color.FromArgb(30, 142, 62));
        g.FillRectangle(accent, 9.5f, 3.2f, 1.6f, 3.1f);
    }

    private static void DrawClose(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(90, 101, 119), 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(pen, 4.2f, 4.2f, 13.8f, 13.8f);
        g.DrawLine(pen, 13.8f, 4.2f, 4.2f, 13.8f);
    }

    private static void DrawUploadPhoto(Graphics g)
    {
        using var pen = new Pen(Color.FromArgb(25, 103, 210), 1.7f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawRectangle(pen, 2f, 3f, 14f, 12f);
        g.DrawLine(pen, 9f, 12.5f, 9f, 6f);
        g.DrawLine(pen, 6f, 8.8f, 9f, 5.8f);
        g.DrawLine(pen, 12f, 8.8f, 9f, 5.8f);
    }

    private static void DrawRemovePhoto(Graphics g)
    {
        using var framePen = new Pen(Color.FromArgb(90, 101, 119), 1.6f)
        {
            LineJoin = LineJoin.Round
        };
        g.DrawRectangle(framePen, 2f, 3f, 14f, 12f);

        using var crossPen = new Pen(Color.FromArgb(197, 34, 31), 2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(crossPen, 6f, 6.2f, 12f, 11.8f);
        g.DrawLine(crossPen, 12f, 6.2f, 6f, 11.8f);
    }

    private static void DrawExportDocx(Graphics g)
    {
        using var docBrush = new SolidBrush(Color.FromArgb(24, 90, 189));
        var page = new[]
        {
            new PointF(3f, 1.5f),
            new PointF(11.5f, 1.5f),
            new PointF(15f, 5f),
            new PointF(15f, 16.5f),
            new PointF(3f, 16.5f)
        };
        g.FillPolygon(docBrush, page);

        using var foldBrush = new SolidBrush(Color.FromArgb(147, 197, 253));
        g.FillPolygon(foldBrush, [new PointF(11.5f, 1.5f), new PointF(15f, 5f), new PointF(11.5f, 5f)]);

        using var linePen = new Pen(Color.White, 1.4f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawLine(linePen, 5.5f, 8f, 12.5f, 8f);
        g.DrawLine(linePen, 5.5f, 11f, 12.5f, 11f);
        g.DrawLine(linePen, 5.5f, 14f, 10.2f, 14f);
    }

    private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
    {
        var diameter = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
