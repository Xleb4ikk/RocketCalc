using System.Drawing;
using System.Windows.Forms;
using RocketCalc.Core.Models;

namespace RocketCalc.App;

/// <summary>
/// Вкладка «Результаты»: предупреждения и сводная таблица результатов расчёта.
/// </summary>
public class ResultsTab : UserControl
{
    private readonly Label _warningLabel = new();
    private readonly DataGridView _grid = UiHelper.CreateGrid("Параметр", "Значение", "Единица");

    public ResultsTab()
    {
        _warningLabel.ForeColor = Color.Red;
        _warningLabel.AutoSize = true;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(_warningLabel, 0, 0);
        root.Controls.Add(_grid, 0, 1);
        Controls.Add(root);
    }

    public void ShowResult(RocketResult result)
    {
        _warningLabel.Text = string.Join(Environment.NewLine, result.Warnings);

        _grid.Rows.Clear();

        AddRow("Плотность топливной смеси", result.PropellantDensity.ToString("N1"), "кг/м³");
        AddRow("Объём бака", result.TankVolume.ToString("N2"), "м³");

        AddRow("Масса топлива", result.PropellantMass.ToString("N0"), "кг");
        AddRow("Масса бака", result.TankMass.ToString("N0"), "кг");
        AddRow("Масса двигателей", result.EnginesMass.ToString("N0"), "кг");
        AddRow("Масса полезной нагрузки", result.PayloadMass.ToString("N0"), "кг");
        AddRow("Конечная (сухая) масса", result.DryMass.ToString("N0"), "кг");
        AddRow("Стартовая масса", result.StartMass.ToString("N0"), "кг");

        AddRow("Диаметр ракеты", result.Diameter.ToString("N2"), "м");
        AddRow("Длина ракеты", result.Length.ToString("N2"), "м");

        AddRow("Запас характеристической скорости Δv", result.DeltaV.ToString("N0"), "м/с");
        AddRow("Суммарная тяга", (result.Thrust / 1000).ToString("N0"), "кН");
        AddRow("Расход топлива", result.MassFlow.ToString("N1"), "кг/с");
        AddRow("Время работы двигателя", FormatBurnTime(result.BurnTime), "");

        AddRow("Ускорение в начале", result.AccelerationStart.ToString("N2"), "м/с²");
        AddRow("Ускорение в конце", result.AccelerationEnd.ToString("N2"), "м/с²");

        // При g = 0 TWR не считается, остаются только ускорения выше
        if (result.TwrStart.HasValue && result.TwrEnd.HasValue)
        {
            AddRow("TWR в начале", result.TwrStart.Value.ToString("N2"), "");
            AddRow("TWR в конце", result.TwrEnd.Value.ToString("N2"), "");
        }
    }

    private void AddRow(string name, string value, string unit)
    {
        _grid.Rows.Add(name, value, unit);
    }

    // Например: «293 с (4 мин 53 с)»
    private static string FormatBurnTime(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Round(seconds));
        return $"{seconds:N0} с ({(int)time.TotalMinutes} мин {time.Seconds} с)";
    }
}
