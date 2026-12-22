namespace EmployeeAccounting.UI;

/// <summary>
/// Элемент выпадающего списка справочников (поддерживает пустой/общий пункт с Id = null).
/// </summary>
public sealed record LookupComboItem(int? Id, string Name)
{
    public override string ToString() => Name;
}

/// <summary>
/// Вспомогательные методы для единого оформления кнопок, иконок и подсказок (ToolTip).
/// </summary>
public static class UiControlHelper
{
    public static Button CreateActionButton(
        string text,
        AppIconKind iconKind,
        string toolTipText,
        ToolTip toolTip,
        List<Image> ownedImages,
        int minWidth = 120)
    {
        var icon = ButtonIconFactory.CreateButtonIcon(iconKind);
        ownedImages.Add(icon);

        var button = new Button
        {
            Text = $" {text}",
            Image = icon,
            ImageAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleCenter,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            AutoSize = true,
            MinimumSize = new Size(minWidth, 34),
            Padding = new Padding(8, 3, 10, 3),
            Margin = new Padding(0, 0, 8, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(30, 41, 59),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        button.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(239, 246, 255);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(219, 234, 254);

        toolTip.SetToolTip(button, toolTipText);
        return button;
    }

    public static ToolTip CreateStandardToolTip()
    {
        return new ToolTip
        {
            AutoPopDelay = 7000,
            InitialDelay = 300,
            ReshowDelay = 150,
            ShowAlways = true
        };
    }

    public static void DisposeImages(IEnumerable<Image> images)
    {
        foreach (var image in images)
        {
            image.Dispose();
        }
    }
}
