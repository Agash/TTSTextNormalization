using System.Collections.Frozen;

namespace TTSTextNormalization.Internal;

/// <summary>What a language tag asks for: the data to use, and the region whose money is meant.</summary>
/// <param name="Data">The name of the language's data, or the tag's language when there is none.</param>
/// <param name="Region">The two letters or three digits of the region, or an empty text.</param>
internal readonly record struct LanguageTag(string Data, string Region)
{
    private static readonly Dictionary<string, string> _likelyRegions =
    [
        with(StringComparer.OrdinalIgnoreCase),
    ];
    private static readonly Dictionary<string, string> _variants =
    [
        with(StringComparer.OrdinalIgnoreCase),
    ];
    private static readonly FrozenDictionary<string, string> _names = ReadNames();

    internal static LanguageTag Resolve(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        string[] parts = tag.Replace('_', '-').Split('-');
        string language = parts[0] switch
        {
            var norwegian when norwegian.Equals("nb", StringComparison.OrdinalIgnoreCase) => "no",
            var filipino when filipino.Equals("tl", StringComparison.OrdinalIgnoreCase) => "fil",
            _ => parts[0],
        };
        string script = parts.Skip(1).FirstOrDefault(static part => part.Length == 4) ?? "";
        string region = parts
            .Skip(1)
            .FirstOrDefault(static part =>
                part.Length == 2 || (part.Length == 3 && part.All(char.IsAsciiDigit))
            )
            ?.ToUpperInvariant()
            ?? "";
        string data = _names.GetValueOrDefault($"{language}-{script}")
            ?? _names.GetValueOrDefault($"{language}-{region}")
            ?? (script.Length == 0 ? _variants.GetValueOrDefault($"{language}-{region}") : null)
            ?? _names.GetValueOrDefault(language, language);
        if (region.Length != 2)
        {
            region = _likelyRegions.GetValueOrDefault(data)
                ?? _likelyRegions.GetValueOrDefault(language, "");
        }

        return new LanguageTag(data, region);
    }

    private static FrozenDictionary<string, string> ReadNames()
    {
        foreach (string[] line in LanguageFile.Read("shared"))
        {
            switch (line)
            {
                case ["l", var language, var region]:
                    _likelyRegions[language] = region;
                    break;
                case ["t", var tag, var data]:
                    _variants[tag] = data;
                    break;
            }
        }

        return LanguageData.Languages.ToFrozenDictionary(
            static name => name,
            StringComparer.OrdinalIgnoreCase
        );
    }
}
