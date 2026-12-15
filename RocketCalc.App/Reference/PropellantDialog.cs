using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App.Reference;

/// <summary>
/// Окно добавления или изменения топливной пары (горючее + окислитель).
/// </summary>
public class PropellantDialog : EditDialogBase
{
    private readonly TextBox _nameBox = new();
    private readonly TextBox _fuelDensityBox = new();
    private readonly TextBox _oxidizerDensityBox = new();
    private readonly TextBox _ratioBox = new();

    private readonly int _propellantId;
    private readonly List<Propellant> _existingPropellants;

    /// <summary>Введённая топливная пара. Заполняется, когда окно закрыто кнопкой «Сохранить».</summary>
    public Propellant? Result { get; private set; }

    /// <param name="existingPropellants">Топливные пары, которые уже есть в справочнике (чтобы названия не повторялись).</param>
    /// <param name="propellantToEdit">Изменяемая пара; null — добавляется новая.</param>
    public PropellantDialog(List<Propellant> existingPropellants, Propellant? propellantToEdit = null)
        : base(propellantToEdit == null ? "Новая топливная пара" : "Изменение топливной пары")
    {
        _existingPropellants = existingPropellants;
        _propellantId = propellantToEdit?.Id ?? 0;      // 0 — у новой пары номера ещё нет

        AddField("Название (горючее + окислитель)", _nameBox);
        AddField("Плотность горючего, кг/м³", _fuelDensityBox);
        AddField("Плотность окислителя, кг/м³", _oxidizerDensityBox);
        AddField("Рекомендуемое O/F (окислитель к горючему)", _ratioBox);

        if (propellantToEdit != null)
            ShowPropellant(propellantToEdit);
    }

    private void ShowPropellant(Propellant propellant)
    {
        _nameBox.Text = propellant.Name;
        _fuelDensityBox.Text = NumberFields.Format(propellant.FuelDensity);
        _oxidizerDensityBox.Text = NumberFields.Format(propellant.OxidizerDensity);
        _ratioBox.Text = NumberFields.Format(propellant.DefaultRatio);
    }

    protected override List<string> ReadFields()
    {
        var errors = new List<string>();

        double fuelDensity = NumberFields.ReadNumber(_fuelDensityBox, "Плотность горючего", errors);
        double oxidizerDensity = NumberFields.ReadNumber(_oxidizerDensityBox, "Плотность окислителя", errors);
        double ratio = NumberFields.ReadNumber(_ratioBox, "Соотношение O/F", errors);

        if (errors.Count > 0)
            return errors;

        var propellant = new Propellant(_propellantId, _nameBox.Text.Trim(), fuelDensity, oxidizerDensity, ratio);

        // Остальные проверки (название, положительные числа) делает ядро
        errors.AddRange(ReferenceValidator.ValidatePropellant(propellant, _existingPropellants));

        if (errors.Count == 0)
            Result = propellant;

        return errors;
    }
}
