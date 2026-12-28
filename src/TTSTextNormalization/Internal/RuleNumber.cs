namespace TTSTextNormalization.Internal;

/// <summary>A part of the number, spelled in its place.</summary>
/// <param name="Of">Which part.</param>
/// <param name="Set">The rules that spell it, or <see langword="null"/> for the set the rule is in.</param>
/// <param name="IsDigits">Whether it stays in digits.</param>
/// <param name="IsTriple">
/// Whether it is written with a third sign. Left over: the rule before this one spells it, or the digits of a fraction
/// are joined. Quotient: the zeros in front of a fraction's digits are spelled too.
/// </param>
internal sealed record RuleNumber(NumberPart Of, string? Set, bool IsDigits, bool IsTriple)
    : RulePart;
