using System.Windows.Forms;
using RocketCalc.Core.Models;
using ScottPlot.WinForms;

namespace RocketCalc.App;

/// <summary>
/// Вкладка «Графики»: масса, ускорение и TWR от времени (три графика один под другим).
/// </summary>
public class PlotsTab : UserControl
{
    private readonly FormsPlot _massPlot = new();
    private readonly FormsPlot _accelerationPlot = new();
    private readonly FormsPlot _twrPlot = new();

    public PlotsTab()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };

        foreach (FormsPlot plot in new[] { _massPlot, _accelerationPlot, _twrPlot })
        {
            plot.Dock = DockStyle.Fill;
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
            root.Controls.Add(plot);
        }

        Controls.Add(root);
    }

    public void ShowResult(RocketResult result)
    {
        double[] time = result.Timeline.Select(point => point.Time).ToArray();
        double[] massInTons = result.Timeline.Select(point => point.Mass / 1000).ToArray();
        double[] acceleration = result.Timeline.Select(point => point.Acceleration).ToArray();

        DrawPlot(_massPlot, "Масса ракеты", "Масса, т", time, massInTons);
        DrawPlot(_accelerationPlot, "Ускорение", "Ускорение a = F / m, м/с²", time, acceleration);

        // При g = 0 TWR не считается, тогда третий график остаётся пустым
        if (result.TwrStart.HasValue)
        {
            double[] twr = result.Timeline.Select(point => point.Twr!.Value).ToArray();
            DrawPlot(_twrPlot, "Тяговооружённость (TWR)", "TWR", time, twr);

            _twrPlot.Plot.Add.HorizontalLine(1);     // порог взлёта: при TWR ≤ 1 ракета не взлетит
            _twrPlot.Plot.Axes.AutoScale();
            _twrPlot.Refresh();
        }
        else
        {
            _twrPlot.Plot.Clear();
            _twrPlot.Plot.Title("TWR при g = 0 не считается");
            _twrPlot.Refresh();
        }
    }

    private static void DrawPlot(FormsPlot formsPlot, string title, string yLabel, double[] x, double[] y)
    {
        formsPlot.Plot.Clear();
        formsPlot.Plot.Add.ScatterLine(x, y);
        formsPlot.Plot.Title(title);
        formsPlot.Plot.XLabel("Время t, с");
        formsPlot.Plot.YLabel(yLabel);
        formsPlot.Plot.Axes.AutoScale();
        formsPlot.Refresh();
    }
}
