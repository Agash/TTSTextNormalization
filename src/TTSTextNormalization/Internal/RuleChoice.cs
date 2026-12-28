namespace TTSTextNormalization.Internal;

/// <summary>What differs between a round number and the ones after it: <c>[otherwise|when round]</c>.</summary>
/// <param name="Otherwise">Written when something is left over.</param>
/// <param name="WhenRound">Written when nothing is.</param>
internal sealed record RuleChoice(RulePart[] Otherwise, RulePart[] WhenRound) : RulePart;
