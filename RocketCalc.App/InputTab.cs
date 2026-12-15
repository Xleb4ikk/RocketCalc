using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App;

/// <summary>
/// Вкладка «Ввод данных»: топливо, бак, двигатель, нагрузка и условия.
/// При любом изменении полей проверяет данные и показывает промежуточные значения
/// (плотность смеси, объём и массу бака и т. д.).
/// </summary>
public class InputTab : UserControl
{
    private readonly IReferenceRepository _repository;
    private readonly IRocketCalculator _calculator;

    // Пока true, изменения в списках не считаются действиями пользователя (идёт обновление справочников)
    private bool _isReloading;

    // Поля ввода
    private readonly ComboBox _propellantBox = new();
    private readonly TextBox _ratioBox = new();
    private readonly TextBox _diameterBox = new();
    private readonly TextBox _lengthBox = new();
    private readonly TextBox _thicknessBox = new();     // в миллиметрах
    private readonly ComboBox _materialBox = new();
    private readonly TextBox _fillBox = new();
    private readonly ComboBox _engineBox = new();
    private readonly TextBox _engineCountBox = new();
    private readonly TextBox _payloadBox = new();
    private readonly TextBox _gravityBox = new();

    // Подписи с промежуточными значениями
    private readonly Label _densityValue = new();
    private readonly Label _tankVolumeValue = new();
    private readonly Label _tankMassValue = new();
    private readonly Label _thrustValue = new();
    private readonly Label _ispValue = new();
    private readonly Label _enginesMassValue = new();
    private readonly Label _dryMassValue = new();

    private readonly Label _errorLabel = new();
    private readonly Button _calculateButton = new();

    /// <summary>Пользователь нажал «Рассчитать».</summary>
    public event EventHandler? CalculateClicked;

    public InputTab(IReferenceRepository repository, IRocketCalculator calculator)
    {
        _repository = repository;
        _calculator = calculator;

        BuildLayout();
        FillLists();
        SetDefaultValues();
        SubscribeToChanges();   // подписываемся в конце, чтобы заполнение не вызывало лишних проверок
        UpdateInfo();
    }

    // ---------- Чтение и проверка данных ----------

    /// <summary>
    /// Читает значения из полей и проверяет их.
    /// Возвращает список ошибок. Если ошибок нет, input содержит исходные данные, иначе null.
    /// </summary>
    public List<string> ReadInput(out RocketInput? input)
    {
        var errors = new List<string>();

        var propellant = _propellantBox.SelectedItem as Propellant;
        var material = _materialBox.SelectedItem as TankMaterial;
        var engine = _engineBox.SelectedItem as Engine;

        if (propellant == null) errors.Add("Выберите топливную пару.");
        if (material == null) errors.Add("Выберите материал бака.");
        if (engine == null) errors.Add("Выберите двигатель.");

        double ratio = NumberFields.ReadNumber(_ratioBox, "Соотношение O/F", errors);
        double diameter = NumberFields.ReadNumber(_diameterBox, "Диаметр бака", errors);
        double length = NumberFields.ReadNumber(_lengthBox, "Длина бака", errors);
        double thicknessMm = NumberFields.ReadNumber(_thicknessBox, "Толщина стенки", errors);
        double fill = NumberFields.ReadNumber(_fillBox, "Коэффициент заполнения", errors);
        int engineCount = NumberFields.ReadInteger(_engineCountBox, "Количество двигателей", errors);
        double payload = NumberFields.ReadNumber(_payloadBox, "Масса нагрузки", errors);
        double gravity = NumberFields.ReadNumber(_gravityBox, "Ускорение g", errors);

        if (errors.Count > 0 || propellant == null || material == null || engine == null)
        {
            input = null;
            return errors;
        }

        input = new RocketInput
        {
            Propellant = propellant,
            MixtureRatio = ratio,
            TankDiameter = diameter,
            TankLength = length,
            WallThickness = thicknessMm / 1000,     // из миллиметров в метры
            Material = material,
            FillFactor = fill,
            Engine = engine,
            EngineCount = engineCount,
            PayloadMass = payload,
            Gravity = gravity
        };

        // Остальные проверки (двигатель и топливо, толщина стенки, отрицательные числа) делает ядро
        errors.AddRange(_calculator.Validate(input));
        if (errors.Count > 0)
            input = null;

        return errors;
    }

    // ---------- Обновление экрана ----------

    private void UpdateInfo()
    {
        List<string> errors = ReadInput(out RocketInput? input);

        if (input == null)
            ClearInfo();
        else
            ShowInfo(input, _calculator.Calculate(input));

        _errorLabel.Text = string.Join(Environment.NewLine, errors);
    }

