using EmployeeAccounting.ApiClient;
using EmployeeAccounting.DTOs;

namespace EmployeeAccounting.UI;

/// <summary>
/// Главная форма Desktop-клиента: отображение списка работников, фильтрация и управление записями через REST API.
/// </summary>
public sealed class EmployeeListForm : Form
{
    private readonly IEmployeeApiClient _apiClient;
    private readonly ApiClientSettings _apiSettings;

    private readonly ToolTip _toolTip;
    private readonly List<Image> _ownedImages = [];
    private readonly Icon _appIcon;

    private TextBox _fullNameTextBox = null!;
    private ComboBox _departmentComboBox = null!;
    private DateTimePicker _birthDateFromPicker = null!;
    private DateTimePicker _birthDateToPicker = null!;

    private Button _searchButton = null!;
    private Button _resetButton = null!;
    private Button _createButton = null!;
    private Button _editButton = null!;
    private Button _exportDocxButton = null!;
    private Button _deleteButton = null!;
    private Button _refreshButton = null!;

    private DataGridView _employeesGrid = null!;
    private ToolStripStatusLabel _countStatusLabel = null!;
    private ToolStripStatusLabel _connectionStatusLabel = null!;

    private bool _isBusy;

    public EmployeeListForm(IEmployeeApiClient apiClient, ApiClientSettings apiSettings)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _apiSettings = apiSettings ?? throw new ArgumentNullException(nameof(apiSettings));

        _toolTip = UiControlHelper.CreateStandardToolTip();
        _appIcon = ButtonIconFactory.CreateApplicationIcon();

