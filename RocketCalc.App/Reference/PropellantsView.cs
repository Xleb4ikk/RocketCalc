using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App.Reference;

/// <summary>
/// Справочник топливных пар: таблица и кнопки добавления, изменения и удаления.
/// </summary>
public class PropellantsView : UserControl
{
    private readonly IReferenceRepository _repository;

    private List<Propellant> _propellants = new();

    private readonly DataGridView _grid = UiHelper.CreateGrid(
        "Топливная пара", "Плотность горючего, кг/м³", "Плотность окислителя, кг/м³", "Рекомендуемое O/F");

    /// <summary>Справочник изменился (пара добавлена, изменена или удалена).</summary>
    public event EventHandler? DataChanged;

    public PropellantsView(IReferenceRepository repository)
    {
        _repository = repository;

        BuildLayout();
        _grid.CellDoubleClick += OnGridDoubleClick;
        Reload();
    }

    /// <summary>Заново читает топливные пары из базы и обновляет таблицу.</summary>
    public void Reload()
    {
        _propellants = _repository.GetPropellants();
        ShowPropellants();
    }

    /// <summary>Выбранная в таблице топливная пара; null, если ничего не выбрано.</summary>
    private Propellant? SelectedPropellant => _grid.CurrentRow?.Tag as Propellant;

    /// <summary>Показывает топливные пары в таблице. Выбор строки и сортировка сохраняются.</summary>
    private void ShowPropellants(int? selectId = null)
    {
        selectId ??= SelectedPropellant?.Id;
        DataGridViewColumn? sortedColumn = _grid.SortedColumn;
        SortOrder sortOrder = _grid.SortOrder;

        _grid.Rows.Clear();
        foreach (Propellant propellant in _propellants)
        {
            int rowIndex = _grid.Rows.Add(
                propellant.Name,
                propellant.FuelDensity,
                propellant.OxidizerDensity,
                propellant.DefaultRatio);

            _grid.Rows[rowIndex].Tag = propellant;      // по Tag находим пару, когда строку выбрали
        }

        UiHelper.RestoreSorting(_grid, sortedColumn, sortOrder);
        UiHelper.SelectRowByTag(_grid, tag => tag is Propellant propellant && propellant.Id == selectId);
    }

    // ---------- Обработчики событий ----------

    private void OnAddClick(object? sender, EventArgs e)
    {
        using var dialog = new PropellantDialog(_propellants);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
            return;

        int newId = _repository.AddPropellant(dialog.Result);

        _propellants = _repository.GetPropellants();
        ShowPropellants(newId);

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditClick(object? sender, EventArgs e)
    {
        Propellant? propellant = SelectedPropellant;
        if (propellant == null)
        {
            MessageBox.Show("Выберите топливную пару в таблице.", "Изменение", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new PropellantDialog(_propellants, propellant);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
            return;

        _repository.UpdatePropellant(dialog.Result);

        _propellants = _repository.GetPropellants();
        ShowPropellants(propellant.Id);

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDeleteClick(object? sender, EventArgs e)
    {
        Propellant? propellant = SelectedPropellant;
        if (propellant == null)
        {
            MessageBox.Show("Выберите топливную пару в таблице.", "Удаление", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Пару, на которой работают двигатели, удалять нельзя. Двигатели читаем заново: они могли измениться.
        string? error = ReferenceValidator.GetPropellantDeleteError(propellant, _repository.GetEngines());
        if (error != null)
        {
            MessageBox.Show(error, "Удаление невозможно", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        DialogResult answer = MessageBox.Show(
            $"Удалить топливную пару «{propellant.Name}» из справочника?",
            "Удаление",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        _repository.DeletePropellant(propellant.Id);

        _propellants = _repository.GetPropellants();
        ShowPropellants();

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnGridDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        // RowIndex = -1 — двойной щелчок по заголовку колонки, а не по топливной паре
        if (e.RowIndex >= 0)
            OnEditClick(sender, EventArgs.Empty);
    }

    // ---------- Расположение элементов ----------

    private void BuildLayout()
    {
        // Сверху вниз: таблица (всё свободное место) и кнопки
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(4) };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(_grid, 0, 0);
        root.Controls.Add(UiHelper.CreateEditButtons(OnAddClick, OnEditClick, OnDeleteClick), 0, 1);

        Controls.Add(root);
    }
}
