using MIA_LW5.App.Services;

namespace MIA_LW5.App.Tests.Services;

public class CurrencyConverterTests
{
    private readonly CurrencyConverter _converter = new();

    [Fact]
    public void Convert_WithPositiveRate_ReturnsProductRoundedToKopecks()
    {
        var amount = 100m;
        var rate = 41.505m;

        var result = _converter.Convert(amount, rate);

        Assert.Equal(4150.50m, result);
        Assert.NotEqual(4150.51m, result);
        Assert.InRange(result, 4150m, 4151m);
        Assert.NotInRange(result, 0m, 1000m);
    }

    [Fact]
    public void Convert_WithZeroAmount_ReturnsZero()
    {
        var result = _converter.Convert(0m, 41.50m);

        Assert.Equal(0m, result);
        Assert.True(result == 0m);
        Assert.False(result > 0m);
    }

    [Fact]
    public void Convert_WithNegativeAmount_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() => _converter.Convert(-10m, 41.50m));

        Assert.Contains("від'ємною", exception.Message);
        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Convert_WithNonPositiveRate_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() => _converter.Convert(10m, 0m));

        Assert.Contains("Курс конвертації", exception.Message);
        Assert.StartsWith("Курс", exception.Message);
        Assert.Equal("rate", exception.ParamName);
    }

    [Fact]
    public void Convert_WithAmountAboveLimit_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => _converter.Convert(CurrencyConverter.MaxAmount + 1m, 1m));

        Assert.Equal("amount", exception.ParamName);
        Assert.Contains("перевищувати", exception.Message);
    }

    [Fact]
    public void GetCurrency_WithDifferentLetterCase_ReturnsSameCachedInstance()
    {
        var lowerCase = _converter.GetCurrency("usd");
        var upperCase = _converter.GetCurrency(" USD ");

        Assert.Same(lowerCase, upperCase);
        Assert.NotSame(lowerCase, _converter.GetCurrency("EUR"));
        Assert.NotNull(lowerCase);
        Assert.Equal("USD", lowerCase.Code);
        Assert.Equal("Долар США", lowerCase.Name);
    }

    [Fact]
    public void FindCurrency_WithUnknownCode_ReturnsNull()
    {
        Assert.Null(_converter.FindCurrency("XYZ"));
        Assert.Null(_converter.FindCurrency(null));
        Assert.NotNull(_converter.FindCurrency("EUR"));
        Assert.True(_converter.SupportedCurrencies.Count >= 3);
        Assert.False(_converter.FindCurrency("UAH")!.RateToUah > 1m);
    }

    [Fact]
    public void GetCurrency_WithUnknownCode_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() => _converter.GetCurrency("XYZ"));

        Assert.Contains("не підтримується", exception.Message);
        Assert.Equal("code", exception.ParamName);
    }

    [Fact]
    public void FormatAmount_ReturnsAmountWithCurrencyCode()
    {
        var formatted = _converter.FormatAmount(1234.5m, "usd");

        Assert.StartsWith("1,234.50", formatted);
        Assert.Contains("USD", formatted);
        Assert.Matches(@"^\d{1,3}(,\d{3})*\.\d{2} [A-Z]{3}$", formatted);
    }

    [Theory]
    [InlineData("USD", 100, 4150.0)]
    [InlineData("EUR", 200, 9020.0)]
    [InlineData("PLN", 50, 520.0)]
    [InlineData("UAH", 10, 10.0)]
    public void ConvertToUah_WithKnownCurrency_ReturnsExpectedAmount(
        string code, int amount, double expected)
    {
        var result = _converter.ConvertToUah(amount, code);

        Assert.Equal((decimal)expected, result);
    }

    [Theory]
    [MemberData(nameof(CrossConversionCases))]
    public void Convert_BetweenCurrencies_UsesCrossRate(
        decimal amount, string fromCode, string toCode, decimal expected)
    {
        var result = _converter.Convert(amount, fromCode, toCode);

        Assert.Equal(expected, result);
    }

    public static IEnumerable<object[]> CrossConversionCases()
    {
        yield return new object[] { 100m, "USD", "UAH", 4150.00m };
        yield return new object[] { 100m, "USD", "EUR", 92.02m };
        yield return new object[] { 1000m, "UAH", "USD", 24.10m };
        yield return new object[] { 100m, "EUR", "PLN", 433.65m };
    }

    [Theory]
    [ClassData(typeof(InvalidConversionCases))]
    public void Convert_WithInvalidArguments_ThrowsExpectedException(
        decimal amount, decimal rate, Type expectedException, string messagePart)
    {
        var exception = Assert.Throws(expectedException, () => _converter.Convert(amount, rate));

        Assert.Contains(messagePart, exception.Message);
    }

    [Fact]
    public void Constructor_WithDuplicateCurrency_ThrowsArgumentException()
    {
        var currencies = new[]
        {
            new CurrencyInfo("UAH", "Гривня", 1m),
            new CurrencyInfo("usd", "Долар", 41.5m),
            new CurrencyInfo("USD", "Долар США", 41.5m)
        };

        var exception = Assert.Throws<ArgumentException>(() => new CurrencyConverter(currencies));

        Assert.Contains("двічі", exception.Message);
    }

    [Fact]
    public void Constructor_WithoutBaseCurrency_ThrowsArgumentException()
    {
        var currencies = new[] { new CurrencyInfo("USD", "Долар США", 41.5m) };

        var exception = Assert.Throws<ArgumentException>(() => new CurrencyConverter(currencies));

        Assert.Contains("UAH", exception.Message);
    }

    [Fact]
    public void CurrencyInfo_WithInvalidCode_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() => new CurrencyInfo("US", "Долар", 41.5m));

        Assert.Contains("3 літери", exception.Message);
    }
}

public sealed class InvalidConversionCases : IEnumerable<object[]>
{
    public IEnumerator<object[]> GetEnumerator()
    {
        yield return new object[] { -1m, 41.5m, typeof(ArgumentException), "від'ємною" };
        yield return new object[] { 10m, -1m, typeof(ArgumentException), "додатним" };
        yield return new object[] { CurrencyConverter.MaxAmount + 1m, 1m, typeof(ArgumentOutOfRangeException), "перевищувати" };
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
