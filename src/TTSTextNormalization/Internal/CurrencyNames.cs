using System.Collections.Frozen;

namespace TTSTextNormalization.Internal;

/// <summary>Finds the currency that a symbol or a code beside a number means, and says amounts of it.</summary>
internal sealed class CurrencyNames
{
    /// <summary>Whose currency a symbol such as <c>$</c> is when the region has another one.</summary>
    private static readonly string[] _preferred =
    [
        "USD",
        "GBP",
        "EUR",
        "JPY",
        "INR",
        "KRW",
        "RUB",
        "PHP",
        "ILS",
        "TRY",
    ];

    /// <summary>The dollars and the like written with a letter, the same in every language.</summary>
    private static readonly (string Symbol, string Code)[] _dollars =
    [
        ("US$", "USD"),
        ("CA$", "CAD"),
        ("C$", "CAD"),
        ("A$", "AUD"),
        ("AU$", "AUD"),
        ("NZ$", "NZD"),
        ("HK$", "HKD"),
        ("NT$", "TWD"),
        ("S$", "SGD"),
        ("MX$", "MXN"),
        ("R$", "BRL"),
    ];

    /// <summary>Codes that chat also writes as words: "TOP 10", "10 all".</summary>
    private static readonly FrozenSet<string> _alsoWords = FrozenSet.Create(
        StringComparer.Ordinal,
        ["ALL", "BAM", "BOB", "CUP", "GEL", "MAD", "MOP", "PEN", "TOP", "TRY"]
    );

