using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>
/// Takes out what is not written to be read, and gives letters in a fancy style, digits of any script and typographic marks their plain form.
/// </summary>
internal static class CharacterCleanup
{
    private const int FirstStyledLetter = 0x1D400;
    private const int LastStyledLetter = 0x1D6A3;
    private const int FirstStyledDigit = 0x1D7CE;
    private const int LastStyledDigit = 0x1D7FF;

    internal static string Apply(string text)
    {
        if (!text.AsSpan().ContainsAnyExceptInRange(' ', '~'))
        {
            return text;
        }

        StringBuilder result = new(text.Length);
        // Half a surrogate pair comes out as U+FFFD, which is dropped, so the text needs no check before.
        foreach (Rune rune in text.EnumerateRunes())
        {
            Append(result, rune);
        }

        return result.ToString();
    }

    private static void Append(StringBuilder result, Rune rune)
    {
        switch (rune.Value)
        {
            case '\t' or '\n' or '\r':
                _ = result.Append(' ');
                break;

            // Controls, byte order mark, zero-width space and marks for the writing direction. The zero-width joiners
            // stay: emojis, Persian and the Indian scripts are written with them.
            case < ' '
            or (>= 0x7F and <= 0x9F)
            or 0xAD
            or 0x200B
            or 0x200E
            or 0x200F
            or (>= 0x202A and <= 0x202E)
            or (>= 0x2060 and <= 0x2069)
            or 0xFEFF
            or 0xFFFD:
                break;
            case '“' or '”' or '„' or '«' or '»':
                _ = result.Append('"');
                break;
            case '‘' or '’' or '‚' or '‹' or '›':
                _ = result.Append('\'');
                break;
            case '…':
                _ = result.Append("...");
                break;
            case '—' or '–' or '−':
                _ = result.Append('-');
                break;
            case '￡':
                _ = result.Append('£');
                break;
            case '￥':
                _ = result.Append('¥');
                break;
            case '￦':
                _ = result.Append('₩');
                break;
            case >= '！' and <= '～':
                _ = result.Append((char)(rune.Value - '！' + '!'));
                break;
            case >= FirstStyledLetter and <= LastStyledLetter:
                int letter = (rune.Value - FirstStyledLetter) % 52;
                _ = result.Append((char)(letter < 26 ? 'A' + letter : 'a' + letter - 26));
                break;
            case >= FirstStyledDigit and <= LastStyledDigit:
                _ = result.Append((char)('0' + ((rune.Value - FirstStyledDigit) % 10)));
                break;
            case > 0x7F when Rune.IsDigit(rune):
                _ = result.Append((char)('0' + (int)Rune.GetNumericValue(rune)));
                break;
            default:
                Span<char> characters = stackalloc char[2];
                _ = result.Append(characters[..rune.EncodeToUtf16(characters)]);
                break;
        }
    }
}
