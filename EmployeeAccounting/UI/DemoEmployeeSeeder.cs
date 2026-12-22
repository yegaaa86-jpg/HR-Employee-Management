using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.UI;

/// <summary>
/// Наполнение базы данных демонстрационными записями работников (с программно сгенерированными PNG-портретами)
/// для проверки приложения и подготовки виртуальной машины с данными.
/// </summary>
public static class DemoEmployeeSeeder
{
    public static async Task<int> SeedIfEmptyAsync(
        BLL.IEmployeeService employeeService,
        BLL.ILookupService lookupService,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employeeService);
        ArgumentNullException.ThrowIfNull(lookupService);

        var existing = await employeeService.SearchAsync(new EmployeeFilterDto(), cancellationToken);
        if (existing.Count > 0)
        {
            return 0;
        }

        var departments = await lookupService.GetDepartmentsAsync(cancellationToken);
        var positions = await lookupService.GetPositionsAsync(cancellationToken);
        var localities = await lookupService.GetLocalitiesAsync(cancellationToken);

        if (localities.Count == 0)
        {
            return 0;
        }

        int? FindDept(string name) =>
            departments.FirstOrDefault(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id
            ?? departments.FirstOrDefault()?.Id;

        int? FindPos(string name) =>
            positions.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id
            ?? positions.FirstOrDefault()?.Id;

        int FindCity(string name) =>
            localities.FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id
            ?? localities[0].Id;

        var samples = new[]
        {
            new EmployeeEditDto
            {
                LastName = "Соколов",
                FirstName = "Алексей",
                MiddleName = "Викторович",
                BirthDate = new DateTime(1981, 4, 12),
                BirthPlaceId = FindCity("Москва"),
                Phone = "+7 (495) 710-20-30",
                Email = "a.sokolov@enterprise.ru",
                Address = "г. Москва, Ленинский пр-т, д. 42, кв. 18",
                PositionId = FindPos("Директор"),
                DepartmentId = FindDept("Руководство"),
                Salary = 320000.00m,
                Notes = "Генеральный директор организации.",
                Photo = CreateAvatarPng("СА", Color.FromArgb(25, 103, 210)),
                PhotoFileName = "sokolov.png"
            },
            new EmployeeEditDto
            {
                LastName = "Морозова",
                FirstName = "Елена",
                MiddleName = "Сергеевна",
                BirthDate = new DateTime(1987, 9, 24),
                BirthPlaceId = FindCity("Санкт-Петербург"),
                Phone = "+7 (921) 540-18-77",
                Email = "e.morozova@enterprise.ru",
                Address = "г. Москва, ул. Профсоюзная, д. 19, кв. 104",
                PositionId = FindPos("Заместитель директора"),
                DepartmentId = FindDept("Руководство"),
                Salary = 250000.00m,
                Notes = "Курирует операционное управление и развитие персонала.",
                Photo = CreateAvatarPng("МЕ", Color.FromArgb(124, 58, 237)),
                PhotoFileName = "morozova.png"
            },
            new EmployeeEditDto
            {
                LastName = "Ковалёв",
                FirstName = "Дмитрий",
                MiddleName = "Андреевич",
                BirthDate = new DateTime(1994, 2, 8),
                BirthPlaceId = FindCity("Новосибирск"),
                Phone = "+7 (916) 884-63-15",
                Email = "d.kovalev@enterprise.ru",
                Address = "г. Москва, Варшавское ш., д. 87, кв. 51",
                PositionId = FindPos("Старший разработчик"),
                DepartmentId = FindDept("Отдел разработки"),
                Salary = 215000.00m,
                Notes = "Ведущий разработчик внутренних корпоративных систем (.NET / PostgreSQL).",
                Photo = CreateAvatarPng("КД", Color.FromArgb(13, 148, 136)),
                PhotoFileName = "kovalev.png"
            },
            new EmployeeEditDto
            {
                LastName = "Волкова",
                FirstName = "Анна",
                MiddleName = "Игоревна",
                BirthDate = new DateTime(1997, 11, 3),
                BirthPlaceId = FindCity("Казань"),
                Phone = "+7 (903) 312-49-90",
                Email = "a.volkova@enterprise.ru",
                Address = "г. Москва, ул. Вавилова, д. 14, кв. 29",
                PositionId = FindPos("Специалист по маркетингу"),
                DepartmentId = FindDept("Отдел маркетинга"),
                Salary = 135000.00m,
                Notes = "Отвечает за аналитику рынка и продвижение продукции.",
                Photo = CreateAvatarPng("ВА", Color.FromArgb(219, 39, 119)),
                PhotoFileName = "volkova.png"
            },
            new EmployeeEditDto
            {
                LastName = "Кузнецов",
                FirstName = "Илья",
                MiddleName = "Николаевич",
                BirthDate = new DateTime(1985, 7, 19),
                BirthPlaceId = FindCity("Екатеринбург"),
                Phone = "+7 (985) 607-41-22",
                Email = "i.kuznetsov@enterprise.ru",
                Address = "г. Подольск, ул. Кирова, д. 31, кв. 7",
                PositionId = FindPos("Мастер производственного цеха"),
                DepartmentId = FindDept("Производственный цех"),
                Salary = 148000.00m,
                Notes = "Руководит сменой и контролем качества на производственной линии.",
                Photo = CreateAvatarPng("КИ", Color.FromArgb(217, 119, 6)),
                PhotoFileName = "kuznetsov.png"
            }
        };

        var inserted = 0;
        foreach (var sample in samples)
        {
            var (validation, id) = await employeeService.SaveAsync(sample, cancellationToken);
            if (validation.IsValid && id.HasValue)
            {
                inserted++;
            }
        }

        return inserted;
    }

    public static byte[] CreateAvatarPng(string initials, Color accentColor)
    {
        using var bmp = new Bitmap(240, 260);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(241, 245, 249));

        using var circleBrush = new SolidBrush(accentColor);
        g.FillEllipse(circleBrush, 45f, 35f, 150f, 150f);

        using var font = new Font("Segoe UI", 40f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var textBrush = new SolidBrush(Color.White);
        var textSize = g.MeasureString(initials, font);
        g.DrawString(
            initials,
            font,
            textBrush,
            45f + (150f - textSize.Width) / 2f,
            35f + (150f - textSize.Height) / 2f);

        using var captionFont = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var captionBrush = new SolidBrush(Color.FromArgb(71, 85, 105));
        const string caption = "Карточка сотрудника";
        var capSize = g.MeasureString(caption, captionFont);
        g.DrawString(caption, captionFont, captionBrush, (240f - capSize.Width) / 2f, 210f);

        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