    /// <summary>Codes that are recognized in lower case too.</summary>
    private static readonly FrozenSet<string> _common = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase,
        [
            "AUD",
            "BRL",
            "CAD",
            "CHF",
            "CNY",
            "CZK",
            "DKK",
            "EUR",
            "GBP",
            "HUF",
            "INR",
            "JPY",
            "KRW",
            "MXN",
            "NOK",
            "NZD",
            "PLN",
            "SEK",
            "USD",
        ]
    );

    private static readonly FrozenDictionary<string, string> _regionCurrencies = LanguageFile
        .Read("shared")
        .Where(static line => line[0] == "g")
        .ToFrozenDictionary(static line => line[1], static line => line[2], StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, int> _minorDigits = LanguageFile
        .Read("shared")
        .Where(static line => line[0] == "d")
        .ToFrozenDictionary(
            static line => line[1],
            static line => line[2][0] - '0',
            StringComparer.Ordinal
        );

    private readonly LanguageData _language;
    private readonly int _longest;
    private readonly string? _regionCurrency;
    private readonly FrozenDictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> _symbols;

    internal CurrencyNames(LanguageData language, string region)
    {
        _language = language;
        _regionCurrency = _regionCurrencies.GetValueOrDefault(region);
        Dictionary<string, string> symbols = [with(StringComparer.Ordinal)];

        // The region's own currency first, then the symbols that mean one currency, then the shared ones.
        if (
            _regionCurrency is not null
            && language.Currencies.TryGetValue(_regionCurrency, out CurrencyName? own)
        )
        {
            Add(symbols, own.Symbol, _regionCurrency);
            Add(symbols, own.ShortSymbol, _regionCurrency);
        }

        foreach (
            (string symbol, string code) in _dollars.Where(dollar =>
                language.Currencies.ContainsKey(dollar.Code)
            )
        )
        {
            Add(symbols, symbol, code);
        }

        foreach (string code in _preferred)
        {
            Add(symbols, language.Currencies.GetValueOrDefault(code)?.Symbol ?? "", code);
        }

        if (language.Currencies.ContainsKey("USD"))
        {
            Add(symbols, "$", "USD");
        }

        foreach ((string code, CurrencyName name) in language.Currencies)
        {
            Add(symbols, name.Symbol, code);
        }

        foreach (
            string code in _preferred.Concat(language.Currencies.Keys.Order(StringComparer.Ordinal))
        )
        {
            // "kr" is a word, or a currency of three countries.
            if (
                language.Currencies.GetValueOrDefault(code) is { } name
                && !name.ShortSymbol.Any(char.IsLetter)
            )
            {
                Add(symbols, name.ShortSymbol, code);
            }
        }

        _longest = symbols.Count == 0 ? 0 : symbols.Keys.Max(static symbol => symbol.Length);
        _symbols = symbols
            .ToFrozenDictionary(StringComparer.Ordinal)
            .GetAlternateLookup<ReadOnlySpan<char>>();
    }

    /// <summary>Finds a symbol or code that ends the text, with or without a space after it.</summary>
    /// <returns>The code, and where the symbol starts.</returns>
    internal (string? Code, int Start) Before(ReadOnlySpan<char> text)
    {
        ReadOnlySpan<char> trimmed =
            text is [.., var last] && char.IsWhiteSpace(last) ? text[..^1] : text;
        for (int length = Math.Min(Math.Max(_longest, 3), trimmed.Length); length > 0; length--)
        {
            int start = trimmed.Length - length;
            ReadOnlySpan<char> symbol = trimmed[start..];
            if (
                Find(symbol) is { } code
                && !(
                    Characters.JoinsWordAt(trimmed, start - 1)
                    && (char.IsLetter(symbol[0]) || char.IsLetter(trimmed[start - 1]))
                )
            )
            {
                return (code, start);
            }
        }

        return (null, text.Length);
    }

    /// <summary>Finds a symbol or code that starts the text, with or without a space before it. One
    /// that a digit follows belongs to the next number.</summary>
    /// <returns>The code, and the length of the space and the symbol.</returns>
    internal (string? Code, int Length) After(ReadOnlySpan<char> text, bool codesOnly)
    {
        int space = text is [var first, ..] && char.IsWhiteSpace(first) ? 1 : 0;
        ReadOnlySpan<char> rest = text[space..];
        for (int length = Math.Min(Math.Max(_longest, 3), rest.Length); length > 0; length--)
        {
            ReadOnlySpan<char> symbol = rest[..length];
            if (
                (codesOnly ? Code(symbol) : Find(symbol)) is { } code
                && !(char.IsLetter(symbol[^1]) && Characters.JoinsWordAt(rest, length))
                && !(length < rest.Length && char.IsAsciiDigit(rest[length]))
            )
            {
                return (code, space + length);
            }
        }

        return (null, 0);
    }

    /// <summary>Says an amount: "ten US dollars fifty cents".</summary>
    internal string Say(Amount amount, string code)
    {
        PluralForms names = _language.Currencies[code].Names;
        int digits = _minorDigits.GetValueOrDefault(code, 2);
        if (amount.TrimmedFraction.Length == 0)
        {
            return Join(new Amount(amount.Whole), code, names);
        }

        if (
            digits == 2
            && amount.Fraction.Length <= digits
            && _language.MinorCurrencies.TryGetValue(code, out PluralForms? minorNames)
        )
        {
            string padded = amount.Fraction.PadRight(digits, '0');
            Amount minor = new(((padded[0] - '0') * 10) + padded[1] - '0');
            string cents =
                $"{Count(minor, feminine: false)} {minorNames[_language.Plurals.Category(minor)]}";
            return amount.Whole == 0
                ? cents
                : $"{Join(new Amount(amount.Whole), code, names)} {cents}";
        }

        return Join(amount, code, names);
    }

    private static void Add(Dictionary<string, string> symbols, string symbol, string code)
    {
        if (symbol.Length > 0)
        {
            _ = symbols.TryAdd(CharacterCleanup.Apply(symbol), code);
        }
    }

    private string Join(Amount amount, string code, PluralForms names)
    {
        string name = names[_language.Plurals.Category(amount)];
        if (
            amount is { IsWhole: true, Whole: >= 1_000_000 }
            && amount.Whole % 1_000_000 == 0
            && _language.Value("millions")?.Split(';') is [var word, var beforeVowel]
        )
        {
            // "un millón de euros"
            name =
                beforeVowel is [.., '\'']
                && "aeiou".Contains(char.ToLowerInvariant(name[0]), StringComparison.Ordinal)
                    ? beforeVowel + name
                    : $"{word} {name}";
        }

        return (_language.Value("amount") ?? "{0} {1}")
            .Replace(
                "{0}",
                Count(amount, _language.FeminineCurrencies.Contains(code)),
                StringComparison.Ordinal
            )
            .Replace("{1}", name, StringComparison.Ordinal);
    }

    private string Count(Amount amount, bool feminine) =>
        _language.Numbers?.CountOf(amount, feminine) ?? amount.ToText(_language.DecimalSign);

    private string? Find(ReadOnlySpan<char> symbol) =>
        _symbols.TryGetValue(symbol, out string? code) ? code : Code(symbol);

    private string? Code(ReadOnlySpan<char> text)
    {
        if (text.Length != 3 || !char.IsAsciiLetter(text[0]))
        {
            return null;
        }

        string code = text.ToString();
        if (_common.TryGetValue(code, out string? common))
        {
            code = common;
        }

        return
            _language.Currencies.ContainsKey(code)
            && (code == _regionCurrency || !_alsoWords.Contains(code))
            ? code
            : null;
    }
}