    private void ShowInfo(RocketInput input, RocketResult result)
    {
        _densityValue.Text = result.PropellantDensity.ToString("N1");
        _tankVolumeValue.Text = result.TankVolume.ToString("N2");
        _tankMassValue.Text = result.TankMass.ToString("N0");
        _thrustValue.Text = (result.Thrust / 1000).ToString("N0");
        _ispValue.Text = input.Engine.Isp.ToString("N1");
        _enginesMassValue.Text = result.EnginesMass.ToString("N0");
        _dryMassValue.Text = result.DryMass.ToString("N0");
    }

    private void ClearInfo()
    {
        const string noValue = "—";

        _densityValue.Text = noValue;
        _tankVolumeValue.Text = noValue;
        _tankMassValue.Text = noValue;
        _thrustValue.Text = noValue;
        _ispValue.Text = noValue;
        _enginesMassValue.Text = noValue;
        _dryMassValue.Text = noValue;
    }

    // ---------- Обработчики событий ----------

    private void OnInputChanged(object? sender, EventArgs e)
    {
        if (_isReloading)
            return;

        UpdateInfo();
    }

    private void OnPropellantChanged(object? sender, EventArgs e)
    {
        if (_isReloading)
            return;

        // При смене топлива подставляем рекомендуемое O/F для этой пары
        if (_propellantBox.SelectedItem is Propellant propellant)
            _ratioBox.Text = NumberFields.Format(propellant.DefaultRatio);

        UpdateInfo();
    }

