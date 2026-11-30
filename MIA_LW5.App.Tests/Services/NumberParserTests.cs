using MIA_LW5.App.Services;

namespace MIA_LW5.App.Tests.Services;

public class NumberParserTests
{
    private readonly NumberParser _parser = new();

    [Fact]
    public void ParseInt_WithPositiveValue_ReturnsInteger()
    {
        var result = _parser.ParseInt("42");

        Assert.Equal(42, result);
    }

    [Theory]
    [InlineData("42", 42)]
    [InlineData("  -7  ", -7)]
    [InlineData("0", 0)]
    [InlineData("1 000", 1000)]
    public void ParseInt_WithValidInput_ReturnsExpectedValue(string input, int expected)
    {
        var result = _parser.ParseInt(input);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ParseInt_WithNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => _parser.ParseInt(null));

        Assert.Equal("value", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12.5")]
    [InlineData("2147483648")]
    public void ParseInt_WithInvalidInput_ThrowsFormatException(string input)
    {
        Assert.Throws<FormatException>(() => _parser.ParseInt(input));
    }

    [Theory]
    [InlineData("3.14", 3.14)]
    [InlineData("3,14", 3.14)]
    [InlineData("1 234,5", 1234.5)]
    [InlineData("-0,5", -0.5)]
    [InlineData("1e3", 1000.0)]
    public void ParseDouble_WithValidInput_ReturnsExpectedValue(string input, double expected)
    {
        var result = _parser.ParseDouble(input);

        Assert.Equal(expected, result, 10);
        Assert.InRange(result, expected - 0.001, expected + 0.001);
    }

    [Fact]
    public void ParseDouble_WithNull_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => _parser.ParseDouble(null));

        Assert.Equal("value", exception.ParamName);
        Assert.Contains("null", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1,2,3")]
    [InlineData("3.14.15")]
    public void ParseDouble_WithInvalidInput_ThrowsFormatException(string input)
    {
        var exception = Assert.Throws<FormatException>(() => _parser.ParseDouble(input));

        Assert.Contains("числом", exception.Message);
    }

    [Theory]
    [InlineData("42", 42)]
    [InlineData("  -15  ", -15)]
    [InlineData("2 000", 2000)]
    public void TryParseInt_WithValidInput_ReturnsTrueAndValue(string input, int expected)
    {
        var success = _parser.TryParseInt(input, out var result);

        Assert.True(success);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12,5")]
    [InlineData("9999999999999")]
    public void TryParseInt_WithInvalidInput_ReturnsFalseAndZero(string? input)
    {
        var success = _parser.TryParseInt(input, out var result);

        Assert.False(success);
        Assert.Equal(0, result);
    }
}
