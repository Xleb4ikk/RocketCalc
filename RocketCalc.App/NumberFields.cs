using System.Globalization;
using System.Windows.Forms;

namespace RocketCalc.App;

/// <summary>
/// Чтение чисел из текстовых полей и вывод чисел в поля. Общий код для всех вкладок и окон.
/// В поля можно вводить и запятую, и точку: «0,97» и «0.97» читаются одинаково.
/// </summary>
internal static class NumberFields
{
    /// <summary>Пробует прочитать число из текста. Бесконечность и «не число» (NaN) числами не считаются.</summary>
    public static bool TryParse(string text, out double value)
    {
        string normalized = text.Trim().Replace(',', '.');

        bool isNumber = double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        return isNumber && !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>Читает число из поля. Если не получилось — добавляет ошибку и возвращает 0.</summary>
    public static double ReadNumber(TextBox box, string fieldName, List<string> errors)
    {
        if (TryParse(box.Text, out double value))
            return value;

        errors.Add($"Поле «{fieldName}» не заполнено или не является числом.");
        return 0;
    }

    /// <summary>Читает целое число из поля. Если не получилось — добавляет ошибку и возвращает 0.</summary>
    public static int ReadInteger(TextBox box, string fieldName, List<string> errors)
    {
        if (int.TryParse(box.Text.Trim(), out int value))
            return value;

        errors.Add($"Поле «{fieldName}» не заполнено или не является целым числом.");
        return 0;
    }

    /// <summary>Число в текст для поля ввода (без разделителей тысяч, чтобы его можно было прочитать обратно).</summary>
    public static string Format(double value)
    {
        return value.ToString(CultureInfo.CurrentCulture);
    }
}
