namespace TTSTextNormalization.Internal;

/// <summary>A word that agrees with the number: <c>$(cardinal,one{million}other{millions})$</c>.</summary>
/// <param name="IsOrdinal">Whether the category is the one of an ordinal.</param>
/// <param name="Forms">The word's forms.</param>
internal sealed record RulePlural(bool IsOrdinal, PluralForms Forms) : RulePart;
