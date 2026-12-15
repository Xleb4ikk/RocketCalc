using System.Windows.Forms;
using RocketCalc.App.Reference;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App;

/// <summary>
/// Вкладка «Справочник»: двигатели и топливные пары можно искать, добавлять, изменять и удалять,
/// материалы бака — только смотреть.
/// </summary>
public class ReferenceTab : UserControl
{
    private readonly EnginesView _enginesView;
    private readonly PropellantsView _propellantsView;

    /// <summary>Двигатели или топливные пары изменились. Другие вкладки должны обновить свои списки.</summary>
    public event EventHandler? DataChanged;

    public ReferenceTab(IReferenceRepository repository)
    {
        _enginesView = new EnginesView(repository);
        _propellantsView = new PropellantsView(repository);

        _enginesView.DataChanged += OnEnginesChanged;
        _propellantsView.DataChanged += OnPropellantsChanged;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(UiHelper.CreatePage("Двигатели", _enginesView));
        tabs.TabPages.Add(UiHelper.CreatePage("Топливные пары", _propellantsView));
        tabs.TabPages.Add(CreateMaterialsPage(repository.GetMaterials()));
        Controls.Add(tabs);
    }

    private void OnEnginesChanged(object? sender, EventArgs e)
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnPropellantsChanged(object? sender, EventArgs e)
    {
        // У двигателей показывается название топливной пары, а в фильтре есть список пар
        _enginesView.Reload();

        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    private static TabPage CreateMaterialsPage(List<TankMaterial> materials)
    {
        DataGridView grid = UiHelper.CreateGrid("Материал", "Плотность, кг/м³");

        foreach (TankMaterial material in materials)
        {
            grid.Rows.Add(material.Name, material.Density);
        }

        return UiHelper.CreatePage("Материалы", grid);
    }
}