    private void OnEngineChanged(object? sender, EventArgs e)
    {
        if (_isReloading)
            return;

        if (_engineBox.SelectedItem is Engine engine &&
            _propellantBox.SelectedItem is Propellant propellant &&
            !engine.FitsPropellant(propellant))
        {
            MessageBox.Show(
                engine.GetMismatchMessage(propellant),
                "Двигатель не подходит",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        UpdateInfo();
    }

    private void OnCalculateButtonClick(object? sender, EventArgs e)
    {
        CalculateClicked?.Invoke(this, EventArgs.Empty);
    }

    // ---------- Начальное заполнение ----------

    private void FillLists()
    {
        _materialBox.DisplayMember = "Name";
        _materialBox.DataSource = _repository.GetMaterials();

        FillPropellantAndEngineLists();
    }

    private void FillPropellantAndEngineLists()
    {
        _propellantBox.DisplayMember = "Name";
        _propellantBox.DataSource = _repository.GetPropellants();

        _engineBox.DisplayMember = "Name";
        _engineBox.DataSource = _repository.GetEngines();
    }

    /// <summary>
    /// Заново читает топливные пары и двигатели из справочника (после того, как их добавили, изменили или удалили).
    /// То, что пользователь выбрал до этого, остаётся выбранным, если оно ещё есть в справочнике.
    /// </summary>
    public void ReloadReference()
    {
        int? propellantId = (_propellantBox.SelectedItem as Propellant)?.Id;
        int? engineId = (_engineBox.SelectedItem as Engine)?.Id;

        _isReloading = true;
        FillPropellantAndEngineLists();
        SelectById(_propellantBox, propellantId);
        SelectById(_engineBox, engineId);
        _isReloading = false;

        // Если прежняя топливная пара исчезла, выбралась первая в списке — берём для неё рекомендуемое O/F
        if (_propellantBox.SelectedItem is Propellant propellant && propellant.Id != propellantId)
            _ratioBox.Text = NumberFields.Format(propellant.DefaultRatio);

        UpdateInfo();
    }

    /// <summary>Выбирает в списке элемент с нужным Id. Если такого нет, выбор не меняется.</summary>
    private static void SelectById(ComboBox box, int? id)
    {
        for (int i = 0; i < box.Items.Count; i++)
        {
            bool found = box.Items[i] switch
            {
                Propellant propellant => propellant.Id == id,
                Engine engine => engine.Id == id,
                _ => false
            };

            if (found)
            {
                box.SelectedIndex = i;
                return;
            }
        }
    }

    // Значения по умолчанию — пример из задания, чтобы сразу можно было сверить результат
    private void SetDefaultValues()
    {
        if (_propellantBox.SelectedItem is Propellant propellant)
            _ratioBox.Text = NumberFields.Format(propellant.DefaultRatio);

        _diameterBox.Text = NumberFields.Format(3.0);
        _lengthBox.Text = NumberFields.Format(10);
        _thicknessBox.Text = NumberFields.Format(6);
        _fillBox.Text = NumberFields.Format(0.97);
        _engineCountBox.Text = "1";
        _payloadBox.Text = NumberFields.Format(5000);
        _gravityBox.Text = NumberFields.Format(9.81);
    }

    private void SubscribeToChanges()
    {
        _propellantBox.SelectedIndexChanged += OnPropellantChanged;
        _engineBox.SelectedIndexChanged += OnEngineChanged;
        _materialBox.SelectedIndexChanged += OnInputChanged;

        _ratioBox.TextChanged += OnInputChanged;
        _diameterBox.TextChanged += OnInputChanged;
        _lengthBox.TextChanged += OnInputChanged;
        _thicknessBox.TextChanged += OnInputChanged;
        _fillBox.TextChanged += OnInputChanged;
        _engineCountBox.TextChanged += OnInputChanged;
        _payloadBox.TextChanged += OnInputChanged;
        _gravityBox.TextChanged += OnInputChanged;

        _calculateButton.Click += OnCalculateButtonClick;
    }

    // ---------- Расположение элементов ----------

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

        root.Controls.Add(CreateFuelGroup(), 0, 0);
        root.Controls.Add(CreateTankGroup(), 1, 0);
        root.Controls.Add(CreateEngineGroup(), 0, 1);
        root.Controls.Add(CreateConditionsGroup(), 1, 1);

        Control bottom = CreateBottomPanel();
        root.Controls.Add(bottom, 0, 2);
        root.SetColumnSpan(bottom, 2);

        Controls.Add(root);
    }

    private GroupBox CreateFuelGroup()
    {
        GroupBox group = UiHelper.CreateGroup("Топливо", out TableLayoutPanel table);

        _propellantBox.DropDownStyle = ComboBoxStyle.DropDownList;

        UiHelper.AddRow(table, "Топливная пара", _propellantBox);
        UiHelper.AddRow(table, "Соотношение O/F", _ratioBox);
        UiHelper.AddRow(table, "Плотность смеси, кг/м³", _densityValue);
        return group;
    }

    private GroupBox CreateTankGroup()
    {
        GroupBox group = UiHelper.CreateGroup("Бак", out TableLayoutPanel table);

        _materialBox.DropDownStyle = ComboBoxStyle.DropDownList;

        UiHelper.AddRow(table, "Диаметр, м", _diameterBox);
        UiHelper.AddRow(table, "Длина цилиндрической части, м", _lengthBox);
        UiHelper.AddRow(table, "Толщина стенки, мм", _thicknessBox);
        UiHelper.AddRow(table, "Материал", _materialBox);
        UiHelper.AddRow(table, "Коэффициент заполнения", _fillBox);
        UiHelper.AddRow(table, "Объём бака, м³", _tankVolumeValue);
        UiHelper.AddRow(table, "Масса бака, кг", _tankMassValue);
        return group;
    }

    private GroupBox CreateEngineGroup()
    {
        GroupBox group = UiHelper.CreateGroup("Двигатель", out TableLayoutPanel table);

        _engineBox.DropDownStyle = ComboBoxStyle.DropDownList;

        UiHelper.AddRow(table, "Двигатель", _engineBox);
        UiHelper.AddRow(table, "Количество", _engineCountBox);
        UiHelper.AddRow(table, "Суммарная тяга, кН", _thrustValue);
        UiHelper.AddRow(table, "Удельный импульс, с", _ispValue);
        UiHelper.AddRow(table, "Масса двигателей, кг", _enginesMassValue);
        return group;
    }

    private GroupBox CreateConditionsGroup()
    {
        GroupBox group = UiHelper.CreateGroup("Нагрузка и условия", out TableLayoutPanel table);

        // Кнопки подставляют в поле g готовые значения
        var presetsPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        presetsPanel.Controls.Add(CreateGravityButton("Земля", 9.81));
        presetsPanel.Controls.Add(CreateGravityButton("Луна", 1.62));
        presetsPanel.Controls.Add(CreateGravityButton("Космос", 0));

        UiHelper.AddRow(table, "Масса полезной нагрузки, кг", _payloadBox);
        UiHelper.AddRow(table, "Ускорение g, м/с²", _gravityBox);
        UiHelper.AddRow(table, "Готовые значения g", presetsPanel);
        UiHelper.AddRow(table, "Сухая масса, кг", _dryMassValue);
        return group;
    }

    private Button CreateGravityButton(string text, double gravity)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (sender, e) => _gravityBox.Text = NumberFields.Format(gravity);
        return button;
    }

    private Control CreateBottomPanel()
    {
        _calculateButton.Text = "Рассчитать";
        _calculateButton.Location = new Point(0, 5);
        _calculateButton.Size = new Size(160, 35);

        _errorLabel.ForeColor = Color.Red;
        _errorLabel.Location = new Point(175, 5);
        _errorLabel.Size = new Size(700, 80);
        _errorLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        var panel = new Panel { Dock = DockStyle.Fill };
        panel.Controls.Add(_calculateButton);
        panel.Controls.Add(_errorLabel);
        return panel;
    }
}
