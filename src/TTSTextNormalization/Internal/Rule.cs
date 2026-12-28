using System.Globalization;

namespace TTSTextNormalization.Internal;

/// <summary>One number spelling rule.</summary>
/// <param name="Kind">The numbers it is for.</param>
/// <param name="Base">The first number it is for.</param>
/// <param name="Divisor">The largest power of the rule's radix that is not above the base value.</param>
/// <param name="Parts">What it writes.</param>
internal sealed record Rule(RuleKind Kind, long Base, long Divisor, RulePart[] Parts)
{
    /// <summary>Gets a value indicating whether the rule spells what is left over.</summary>
    internal bool HasRemainder { get; } =
        Parts.Any(static part =>
            part is RuleNumber { Of: NumberPart.Remainder }
            || (
                part is RuleChoice choice
                && choice.Otherwise.Any(static inner =>
                    inner is RuleNumber { Of: NumberPart.Remainder }
                )
            )
        );

    /// <summary>Reads a rule from its key ("1100/100") and what it writes.</summary>
    internal static Rule Parse(string key, string body)
    {
        // An apostrophe keeps the spaces after it.
        string text = body.TrimStart();
        RulePart[] parts = ParseParts(text is ['\'', ..] ? text[1..] : text);
        if (!char.IsAsciiDigit(key[0]) || key == "0.x")
        {
            return new Rule(key == "-x" ? RuleKind.Negative : RuleKind.Fraction, 0, 1, parts);
        }

        string[] numbers = key.TrimEnd('>').Split('/');
        long first = long.Parse(numbers[0], CultureInfo.InvariantCulture);
        long radix = numbers.Length > 1 ? long.Parse(numbers[1], CultureInfo.InvariantCulture) : 10;
        long divisor = 1;
        while (radix > 1 && divisor <= first / radix)
        {
            divisor *= radix;
        }

        for (int lower = key.Length - key.TrimEnd('>').Length; lower > 0 && divisor > 1; lower--)
        {
            divisor /= radix;
        }

        return new Rule(RuleKind.Whole, first, divisor, parts);
    }

    private static RulePart[] ParseParts(string text)
    {
        List<RulePart> parts = [];
        int index = 0;
        while (index < text.Length)
        {
            (RulePart part, index) = text[index] switch
            {
                '[' => ParseChoice(text, index),
                '$' when text.AsSpan(index).StartsWith("$(") => ParsePlural(text, index),
                '<' or '>' or '=' => ParseNumber(text, index),
                _ => ParseText(text, index),
            };
            parts.Add(part);
        }

        return [.. parts];
    }

    private static (RulePart Part, int End) ParseText(string text, int start)
    {
        int end = text.AsSpan(start + 1).IndexOfAny("[<>=$");
        end = end < 0 ? text.Length : start + 1 + end;
        return (new RuleText(text[start..end]), end);
    }

    private static (RulePart Part, int End) ParseChoice(string text, int start)
    {
        int end = start + text.AsSpan(start).IndexOf(']');
        string[] sides = text[(start + 1)..end].Split('|');
        return (
            new RuleChoice(ParseParts(sides[0]), sides.Length > 1 ? ParseParts(sides[1]) : []),
            end + 1
        );
    }

    private static (RulePart Part, int End) ParsePlural(string text, int start)
    {
        int end = text.IndexOf(")$", start, StringComparison.Ordinal);
        string content = text[(start + 2)..end];
        int comma = content.IndexOf(',', StringComparison.Ordinal);
        string forms = content[(comma + 1)..]
            .TrimEnd('}')
            .Replace("}", ";", StringComparison.Ordinal)
            .Replace("{", "=", StringComparison.Ordinal);
        return (
            new RulePlural(
                content.StartsWith("ordinal", StringComparison.Ordinal),
                PluralForms.Parse(forms)
            ),
            end + 2
        );
    }

    private static (RulePart Part, int End) ParseNumber(string text, int start)
    {
        char sign = text[start];
        int length = text.AsSpan(start + 1).IndexOf(sign);
        if (length < 0)
        {
            return ParseText(text, start);
        }

        int close = start + 1 + length;
        string name = text[(start + 1)..close];
        int end = close + 1;
        bool isTriple =
            sign != '='
            && end < text.Length
            && text[end] == sign
            && (end + 1 == text.Length || text[end + 1] != '%');
        NumberPart part = sign switch
        {
            '<' => NumberPart.Quotient,
            '>' => NumberPart.Remainder,
            _ => NumberPart.Same,
        };
        bool isSet = name is ['%', ..];
        return (
            new RuleNumber(part, isSet ? name : null, name.Length > 0 && !isSet, isTriple),
            isTriple ? end + 1 : end
        );
    }
}
