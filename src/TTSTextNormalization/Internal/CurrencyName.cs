namespace TTSTextNormalization.Internal;

/// <summary>A currency in one language.</summary>
/// <param name="Symbol">The symbol that means this currency alone, or an empty text.</param>
/// <param name="ShortSymbol">The symbol it shares with others, or an empty text.</param>
/// <param name="Names">What the currency is called after an amount.</param>
internal sealed record CurrencyName(string Symbol, string ShortSymbol, PluralForms Names);
