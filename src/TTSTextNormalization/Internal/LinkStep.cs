using System.Buffers;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>Replaces web addresses, with or without a scheme, with a word.</summary>
internal static class LinkStep
{
    private static readonly SearchValues<char> _ends = SearchValues.Create(" <>\"()");
    private static readonly SearchValues<char> _marks = SearchValues.Create(".,!?;:'*_");

    internal static string Apply(string text, string link)
    {
        if (
            !text.Contains('.', StringComparison.Ordinal)
            && !text.Contains("://", StringComparison.Ordinal)
        )
        {
            return text;
        }

        StringBuilder result = new(text.Length);
        ReadOnlySpan<char> rest = text;
        while (!rest.IsEmpty)
        {
            int end = rest.IndexOfAny(_ends);
            ReadOnlySpan<char> word = end < 0 ? rest : rest[..end];
            int start = StartOf(word);
            if (start >= 0)
            {
                ReadOnlySpan<char> address = word[start..].TrimEnd(_marks);
                _ = result.Append(word[..start]).Append(' ').Append(link).Append(' ');
                _ = result.Append(word[(start + address.Length)..]);
            }
            else
            {
                _ = result.Append(word);
            }

            if (end < 0)
            {
                break;
            }

            _ = result.Append(rest[end]);
            rest = rest[(end + 1)..];
        }

        return result.ToString();
    }

    private static ReadOnlySpan<char> TrimEnd(
        this ReadOnlySpan<char> text,
        SearchValues<char> values
    ) => text[..(text.LastIndexOfAnyExcept(values) + 1)];

    private static int StartOf(ReadOnlySpan<char> word)
    {
        foreach (string start in (ReadOnlySpan<string>)["https://", "http://", "www."])
        {
            int index = word.IndexOf(start, StringComparison.OrdinalIgnoreCase);
            if (
                index >= 0
                && word.Length > index + start.Length
                && char.IsLetterOrDigit(word[index + start.Length])
                && (
                    index == 0 || (!Characters.JoinsWord(word[index - 1]) && word[index - 1] != '@')
                )
            )
            {
                return index;
            }
        }

        return IsAddressWithPath(word) ? 0 : -1;
    }

    // twitch.tv/name: names divided by dots, the last of letters only, then a slash.
    private static bool IsAddressWithPath(ReadOnlySpan<char> word)
    {
        int slash = word.IndexOf('/');
        int dot = slash < 0 ? -1 : word[..slash].LastIndexOf('.');
        if (dot <= 0 || slash - dot < 3)
        {
            return false;
        }

        foreach (char value in word[..slash])
        {
            if (!char.IsAsciiLetterOrDigit(value) && value is not ('.' or '-'))
            {
                return false;
            }
        }

        return !word[(dot + 1)..slash].ContainsAnyExceptInRange('A', 'z')
            && char.IsAsciiLetterOrDigit(word[0]);
    }
}
