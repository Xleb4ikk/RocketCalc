using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App.Reference;

/// <summary>
/// Окно добавления или изменения двигателя.
/// Тяга вводится в килоньютонах (как в таблице справочника), в базе хранится в ньютонах.
/// </summary>
public class EngineDialog : EditDialogBase
{
    private readonly TextBox _nameBox = new();
    private readonly ComboBox _propellantBox = new();
    private readonly TextBox _thrustBox = new();     // в килоньютонах
    private readonly TextBox _ispBox = new();
    private readonly TextBox _massBox = new();
    private readonly TextBox _lengthBox = new();

    private readonly int _engineId;
    private readonly List<Engine> _existingEngines;
    private readonly List<Propellant> _propellants;

    /// <summary>Введённый двигатель. Заполняется, когда окно закрыто кнопкой «Сохранить».</summary>
    public Engine? Result { get; private set; }

    /// <param name="propellants">Топливные пары, из которых можно выбрать.</param>
    /// <param name="existingEngines">Двигатели, которые уже есть в справочнике (чтобы названия не повторялись).</param>
    /// <param name="engineToEdit">Изменяемый двигатель; null — добавляется новый.</param>
    public EngineDialog(List<Propellant> propellants, List<Engine> existingEngines, Engine? engineToEdit = null)
        : base(engineToEdit == null ? "Новый двигатель" : "Изменение двигателя")
    {
        _propellants = propellants;
        _existingEngines = existingEngines;
        _engineId = engineToEdit?.Id ?? 0;      // 0 — у нового двигателя номера ещё нет

        _propellantBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _propellantBox.DisplayMember = "Name";
        _propellantBox.DataSource = propellants;

        AddField("Название", _nameBox);
        AddField("Топливная пара", _propellantBox);
        AddField("Тяга в вакууме, кН", _thrustBox);
        AddField("Удельный импульс в вакууме, с", _ispBox);
        AddField("Масса, кг", _massBox);
        AddField("Длина, м", _lengthBox);

        if (engineToEdit != null)
            ShowEngine(engineToEdit);
    }

    private void ShowEngine(Engine engine)
    {
        _nameBox.Text = engine.Name;
        _propellantBox.SelectedItem = _propellants.FirstOrDefault(p => p.Id == engine.PropellantId);
        _thrustBox.Text = NumberFields.Format(Units.NewtonsToKilonewtons(engine.Thrust));
        _ispBox.Text = NumberFields.Format(engine.Isp);
        _massBox.Text = NumberFields.Format(engine.Mass);
        _lengthBox.Text = NumberFields.Format(engine.Length);
    }

    protected override List<string> ReadFields()
    {
        var errors = new List<string>();

        var propellant = _propellantBox.SelectedItem as Propellant;
        if (propellant == null)
            errors.Add("Выберите топливную пару.");

        double thrustKn = NumberFields.ReadNumber(_thrustBox, "Тяга", errors);
        double isp = NumberFields.ReadNumber(_ispBox, "Удельный импульс", errors);
        double mass = NumberFields.ReadNumber(_massBox, "Масса", errors);
        double length = NumberFields.ReadNumber(_lengthBox, "Длина", errors);

        if (errors.Count > 0 || propellant == null)
            return errors;

        var engine = new Engine(
            _engineId,
            _nameBox.Text.Trim(),
            propellant.Id,
            Units.KilonewtonsToNewtons(thrustKn),
            isp,
            mass,
            length);

        // Остальные проверки (название, положительные числа) делает ядро
        errors.AddRange(ReferenceValidator.ValidateEngine(engine, _existingEngines, _propellants));

        if (errors.Count == 0)
            Result = engine;

        return errors;
    }
}