        InitializeLayout();
        Load += EmployeeListForm_Load;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
            _appIcon.Dispose();
            UiControlHelper.DisposeImages(_ownedImages);
        }

        base.Dispose(disposing);
    }

    private void InitializeLayout()
    {
        Text = "Список работников организации";
        Icon = _appIcon;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        BackColor = Color.FromArgb(245, 247, 250);
        MinimumSize = new Size(980, 620);
        Size = new Size(1220, 740);
        AutoScaleMode = AutoScaleMode.Font;

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12, 10, 12, 8)
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        rootLayout.Controls.Add(BuildSearchGroupBox(), 0, 0);
        rootLayout.Controls.Add(BuildActionsGroupBox(), 0, 1);
        rootLayout.Controls.Add(BuildGridGroupBox(), 0, 2);

        var statusStrip = new StatusStrip
        {
            BackColor = Color.White,
            SizingGrip = true
        };
        _countStatusLabel = new ToolStripStatusLabel("Подключение к веб-серверу...")
        {
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _connectionStatusLabel = new ToolStripStatusLabel($"REST API (HTTPS): {_apiSettings.BaseUrl}")
        {
            ForeColor = Color.FromArgb(71, 85, 105)
        };
        statusStrip.Items.AddRange([_countStatusLabel, _connectionStatusLabel]);

        Controls.Add(rootLayout);
        Controls.Add(statusStrip);
    }

    private GroupBox BuildSearchGroupBox()
    {
        var groupBox = new GroupBox
        {
            Text = "Поиск и фильтрация",
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 8, 12, 10),
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.White
        };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 5,
            RowCount = 2
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var fullNameLabel = CreateFilterLabel("ФИО:");
        _fullNameTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Фамилия, имя или отчество...",
            Margin = new Padding(4, 4, 14, 6)
        };
        _fullNameTextBox.KeyDown += FullNameTextBox_KeyDown;
        _toolTip.SetToolTip(_fullNameTextBox, "Введите часть фамилии, имени или отчества (регистр не учитывается)");

        var departmentLabel = CreateFilterLabel("Подразделение:");
        _departmentComboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(4, 4, 14, 6)
        };
        _toolTip.SetToolTip(_departmentComboBox, "Фильтр по подразделению организации");

        var dateFromLabel = CreateFilterLabel("Дата рождения С:");
        _birthDateFromPicker = CreateFilterDatePicker("Нижняя граница даты рождения (отметьте флажок для фильтрации)");

        var dateToLabel = CreateFilterLabel("Дата рождения ПО:");
        _birthDateToPicker = CreateFilterDatePicker("Верхняя граница даты рождения (отметьте флажок для фильтрации)");

        var filterButtonsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right | AnchorStyles.Top,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(8, 2, 0, 0)
        };

        _resetButton = UiControlHelper.CreateActionButton(
            "Сбросить",
            AppIconKind.Reset,
            "Сбросить все параметры поиска и отобразить полный список работников",
            _toolTip,
            _ownedImages,
            minWidth: 112);
        _resetButton.Click += async (_, _) => await ResetFiltersAsync();

        _searchButton = UiControlHelper.CreateActionButton(
            "Найти",
            AppIconKind.Search,
            "Отправить запрос поиска работников на веб-сервер",
            _toolTip,
            _ownedImages,
            minWidth: 108);
        _searchButton.Click += async (_, _) => await LoadEmployeesAsync();

        filterButtonsPanel.Controls.Add(_resetButton);
        filterButtonsPanel.Controls.Add(_searchButton);

        grid.Controls.Add(fullNameLabel, 0, 0);
        grid.Controls.Add(_fullNameTextBox, 1, 0);
        grid.Controls.Add(departmentLabel, 2, 0);
        grid.Controls.Add(_departmentComboBox, 3, 0);
        grid.Controls.Add(filterButtonsPanel, 4, 0);
        grid.SetRowSpan(filterButtonsPanel, 2);

        grid.Controls.Add(dateFromLabel, 0, 1);
        grid.Controls.Add(_birthDateFromPicker, 1, 1);
        grid.Controls.Add(dateToLabel, 2, 1);
        grid.Controls.Add(_birthDateToPicker, 3, 1);

        groupBox.Controls.Add(grid);
        return groupBox;
    }

    private GroupBox BuildActionsGroupBox()
    {
        var groupBox = new GroupBox
        {
            Text = "Управление записями",
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 8, 12, 6),
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.White
        };

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight
        };

        _createButton = UiControlHelper.CreateActionButton(
            "Создать",
            AppIconKind.Create,
            "Открыть пустую карточку для создания нового работника",
            _toolTip,
            _ownedImages,
            minWidth: 120);
        _createButton.Click += async (_, _) => await OpenEmployeeDetailAsync(employeeId: null);

        _editButton = UiControlHelper.CreateActionButton(
            "Открыть / Редактировать",
            AppIconKind.Edit,
            "Открыть карточку выбранного работника для просмотра и редактирования (или двойной клик по строке)",
            _toolTip,
            _ownedImages,
            minWidth: 205);
        _editButton.Enabled = false;
        _editButton.Click += async (_, _) => await OpenSelectedEmployeeAsync();

        _exportDocxButton = UiControlHelper.CreateActionButton(
            "Сформировать DOCX",
            AppIconKind.ExportDocx,
            "Сформировать и сохранить документ Word (.docx) со всеми сведениями и фотографией выбранного работника",
            _toolTip,
            _ownedImages,
            minWidth: 180);
        _exportDocxButton.Enabled = false;
        _exportDocxButton.Click += async (_, _) => await ExportSelectedEmployeeDocxAsync();

        _deleteButton = UiControlHelper.CreateActionButton(
            "Удалить",
            AppIconKind.Delete,
            "Удалить выбранного работника через REST API веб-сервера с подтверждением",
            _toolTip,
            _ownedImages,
            minWidth: 120);
        _deleteButton.Enabled = false;
        _deleteButton.Click += async (_, _) => await DeleteSelectedEmployeeAsync();

        _refreshButton = UiControlHelper.CreateActionButton(
            "Обновить список",
            AppIconKind.Refresh,
            "Запросить актуальный список работников и подразделений с веб-сервера",
            _toolTip,
            _ownedImages,
            minWidth: 165);
        _refreshButton.Click += async (_, _) => await RefreshAllAsync();

        panel.Controls.AddRange([_createButton, _editButton, _exportDocxButton, _deleteButton, _refreshButton]);
        groupBox.Controls.Add(panel);
        return groupBox;
    }

    private GroupBox BuildGridGroupBox()
    {
        var groupBox = new GroupBox
        {
            Text = "Перечень работников (редактирование доступно только в карточке работника)",
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 10, 10, 10),
            Margin = new Padding(0),
            BackColor = Color.White
        };

        _employeesGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToOrderColumns = true,
            EditMode = DataGridViewEditMode.EditProgrammatically,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoGenerateColumns = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            GridColor = Color.FromArgb(226, 232, 240),
            EnableHeadersVisualStyles = false,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None
        };

        _employeesGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Padding(6, 6, 6, 6),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        _employeesGrid.ColumnHeadersHeight = 34;
        _employeesGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        _employeesGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White,
            ForeColor = Color.FromArgb(15, 23, 42),
            SelectionBackColor = Color.FromArgb(219, 234, 254),
            SelectionForeColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(6, 4, 6, 4)
        };
        _employeesGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(248, 250, 252)
        };
        _employeesGrid.RowTemplate.Height = 30;

        _employeesGrid.Columns.AddRange(
        [
            new DataGridViewTextBoxColumn
            {
                Name = "FullNameColumn",
                HeaderText = "ФИО",
                DataPropertyName = nameof(EmployeeListItemDto.FullName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 210,
                FillWeight = 28
            },
            new DataGridViewTextBoxColumn
            {
                Name = "BirthDateColumn",
                HeaderText = "Дата рождения",
                DataPropertyName = nameof(EmployeeListItemDto.BirthDate),
                Width = 118,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "dd.MM.yyyy",
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "BirthPlaceColumn",
                HeaderText = "Место рождения",
                DataPropertyName = nameof(EmployeeListItemDto.BirthPlaceName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 125,
                FillWeight = 16
            },
            new DataGridViewTextBoxColumn
            {
                Name = "PositionColumn",
                HeaderText = "Должность",
                DataPropertyName = nameof(EmployeeListItemDto.PositionName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 140,
                FillWeight = 18
            },
            new DataGridViewTextBoxColumn
            {
                Name = "DepartmentColumn",
                HeaderText = "Подразделение",
                DataPropertyName = nameof(EmployeeListItemDto.DepartmentName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 150,
                FillWeight = 20
            },
            new DataGridViewTextBoxColumn
            {
                Name = "PhoneColumn",
                HeaderText = "Телефон",
                DataPropertyName = nameof(EmployeeListItemDto.Phone),
                Width = 135
            },
            new DataGridViewTextBoxColumn
            {
                Name = "EmailColumn",
                HeaderText = "Email",
                DataPropertyName = nameof(EmployeeListItemDto.Email),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 140,
                FillWeight = 18
            },
            new DataGridViewTextBoxColumn
            {
                Name = "SalaryColumn",
                HeaderText = "Зарплата",
                DataPropertyName = nameof(EmployeeListItemDto.Salary),
                Width = 115,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "N2",
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            }
        ]);

        _employeesGrid.SelectionChanged += (_, _) => UpdateSelectionButtons();
        _employeesGrid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await OpenSelectedEmployeeAsync();
            }
        };
        _employeesGrid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && GetSelectedEmployee() is not null)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                await OpenSelectedEmployeeAsync();
            }
        };

        groupBox.Controls.Add(_employeesGrid);
        return groupBox;
    }

    private static Label CreateFilterLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 8, 4, 6),
            ForeColor = Color.FromArgb(51, 65, 85)
        };
    }

    private DateTimePicker CreateFilterDatePicker(string tooltipText)
    {
        var picker = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd.MM.yyyy",
            ShowCheckBox = true,
            Value = DateTime.Today,
            Checked = false,
            Margin = new Padding(4, 4, 14, 4)
        };
        _toolTip.SetToolTip(picker, tooltipText);
        return picker;
    }

    private async void EmployeeListForm_Load(object? sender, EventArgs e)
    {
        await RefreshAllAsync();
    }

    private async void FullNameTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await LoadEmployeesAsync();
        }
    }

    private async Task RefreshAllAsync(int? selectEmployeeId = null)
    {
        if (_isBusy)
        {
            return;
        }

        SetBusy(true, "Загрузка данных с веб-сервера...");
        try
        {
            var selectedDeptId = (_departmentComboBox.SelectedItem as LookupComboItem)?.Id;
            await LoadDepartmentFilterAsync(selectedDeptId);
            await LoadEmployeesCoreAsync(selectEmployeeId);
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(this, "Ошибка обращения к веб-серверу", ex);
            _countStatusLabel.Text = "Ошибка получения данных от REST API.";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadDepartmentFilterAsync(int? preserveDepartmentId)
    {
        var departments = await _apiClient.GetDepartmentsAsync();

        var items = new List<LookupComboItem>
        {
            new(null, "Все подразделения")
        };
        items.AddRange(departments.Select(d => new LookupComboItem(d.Id, d.Name)));

        _departmentComboBox.DataSource = items;
        _departmentComboBox.DisplayMember = nameof(LookupComboItem.Name);
        _departmentComboBox.ValueMember = nameof(LookupComboItem.Id);

        var targetIndex = preserveDepartmentId.HasValue
            ? items.FindIndex(item => item.Id == preserveDepartmentId.Value)
            : 0;
        _departmentComboBox.SelectedIndex = targetIndex >= 0 ? targetIndex : 0;
    }

    private async Task LoadEmployeesAsync(int? selectEmployeeId = null)
    {
        if (_isBusy)
        {
            return;
        }

        if (_birthDateFromPicker.Checked &&
            _birthDateToPicker.Checked &&
            _birthDateFromPicker.Value.Date > _birthDateToPicker.Value.Date)
        {
            MessageBox.Show(
                this,
                "Дата рождения «С» не может быть позже даты рождения «ПО».",
                "Некорректный период дат",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        SetBusy(true, "Поиск работников...");
        try
        {
            await LoadEmployeesCoreAsync(selectEmployeeId);
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(this, "Ошибка поиска", ex);
            _countStatusLabel.Text = "Не удалось выполнить поиск.";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadEmployeesCoreAsync(int? selectEmployeeId)
    {
        var filter = new EmployeeFilterDto
        {
            FullNameQuery = _fullNameTextBox.Text,
            DepartmentId = (_departmentComboBox.SelectedItem as LookupComboItem)?.Id,
            BirthDateFrom = _birthDateFromPicker.Checked ? _birthDateFromPicker.Value.Date : null,
            BirthDateTo = _birthDateToPicker.Checked ? _birthDateToPicker.Value.Date : null
        };

        var employees = await _apiClient.SearchEmployeesAsync(filter);
        _employeesGrid.DataSource = employees.ToList();
        _employeesGrid.ClearSelection();

        if (selectEmployeeId.HasValue)
        {
            SelectRowByEmployeeId(selectEmployeeId.Value);
        }
        else if (_employeesGrid.Rows.Count > 0)
        {
            _employeesGrid.Rows[0].Selected = true;
        }

        UpdateSelectionButtons();
        _countStatusLabel.Text = $"Найдено работников: {employees.Count}";
    }

    private async Task ResetFiltersAsync()
    {
        _fullNameTextBox.Clear();
        if (_departmentComboBox.Items.Count > 0)
        {
            _departmentComboBox.SelectedIndex = 0;
        }

        _birthDateFromPicker.Checked = false;
        _birthDateToPicker.Checked = false;

        await LoadEmployeesAsync();
    }

    private async Task OpenSelectedEmployeeAsync()
    {
        var selected = GetSelectedEmployee();
        if (selected is null)
        {
            return;
        }

        await OpenEmployeeDetailAsync(selected.Id);
    }

    private async Task ExportSelectedEmployeeDocxAsync()
    {
        var selected = GetSelectedEmployee();
        if (selected is null || _isBusy)
        {
            return;
        }

        SetBusy(true, "Формирование документа Word (.docx) на сервере...");
        try
        {
            await DocumentExportUiHelper.ExportEmployeeDocxAsync(this, _apiClient, selected.Id, selected.FullName);
            _countStatusLabel.Text = $"Документ для «{selected.FullName}» обработан.";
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

    private async Task OpenEmployeeDetailAsync(int? employeeId)
    {
        using var detailForm = new EmployeeDetailForm(_apiClient, employeeId);
        detailForm.ShowDialog(this);

        if (detailForm.HasSavedChanges)
        {
            await LoadEmployeesAsync(detailForm.CurrentEmployeeId);
        }
    }

    private async Task DeleteSelectedEmployeeAsync()
    {
        var selected = GetSelectedEmployee();
        if (selected is null || _isBusy)
        {
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            $"Вы действительно хотите удалить работника «{selected.FullName}»?\nЭто действие нельзя отменить.",
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        SetBusy(true, "Удаление записи...");
        try
        {
            var deleted = await _apiClient.DeleteEmployeeAsync(selected.Id);
            if (!deleted)
            {
                MessageBox.Show(
                    this,
                    "Запись работника уже отсутствует на сервере.",
                    "Удаление работника",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            await LoadEmployeesCoreAsync(selectEmployeeId: null);
        }
        catch (Exception ex)
        {
            UiErrorHelper.ShowError(this, "Ошибка удаления", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private EmployeeListItemDto? GetSelectedEmployee()
    {
        if (_employeesGrid.SelectedRows.Count == 0)
        {
            return null;
        }

        return _employeesGrid.SelectedRows[0].DataBoundItem as EmployeeListItemDto;
    }

    private void SelectRowByEmployeeId(int employeeId)
    {
        foreach (DataGridViewRow row in _employeesGrid.Rows)
        {
            if (row.DataBoundItem is EmployeeListItemDto item && item.Id == employeeId)
            {
                row.Selected = true;
                if (row.Cells.Count > 0)
                {
                    _employeesGrid.CurrentCell = row.Cells[0];
                }

                break;
            }
        }
    }

    private void UpdateSelectionButtons()
    {
        var hasSelection = !_isBusy && GetSelectedEmployee() is not null;
        _editButton.Enabled = hasSelection;
        _exportDocxButton.Enabled = hasSelection;
        _deleteButton.Enabled = hasSelection;
    }

    private void SetBusy(bool busy, string? statusText = null)
    {
        _isBusy = busy;
        UseWaitCursor = busy;
        _searchButton.Enabled = !busy;
        _resetButton.Enabled = !busy;
        _createButton.Enabled = !busy;
        _refreshButton.Enabled = !busy;
        _fullNameTextBox.Enabled = !busy;
        _departmentComboBox.Enabled = !busy;
        _birthDateFromPicker.Enabled = !busy;
        _birthDateToPicker.Enabled = !busy;
        UpdateSelectionButtons();

        if (!string.IsNullOrWhiteSpace(statusText))
        {
            _countStatusLabel.Text = statusText;
        }
    }
}
