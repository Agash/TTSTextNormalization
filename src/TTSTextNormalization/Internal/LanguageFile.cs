using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Text;

namespace TTSTextNormalization.Internal;

/// <summary>The data files in the assembly, written by <c>scripts/update-language-data.cs</c>.</summary>
internal static class LanguageFile
{
    private const string Extension = ".br";

    internal static IEnumerable<string> Names =>
        typeof(LanguageFile)
            .Assembly.GetManifestResourceNames()
            .Where(static name => name.EndsWith(Extension, StringComparison.Ordinal))
            .Select(static name => name[..^Extension.Length]);

    /// <summary>Reads the lines of a file, each split into its fields.</summary>
    [SuppressMessage(
        "Design",
        "MA0045:Do not use blocking calls in a sync method (need to make calling method async)",
        Justification = "The file is in the assembly, in memory: nothing is waited for."
    )]
    internal static IEnumerable<string[]> Read(string name)
    {
        using Stream? packed = typeof(LanguageFile).Assembly.GetManifestResourceStream(
            name + Extension
        );
        if (packed is null)
        {
            yield break;
        }

        using BrotliStream brotli = new(packed, CompressionMode.Decompress);
        using StreamReader reader = new(brotli, Encoding.UTF8);
        while (reader.ReadLine() is { } line)
        {
            yield return line.Split('\t');
        }
    }
}
