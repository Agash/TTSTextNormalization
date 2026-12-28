namespace TTSTextNormalization.Internal;

/// <summary>Where a word ends, in scripts with and without spaces.</summary>
internal static class Characters
{
    /// <summary>Whether the character is a letter of a script that writes words without spaces between them.</summary>
    internal static bool IsUnspaced(char value) =>
        value
            is (>= '\u0E00' and <= '\u0EFF') // Thai, Lao
                or (>= '\u1000' and <= '\u109F') // Myanmar
                or (>= '\u1100' and <= '\u11FF') // Hangul letters
                or (>= '\u1780' and <= '\u17FF') // Khmer
                or (>= '\u3005' and <= '\u9FFF') // Kana, Hangul letters, Chinese characters
                or (>= '\uAC00' and <= '\uD7FF') // Hangul syllables
                or (>= '\uF900' and <= '\uFAFF');

    /// <summary>Whether the character belongs to the word a number or an abbreviation beside it would be part of.</summary>
    internal static bool JoinsWord(char value) => char.IsLetterOrDigit(value) && !IsUnspaced(value);

    internal static bool JoinsWordAt(ReadOnlySpan<char> text, int index) =>
        (uint)index < (uint)text.Length && JoinsWord(text[index]);
}
