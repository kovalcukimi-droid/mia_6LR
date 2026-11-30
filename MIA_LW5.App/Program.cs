using System.Globalization;
using MIA_LW5.App.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

Console.WriteLine("=== LW5. Завдання 1: CurrencyConverter (варіант 14) ===");

var converter = new CurrencyConverter();

foreach (var currency in converter.SupportedCurrencies)
{
    Console.WriteLine($"  {currency.Code} — {currency.Name}, курс до UAH: {currency.RateToUah:N2}");
}

Console.WriteLine();
Console.WriteLine($"100 USD -> UAH: {converter.ConvertToUah(100m, "USD"):N2}");
Console.WriteLine($"100 USD -> EUR: {converter.Convert(100m, "USD", "EUR"):N2}");
Console.WriteLine($"Формат: {converter.FormatAmount(1234.5m, "usd")}");

Console.WriteLine();
Console.WriteLine("=== LW5. Завдання 3: NumberParser (варіант 14 + 5 = 19) ===");

var parser = new NumberParser();

Console.WriteLine($"ParseInt(\"  -42 \"): {parser.ParseInt("  -42 ")}");
Console.WriteLine($"ParseInt(\"1 000\"): {parser.ParseInt("1 000")}");
Console.WriteLine($"ParseDouble(\"3,14\"): {parser.ParseDouble("3,14")}");
Console.WriteLine($"ParseDouble(\"1 234,5\"): {parser.ParseDouble("1 234,5")}");
Console.WriteLine($"TryParseInt(\"abc\"): {parser.TryParseInt("abc", out var invalidValue)} (result = {invalidValue})");

foreach (var invalid in new[] { "abc", string.Empty })
{
    try
    {
        parser.ParseInt(invalid);
    }
    catch (Exception exception) when (exception is FormatException or ArgumentNullException)
    {
        Console.WriteLine($"ParseInt(\"{invalid}\") -> {exception.GetType().Name}: {exception.Message}");
    }
}
