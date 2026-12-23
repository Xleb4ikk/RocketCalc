using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App.Reference;

/// <summary>
/// Справочник двигателей: фильтры сверху, таблица посередине, кнопки добавления, изменения
/// и удаления снизу. Заголовок колонки в таблице можно нажать, чтобы отсортировать двигатели.
/// </summary>
public class EnginesView : UserControl
{
    private const string AnyPropellantText = "Все топливные пары";

    private readonly IReferenceRepository _repository;

    // Данные из базы. Фильтруем мы их в памяти: двигателей в справочнике немного.
    private List<Engine> _engines = new();
    private List<Propellant> _propellants = new();

    // Фильтры
    private readonly TextBox _nameBox = new();
    private readonly ComboBox _propellantBox = new();
    private readonly RangeBox _thrustRange = new();     // кН
    private readonly RangeBox _ispRange = new();
    private readonly RangeBox _ratioRange = new();
    private readonly RangeBox _massFlowRange = new();
    private readonly RangeBox _massRange = new();
    private readonly RangeBox _lengthRange = new();
    private readonly Label _countLabel = new();

    private readonly DataGridView _grid = UiHelper.CreateGrid(
        "Двигатель", "Топливная пара", "Тяга, кН", "Удельный импульс, с", "O/F",
        "Расход топлива, кг/с", "Масса, кг", "Длина, м");

    // Пока true, изменения фильтров не обновляют таблицу (чтобы не перерисовывать её по многу раз подряд)
    private bool _isUpdatingFilters;

    /// <summary>Справочник изменился (двигатель добавлен, изменён или удалён).</summary>
    public event EventHandler? DataChanged;

    public EnginesView(IReferenceRepository repository)
    {
        _repository = repository;

        // Название топливной пары длинное — отдаём этой колонке вдвое больше места, чем остальным
        _grid.Columns[1].FillWeight = 200;

        BuildLayout();
        SubscribeToChanges();
        Reload();
    }

    // ---------- Загрузка и показ данных ----------

    /// <summary>Заново читает двигатели и топливные пары из базы и обновляет экран.</summary>
    public void Reload()
    {
        _engines = _repository.GetEngines();
        _propellants = _repository.GetPropellants();

        FillPropellantList();
        ShowEngines();
    }

    /// <summary>Выбранный в таблице двигатель; null, если ничего не выбрано.</summary>
    private Engine? SelectedEngine => _grid.CurrentRow?.Tag as Engine;

    /// <summary>
    /// Показывает в таблице двигатели, подходящие под фильтры.
    /// Выбор строки и сортировка сохраняются; selectId — какой двигатель выбрать (по умолчанию прежний).
    /// </summary>
    private void ShowEngines(int? selectId = null)
    {
        selectId ??= SelectedEngine?.Id;
        DataGridViewColumn? sortedColumn = _grid.SortedColumn;
        SortOrder sortOrder = _grid.SortOrder;

        List<Engine> found = ReadFilter().Apply(_engines);

        _grid.Rows.Clear();
        foreach (Engine engine in found)
        {
            string propellantName = _propellants.FirstOrDefault(p => p.Id == engine.PropellantId)?.Name ?? "—";

            int rowIndex = _grid.Rows.Add(
                engine.Name,
                propellantName,
                Units.NewtonsToKilonewtons(engine.Thrust),
                engine.Isp,
                engine.MixtureRatio,
                Math.Round(engine.MassFlow, 1),
                engine.Mass,
                engine.Length);

            _grid.Rows[rowIndex].Tag = engine;      // по Tag находим двигатель, когда строку выбрали
        }

        UiHelper.RestoreSorting(_grid, sortedColumn, sortOrder);
        UiHelper.SelectRowByTag(_grid, tag => tag is Engine engine && engine.Id == selectId);

        _countLabel.Text = $"Найдено: {found.Count} из {_engines.Count}";
    }

    // ---------- Фильтры ----------

    /// <summary>Собирает условия поиска из полей фильтра.</summary>
    private EngineFilter ReadFilter()
    {
        return new EngineFilter
        {
            NameContains = _nameBox.Text,
            PropellantId = GetSelectedPropellantId(),

            // В поле тяга в килоньютонах, а в двигателях — в ньютонах.
            // Пустая граница (null) остаётся пустой после перевода.
            MinThrust = ToNewtons(_thrustRange.From),
            MaxThrust = ToNewtons(_thrustRange.To),

            MinIsp = _ispRange.From,
            MaxIsp = _ispRange.To,
            MinMixtureRatio = _ratioRange.From,
            MaxMixtureRatio = _ratioRange.To,
            MinMassFlow = _massFlowRange.From,
            MaxMassFlow = _massFlowRange.To,
            MinMass = _massRange.From,
            MaxMass = _massRange.To,
            MinLength = _lengthRange.From,
            MaxLength = _lengthRange.To
        };
    }

    private static double? ToNewtons(double? kilonewtons)
    {
        return kilonewtons == null ? null : Units.KilonewtonsToNewtons(kilonewtons.Value);
    }

    /// <summary>Номер выбранной в фильтре топливной пары; null, если выбрано «Все».</summary>
    private int? GetSelectedPropellantId()
    {
        // В списке первая строка — «Все топливные пары», дальше идут пары в том же порядке, что и в _propellants
        int index = _propellantBox.SelectedIndex;
        if (index <= 0)
            return null;

        return _propellants[index - 1].Id;
    }

