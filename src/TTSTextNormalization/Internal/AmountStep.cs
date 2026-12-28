using System.Buffers;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>
/// Writes out what is written in digits: money, percentages, ordinals, times of day, versions and plain numbers. A
/// number inside a word or a name ("Item1", "B-52") is left alone.
/// </summary>
internal sealed class AmountStep(
    LanguageData language,
    CurrencyNames? currencies,
    bool speakNumbers
)
{
    private static readonly SearchValues<char> _noSpaceAfter = SearchValues.Create(" ([{\"'#@/-");

    private readonly NumberSpelling? _numbers = speakNumbers ? language.Numbers : null;
    private readonly PluralForms? _percent =
        speakNumbers && language.Value("percent") is { } percent
            ? PluralForms.Parse(percent)
            : null;

    internal string Apply(string text)
    {
        if (!text.AsSpan().ContainsAnyInRange('0', '9'))
        {
            return text;
        }

        StringBuilder result = new(text.Length * 2);
        int copied = 0;
        int index = 0;
        while (index < text.Length)
        {
            if (!char.IsAsciiDigit(text[index]))
            {
                index++;
                continue;
            }

            var number = WrittenNumber.Read(text, index, language);
            if (Say(text, copied, number) is { } said)
            {
                _ = result.Append(text, copied, said.Start - copied);
                AppendWords(result, said.Words, said.End < text.Length ? text[said.End] : ' ');
                copied = said.End;
                index = said.End;
            }
            else
            {
                index = number.End;
            }
        }

        return result.Append(text, copied, text.Length - copied).ToString();
    }

    private static void AppendWords(StringBuilder result, string words, char next)
    {
        // Scripts without spaces between words get none.
        if (words.Length > 0 && Characters.IsUnspaced(words[0]))
        {
            _ = result.Append(words);
        }
        else
        {
            bool isApart = result.Length > 0 && !_noSpaceAfter.Contains(result[^1]);
            _ = result
                .Append(isApart ? " " : "")
                .Append(words)
                .Append(char.IsLetterOrDigit(next) ? " " : "");
        }
    }

    // A minus stands before the number and after a space; "5-10" and "Item-1" have a hyphen.
    private static bool IsMinus(string text, int index, int from) =>
        index >= from
        && text[index] == '-'
        && (index == 0 || char.IsWhiteSpace(text[index - 1]) || text[index - 1] is '(' or '"');

    private static bool IsInName(string text, int start) =>
        Characters.JoinsWordAt(text, start - 1)
        || (
            start > 1
            && text[start - 1] is '-' or '_' or '.'
            && Characters.JoinsWord(text[start - 2])
        );

    private static bool IsFollowedByName(ReadOnlySpan<char> rest) =>
        Characters.JoinsWordAt(rest, 0)
        || (rest is ['-' or '_', var next, ..] && char.IsAsciiDigit(next));

    private static int PercentLength(ReadOnlySpan<char> rest)
    {
        if (rest is ['%' or '٪', ..])
        {
            return 1;
        }

        return rest is [' ' or '\u00A0' or '\u202F', '%' or '٪', ..] ? 2 : 0;
    }

    // The letters that make "1st" an ordinal, with the mark some languages put before them ("1:a", "1.º").
    private static int EndingLength(ReadOnlySpan<char> rest)
    {
        int length = rest is ['.' or ':' or '\'', var letter, ..] && char.IsLetter(letter) ? 1 : 0;
        while (length < rest.Length && length < 12 && char.IsLetter(rest[length]))
        {
            length++;
        }

        return length < rest.Length && char.IsDigit(rest[length]) ? 0 : length;
    }

    // The minutes of "12:30"; a zero in front is said, so that "12:05" is no 125.
    private static string? Minutes(ReadOnlySpan<char> rest, NumberSpelling numbers)
    {
        if (
            rest is not [':', >= '0' and <= '5' and var tens, >= '0' and <= '9' and var ones, ..]
            || rest is [_, _, _, ':' or (>= '0' and <= '9'), ..]
        )
        {
            return null;
        }

        return tens == '0'
            ? $"{numbers.Count(new Amount(0))} {numbers.Count(new Amount(ones - '0'))}"
            : numbers.Count(new Amount(((tens - '0') * 10) + ones - '0'));
    }

    private Spoken? Say(string text, int from, WrittenNumber number)
    {
        if (currencies is not null && SayMoney(text, from, number, currencies) is { } money)
        {
            return money;
        }

        if (_numbers is null || IsInName(text, number.Start))
        {
            return null;
        }

        return number.Amount is { } value
            ? SayNumber(text, from, number, value, _numbers)
            : SayParts(text, number, _numbers);
    }

    private Spoken? SayMoney(string text, int from, WrittenNumber number, CurrencyNames names)
    {
        if (number.Amount is not { } amount)
        {
            return null;
        }

        // "$10 CAD": the code says which dollar.
        (string? symbol, int start) = names.Before(text.AsSpan(from, number.Start - from));
        bool hasSymbol = symbol is not null;
        (string? code, int length) = names.After(text.AsSpan(number.End), codesOnly: hasSymbol);
        int end = number.End + length;
        bool isWhole = hasSymbol
            ? length > 0 || !Characters.JoinsWordAt(text, end)
            : !IsInName(text, number.Start);
        return isWhole && (code ?? symbol) is { } currency
            ? WithSign(
                text,
                from,
                hasSymbol ? from + start : number.Start,
                end,
                names.Say(amount, currency)
            )
            : null;
    }

    private Spoken? SayNumber(
        string text,
        int from,
        WrittenNumber number,
        Amount value,
        NumberSpelling numbers
    )
    {
        ReadOnlySpan<char> rest = text.AsSpan(number.End);
        bool percentBefore = number.Start > from && text[number.Start - 1] == '%';
        int percentAfter = percentBefore ? 0 : PercentLength(rest);
        if (_percent is not null && (percentBefore || percentAfter > 0))
        {
            string words = _percent[language.Plurals.Category(value)]
                .Replace("{0}", numbers.CountOf(value, feminine: false), StringComparison.Ordinal);
            return WithSign(
                text,
                from,
                number.Start - (percentBefore ? 1 : 0),
                number.End + percentAfter,
                words
            );
        }

        if (value.IsWhole)
        {
            int ending = EndingLength(rest);
            if (ending > 0 && numbers.Ordinal(value.Whole, rest[..ending]) is { } ordinal)
            {
                return new Spoken(number.Start, number.End + ending, ordinal);
            }

            if (Minutes(rest, numbers) is { } minutes)
            {
                return new Spoken(
                    number.Start,
                    number.End + 3,
                    $"{numbers.Count(value)} {minutes}"
                );
            }
        }

        if (IsFollowedByName(rest))
        {
            return null;
        }

        // "007" is said digit by digit.
        string said = number.HasLeadingZero
            ? string.Join(
                ' ',
                number.Digits.Select(digit => numbers.Count(new Amount(digit - '0')))
            )
            : numbers.Count(value);
        return WithSign(text, from, number.Start, number.End, said);
    }

    private Spoken? SayParts(string text, WrittenNumber number, NumberSpelling numbers) =>
        number.Parts.Length < 2 || IsFollowedByName(text.AsSpan(number.End))
            ? null
            : new Spoken(
                number.Start,
                number.End,
                string.Join(
                    $" {language.Value("dot") ?? "."} ",
                    number.Parts.Select(part => numbers.Count(new Amount(part)))
                )
            );

    private Spoken WithSign(string text, int from, int start, int end, string words) =>
        IsMinus(text, start - 1, from)
            ? new Spoken(start - 1, end, $"{_numbers?.Minus ?? "-"}{words}")
            : new Spoken(start, end, words);

    private readonly record struct Spoken(int Start, int End, string Words);
}
