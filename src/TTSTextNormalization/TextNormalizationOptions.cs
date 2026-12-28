using System.Collections.Frozen;

namespace TTSTextNormalization;

/// <summary>What <see cref="TextNormalizer"/> changes, and the language it writes in. Everything is on by default.</summary>
public sealed record TextNormalizationOptions
{
    /// <summary>
    /// Gets the language of the text as a BCP 47 tag: <c>en</c>, <c>de-CH</c>, <c>pt-BR</c>. The region decides the
    /// currency a shared symbol stands for: <c>$</c> is the Canadian dollar in <c>en-CA</c>. In a language the library
    /// has no data for (see <see cref="TextNormalizer.Languages"/>), only what needs no words is done.
    /// </summary>
    public string Language { get; init; } = "en";

    /// <summary>Gets a value indicating whether a web address is replaced with <see cref="LinkText"/>.</summary>
    public bool ReplaceLinks { get; init; } = true;

    /// <summary>Gets what is said for a web address; the language's word for a link when it is <see langword="null"/>.</summary>
    public string? LinkText { get; init; }

    /// <summary>Gets a value indicating whether an emoji is replaced with its name.</summary>
    public bool SpeakEmojis { get; init; } = true;

    /// <summary>Gets a word said before each emoji's name, "emoji" for example.</summary>
    public string EmojiPrefix { get; init; } = "";

    /// <summary>Gets a word said after each emoji's name.</summary>
    public string EmojiSuffix { get; init; } = "";

    /// <summary>Gets a value indicating whether the same emoji several times in a row is said once.</summary>
    public bool CollapseEmojis { get; init; } = true;

    /// <summary>Gets a value indicating whether an amount of money is written out: "$5.50" as "five US dollars fifty cents".</summary>
    public bool SpeakCurrencies { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether numbers, percentages, ordinals, times of day and versions are written out. A
    /// language without number spelling rules keeps the digits.
    /// </summary>
    public bool SpeakNumbers { get; init; } = true;

    /// <summary>Gets a value indicating whether a chat abbreviation is replaced with what it stands for.</summary>
    public bool ExpandAbbreviations { get; init; } = true;

    /// <summary>
    /// Gets abbreviations of your own, whatever their case. One that the language already has is said your way.
    /// </summary>
    public IReadOnlyDictionary<string, string> Abbreviations { get; init; } =
        FrozenDictionary<string, string>.Empty;

    /// <summary>Gets a value indicating whether the language's own abbreviations are used besides <see cref="Abbreviations"/>.</summary>
    public bool UseBuiltInAbbreviations { get; init; } = true;

    /// <summary>Gets a value indicating whether a repeated punctuation mark is written once: "what???" as "what?".</summary>
    public bool CollapsePunctuation { get; init; } = true;

    /// <summary>Gets a value indicating whether a letter is written at most twice in a row: "soooo" as "soo".</summary>
    public bool CollapseLetters { get; init; } = true;

    /// <summary>Gets a step of your own that runs on the original text, before everything else.</summary>
    public Func<string, string>? Before { get; init; }

    /// <summary>Gets a step of your own that runs after everything else; only spaces are tidied afterwards.</summary>
    public Func<string, string>? After { get; init; }
}
