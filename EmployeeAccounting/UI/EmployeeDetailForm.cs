using EmployeeAccounting.ApiClient;
using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.UI;

/// <summary>
/// Форма детальной карточки работника: ввод/вывод данных и обмен с REST API веб-сервера.
/// </summary>
public sealed class EmployeeDetailForm : Form
{
    private const int MaxUiPhotoSelectionBytes = 10 * 1024 * 1024; // 10 МБ

    private readonly IEmployeeApiClient _apiClient;

    private readonly ToolTip _toolTip;
    private readonly ErrorProvider _errorProvider;
    private readonly List<Image> _ownedImages = [];
    private readonly Icon _appIcon;

    private TextBox _lastNameTextBox = null!;
    private TextBox _firstNameTextBox = null!;
    private TextBox _middleNameTextBox = null!;
    private DateTimePicker _birthDatePicker = null!;
    private ComboBox _birthPlaceComboBox = null!;

    private TextBox _phoneTextBox = null!;
    private TextBox _emailTextBox = null!;
    private TextBox _addressTextBox = null!;
    private ComboBox _positionComboBox = null!;
    private ComboBox _departmentComboBox = null!;
    private NumericUpDown _salaryNumeric = null!;
    private TextBox _notesTextBox = null!;

    private PictureBox _photoPictureBox = null!;
    private Label _photoInfoLabel = null!;
    private Button _uploadPhotoButton = null!;
    private Button _removePhotoButton = null!;

    private Button _reloadButton = null!;
    private Button _exportDocxButton = null!;
    private Button _saveButton = null!;
    private Button _closeButton = null!;

    private byte[]? _currentPhotoBytes;
    private string? _currentPhotoFileName;
    private bool _isBusy;

