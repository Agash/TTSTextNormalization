using System.Collections.Frozen;

namespace TTSTextNormalization.Internal;

/// <summary>A word in the form each plural category takes: "one=euro;other=euros".</summary>
internal sealed class PluralForms
{
    private readonly FrozenDictionary<string, string> _forms;
    private readonly string _other;

    private PluralForms(FrozenDictionary<string, string> forms)
    {
        _forms = forms;
        _other = forms.GetValueOrDefault(PluralRules.Other) ?? forms.Values.FirstOrDefault("");
    }

    internal string this[string category] => _forms.GetValueOrDefault(category, _other);

    internal static PluralForms Parse(string text) =>
        new(
            text.Split(';')
                .Select(static form => form.Split('=', 2))
                .ToFrozenDictionary(
                    static form => form[0],
                    static form => form[1],
                    StringComparer.Ordinal
                )
        );
}
