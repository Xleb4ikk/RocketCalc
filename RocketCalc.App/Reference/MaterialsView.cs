using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App.Reference;

/// <summary>
/// Справочник материалов бака: таблица и кнопки добавления, изменения и удаления.
/// </summary>
public class MaterialsView : UserControl
{
    private readonly IReferenceRepository _repository;

    private List<TankMaterial> _materials = new();

    private readonly DataGridView _grid = UiHelper.CreateGrid("Материал", "Плотность, кг/м³");

    /// <summary>Справочник изменился (материал добавлен, изменён или удалён).</summary>
    public event EventHandler? DataChanged;

    public MaterialsView(IReferenceRepository repository)
    {
        _repository = repository;

        BuildLayout();
        _grid.CellDoubleClick += OnGridDoubleClick;
        Reload();
    }

    /// <summary>Заново читает материалы из базы и обновляет таблицу.</summary>
    public void Reload()
    {
        _materials = _repository.GetMaterials();
        ShowMaterials();
    }

    /// <summary>Выбранный в таблице материал; null, если ничего не выбрано.</summary>
    private TankMaterial? SelectedMaterial => _grid.CurrentRow?.Tag as TankMaterial;

    /// <summary>Показывает материалы в таблице. Выбор строки и сортировка сохраняются.</summary>
    private void ShowMaterials(int? selectId = null)
    {
        selectId ??= SelectedMaterial?.Id;
        DataGridViewColumn? sortedColumn = _grid.SortedColumn;
        SortOrder sortOrder = _grid.SortOrder;

        _grid.Rows.Clear();
        foreach (TankMaterial material in _materials)
        {
            int rowIndex = _grid.Rows.Add(material.Name, material.Density);

            _grid.Rows[rowIndex].Tag = material;      // по Tag находим материал, когда строку выбрали
        }

        UiHelper.RestoreSorting(_grid, sortedColumn, sortOrder);
        UiHelper.SelectRowByTag(_grid, tag => tag is TankMaterial material && material.Id == selectId);
    }

    // ---------- Обработчики событий ----------

    private void OnAddClick(object? sender, EventArgs e)
    {
        using var dialog = new MaterialDialog(_materials);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
            return;

        int newId = _repository.AddMaterial(dialog.Result);

        _materials = _repository.GetMaterials();
        ShowMaterials(newId);

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnEditClick(object? sender, EventArgs e)
    {
        TankMaterial? material = SelectedMaterial;
        if (material == null)
        {
            MessageBox.Show("Выберите материал в таблице.", "Изменение", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new MaterialDialog(_materials, material);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
            return;

        _repository.UpdateMaterial(dialog.Result);

        _materials = _repository.GetMaterials();
        ShowMaterials(material.Id);

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnDeleteClick(object? sender, EventArgs e)
    {
        TankMaterial? material = SelectedMaterial;
        if (material == null)
        {
            MessageBox.Show("Выберите материал в таблице.", "Удаление", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        DialogResult answer = MessageBox.Show(
            $"Удалить материал «{material.Name}» из справочника?",
            "Удаление",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        _repository.DeleteMaterial(material.Id);

        _materials = _repository.GetMaterials();
        ShowMaterials();

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnGridDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        // RowIndex = -1 — двойной щелчок по заголовку колонки, а не по материалу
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