    public EmployeeDetailForm(IEmployeeApiClient apiClient, int? employeeId = null)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));

        CurrentEmployeeId = employeeId;
        _toolTip = UiControlHelper.CreateStandardToolTip();
        _errorProvider = new ErrorProvider
        {
            BlinkStyle = ErrorBlinkStyle.NeverBlink
        };
        _appIcon = ButtonIconFactory.CreateApplicationIcon();

        InitializeLayout();
        UpdateWindowTitle(fullName: null);
        Load += EmployeeDetailForm_Load;
    }

    public int? CurrentEmployeeId { get; private set; }

    public bool HasSavedChanges { get; private set; }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_photoPictureBox?.Image is not null)
            {
                _photoPictureBox.Image.Dispose();
                _photoPictureBox.Image = null;
            }

            _errorProvider.Dispose();
            _toolTip.Dispose();
            _appIcon.Dispose();
            UiControlHelper.DisposeImages(_ownedImages);
        }

        base.Dispose(disposing);
    }

    private void InitializeLayout()
    {
        Icon = _appIcon;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        BackColor = Color.FromArgb(245, 247, 250);
        MinimumSize = new Size(890, 650);
        Size = new Size(960, 700);
        AutoScaleMode = AutoScaleMode.Font;
        ShowInTaskbar = false;

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12, 10, 12, 10)
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var contentLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };
        contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67f));
        contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var leftColumn = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 10, 0)
        };
        leftColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        leftColumn.Controls.Add(BuildMainInfoGroupBox(), 0, 0);
        leftColumn.Controls.Add(BuildContactsAndWorkGroupBox(), 0, 1);

        contentLayout.Controls.Add(leftColumn, 0, 0);
        contentLayout.Controls.Add(BuildPhotoGroupBox(), 1, 0);

        rootLayout.Controls.Add(contentLayout, 0, 0);
        rootLayout.Controls.Add(BuildFooterPanel(), 0, 1);

        Controls.Add(rootLayout);
        RenderPhotoPreview(null);
    }

    private GroupBox BuildMainInfoGroupBox()
    {
        var groupBox = new GroupBox
        {
            Text = "Основные сведения (* — обязательные поля)",
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 10, 16, 10),
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.White
        };

        var grid = CreateFieldTable(rowCount: 5);

        _lastNameTextBox = CreateTextBox(100, "Введите фамилию");
        _firstNameTextBox = CreateTextBox(100, "Введите имя");
        _middleNameTextBox = CreateTextBox(100, "Введите отчество");

        _birthDatePicker = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = " ",
            ShowCheckBox = true,
            Value = DateTime.Today.AddYears(-25),
            Checked = false,
            Margin = new Padding(4, 4, 22, 4)
        };
        _birthDatePicker.ValueChanged += BirthDatePicker_ValueChanged;
        _toolTip.SetToolTip(_birthDatePicker, "Установите флажок и выберите дату рождения работника");

        _birthPlaceComboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(4, 4, 22, 4)
        };
        _birthPlaceComboBox.SelectedIndexChanged += (_, _) => _errorProvider.SetError(_birthPlaceComboBox, string.Empty);
        _toolTip.SetToolTip(_birthPlaceComboBox, "Выберите населённый пункт (место рождения) из справочника");

        AddFieldRow(grid, 0, "Фамилия *:", _lastNameTextBox);
        AddFieldRow(grid, 1, "Имя *:", _firstNameTextBox);
        AddFieldRow(grid, 2, "Отчество *:", _middleNameTextBox);
        AddFieldRow(grid, 3, "Дата рождения *:", _birthDatePicker);
        AddFieldRow(grid, 4, "Место рождения *:", _birthPlaceComboBox);

        groupBox.Controls.Add(grid);
        return groupBox;
    }

    private GroupBox BuildContactsAndWorkGroupBox()
    {
        var groupBox = new GroupBox
        {
            Text = "Контакты и работа",
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 10, 16, 10),
            Margin = new Padding(0),
            BackColor = Color.White
        };

        var grid = CreateFieldTable(rowCount: 7);
        grid.RowStyles[6] = new RowStyle(SizeType.Percent, 100f);

        _phoneTextBox = CreateTextBox(50, "+7 (999) 123-45-67");
        _emailTextBox = CreateTextBox(255, "ivanov@company.ru");
        _addressTextBox = CreateTextBox(500, "Город, улица, дом, квартира");

        _positionComboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(4, 4, 22, 4)
        };
        _toolTip.SetToolTip(_positionComboBox, "Выберите должность работника из справочника");

        _departmentComboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(4, 4, 22, 4)
        };
        _toolTip.SetToolTip(_departmentComboBox, "Выберите подразделение организации из справочника");

        _salaryNumeric = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            ThousandsSeparator = true,
            Minimum = 0,
            Maximum = 999_999_999.99m,
            Increment = 1000,
            Margin = new Padding(4, 4, 22, 4)
        };
        _salaryNumeric.Text = string.Empty;
        _salaryNumeric.ValueChanged += (_, _) => _errorProvider.SetError(_salaryNumeric, string.Empty);
        _toolTip.SetToolTip(_salaryNumeric, "Текущая заработная плата (неотрицательное число, можно оставить пустым)");

        _notesTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            AcceptsReturn = true,
            MinimumSize = new Size(0, 68),
            Margin = new Padding(4, 4, 22, 4)
        };
        _toolTip.SetToolTip(_notesTextBox, "Дополнительные сведения о работнике");

        AddFieldRow(grid, 0, "Телефон:", _phoneTextBox);
        AddFieldRow(grid, 1, "Email:", _emailTextBox);
        AddFieldRow(grid, 2, "Адрес проживания:", _addressTextBox);
        AddFieldRow(grid, 3, "Должность:", _positionComboBox);
        AddFieldRow(grid, 4, "Подразделение:", _departmentComboBox);
        AddFieldRow(grid, 5, "Текущая зарплата:", _salaryNumeric);
        AddFieldRow(grid, 6, "Примечание:", _notesTextBox, alignLabelTop: true);

        groupBox.Controls.Add(grid);
        return groupBox;
    }

    private GroupBox BuildPhotoGroupBox()
    {
        var groupBox = new GroupBox
        {
            Text = "Фотография",
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 10, 12, 12),
            Margin = new Padding(0),
            BackColor = Color.White
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _photoPictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(246, 248, 250),
            Margin = new Padding(0, 0, 0, 8)
        };

        _photoInfoLabel = new Label
        {
            Text = "Допустимые форматы: JPG, JPEG, PNG, BMP.\nМаксимальный размер файла: 10 МБ.",
            Dock = DockStyle.Fill,
            AutoSize = true,
            ForeColor = Color.FromArgb(71, 85, 105),
            Font = new Font("Segoe UI", 8.5f),
            Margin = new Padding(0, 0, 0, 10)
        };

        _uploadPhotoButton = UiControlHelper.CreateActionButton(
            "Загрузить фото",
            AppIconKind.UploadPhoto,
            "Выбрать фотографию работника на диске (JPG, JPEG, PNG, BMP, не более 10 МБ)",
            _toolTip,
            _ownedImages,
            minWidth: 160);
        _uploadPhotoButton.Dock = DockStyle.Fill;
        _uploadPhotoButton.Margin = new Padding(0, 0, 0, 6);
        _uploadPhotoButton.Click += UploadPhotoButton_Click;

        _removePhotoButton = UiControlHelper.CreateActionButton(
            "Удалить фото",
            AppIconKind.RemovePhoto,
            "Убрать текущую фотографию из карточки работника",
            _toolTip,
            _ownedImages,
            minWidth: 160);
        _removePhotoButton.Dock = DockStyle.Fill;
        _removePhotoButton.Margin = new Padding(0);
        _removePhotoButton.Enabled = false;
        _removePhotoButton.Click += RemovePhotoButton_Click;

        layout.Controls.Add(_photoPictureBox, 0, 0);
        layout.Controls.Add(_photoInfoLabel, 0, 1);
        layout.Controls.Add(_uploadPhotoButton, 0, 2);
        layout.Controls.Add(_removePhotoButton, 0, 3);

        groupBox.Controls.Add(layout);
        return groupBox;
    }

    private Panel BuildFooterPanel()
    {
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8, 8, 8, 4),
            BackColor = Color.White
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        var leftPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _reloadButton = UiControlHelper.CreateActionButton(
            "Обновить из БД",
            AppIconKind.Refresh,
            "Запросить актуальные значения полей карточки и справочников с веб-сервера",
            _toolTip,
            _ownedImages,
            minWidth: 155);
        _reloadButton.Click += async (_, _) => await ReloadFromServerAsync(showSuccessFeedback: true);

        _exportDocxButton = UiControlHelper.CreateActionButton(
            "Сформировать DOCX",
            AppIconKind.ExportDocx,
            "Сформировать и сохранить документ Word (.docx) со сведениями и фотографией данного работника",
            _toolTip,
            _ownedImages,
            minWidth: 180);
        _exportDocxButton.Enabled = CurrentEmployeeId.HasValue;
        _exportDocxButton.Click += async (_, _) => await ExportCurrentEmployeeDocxAsync();

        leftPanel.Controls.AddRange([_reloadButton, _exportDocxButton]);

        var rightPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        _closeButton = UiControlHelper.CreateActionButton(
            "Закрыть",
            AppIconKind.Close,
            "Закрыть карточку работника и вернуться к общему списку",
            _toolTip,
            _ownedImages,
            minWidth: 115);
        _closeButton.Click += (_, _) => Close();

        _saveButton = UiControlHelper.CreateActionButton(
            "Сохранить",
            AppIconKind.Save,
            "Отправить карточку работника на веб-сервер для проверки и сохранения",
            _toolTip,
            _ownedImages,
            minWidth: 130);
        _saveButton.Click += async (_, _) => await SaveEmployeeAsync();

        rightPanel.Controls.Add(_closeButton);
        rightPanel.Controls.Add(_saveButton);

        footer.Controls.Add(leftPanel, 0, 0);
        footer.Controls.Add(rightPanel, 1, 0);
        return footer;
    }

    private static TableLayoutPanel CreateFieldTable(int rowCount)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = rowCount
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155f));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        for (var i = 0; i < rowCount; i++)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        return table;
    }

    private TextBox CreateTextBox(int maxLength, string placeholder)
    {
        var box = new TextBox
        {
            Dock = DockStyle.Fill,
            MaxLength = maxLength,
            PlaceholderText = placeholder,
            Margin = new Padding(4, 4, 22, 4)
        };
        box.TextChanged += (_, _) => _errorProvider.SetError(box, string.Empty);
        return box;
    }

    private static void AddFieldRow(
        TableLayoutPanel table,
        int rowIndex,
        string labelText,
        Control control,
        bool alignLabelTop = false)
    {
        var label = new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = alignLabelTop ? AnchorStyles.Left | AnchorStyles.Top : AnchorStyles.Left,
            Margin = new Padding(0, 7, 6, 4),
            ForeColor = Color.FromArgb(51, 65, 85)
        };
        table.Controls.Add(label, 0, rowIndex);
        table.Controls.Add(control, 1, rowIndex);
    }

    private async void EmployeeDetailForm_Load(object? sender, EventArgs e)
    {
        await ReloadFromServerAsync(showSuccessFeedback: false);
    }

    private void BirthDatePicker_ValueChanged(object? sender, EventArgs e)
    {
        _birthDatePicker.CustomFormat = _birthDatePicker.Checked ? "dd.MM.yyyy" : " ";
        _errorProvider.SetError(_birthDatePicker, string.Empty);
    }

    private async Task ReloadFromServerAsync(bool showSuccessFeedback)
    {
        if (_isBusy)
        {
            return;
        }

        SetBusy(true);
        _errorProvider.Clear();

        try
        {
            await LoadLookupsAsync();

            if (CurrentEmployeeId.HasValue)
            {
                var employee = await _apiClient.GetEmployeeByIdAsync(CurrentEmployeeId.Value);
                if (employee is null)
                {
                    MessageBox.Show(
                        this,
                        "Запись работника не найдена на сервере. Возможно, она была удалена.",
                        "Карточка работника",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    Close();
                    return;
                }

                PopulateFormFromEmployee(employee);
                UpdateWindowTitle(employee.FullName);

                if (showSuccessFeedback)
                {
                    MessageBox.Show(
                        this,
                        "Данные карточки обновлены с веб-сервера.",
                        "Обновление данных",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            else if (!showSuccessFeedback)
            {
                ResetFieldsForCreate();
            }
            else
            {
                MessageBox.Show(
                    this,
                    "Справочники обновлены с веб-сервера. Карточка ещё не сохранена.",
                    "Обновление данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(this, "Ошибка обращения к веб-серверу", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadLookupsAsync()
    {
        var preservedBirthPlace = (_birthPlaceComboBox.SelectedItem as LookupComboItem)?.Id;
        var preservedPosition = (_positionComboBox.SelectedItem as LookupComboItem)?.Id;
        var preservedDepartment = (_departmentComboBox.SelectedItem as LookupComboItem)?.Id;

        var localitiesTask = _apiClient.GetLocalitiesAsync();
        var positionsTask = _apiClient.GetPositionsAsync();
        var departmentsTask = _apiClient.GetDepartmentsAsync();

        await Task.WhenAll(localitiesTask, positionsTask, departmentsTask);

        BindComboBox(
            _birthPlaceComboBox,
            "— Выберите населённый пункт —",
            localitiesTask.Result.Select(l => new LookupComboItem(l.Id, l.Name)),
            preservedBirthPlace);

        BindComboBox(
            _positionComboBox,
            "— Не выбрано —",
            positionsTask.Result.Select(p => new LookupComboItem(p.Id, p.Name)),
            preservedPosition);

        BindComboBox(
            _departmentComboBox,
            "— Не выбрано —",
            departmentsTask.Result.Select(d => new LookupComboItem(d.Id, d.Name)),
            preservedDepartment);
    }

    private static void BindComboBox(
        ComboBox comboBox,
        string emptyLabel,
        IEnumerable<LookupComboItem> items,
        int? selectedId)
    {
        var data = new List<LookupComboItem> { new(null, emptyLabel) };
        data.AddRange(items);

        comboBox.DataSource = data;
        comboBox.DisplayMember = nameof(LookupComboItem.Name);
        comboBox.ValueMember = nameof(LookupComboItem.Id);

        SelectComboItemById(comboBox, selectedId);
    }

    private static void SelectComboItemById(ComboBox comboBox, int? id)
    {
        if (comboBox.DataSource is not List<LookupComboItem> items || items.Count == 0)
        {
            return;
        }

        if (!id.HasValue)
        {
            comboBox.SelectedIndex = 0;
            return;
        }

        var index = items.FindIndex(x => x.Id == id.Value);
        comboBox.SelectedIndex = index >= 0 ? index : 0;
    }

    private void ResetFieldsForCreate()
    {
        _lastNameTextBox.Clear();
        _firstNameTextBox.Clear();
        _middleNameTextBox.Clear();
        _birthDatePicker.Checked = false;
        _birthDatePicker.CustomFormat = " ";
        SelectComboItemById(_birthPlaceComboBox, null);

        _phoneTextBox.Clear();
        _emailTextBox.Clear();
        _addressTextBox.Clear();
        SelectComboItemById(_positionComboBox, null);
        SelectComboItemById(_departmentComboBox, null);
        _salaryNumeric.Value = 0;
        _salaryNumeric.Text = string.Empty;
        _notesTextBox.Clear();

        _currentPhotoBytes = null;
        _currentPhotoFileName = null;
        RenderPhotoPreview(null);
        UpdateWindowTitle(null);
    }

    private void PopulateFormFromEmployee(EmployeeDetailDto employee)
    {
        _lastNameTextBox.Text = employee.LastName;
        _firstNameTextBox.Text = employee.FirstName;
        _middleNameTextBox.Text = employee.MiddleName;

        var clampedDate = employee.BirthDate.Date;
        if (clampedDate < _birthDatePicker.MinDate)
        {
            clampedDate = _birthDatePicker.MinDate;
        }
        else if (clampedDate > _birthDatePicker.MaxDate)
        {
            clampedDate = _birthDatePicker.MaxDate;
        }

        _birthDatePicker.Value = clampedDate;
        _birthDatePicker.Checked = true;
        _birthDatePicker.CustomFormat = "dd.MM.yyyy";

        SelectComboItemById(_birthPlaceComboBox, employee.BirthPlaceId);
        _phoneTextBox.Text = employee.Phone ?? string.Empty;
        _emailTextBox.Text = employee.Email ?? string.Empty;
        _addressTextBox.Text = employee.Address ?? string.Empty;
        SelectComboItemById(_positionComboBox, employee.PositionId);
        SelectComboItemById(_departmentComboBox, employee.DepartmentId);

        if (employee.Salary.HasValue)
        {
            _salaryNumeric.Value = Math.Clamp(employee.Salary.Value, _salaryNumeric.Minimum, _salaryNumeric.Maximum);
            _salaryNumeric.Text = _salaryNumeric.Value.ToString("N2");
        }
        else
        {
            _salaryNumeric.Value = 0;
            _salaryNumeric.Text = string.Empty;
        }

        _notesTextBox.Text = employee.Notes ?? string.Empty;

        _currentPhotoBytes = employee.Photo;
        _currentPhotoFileName = null;
        RenderPhotoPreview(_currentPhotoBytes);
    }

    private void UploadPhotoButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выбор фотографии работника",
            Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var fileInfo = new FileInfo(dialog.FileName);
            if (fileInfo.Length > MaxUiPhotoSelectionBytes)
            {
                var sizeMb = fileInfo.Length / (1024.0 * 1024.0);
                MessageBox.Show(
                    this,
                    $"Выбранный файл ({sizeMb:F2} МБ) превышает допустимый размер 10 МБ.",
                    "Ограничение размера фотографии",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var bytes = File.ReadAllBytes(dialog.FileName);
            RenderPhotoPreview(bytes);
            _currentPhotoBytes = bytes;
            _currentPhotoFileName = Path.GetFileName(dialog.FileName);
            _errorProvider.SetError(_photoPictureBox, string.Empty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Не удалось прочитать выбранный файл изображения: {ex.Message}",
                "Ошибка чтения файла",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void RemovePhotoButton_Click(object? sender, EventArgs e)
    {
        _currentPhotoBytes = null;
        _currentPhotoFileName = null;
        RenderPhotoPreview(null);
        _errorProvider.SetError(_photoPictureBox, string.Empty);
    }

    private void RenderPhotoPreview(byte[]? photoBytes)
    {
        Image newImage;

        if (photoBytes is { Length: > 0 })
        {
            using var ms = new MemoryStream(photoBytes);
            using var sourceImage = Image.FromStream(ms);
            newImage = new Bitmap(sourceImage);

            var sizeKb = photoBytes.Length / 1024.0;
            var sizeText = sizeKb >= 1024
                ? $"{sizeKb / 1024.0:F2} МБ"
                : $"{sizeKb:F1} КБ";
            _photoInfoLabel.Text =
                $"Размер загруженного фото: {sizeText} (макс. 10 МБ).\nФорматы: JPG, JPEG, PNG, BMP.";
            _removePhotoButton.Enabled = !_isBusy;
        }
        else
        {
            newImage = ButtonIconFactory.CreateEmptyPhotoPlaceholder();
            _photoInfoLabel.Text =
                "Допустимые форматы: JPG, JPEG, PNG, BMP.\nМаксимальный размер файла: 10 МБ.";
            _removePhotoButton.Enabled = false;
        }

        var oldImage = _photoPictureBox.Image;
        _photoPictureBox.Image = newImage;
        oldImage?.Dispose();
    }

    private async Task SaveEmployeeAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var dto = BuildDtoFromForm();
        _errorProvider.Clear();

        SetBusy(true);
        try
        {
            if (CurrentEmployeeId.HasValue && CurrentEmployeeId.Value > 0)
            {
                var found = await _apiClient.UpdateEmployeeAsync(CurrentEmployeeId.Value, dto);
                if (!found)
                {
                    MessageBox.Show(
                        this,
                        "Запись работника не найдена на сервере. Возможно, она была удалена другим пользователем.",
                        "Ошибка сохранения",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                CurrentEmployeeId = await _apiClient.CreateEmployeeAsync(dto);
            }

            HasSavedChanges = true;
            _currentPhotoFileName = null;

            var fullName = $"{dto.LastName.Trim()} {dto.FirstName.Trim()} {dto.MiddleName.Trim()}".Trim();
            UpdateWindowTitle(fullName);

            MessageBox.Show(
                this,
                "Данные работника успешно сохранены на сервере.",
                "Сохранение выполнено",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (ApiValidationException valEx)
        {
            ApplyServerValidationErrors(valEx.Errors);
            MessageBox.Show(
                this,
                $"Проверьте корректность заполнения полей:\n\n{valEx.Message}",
                "Ошибка валидации данных",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(this, "Ошибка сохранения", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private EmployeeEditDto BuildDtoFromForm()
    {
        decimal? salary = string.IsNullOrWhiteSpace(_salaryNumeric.Text)
            ? null
            : _salaryNumeric.Value;

        return new EmployeeEditDto
        {
            Id = CurrentEmployeeId,
            LastName = _lastNameTextBox.Text,
            FirstName = _firstNameTextBox.Text,
            MiddleName = _middleNameTextBox.Text,
            BirthDate = _birthDatePicker.Checked ? _birthDatePicker.Value.Date : null,
            BirthPlaceId = (_birthPlaceComboBox.SelectedItem as LookupComboItem)?.Id,
            Phone = _phoneTextBox.Text,
            Email = _emailTextBox.Text,
            Address = _addressTextBox.Text,
            PositionId = (_positionComboBox.SelectedItem as LookupComboItem)?.Id,
            DepartmentId = (_departmentComboBox.SelectedItem as LookupComboItem)?.Id,
            Salary = salary,
            Notes = _notesTextBox.Text,
            Photo = _currentPhotoBytes,
            PhotoFileName = _currentPhotoFileName
        };
    }

    private void ApplyServerValidationErrors(IReadOnlyList<ClientValidationError> errors)
    {
        Control? firstInvalidControl = null;

        foreach (var error in errors)
        {
            Control? control = error.FieldName switch
            {
                nameof(EmployeeEditDto.LastName) => _lastNameTextBox,
                nameof(EmployeeEditDto.FirstName) => _firstNameTextBox,
                nameof(EmployeeEditDto.MiddleName) => _middleNameTextBox,
                nameof(EmployeeEditDto.BirthDate) => _birthDatePicker,
                nameof(EmployeeEditDto.BirthPlaceId) => _birthPlaceComboBox,
                nameof(EmployeeEditDto.Phone) => _phoneTextBox,
                nameof(EmployeeEditDto.Email) => _emailTextBox,
                nameof(EmployeeEditDto.Address) => _addressTextBox,
                nameof(EmployeeEditDto.Salary) => _salaryNumeric,
                nameof(EmployeeEditDto.Photo) => _photoPictureBox,
                _ => null
            };

            if (control is null)
            {
                continue;
            }

            var existing = _errorProvider.GetError(control);
            var combined = string.IsNullOrEmpty(existing)
                ? error.Message
                : $"{existing}{Environment.NewLine}{error.Message}";
            _errorProvider.SetError(control, combined);

            firstInvalidControl ??= control;
        }

        firstInvalidControl?.Focus();
    }

    private void UpdateWindowTitle(string? fullName)
    {
        Text = CurrentEmployeeId.HasValue && !string.IsNullOrWhiteSpace(fullName)
            ? $"Карточка работника — {fullName}"
            : "Карточка работника — создание";
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        UseWaitCursor = busy;
        _saveButton.Enabled = !busy;
        _reloadButton.Enabled = !busy;
        _exportDocxButton.Enabled = !busy && CurrentEmployeeId.HasValue;
        _closeButton.Enabled = !busy;
        _uploadPhotoButton.Enabled = !busy;
        _removePhotoButton.Enabled = !busy && _currentPhotoBytes is { Length: > 0 };
    }

    private async Task ExportCurrentEmployeeDocxAsync()
    {
        if (_isBusy || !CurrentEmployeeId.HasValue)
        {
            return;
        }

        var fullName = $"{_lastNameTextBox.Text.Trim()} {_firstNameTextBox.Text.Trim()} {_middleNameTextBox.Text.Trim()}".Trim();
        SetBusy(true);
        try
        {
            await DocumentExportUiHelper.ExportEmployeeDocxAsync(this, _apiClient, CurrentEmployeeId.Value, fullName);
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(this, "Ошибка формирования документа", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }
}
