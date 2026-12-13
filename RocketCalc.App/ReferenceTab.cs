using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App;

/// <summary>
/// Вкладка «Справочник»: просмотр двигателей, топливных пар и материалов из базы данных.
/// </summary>
public class ReferenceTab : UserControl
{
    public ReferenceTab(IReferenceRepository repository)
    {
        List<Propellant> propellants = repository.GetPropellants();

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateEnginesPage(repository.GetEngines(), propellants));
        tabs.TabPages.Add(CreatePropellantsPage(propellants));
        tabs.TabPages.Add(CreateMaterialsPage(repository.GetMaterials()));
        Controls.Add(tabs);
    }

    private static TabPage CreateEnginesPage(List<Engine> engines, List<Propellant> propellants)
    {
        DataGridView grid = UiHelper.CreateGrid(
            "Двигатель", "Топливная пара", "Тяга, кН", "Удельный импульс, с", "Масса, кг", "Длина, м");

        foreach (Engine engine in engines)
        {
            Propellant? propellant = propellants.FirstOrDefault(p => p.Id == engine.PropellantId);
            grid.Rows.Add(
                engine.Name,
                propellant?.Name ?? "—",
                engine.Thrust / 1000,
                engine.Isp,
                engine.Mass,
                engine.Length);
        }

        return UiHelper.CreatePage("Двигатели", grid);
    }

    private static TabPage CreatePropellantsPage(List<Propellant> propellants)
    {
        DataGridView grid = UiHelper.CreateGrid(
            "Топливная пара", "Плотность горючего, кг/м³", "Плотность окислителя, кг/м³", "Рекомендуемое O/F");

        foreach (Propellant propellant in propellants)
        {
            grid.Rows.Add(
                propellant.Name,
                propellant.FuelDensity,
                propellant.OxidizerDensity,
                propellant.DefaultRatio);
        }

        return UiHelper.CreatePage("Топливные пары", grid);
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
