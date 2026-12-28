using TTSTextNormalization.Internal;

namespace TTSTextNormalization;

/// <summary>
/// Turns written text into text a speech engine reads well: links, emojis, money, numbers and chat abbreviations become
/// words of the language, and shouted punctuation and stretched letters are cut. Safe to use from several threads.
/// </summary>
public sealed class TextNormalizer : ITextNormalizer
{
    private readonly TextNormalizationOptions _options;
    private readonly LanguageData _language;
    private readonly AbbreviationStep? _abbreviations;
    private readonly AmountStep? _amounts;
    private readonly EmojiStep? _emojis;
    private readonly string? _link;

    /// <summary>Initializes a new instance of the <see cref="TextNormalizer"/> class for English with everything on.</summary>
    public TextNormalizer()
        : this(new TextNormalizationOptions()) { }

    /// <summary>Initializes a new instance of the <see cref="TextNormalizer"/> class.</summary>
    /// <param name="options">The language and what to change.</param>
    public TextNormalizer(TextNormalizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        var tag = LanguageTag.Resolve(options.Language);
        _language = LanguageData.Load(tag.Data);
        _link = options.ReplaceLinks ? options.LinkText ?? _language.Value("link") ?? "link" : null;
        _emojis = options.SpeakEmojis ? new EmojiStep(_language, options) : null;
        _amounts =
            options.SpeakCurrencies || options.SpeakNumbers
                ? new AmountStep(
                    _language,
                    options.SpeakCurrencies ? new CurrencyNames(_language, tag.Region) : null,
                    options.SpeakNumbers
                )
                : null;
        _abbreviations = options.ExpandAbbreviations
            ? new AbbreviationStep(_language, options)
            : null;
    }

    /// <summary>Gets the languages with emoji names, currencies and numbers, as BCP 47 tags.</summary>
    public static IReadOnlyCollection<string> Languages => LanguageData.Languages;

    /// <inheritdoc/>
    public string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string result = CharacterCleanup.Apply(_options.Before?.Invoke(text) ?? text);
        if (_link is not null)
        {
            result = LinkStep.Apply(result, _link);
        }

        result = _emojis?.Apply(result) ?? result;
        result = _amounts?.Apply(result) ?? result;
        result = _abbreviations?.Apply(result) ?? result;
        if (_options.CollapsePunctuation || _options.CollapseLetters)
        {
            result = RepetitionStep.Apply(
                result,
                _options.CollapsePunctuation,
                _options.CollapseLetters
            );
        }

        return Spacing.Apply(_options.After?.Invoke(result) ?? result);
    }
}
