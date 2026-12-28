using System.Collections.Concurrent;

namespace TTSTextNormalization.Internal;

/// <summary>
/// Spells numbers by the rules of a language (CLDR rule-based number formats): one set of rules counts, others make
/// ordinals or agree with a feminine noun.
/// </summary>
internal sealed class NumberSpelling
{
    private const string Digits = "%digits-ordinal";

    private readonly RuleSet _counting;
    private readonly RuleSet _feminine;
    private readonly RuleSet _masculine;
    private readonly (RuleSet Digits, RuleSet Words)[] _ordinals;
    private readonly ConcurrentDictionary<string, RuleSet> _sets = new(StringComparer.Ordinal);
    private readonly IReadOnlyDictionary<string, string> _source;

    internal NumberSpelling(
        IReadOnlyDictionary<string, string> source,
        PluralRules cardinals,
        PluralRules ordinals,
        char decimalSign
    )
    {
        _source = source;
        Cardinals = cardinals;
        Ordinals = ordinals;
        DecimalSign = decimalSign;
        _counting = First(
            "numbering-verbose",
            "numbering",
            "cardinal-verbose",
            "cardinal",
            "cardinal-masculine"
        );
        _masculine = First(
            "cardinal-verbose",
            "cardinal-masculine",
            "cardinal-reale",
            "cardinal",
            "numbering"
        );
        _feminine = First(
            "cardinal-feminine",
            "cardinal-verbose",
            "cardinal-reale",
            "cardinal",
            "numbering"
        );
        _ordinals =
        [
            .. source
                .Keys.Where(static name => name.StartsWith(Digits, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .SelectMany(name =>
                    Ordinal(name[Digits.Length..]) is { } words
                        ? ((RuleSet, RuleSet)[])[(Set(name), words)]
                        : []
                ),
        ];
    }

    internal PluralRules Cardinals { get; }

    internal PluralRules Ordinals { get; }

    internal char DecimalSign { get; }

    /// <summary>Gets what is said before a negative number, with the space after it.</summary>
    internal string Minus => _counting.Minus;

    /// <summary>Spells a number that stands alone.</summary>
    internal string Count(Amount amount) => _counting.Spell(amount);

    /// <summary>Spells a number before the thing it counts.</summary>
    internal string CountOf(Amount amount, bool feminine)
    {
        RuleSet counted = feminine ? _feminine : _masculine;
        return (amount.IsWhole ? counted : _counting).Spell(amount);
    }

    /// <summary>Spells an ordinal written in digits ("21st"), or returns <see langword="null"/> when it is none.</summary>
    internal string? Ordinal(long number, ReadOnlySpan<char> ending)
    {
        Span<char> written = stackalloc char[ending.Length];
        written = written[..Plain(ending, written)];
        if (written.IsEmpty)
        {
            return null;
        }

        Span<char> plain = stackalloc char[32];
        foreach ((RuleSet digits, RuleSet words) in _ordinals)
        {
            string text = digits.Spell(new Amount(number));
            ReadOnlySpan<char> expected = text.AsSpan(
                text.AsSpan().LastIndexOfAnyInRange('0', '9') + 1
            );
            if (
                expected.Length <= plain.Length
                && written.SequenceEqual(plain[..Plain(expected, plain)])
            )
            {
                return words.Spell(new Amount(number));
            }
        }

        return null;
    }

    internal RuleSet Set(string name) =>
        _sets.GetOrAdd(
            name,
            static (name, spelling) => new RuleSet(name, spelling._source[name], spelling),
            this
        );

    // "1.º", "1º" and "1o" are the same ordinal, and so are "2ème" and "2e", or "1ère" and "1re".
    private static int Plain(ReadOnlySpan<char> ending, Span<char> result)
    {
        int length = 0;
        foreach (char value in ending)
        {
            char plain = value switch
            {
                '.' or ':' or '\'' => '\0',
                'º' or 'ᵒ' => 'o',
                'ª' or 'ᵃ' => 'a',
                'ᵉ' or 'è' => 'e',
                'ʳ' => 'r',
                'ˢ' => 's',
                _ => char.ToLowerInvariant(value),
            };
            if (plain != '\0')
            {
                result[length++] = plain;
            }
        }

        return result[..length] switch
        {
            "eme" or "ieme" => Replace(result, "e"),
            "ere" => Replace(result, "re"),
            _ => length,
        };
    }

    private static int Replace(Span<char> result, string ending)
    {
        ending.CopyTo(result);
        return ending.Length;
    }

    private RuleSet? Ordinal(string kind)
    {
        foreach (
            string name in (string[])
                [$"{kind}-verbose", kind, "-masculine", "-verbose", "", "-neuter"]
        )
        {
            if (_source.ContainsKey($"%spellout-ordinal{name}"))
            {
                return Set($"%spellout-ordinal{name}");
            }
        }

        return null;
    }

    private RuleSet First(params ReadOnlySpan<string> names)
    {
        foreach (string name in names)
        {
            if (_source.ContainsKey($"%spellout-{name}"))
            {
                return Set($"%spellout-{name}");
            }
        }

        return Set(
            _source
                .Keys.Order(StringComparer.Ordinal)
                .FirstOrDefault(static name =>
                    name.StartsWith("%spellout-c", StringComparison.Ordinal)
                )
                ?? _source.Keys.Order(StringComparer.Ordinal).First()
        );
    }
}
