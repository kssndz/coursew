using System.Globalization;

namespace SplineFourierApp.Helpers;

/// <summary>
/// Розбір чисел із полів вводу. На українській локалі iPhone клавіатура дає кому як десятковий
/// роздільник, тому комі та крапці віддаємо однакове значення. Підтримується запис "π", "2π", "pi".
/// </summary>
public static class InputParser
{
    public static bool TryDouble(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string s = text.Trim().Replace(',', '.').Replace('−', '-').Replace(" ", "");
        double factor = 1;

        bool endsPi = s.EndsWith("π", StringComparison.Ordinal);
        bool endsPiLatin = s.EndsWith("pi", StringComparison.OrdinalIgnoreCase);
        if (endsPi || endsPiLatin)
        {
            s = endsPi ? s[..^1] : s[..^2];
            factor = Math.PI;
            if (s.EndsWith('*')) s = s[..^1];
            if (s is "" or "+") s = "1";
            else if (s == "-") s = "-1";
        }

        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || !double.IsFinite(v))
            return false;

        value = v * factor;
        return true;
    }

    public static bool TryInt(string? text, out int value)
    {
        value = 0;
        return !string.IsNullOrWhiteSpace(text)
            && int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
