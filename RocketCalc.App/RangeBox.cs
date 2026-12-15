using System.Drawing;
using System.Windows.Forms;

namespace RocketCalc.App;

/// <summary>
/// Пара полей «от … до …» для фильтра по диапазону.
/// Пустое поле означает «без ограничения». Если в поле не число, оно подсвечивается и не учитывается.
/// </summary>
public class RangeBox : TableLayoutPanel
{
    private readonly TextBox _fromBox = new();
    private readonly TextBox _toBox = new();

    /// <summary>Пользователь изменил одну из границ.</summary>
    public event EventHandler? RangeChanged;

    public RangeBox()
    {
        // Четыре колонки: «от», поле, «до», поле. Поля делят свободную ширину поровну.
        AutoSize = true;
        ColumnCount = 4;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        AddCell(CreateLabel("от"), 0);
        AddCell(_fromBox, 1);
        AddCell(CreateLabel("до"), 2);
        AddCell(_toBox, 3);

        _fromBox.TextChanged += OnTextChanged;
        _toBox.TextChanged += OnTextChanged;
    }

    /// <summary>Нижняя граница; null, если поле пустое или в нём не число.</summary>
    public double? From => ReadBound(_fromBox);

    /// <summary>Верхняя граница; null, если поле пустое или в нём не число.</summary>
    public double? To => ReadBound(_toBox);

    /// <summary>Очищает обе границы.</summary>
    public void Clear()
    {
        _fromBox.Clear();
        _toBox.Clear();
    }

    private void OnTextChanged(object? sender, EventArgs e)
    {
        MarkIfInvalid(_fromBox);
        MarkIfInvalid(_toBox);
        RangeChanged?.Invoke(this, EventArgs.Empty);
    }

    private static double? ReadBound(TextBox box)
    {
        return NumberFields.TryParse(box.Text, out double value) ? value : null;
    }

    /// <summary>Непустой текст, который не удалось прочитать как число, подсвечиваем розовым.</summary>
    private static void MarkIfInvalid(TextBox box)
    {
        bool isInvalid = box.Text.Trim() != "" && !NumberFields.TryParse(box.Text, out _);
        box.BackColor = isInvalid ? Color.MistyRose : SystemColors.Window;
    }

    private static Label CreateLabel(string text)
    {
        return new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left };
    }

    private void AddCell(Control control, int column)
    {
        if (control is TextBox)
            control.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        Controls.Add(control, column, 0);
    }
}
