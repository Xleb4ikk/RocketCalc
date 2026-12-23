using System.Drawing;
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
    private readonly TextBox _ratioBox = new();
    private readonly TextBox _massFlowBox = new()
    {
        ReadOnly = true,
        TabStop = false,
        BackColor = SystemColors.Control
    };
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
        AddField("Соотношение O/F (окислитель к горючему)", _ratioBox);
        AddField("Расход топлива, кг/с", _massFlowBox);
        AddField("Масса, кг", _massBox);
        AddField("Длина, м", _lengthBox);

        // Расход топлива не вводится вручную: он считается из тяги и удельного импульса
        _thrustBox.TextChanged += (sender, e) => UpdateMassFlowPreview();
        _ispBox.TextChanged += (sender, e) => UpdateMassFlowPreview();

        if (engineToEdit != null)
            ShowEngine(engineToEdit);
    }

    /// <summary>Показывает расчётный расход топлива для текущих тяги и Isp (ṁ = F / (Isp · g₀)).</summary>
    private void UpdateMassFlowPreview()
    {
        bool thrustOk = NumberFields.TryParse(_thrustBox.Text, out double thrustKn) && thrustKn > 0;
        bool ispOk = NumberFields.TryParse(_ispBox.Text, out double isp) && isp > 0;

        if (thrustOk && ispOk)
        {
            double massFlow = RocketFormulas.MassFlow(Units.KilonewtonsToNewtons(thrustKn), isp);
            _massFlowBox.Text = massFlow.ToString("N2");
        }
        else
        {
            _massFlowBox.Text = "";
        }
    }

    private void ShowEngine(Engine engine)
    {
        _nameBox.Text = engine.Name;
        _propellantBox.SelectedItem = _propellants.FirstOrDefault(p => p.Id == engine.PropellantId);
        _thrustBox.Text = NumberFields.Format(Units.NewtonsToKilonewtons(engine.Thrust));
        _ispBox.Text = NumberFields.Format(engine.Isp);
        _ratioBox.Text = NumberFields.Format(engine.MixtureRatio);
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
        double ratio = NumberFields.ReadNumber(_ratioBox, "Соотношение O/F", errors);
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
            ratio,
            mass,
            length);

        // Остальные проверки (название, положительные числа) делает ядро
        errors.AddRange(ReferenceValidator.ValidateEngine(engine, _existingEngines, _propellants));

        if (errors.Count == 0)
            Result = engine;

        return errors;
    }
}
