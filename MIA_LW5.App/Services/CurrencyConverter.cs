using System.Globalization;

namespace MIA_LW5.App.Services;

public sealed class CurrencyInfo
{
    public CurrencyInfo(string code, string name, decimal rateToUah)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Код валюти обов'язковий.", nameof(code));
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        if (normalizedCode.Length != 3)
        {
            throw new ArgumentException("Код валюти має містити рівно 3 літери.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Назва валюти обов'язкова.", nameof(name));
        }

        if (rateToUah <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rateToUah), "Курс валюти до гривні має бути додатним.");
        }

        Code = normalizedCode;
        Name = name.Trim();
        RateToUah = rateToUah;
    }

    public string Code { get; }

    public string Name { get; }

    public decimal RateToUah { get; }

    public override string ToString() => $"{Code} — {Name} ({RateToUah:N2} UAH)";
}

public sealed class CurrencyConverter
{
    public const decimal MaxAmount = 1_000_000_000m;
    public const string BaseCurrency = "UAH";

    private static readonly CurrencyInfo[] DefaultCurrencies =
    {
        new("UAH", "Українська гривня", 1m),
        new("USD", "Долар США", 41.50m),
        new("EUR", "Євро", 45.10m),
        new("PLN", "Польський злотий", 10.40m),
        new("GBP", "Фунт стерлінгів", 52.80m)
    };

    private readonly Dictionary<string, CurrencyInfo> _currenciesByCode;

    public CurrencyConverter()
        : this(DefaultCurrencies)
    {
    }

    public CurrencyConverter(IEnumerable<CurrencyInfo> currencies)
    {
        if (currencies is null)
        {
            throw new ArgumentNullException(nameof(currencies));
        }

        _currenciesByCode = new Dictionary<string, CurrencyInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var currency in currencies)
        {
            if (currency is null)
            {
                throw new ArgumentException("Список валют не може містити null.", nameof(currencies));
            }

            if (!_currenciesByCode.TryAdd(currency.Code, currency))
            {
                throw new ArgumentException(
                    $"Валюта '{currency.Code}' вказана у списку двічі.", nameof(currencies));
            }
        }

        if (_currenciesByCode.Count == 0)
        {
            throw new ArgumentException("Потрібно передати щонайменше одну валюту.", nameof(currencies));
        }

        if (!_currenciesByCode.ContainsKey(BaseCurrency))
        {
            throw new ArgumentException(
                $"Базову валюту {BaseCurrency} обов'язково треба додати до списку.", nameof(currencies));
        }
    }

    public IReadOnlyCollection<CurrencyInfo> SupportedCurrencies => _currenciesByCode.Values;

    public CurrencyInfo? FindCurrency(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        return _currenciesByCode.TryGetValue(code.Trim(), out var currency) ? currency : null;
    }

    public CurrencyInfo GetCurrency(string? code)
    {
        if (code is null)
        {
            throw new ArgumentNullException(nameof(code), "Код валюти не може бути null.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Код валюти не може бути порожнім.", nameof(code));
        }

        if (!_currenciesByCode.TryGetValue(code.Trim(), out var currency))
        {
            throw new ArgumentException(
                $"Валюта '{code}' не підтримується конвертером.", nameof(code));
        }

        return currency;
    }

    public decimal Convert(decimal amount, decimal rate)
    {
        if (amount < 0)
        {
            throw new ArgumentException("Сума не може бути від'ємною.", nameof(amount));
        }

        if (amount > MaxAmount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), $"Сума не може перевищувати {MaxAmount:N0}.");
        }

        if (rate <= 0)
        {
            throw new ArgumentException("Курс конвертації має бути додатним.", nameof(rate));
        }

        return decimal.Round(amount * rate, 2, MidpointRounding.AwayFromZero);
    }

    public decimal Convert(decimal amount, string? fromCode, string? toCode)
    {
        var from = GetCurrency(fromCode);
        var to = GetCurrency(toCode);

        return Convert(amount, from.RateToUah / to.RateToUah);
    }

    public decimal ConvertToUah(decimal amount, string? code) =>
        Convert(amount, GetCurrency(code).RateToUah);

    public string FormatAmount(decimal amount, string? code)
    {
        var currency = GetCurrency(code);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{amount:N2} {currency.Code}");
    }
}
