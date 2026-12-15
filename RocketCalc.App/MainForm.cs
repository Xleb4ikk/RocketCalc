using System.Drawing;
using System.Windows.Forms;
using RocketCalc.Core;
using RocketCalc.Core.Models;

namespace RocketCalc.App;

/// <summary>
/// Главное окно: четыре вкладки. Сама форма только связывает вкладки между собой,
/// вся математика находится в расчётном ядре.
/// </summary>
public class MainForm : Form
{
    private readonly IRocketCalculator _calculator;

    private readonly TabControl _tabs = new();
    private readonly InputTab _inputTab;
    private readonly ResultsTab _resultsTab = new();
    private readonly PlotsTab _plotsTab = new();
    private readonly ReferenceTab _referenceTab;
    private readonly TabPage _resultsPage;

    public MainForm(IReferenceRepository repository, IRocketCalculator calculator)
    {
        _calculator = calculator;

        Text = "Расчёт одноступенчатой ракеты в вакууме (прототип)";
        ClientSize = new Size(950, 700);
        MinimumSize = new Size(850, 650);

        _inputTab = new InputTab(repository, calculator);
        _inputTab.CalculateClicked += OnCalculateClicked;

        // Если в справочнике что-то изменили, обновляем списки на вкладке ввода данных
        _referenceTab = new ReferenceTab(repository);
        _referenceTab.DataChanged += OnReferenceChanged;

        _resultsPage = UiHelper.CreatePage("Результаты", _resultsTab);

        _tabs.Dock = DockStyle.Fill;
        _tabs.TabPages.Add(UiHelper.CreatePage("Ввод данных", _inputTab));
        _tabs.TabPages.Add(_resultsPage);
        _tabs.TabPages.Add(UiHelper.CreatePage("Графики", _plotsTab));
        _tabs.TabPages.Add(UiHelper.CreatePage("Справочник", _referenceTab));
        Controls.Add(_tabs);
    }

    private void OnReferenceChanged(object? sender, EventArgs e)
    {
        _inputTab.ReloadReference();
    }

    private void OnCalculateClicked(object? sender, EventArgs e)
    {
        List<string> errors = _inputTab.ReadInput(out RocketInput? input);

        if (input == null)
        {
            MessageBox.Show(
                string.Join(Environment.NewLine, errors),
                "Ошибка в исходных данных",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        RocketResult result = _calculator.Calculate(input);

        _resultsTab.ShowResult(result);
        _plotsTab.ShowResult(result);
        _tabs.SelectedTab = _resultsPage;
    }
}
