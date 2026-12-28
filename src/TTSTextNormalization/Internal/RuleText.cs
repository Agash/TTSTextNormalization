namespace TTSTextNormalization.Internal;

/// <summary>Words that are always there.</summary>
/// <param name="Text">The words.</param>
internal sealed record RuleText(string Text) : RulePart;
