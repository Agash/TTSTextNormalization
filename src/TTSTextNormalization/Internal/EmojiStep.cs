using System.Globalization;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>Replaces emojis with their names. A skin tone is left out.</summary>
internal sealed class EmojiStep(LanguageData language, TextNormalizationOptions options)
{
    private const char TextStyle = '\uFE0E';
    private const char EmojiStyle = '\uFE0F';
    private const char SkinToneStart = '\uD83C';
    private const char KeyCap = '\u20E3';

    internal string Apply(string text)
    {
        if (text.AsSpan().IndexOfAnyInRange('\u00A9', '\uFFFF') < 0)
        {
            return text;
        }

        StringBuilder result = new(text.Length);
        string? last = null;
        for (int index = 0; index < text.Length; )
        {
            int length = StringInfo.GetNextTextElementLength(text, index);
            ReadOnlySpan<char> element = text.AsSpan(index, length);
            index += length;
            if (Name(element) is { } name)
            {
                if (!options.CollapseEmojis || name != last)
                {
                    Append(result, name);
                }

                last = name;
                continue;
            }

            if (!element.IsWhiteSpace())
            {
                last = null;
            }

            _ = result.Append(element);
        }

        return result.ToString();
    }

    private void Append(StringBuilder result, string name)
    {
        _ = result.Append(' ');
        if (options.EmojiPrefix.Length > 0)
        {
            _ = result.Append(options.EmojiPrefix).Append(' ');
        }

        _ = result.Append(name).Append(' ');
        if (options.EmojiSuffix.Length > 0)
        {
            _ = result.Append(options.EmojiSuffix).Append(' ');
        }
    }

    private string? Name(ReadOnlySpan<char> element)
    {
        // A letter, or a sign such as © and ™ that is part of the text.
        if (
            element is [< '\u2030' or '™']
            || (char.IsLetterOrDigit(element[0]) && !element.Contains(KeyCap))
        )
        {
            return null;
        }

        Span<char> key =
            element.Length <= 64 ? stackalloc char[element.Length] : new char[element.Length];
        int length = 0;
        for (int index = 0; index < element.Length; index++)
        {
            if (element[index] is TextStyle or EmojiStyle)
            {
                continue;
            }

            if (
                index > 0
                && element[index] == SkinToneStart
                && index + 1 < element.Length
                && element[index + 1] is >= '\uDFFB' and <= '\uDFFF'
            )
            {
                index++;
                continue;
            }

            key[length++] = element[index];
        }

        return language.Emoji(key[..length]);
    }
}
