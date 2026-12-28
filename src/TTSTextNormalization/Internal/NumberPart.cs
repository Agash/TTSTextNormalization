namespace TTSTextNormalization.Internal;

/// <summary>The part of a number that a spelling rule puts in a place.</summary>
internal enum NumberPart
{
    /// <summary>The number itself (<c>=…=</c>).</summary>
    Same,

    /// <summary>How often the rule's divisor fits in it (<c>&lt;…&lt;</c>), or the whole part of a number with a fraction.</summary>
    Quotient,

    /// <summary>What is left over (<c>&gt;…&gt;</c>), or the fraction.</summary>
    Remainder,
}
