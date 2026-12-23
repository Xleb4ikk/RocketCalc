using System.Windows.Forms;
using RocketCalc.App.Reference;
using RocketCalc.Core;

namespace RocketCalc.App;

/// <summary>
/// Вкладка «Справочник»: двигатели и топливные пары можно искать, добавлять, изменять и удалять,
/// материалы бака — добавлять, изменять и удалять.
/// </summary>
public class ReferenceTab : UserControl
{
    private readonly EnginesView _enginesView;
    private readonly PropellantsView _propellantsView;
    private readonly MaterialsView _materialsView;

    /// <summary>Справочники изменились. Другие вкладки должны обновить свои списки.</summary>
    public event EventHandler? DataChanged;

    public ReferenceTab(IReferenceRepository repository)
    {
        _enginesView = new EnginesView(repository);
        _propellantsView = new PropellantsView(repository);
        _materialsView = new MaterialsView(repository);

        _enginesView.DataChanged += OnEnginesChanged;
        _propellantsView.DataChanged += OnPropellantsChanged;
        _materialsView.DataChanged += OnMaterialsChanged;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(UiHelper.CreatePage("Двигатели", _enginesView));
        tabs.TabPages.Add(UiHelper.CreatePage("Топливные пары", _propellantsView));
        tabs.TabPages.Add(UiHelper.CreatePage("Материалы", _materialsView));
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

    private void OnMaterialsChanged(object? sender, EventArgs e)
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }
}
