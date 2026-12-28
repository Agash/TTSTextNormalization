using System.Globalization;

namespace TTSTextNormalization.Internal;

/// <summary>A number as it was written: without its sign, and with every digit of its fraction.</summary>
/// <param name="Whole">The digits before the decimal sign.</param>
/// <param name="Fraction">The digits after it.</param>
internal readonly record struct Amount(long Whole, string Fraction = "")
{
    internal string TrimmedFraction => Fraction.TrimEnd('0');

    internal bool IsWhole => Fraction.Length == 0;

    internal string ToText(char decimalSign) =>
        Whole.ToString(CultureInfo.InvariantCulture) + (IsWhole ? "" : decimalSign + Fraction);
}
