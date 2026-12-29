using System.Globalization;

namespace TTSTextNormalization.Internal;

/// <summary>A number as it stands in a text: "1,234.50" in English, "1.234,50" in German, "1.2.3" as a version.</summary>
/// <param name="Start">Where it starts.</param>
/// <param name="End">Where it ends.</param>
/// <param name="Amount">Its value, or <see langword="null"/> for a version and for more digits than can be said.</param>
/// <param name="Digits">The digits of a whole number.</param>
/// <param name="Parts">The numbers of a version.</param>
internal readonly record struct WrittenNumber(
    int Start,
    int End,
    Amount? Amount,
    string Digits,
    long[] Parts
)
{
    private const int MostDigits = 18;

    internal bool HasLeadingZero => Digits is ['0', _, ..];

    internal static WrittenNumber Read(string text, int start, LanguageData language)
    {
        List<string> parts = [];
        List<char> signs = [];
        int index = start;
        while (true)
        {
            int end = index;
            while (end < text.Length && char.IsAsciiDigit(text[end]))
            {
                end++;
            }

            parts.Add(text[index..end]);
            index = end;
            if (
                index + 1 >= text.Length
                || !IsSign(text[index], language.GroupSign)
                || !char.IsAsciiDigit(text[index + 1])
            )
            {
                break;
            }

            signs.Add(text[index++]);
        }

        // The 2 of "1,2,3": the list goes on.
        if (start > 1 && text[start - 1] is '.' or ',' && char.IsAsciiDigit(text[start - 2]))
        {
            return Whole(start, parts[0]);
        }

        // The longest number that makes sense: "1,2,3" is a list.
        for (int count = parts.Count; count > 1; count--)
        {
            if (
                Interpret(start, index, parts[..count], signs[..(count - 1)], language)
                    is { } number
                && !(count < parts.Count && signs[count - 1] is '.' or ',')
            )
            {
                return number;
            }

            index -= parts[count - 1].Length + 1;
        }

        return Whole(start, parts[0]);
    }

    private static WrittenNumber? Interpret(
        int start,
        int end,
        List<string> parts,
        List<char> signs,
        LanguageData language
    )
    {
        bool hasFraction = signs[^1] is '.' or ',' or '٫' && IsFraction(parts, signs, language);
        int groups = hasFraction ? parts.Count - 1 : parts.Count;
        if (AreGroups(parts, signs, groups))
        {
            string digits = string.Concat(parts.Take(groups));
            return digits.Length > MostDigits
                ? new WrittenNumber(start, end, Amount: null, "", [])
                : new WrittenNumber(
                    start,
                    end,
                    new Amount(Number(digits), hasFraction ? parts[^1] : ""),
                    "",
                    []
                );
        }

        return
            signs.Count > 1
            && signs.TrueForAll(static sign => sign == '.')
            && parts.TrueForAll(static part => part.Length <= MostDigits)
            ? new WrittenNumber(start, end, Amount: null, "", [.. parts.Select(Number)])
            : null;
    }

    private static WrittenNumber Whole(int start, string digits) =>
        new(
            start,
            start + digits.Length,
            digits.Length > MostDigits ? null : new Amount(Number(digits)),
            digits,
            []
        );

    // Whether the last sign is the decimal one. Between two, the last; of one, the language's own, or the one that three
    // digits do not follow.
    private static bool IsFraction(List<string> parts, List<char> signs, LanguageData language) =>
        signs.Count == 1
            ? signs[0] == language.DecimalSign
                || signs[0] == '٫'
                || parts[1].Length != 3
                || parts[0].Length > 3
                || parts[0] is ['0', ..]
            : signs[^1] != signs[0];

    // Thousands: three digits each after the first, or two in India's lakhs and crores.
    private static bool AreGroups(List<string> parts, List<char> signs, int count)
    {
        if (count == 1)
        {
            return true;
        }

        for (int index = 1; index < count; index++)
        {
            bool isLast = index == count - 1;
            if (
                signs[index - 1] != signs[0]
                || (
                    parts[index].Length != 3
                    && (isLast || parts[index].Length != 2 || signs[0] != ',')
                )
            )
            {
                return false;
            }
        }

        return parts[0].Length <= 3;
    }

    private static bool IsSign(char value, char group) =>
        value is '.' or ',' or '٫' or '٬' or '\'' or '\u00A0' or '\u202F'
        || (value == ' ' && char.IsWhiteSpace(group))
        || value == group;

    // Of digits that were found first: their count tells thousands from fractions and versions, and a partial parse
    // (INumberBase.TryParsePartial) would give the value without it.
    private static long Number(string digits) => long.Parse(digits, CultureInfo.InvariantCulture);
}
