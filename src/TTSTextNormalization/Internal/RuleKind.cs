namespace TTSTextNormalization.Internal;

/// <summary>The numbers a spelling rule is for.</summary>
internal enum RuleKind
{
    /// <summary>Whole numbers from a base value on.</summary>
    Whole,

    /// <summary>Numbers with a fraction.</summary>
    Fraction,

    /// <summary>Negative numbers.</summary>
    Negative,
}