    /// <summary>Заполняет список топливных пар в фильтре. Прежний выбор сохраняется, если такая пара ещё есть.</summary>
    private void FillPropellantList()
    {
        int? previousId = GetSelectedPropellantId();

        _isUpdatingFilters = true;
        _propellantBox.Items.Clear();
        _propellantBox.Items.Add(AnyPropellantText);
        foreach (Propellant propellant in _propellants)
        {
            _propellantBox.Items.Add(propellant.Name);
        }

        int index = _propellants.FindIndex(p => p.Id == previousId);
        _propellantBox.SelectedIndex = index + 1;       // если пары нет, index = -1 и выбирается «Все»
        _isUpdatingFilters = false;
    }

    /// <summary>Очищает поля фильтров. Таблицу не обновляет — это делает вызывающий код.</summary>
    private void ClearFilterFields()
    {
        _isUpdatingFilters = true;
        _nameBox.Clear();
        _propellantBox.SelectedIndex = 0;
        _thrustRange.Clear();
        _ispRange.Clear();
        _ratioRange.Clear();
        _massFlowRange.Clear();
        _massRange.Clear();
        _lengthRange.Clear();
        _isUpdatingFilters = false;
    }

    // ---------- Обработчики событий ----------

    private void OnFilterChanged(object? sender, EventArgs e)
    {
        if (!_isUpdatingFilters)
            ShowEngines();
    }

    private void OnResetClick(object? sender, EventArgs e)
    {
        ClearFilterFields();
        ShowEngines();
    }

    private void OnAddClick(object? sender, EventArgs e)
    {
        using var dialog = new EngineDialog(_propellants, _engines);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
            return;

        int newId = _repository.AddEngine(dialog.Result);

        // Сбрасываем фильтры, иначе новый двигатель мог бы оказаться скрыт
        // и пользователь решил бы, что он не добавился
        _engines = _repository.GetEngines();
        ClearFilterFields();
        ShowEngines(newId);

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditClick(object? sender, EventArgs e)
    {
        Engine? engine = SelectedEngine;
        if (engine == null)
        {
            MessageBox.Show("Выберите двигатель в таблице.", "Изменение", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new EngineDialog(_propellants, _engines, engine);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
            return;

        _repository.UpdateEngine(dialog.Result);

        _engines = _repository.GetEngines();
        ShowEngines(engine.Id);

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDeleteClick(object? sender, EventArgs e)
    {
        Engine? engine = SelectedEngine;
        if (engine == null)
        {
            MessageBox.Show("Выберите двигатель в таблице.", "Удаление", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        DialogResult answer = MessageBox.Show(
            $"Удалить двигатель «{engine.Name}» из справочника?",
            "Удаление",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        _repository.DeleteEngine(engine.Id);

        _engines = _repository.GetEngines();
        ShowEngines();

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnGridDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        // RowIndex = -1 — двойной щелчок по заголовку колонки, а не по двигателю
        if (e.RowIndex >= 0)
            OnEditClick(sender, EventArgs.Empty);
    }

    private void SubscribeToChanges()
    {
        _nameBox.TextChanged += OnFilterChanged;
        _propellantBox.SelectedIndexChanged += OnFilterChanged;
        _thrustRange.RangeChanged += OnFilterChanged;
        _ispRange.RangeChanged += OnFilterChanged;
        _ratioRange.RangeChanged += OnFilterChanged;
        _massFlowRange.RangeChanged += OnFilterChanged;
        _massRange.RangeChanged += OnFilterChanged;
        _lengthRange.RangeChanged += OnFilterChanged;

        _grid.CellDoubleClick += OnGridDoubleClick;
    }

    // ---------- Расположение элементов ----------

    private void BuildLayout()
    {
        // Сверху вниз: рамка с фильтрами (по высоте содержимого), таблица (всё свободное место), кнопки
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(4) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(CreateFilterGroup(), 0, 0);
        root.Controls.Add(_grid, 0, 1);
        root.Controls.Add(UiHelper.CreateEditButtons(OnAddClick, OnEditClick, OnDeleteClick), 0, 2);

        Controls.Add(root);
    }

    private GroupBox CreateFilterGroup()
    {
        _propellantBox.DropDownStyle = ComboBoxStyle.DropDownList;

        // Четыре колонки: подпись, поле, подпись, поле
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddFilter(table, "Название содержит", _nameBox, column: 0, row: 0);
        AddFilter(table, "Топливная пара", _propellantBox, column: 1, row: 0);
        AddFilter(table, "Тяга, кН", _thrustRange, column: 0, row: 1);
        AddFilter(table, "Удельный импульс, с", _ispRange, column: 1, row: 1);
        AddFilter(table, "O/F", _ratioRange, column: 0, row: 2);
        AddFilter(table, "Расход топлива, кг/с", _massFlowRange, column: 1, row: 2);
        AddFilter(table, "Масса, кг", _massRange, column: 0, row: 3);
        AddFilter(table, "Длина, м", _lengthRange, column: 1, row: 3);

        // Нижняя строка: кнопка сброса и счётчик найденных двигателей
        var resetButton = UiHelper.CreateButton("Сбросить фильтры", OnResetClick);
        _countLabel.AutoSize = true;

        var bottomPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        bottomPanel.Controls.Add(resetButton);
        bottomPanel.Controls.Add(_countLabel);
        _countLabel.Margin = new Padding(12, 8, 0, 0);

        table.Controls.Add(bottomPanel, 0, 4);
        table.SetColumnSpan(bottomPanel, 4);

        var group = new GroupBox { Text = "Фильтры", Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        group.Controls.Add(table);
        return group;
    }

    /// <summary>Ставит в таблицу фильтров подпись и поле. column — 0 или 1 (левая или правая пара колонок).</summary>
    private static void AddFilter(TableLayoutPanel table, string caption, Control control, int column, int row)
    {
        var label = new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left };
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        table.Controls.Add(label, column * 2, row);
        table.Controls.Add(control, column * 2 + 1, row);
    }
}
