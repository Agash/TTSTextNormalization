using System.Buffers;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>Cuts repeated punctuation to one mark and stretched letters to two.</summary>
internal static class RepetitionStep
{
    private static readonly SearchValues<char> _punctuation = SearchValues.Create("!?.,;:~、。・");

    internal static string Apply(string text, bool punctuation, bool letters)
    {
        StringBuilder result = new(text.Length);
        for (int index = 0; index < text.Length; )
        {
            int end = index + 1;
            while (end < text.Length && Same(text[index], text[end]))
            {
                end++;
            }

            char value = text[index];
            int count = end - index;
            if (punctuation && _punctuation.Contains(value))
            {
                _ = result.Append(value);
            }
            else if (
                letters
                && count > 2
                && (char.IsLetter(value) || value == 'ー')
                && !IsThreeLetterWord(text, index, end)
            )
            {
                _ = result.Append(value, 2);
            }
            else
            {
                _ = result.Append(text, index, count);
            }

            index = end;
        }

        return result.ToString();
    }

    private static bool Same(char first, char other) =>
        first == other || char.ToUpperInvariant(first) == char.ToUpperInvariant(other);

    private static bool IsThreeLetterWord(string text, int start, int end) =>
        end - start == 3
        && text.AsSpan(start, 3) is "III" or "www"
        && (start == 0 || !char.IsLetterOrDigit(text[start - 1]))
        && (end == text.Length || !char.IsLetterOrDigit(text[end]));
}
