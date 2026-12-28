using System.Collections.Frozen;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>Replaces abbreviations that stand alone, or before punctuation, with what they stand for.</summary>
internal sealed class AbbreviationStep
{
    private readonly FrozenDictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> _words;
    private readonly int _longest;

    internal AbbreviationStep(LanguageData language, TextNormalizationOptions options)
    {
        Dictionary<string, string> words = [with(StringComparer.OrdinalIgnoreCase)];
        if (options.UseBuiltInAbbreviations)
        {
            foreach ((string key, string value) in language.Abbreviations)
            {
                words[key] = value;
            }
        }

        foreach ((string key, string value) in options.Abbreviations)
        {
            words[key] = value;
        }

        _longest = words.Count == 0 ? 0 : words.Keys.Max(static key => key.Length);
        _words = words
            .ToFrozenDictionary(StringComparer.OrdinalIgnoreCase)
            .GetAlternateLookup<ReadOnlySpan<char>>();
    }

    internal string Apply(string text)
    {
        if (_longest == 0)
        {
            return text;
        }

        StringBuilder result = new(text.Length);
        for (int index = 0; index < text.Length; )
        {
            int end = WordEnd(text, index);
            if (end == index)
            {
                _ = result.Append(text[index++]);
                continue;
            }

            ReadOnlySpan<char> word = text.AsSpan(index, end - index);
            if (
                word.Length <= _longest
                && !IsHyphenated(text, index, end)
                && _words.TryGetValue(word, out string? meaning)
            )
            {
                _ = result.Append(' ').Append(meaning).Append(' ');
            }
            else
            {
                _ = result.Append(word);
            }

            index = end;
        }

        return result.ToString();
    }

    // What a word of the dictionary may be made of: letters and digits, and marks between or after them ("w/").
    private static int WordEnd(string text, int start)
    {
        if (!char.IsLetterOrDigit(text[start]))
        {
            return start;
        }

        bool unspaced = Characters.IsUnspaced(text[start]);
        int end = start + 1;
        while (
            end < text.Length
            && (
                char.IsLetterOrDigit(text[end])
                    ? Characters.IsUnspaced(text[end]) == unspaced
                    : text[end] is '\'' or '/' or '&' && Characters.JoinsWordAt(text, end + 1)
            )
        )
        {
            end++;
        }

        return end;
    }

    private static bool IsHyphenated(string text, int start, int end) =>
        (start > 1 && text[start - 1] == '-' && Characters.JoinsWord(text[start - 2]))
        || (end < text.Length && text[end] == '-' && Characters.JoinsWordAt(text, end + 1));
}
