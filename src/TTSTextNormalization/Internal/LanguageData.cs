using System.Collections.Concurrent;
using System.Collections.Frozen;

namespace TTSTextNormalization.Internal;

/// <summary>The words and rules of one language. A language without data has none.</summary>
internal sealed class LanguageData
{
    private static readonly ConcurrentDictionary<string, Lazy<LanguageData>> _loaded =
    [
        with(StringComparer.Ordinal),
    ];

    private readonly Dictionary<string, string> _abbreviations =
    [
        with(StringComparer.OrdinalIgnoreCase),
    ];
    private readonly Dictionary<string, CurrencyName> _currencies = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _emojis = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _feminineCurrencies = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, PluralForms> _minorCurrencies =
    [
        with(StringComparer.Ordinal),
    ];
    private readonly Dictionary<string, string> _spelling = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _values = [with(StringComparer.Ordinal)];

    private LanguageData(string name)
    {
        PluralRules cardinals = new();
        PluralRules ordinals = new();
        if (name == "nn")
        {
            Read("no", cardinals, ordinals);
        }
        else if (name.IndexOf('-', StringComparison.Ordinal) is > 0 and var dash)
        {
            Read(name[..dash], cardinals, ordinals);
        }

        Read(name, cardinals, ordinals);
        Plurals = cardinals;
        Numbers =
            _spelling.Count == 0
                ? null
                : new NumberSpelling(_spelling, cardinals, ordinals, DecimalSign);
    }

    /// <summary>Gets the names of the languages with data.</summary>
    internal static FrozenSet<string> Languages { get; } =
        LanguageFile
            .Names.Where(static name => name != "shared")
            .ToFrozenSet(StringComparer.Ordinal);

    internal IReadOnlyDictionary<string, string> Abbreviations => _abbreviations;

    internal IReadOnlyDictionary<string, CurrencyName> Currencies => _currencies;

    internal IReadOnlyDictionary<string, PluralForms> MinorCurrencies => _minorCurrencies;

    internal IReadOnlySet<string> FeminineCurrencies => _feminineCurrencies;

    internal char DecimalSign => Value("decimal") is [var sign, ..] ? sign : '.';

    internal char GroupSign => Value("group") is [var sign, ..] ? sign : ',';

    /// <summary>Gets how numbers are spelled, or <see langword="null"/> when the language has no rules for it.</summary>
    internal NumberSpelling? Numbers { get; }

    internal PluralRules Plurals { get; }

    internal static LanguageData Load(string name) =>
        _loaded
            .GetOrAdd(Languages.Contains(name) ? name : "", static name => new Lazy<LanguageData>(
                () =>
                    new LanguageData(name)
            ))
            .Value;

    internal string? Emoji(ReadOnlySpan<char> key) =>
        _emojis.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(key, out string? name)
            ? name
            : null;

    internal string? Value(string name) => _values.GetValueOrDefault(name);

    private void Read(string name, PluralRules cardinals, PluralRules ordinals)
    {
        foreach (string[] line in LanguageFile.Read(name))
        {
            switch (line)
            {
                case ["e", var emoji, var text]:
                    _emojis[emoji] = text;
                    break;
                case ["c", var code, var symbol, var narrow, var names]:
                    _currencies[code] = new CurrencyName(symbol, narrow, PluralForms.Parse(names));
                    break;
                case ["m", var code, var names]:
                    _minorCurrencies[code] = PluralForms.Parse(names);
                    break;
                case ["f", var codes]:
                    _feminineCurrencies.UnionWith(codes.Split(' '));
                    break;
                case ["r", var set, var rules]:
                    _spelling[set] = rules;
                    break;
                case ["p", var category, var rule]:
                    cardinals.Add(category, rule);
                    break;
                case ["o", var category, var rule]:
                    ordinals.Add(category, rule);
                    break;
                case ["a", var abbreviation, var meaning]:
                    _abbreviations[abbreviation] = meaning;
                    break;
                case ["n", var key, var value]:
                    _values[key] = value;
                    break;
                default:
                    throw new InvalidDataException(
                        $"Unknown line in {name}: {string.Join(' ', line)}"
                    );
            }
        }
    }
}
