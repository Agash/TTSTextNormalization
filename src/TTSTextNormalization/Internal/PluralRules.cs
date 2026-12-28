using System.Globalization;

namespace TTSTextNormalization.Internal;

/// <summary>Finds the plural category of a number, by the rules of UTS 35 ("i % 10 = 2..4 and v = 0").</summary>
internal sealed class PluralRules
{
    internal const string Other = "other";

    private readonly List<(string Category, Relation[][] Condition)> _rules = [];

    /// <summary>Adds a rule, or replaces the one of the same category.</summary>
    internal void Add(string category, string rule)
    {
        _ = _rules.RemoveAll(existing => existing.Category == category);
        _rules.Add(
            (
                category,
                [
                    .. rule.Split(" or ")
                        .Select(static all => all.Split(" and ").Select(Relation.Parse).ToArray()),
                ]
            )
        );
    }

    internal string Category(Amount amount)
    {
        foreach ((string category, Relation[][] condition) in _rules)
        {
            if (condition.Any(all => all.All(relation => relation.Holds(amount))))
            {
                return category;
            }
        }

        return Other;
    }

    private sealed record Relation(
        char Operand,
        long Modulus,
        bool IsNegated,
        (long From, long To)[] Ranges
    )
    {
        internal static Relation Parse(string text)
        {
            bool negated = text.Contains("!=", StringComparison.Ordinal);
            string[] sides = text.Split(negated ? "!=" : "=", StringSplitOptions.TrimEntries);
            string[] left = sides[0].Split('%', StringSplitOptions.TrimEntries);
            return new Relation(
                left[0][0],
                left.Length > 1 ? Number(left[1]) : 0,
                negated,
                [
                    .. sides[1]
                        .Split(',', StringSplitOptions.TrimEntries)
                        .Select(static range => range.Split(".."))
                        .Select(static range => (Number(range[0]), Number(range[^1]))),
                ]
            );
        }

        internal bool Holds(Amount amount)
        {
            // A number with a fraction equals no whole number.
            bool found = false;
            if (Operand != 'n' || amount.TrimmedFraction.Length == 0)
            {
                long value = Operand switch
                {
                    'n' or 'i' => amount.Whole,
                    'v' => amount.Fraction.Length,
                    'w' => amount.TrimmedFraction.Length,
                    'f' => Digits(amount.Fraction),
                    't' => Digits(amount.TrimmedFraction),
                    _ => 0, // The exponent of a number written as "1M".
                };
                value = Modulus > 0 ? value % Modulus : value;
                found = Ranges.Any(range => value >= range.From && value <= range.To);
            }

            return found != IsNegated;
        }

        private static long Number(string text) => long.Parse(text, CultureInfo.InvariantCulture);

        private static long Digits(string text) =>
            text.Length == 0 ? 0 : Number(text.Length > 18 ? text[..18] : text);
    }
}
