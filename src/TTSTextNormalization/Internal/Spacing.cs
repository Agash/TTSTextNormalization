using System.Buffers;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>Leaves one space between words, none before punctuation and one after it.</summary>
internal static class Spacing
{
    private static readonly SearchValues<char> _punctuation = SearchValues.Create(".,!?;:");

    internal static string Apply(string text)
    {
        StringBuilder result = new(text.Length);
        bool space = false;
        for (int index = 0; index < text.Length; index++)
        {
            char value = text[index];
            if (char.IsWhiteSpace(value))
            {
                space = result.Length > 0;
                continue;
            }

            if (space && !EndsWord(text, index))
            {
                _ = result.Append(' ');
            }

            space = false;
            _ = result.Append(value);
            if (_punctuation.Contains(value) && StartsNextWord(text, index))
            {
                _ = result.Append(' ');
            }
        }

        return result.ToString();
    }

    // A mark on its own; ":D" and ".5" are words.
    private static bool EndsWord(string text, int index) =>
        _punctuation.Contains(text[index])
        && (
            index + 1 == text.Length
            || char.IsWhiteSpace(text[index + 1])
            || _punctuation.Contains(text[index + 1])
            || text[index] is '!' or '?'
        );

    // "Hello!World", but neither ":D" nor "e.g.".
    private static bool StartsNextWord(string text, int index) =>
        index + 1 < text.Length
        && char.IsLetter(text[index + 1])
        && index > 0
        && char.IsLetterOrDigit(text[index - 1])
        && (text[index] != '.' || (index > 1 && char.IsLetterOrDigit(text[index - 2])));
}
