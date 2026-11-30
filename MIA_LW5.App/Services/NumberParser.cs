using System.Globalization;

namespace MIA_LW5.App.Services;

public sealed class NumberParser
{
    private const string NullValueMessage = "Значення не може бути null.";
    private const string EmptyValueMessage = "Порожній рядок не є числом.";

    public int ParseInt(string? value)
    {
        var text = RequireText(value, nameof(value));

        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result))
        {
            throw new FormatException($"Рядок '{value}' не є цілим числом.");
        }

        return result;
    }

    public double ParseDouble(string? value)
    {
        var text = RequireText(value, nameof(value)).Replace(',', '.');

        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
        {
            throw new FormatException($"Рядок '{value}' не є числом.");
        }

        return result;
    }

    public bool TryParseInt(string? value, out int result)
    {
        result = 0;

        return TryNormalize(value, out var text) &&
               int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result);
    }

    private static string RequireText(string? value, string parameterName)
    {
        if (value is null)
        {
            throw new ArgumentNullException(parameterName, NullValueMessage);
        }

        if (!TryNormalize(value, out var text))
        {
            throw new FormatException(EmptyValueMessage);
        }

        return text;
    }

    private static bool TryNormalize(string? value, out string text)
    {
        text = string.Empty;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        text = value.Trim()
            .Replace(" ", string.Empty)
            .Replace("\u00A0", string.Empty);

        return true;
    }
}
