namespace TTSTextNormalization;

/// <summary>Turns written text into text a speech engine reads well.</summary>
public interface ITextNormalizer
{
    /// <summary>Writes out what a speech engine would skip, spell or mispronounce.</summary>
    /// <param name="text">The text as it was written, a chat message for example.</param>
    /// <returns>The text to speak; empty when nothing is left to say.</returns>
    string Normalize(string text);
}
