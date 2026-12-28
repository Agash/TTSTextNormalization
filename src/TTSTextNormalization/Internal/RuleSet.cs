using System.Globalization;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>
/// One set of number spelling rules. A rule says how the numbers from its base value on are made of smaller ones:
/// <c>100: &lt;&lt; hundred[ &gt;&gt;]</c> spells the hundreds, the word, and what is left over.
/// </summary>
internal sealed class RuleSet
{
    private readonly Rule? _belowOne;
    private readonly bool _isPrivate;
    private readonly Rule? _negative;
    private readonly Rule[] _rules;
    private readonly NumberSpelling _spelling;
    private readonly Rule? _withFraction;

    internal RuleSet(string name, string source, NumberSpelling spelling)
    {
        _spelling = spelling;
        _isPrivate = name.StartsWith("%%", StringComparison.Ordinal);
        List<Rule> rules = [];
        foreach (string text in source.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            if (text.IndexOf(':', StringComparison.Ordinal) is not (> 0 and var colon))
            {
                continue;
            }

            string key = text[..colon].Trim();
            var rule = Rule.Parse(key, text[(colon + 1)..]);
            switch (key)
            {
                case "-x":
                    _negative = rule;
                    break;
                case "0.x":
                    _belowOne = rule;
                    break;
                case "x.x" or "x,x":
                    // Two such rules name the decimal sign they are for.
                    _withFraction =
                        _withFraction is null || key[1] == spelling.DecimalSign
                            ? rule
                            : _withFraction;
                    break;
                case "Inf" or "NaN":
                    break;
                default:
                    rules.Add(rule);
                    break;
            }
        }

        _rules = [.. rules.OrderBy(static rule => rule.Base)];
    }

    /// <summary>Gets what is said before a negative number.</summary>
    internal string Minus =>
        _negative?.Parts is [RuleText text, ..] && text.Text.Any(char.IsLetter) ? text.Text : "-";

    /// <summary>Spells a number that is not negative.</summary>
    internal string Spell(Amount amount)
    {
        StringBuilder result = new();
        Append(result, amount);
        return result.ToString();
    }

    private static bool IsRound(Rule rule, Amount amount) =>
        rule.Kind == RuleKind.Whole
            ? rule.Base > 0 && rule.Base % rule.Divisor == 0 && amount.Whole % rule.Divisor == 0
            : amount.Whole == 0;

    private static string Numerator(RuleSet set, long numerator, int width)
    {
        string digits = numerator.ToString(CultureInfo.InvariantCulture);
        IEnumerable<string> zeros = Enumerable.Repeat(
            set.Spell(new Amount(0)),
            Math.Max(width - digits.Length, 0)
        );
        return string.Join(' ', zeros.Append(set.Spell(new Amount(numerator))));
    }

    private void Append(StringBuilder result, Amount amount)
    {
        if (
            !amount.IsWhole
            && (amount.Whole == 0 ? _belowOne ?? _withFraction : _withFraction) is { } rule
        )
        {
            Append(result, rule, rule.Parts, amount, amount.Whole);
            return;
        }

        int index = Find(amount.Whole);
        if (index >= 0)
        {
            Append(result, _rules[index], _rules[index].Parts, amount, amount.Whole);
        }
    }

    // The last rule whose base value is not above the number. A rule such as "102:" leaves 200 to the one before it.
    private int Find(long number)
    {
        int index = Array.FindLastIndex(_rules, rule => rule.Base <= number);
        return
            index > 0
            && _rules[index].HasRemainder
            && number % _rules[index].Divisor == 0
            && _rules[index].Base % _rules[index].Divisor != 0
            ? index - 1
            : index;
    }

    private void Append(
        StringBuilder result,
        Rule rule,
        RulePart[] parts,
        Amount amount,
        long plural
    )
    {
        foreach (RulePart part in parts)
        {
            switch (part)
            {
                case RuleText text:
                    _ = result.Append(text.Text);
                    break;
                case RuleChoice choice:
                    Append(
                        result,
                        rule,
                        IsRound(rule, amount) ? choice.WhenRound : choice.Otherwise,
                        amount,
                        plural
                    );
                    break;
                case RulePlural word:
                    PluralRules rules = word.IsOrdinal ? _spelling.Ordinals : _spelling.Cardinals;
                    _ = result.Append(
                        word.Forms[rules.Category(new Amount(plural / rule.Divisor))]
                    );
                    break;
                case RuleNumber number:
                    AppendNumber(result, rule, number, amount);
                    break;
            }
        }
    }

    private void AppendNumber(StringBuilder result, Rule rule, RuleNumber number, Amount amount)
    {
        if (rule.Kind == RuleKind.Fraction && number.Of == NumberPart.Remainder)
        {
            AppendFraction(result, number, amount.Fraction);
            return;
        }

        Amount value = (rule.Kind, number.Of) switch
        {
            (_, NumberPart.Same) => amount,
            (RuleKind.Fraction, _) => new Amount(amount.Whole),
            (_, NumberPart.Quotient) => new Amount(amount.Whole / rule.Divisor),
            _ => new Amount(amount.Whole % rule.Divisor),
        };
        if (number.IsDigits)
        {
            _ = result.Append(value.ToText(_spelling.DecimalSign));
        }
        else if (
            number is { IsTriple: true, Of: NumberPart.Remainder, Set: null }
            && rule.Kind == RuleKind.Whole
        )
        {
            Rule previous = _rules[Math.Max(Array.IndexOf(_rules, rule) - 1, 0)];
            Append(result, previous, previous.Parts, value, value.Whole);
        }
        else
        {
            Target(number).Append(result, value);
        }
    }

    private RuleSet Target(RuleNumber number) =>
        number.Set is null ? this : _spelling.Set(number.Set);

    // Digit by digit ("one five"), or by a set of denominators ("fifteen hundredths").
    private void AppendFraction(StringBuilder result, RuleNumber number, string fraction)
    {
        RuleSet set = Target(number);
        if (set._isPrivate && set != this)
        {
            set.AppendDenominator(result, fraction);
            return;
        }

        for (int index = 0; index < fraction.Length; index++)
        {
            if (index > 0 && !number.IsTriple)
            {
                _ = result.Append(' ');
            }

            set.Append(result, new Amount(fraction[index] - '0'));
        }
    }

    private void AppendDenominator(StringBuilder result, string fraction)
    {
        string digits = fraction.TrimEnd('0') is { Length: > 0 } trimmed ? trimmed : "0";
        digits = digits.Length > 15 ? digits[..15] : digits;
        long denominator = (long)Math.Pow(10, digits.Length);
        long numerator = long.Parse(digits, CultureInfo.InvariantCulture);
        int index = Array.FindIndex(_rules, rule => rule.Base >= denominator);
        index = index < 0 ? _rules.Length - 1 : index;
        Rule rule = _rules[index];
        numerator = (long)((Int128)numerator * rule.Base / denominator);

        // The second of two rules for the same denominator is for several of them.
        if (index + 1 < _rules.Length && _rules[index + 1].Base == rule.Base && numerator != 1)
        {
            rule = _rules[index + 1];
        }

        foreach (RulePart part in rule.Parts)
        {
            _ = part switch
            {
                RuleText text => result.Append(text.Text),
                RulePlural word => result.Append(
                    word.Forms[_spelling.Cardinals.Category(new Amount(numerator))]
                ),
                RuleNumber { IsDigits: true } => result.Append(numerator),
                RuleNumber number => result.Append(
                    Numerator(Target(number), numerator, number.IsTriple ? digits.Length : 0)
                ),
                _ => result,
            };
        }
    }
}
