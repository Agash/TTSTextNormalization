// Writes src/TTSTextNormalization/Data from Unicode's CLDR and data/words.txt:
//   dotnet run scripts/update-language-data.cs [CLDR version]
//
// Each language is a Brotli-compressed list of tab-separated lines; the first field says what a line is:
//   e  emoji, name                      c  currency, symbol, short symbol, names by plural category
//   r  rule set, number spelling rules  p  plural category, rule        o  ordinal category, rule
//   n  separator or pattern, value      a  abbreviation, words          m  currency, names of its hundredth
//   f  currencies counted in the feminine
// A regional variant (pt-PT, zh-Hant) has only the lines that differ from its language, and nn those that differ from no.
#:property ManagePackageVersionsCentrally=false
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1812;CA1852

using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

const string EmojiList = "https://unicode.org/Public/emoji/latest/emoji-test.txt";
string version = args is [var given] ? given : "49.1.0";
string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, ".."));
string output = Path.Combine(root, "src", "TTSTextNormalization", "Data");
string[] variants =
[
    "de-CH",
    "en-IN",
    "es-419",
    "fa-AF",
    "fr-BE",
    "fr-CH",
    "pt-PT",
    "sr-Latn",
    "yue-Hans",
    "zh-Hant",
];
using HttpClient http = new();
http.DefaultRequestHeaders.UserAgent.ParseAdd("update-language-data");

string[] emojis = Emojis(await http.GetStringAsync(EmojiList));
JsonNode coverage = (await Json("cldr-core", "coverageLevels.json"))!["effectiveCoverageLevels"]!;
JsonNode supplemental = (await Json("cldr-core", "supplemental/currencyData.json"))![
    "supplemental"
]!["currencyData"]!;
JsonNode likely = (await Json("cldr-core", "supplemental/likelySubtags.json"))!["supplemental"]![
    "likelySubtags"
]!;
JsonNode parents = (await Json("cldr-core", "supplemental/parentLocales.json"))!["supplemental"]![
    "parentLocales"
]!["parentLocale"]!;
JsonNode cardinals = (await Json("cldr-core", "supplemental/plurals.json"))!["supplemental"]![
    "plurals-type-cardinal"
]!;
JsonNode ordinals = (await Json("cldr-core", "supplemental/ordinals.json"))!["supplemental"]![
    "plurals-type-ordinal"
]!;
Dictionary<string, string> regionCurrencies = RegionCurrencies(supplemental);
string[] current =
[
    .. regionCurrencies.Values.Concat(["TWD", "BGN"]).Distinct().Order(StringComparer.Ordinal),
];
ILookup<string, string> words = Words(Path.Combine(root, "data", "words.txt"));

string[] languages =
[
    .. coverage
        .AsObject()
        .Where(static pair => (string?)pair.Value == "modern")
        .Select(static pair => pair.Key)
        .Where(tag =>
            tag != "und" && (!tag.Contains('-', StringComparison.Ordinal) || variants.Contains(tag))
        )
        .Order(StringComparer.Ordinal),
];

ConcurrentDictionary<string, List<string>> data = new(StringComparer.Ordinal);
await Parallel.ForEachAsync(
    languages,
    new ParallelOptions { MaxDegreeOfParallelism = 8 },
    async (language, _) =>
    {
        if (await Language(language) is { } lines)
        {
            data[language] = lines;
        }
    }
);

if (Directory.Exists(output))
{
    Directory.Delete(output, recursive: true);
}

_ = Directory.CreateDirectory(output);
long size = 0;
foreach (
    (string language, List<string> lines) in data.OrderBy(
        static pair => pair.Key,
        StringComparer.Ordinal
    )
)
{
    IEnumerable<string> own = (
        language == "nn" ? "no"
        : language.Split('-') is [var first, _] ? first
        : null
    )
        is { } parent
        ? lines.Except(data[parent], StringComparer.Ordinal)
        : lines;
    size += Write(language, own);
}

size += Write("shared", Shared());
await File.WriteAllTextAsync(
    Path.Combine(root, "src", "TTSTextNormalization", "THIRD-PARTY-NOTICES.txt"),
    $"""
    The language data in this package (emoji and currency names, number spelling and plural rules) comes from Unicode
    CLDR {version}, https://cldr.unicode.org, under this licence:

    {(await Text("cldr-core", "LICENSE"))!.ReplaceLineEndings("\n").Trim()}

    """.ReplaceLineEndings("\n")
);
Console.WriteLine(
    $"{data.Count} languages, {emojis.Length} emojis, {current.Length} currencies, {size / 1024} KB"
);
Console.WriteLine($"Without data: {string.Join(' ', languages.Except(data.Keys))}");
return;

static string Here([CallerFilePath] string path = "") => path;

async Task<List<string>?> Language(string tag)
{
    JsonNode? names = (await Json("cldr-annotations-full", $"annotations/{tag}/annotations.json"))?[
        "annotations"
    ]!["annotations"];
    JsonNode? derived = (
        await Json("cldr-annotations-derived-full", $"annotationsDerived/{tag}/annotations.json")
    )?["annotationsDerived"]!["annotations"];
    JsonNode? numbers = (await Json("cldr-numbers-full", $"main/{tag}/numbers.json"))?["main"]![
        tag
    ]!["numbers"];
    JsonNode? currencies = (await Json("cldr-numbers-full", $"main/{tag}/currencies.json"))?[
        "main"
    ]![tag]!["numbers"]!["currencies"];
    JsonNode? units = (await Json("cldr-units-full", $"main/{tag}/units.json"))?["main"]![tag]![
        "units"
    ]!["long"];
    if (numbers is null || currencies is null)
    {
        return null;
    }

    List<string> lines = [];
    foreach (string emoji in emojis)
    {
        if (Name(names, emoji) is { } name || (name = Name(derived, emoji)) is not null)
        {
            lines.Add($"e\t{Key(emoji)}\t{name}");
        }
    }

    foreach (string code in current)
    {
        if (currencies[code] is not JsonObject currency)
        {
            continue;
        }

        string forms = Forms(currency, "displayName-count-");
        lines.Add(
            $"c\t{code}\t{Symbol(currency, "symbol", code)}\t{Symbol(currency, "symbol-alt-narrow", code)}\t"
                + (forms.Length > 0 ? forms : $"other={currency["displayName"]}")
        );
    }

    JsonNode symbols = numbers["symbols-numberSystem-latn"]!;
    lines.Add($"n\tdecimal\t{symbols["decimal"]}");
    lines.Add($"n\tgroup\t{symbols["group"]}");
    if (numbers["currencyFormats-numberSystem-latn"]?["unitPattern-count-other"] is { } pattern)
    {
        lines.Add($"n\tamount\t{pattern}");
    }

    if (
        units?["concentr-percent"] is JsonObject percent
        && Forms(percent, "unitPattern-count-") is { Length: > 0 } percents
    )
    {
        lines.Add($"n\tpercent\t{percents}");
    }

    AddPlurals(lines, "p", cardinals, tag);
    AddPlurals(lines, "o", ordinals, tag);
    foreach (string kind in (string[])["SpelloutRules", "OrdinalRules"])
    {
        if (await Text("cldr-rbnf", $"rbnf/{tag.Replace('-', '_')}-{kind}.txt") is { } rules)
        {
            AddRules(lines, rules);
        }
    }

    // Soft hyphens and zero-width spaces only help a line break.
    lines.AddRange(words[tag]);
    return [.. lines.Select(static line => line.Replace("\u00AD", "").Replace("\u200B", ""))];
}

static void AddPlurals(List<string> lines, string kind, JsonNode plurals, string tag)
{
    JsonNode? rules = plurals[tag] ?? plurals[tag.Split('-')[0]];
    foreach ((string name, JsonNode? rule) in rules?.AsObject() ?? [])
    {
        string condition = ((string)rule!).Split('@')[0].Trim();
        if (condition.Length > 0)
        {
            lines.Add($"{kind}\t{name["pluralRule-count-".Length..]}\t{condition}");
        }
    }
}

static void AddRules(List<string> lines, string text)
{
    string? set = null;
    StringBuilder rules = new();
    foreach (string line in text.ReplaceLineEndings("\n").Split('\n').Append("%:"))
    {
        if (line.StartsWith('%'))
        {
            if (set is not null && !set.Contains("lenient", StringComparison.Ordinal))
            {
                lines.Add($"r\t{set}\t{rules}");
            }

            set = line.TrimEnd(':', ' ');
            _ = rules.Clear();
        }
        else if (line.Length > 0)
        {
            // In a decimal number the Japanese middle dot is a pause to a speech engine, and the word is ten.
            _ = rules.Append(line.Replace("<<・>>>", "<<点>>>", StringComparison.Ordinal));
        }
    }
}

static string Symbol(JsonObject currency, string kind, string code) =>
    (string?)currency[kind] is { } symbol && symbol != code ? symbol : "";

static string Forms(JsonObject source, string prefix) =>
    string.Join(
        ';',
        source
            .Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal))
            .Select(pair => $"{pair.Key[prefix.Length..]}={pair.Value}")
    );

// "flag: Germany" is said without the colon, and one of "Experte/Expertin" is enough.
static string? Name(JsonNode? names, string emoji)
{
    JsonNode? entry = names?[emoji] ?? names?[Key(emoji)];
    return (string?)entry?["tts"]?[0] is { } name
        ? Regex.Replace(Regex.Replace(name, @"\s*[:：]\s*", " "), @"(?<=\p{L})/[\p{L}-]+", "")
        : null;
}

static string Key(string emoji) => emoji.Replace("\uFE0F", "", StringComparison.Ordinal);

// Every emoji without a skin tone; the library leaves the tone out before it looks a name up.
static string[] Emojis(string test) =>
    [
        .. test.Split('\n')
            .Where(static line => line.Contains("; fully-qualified", StringComparison.Ordinal))
            .Select(static line => line.Split(';')[0].Trim().Split(' '))
            .Where(static codes =>
                !codes.Any(static code => code is ['1', 'F', '3', 'F', >= 'B' and <= 'F'])
            )
            .Select(static codes =>
                string.Concat(
                    codes.Select(static code => char.ConvertFromUtf32(Convert.ToInt32(code, 16)))
                )
            ),
    ];

static Dictionary<string, string> RegionCurrencies(JsonNode data)
{
    Dictionary<string, string> result = new(StringComparer.Ordinal);
    foreach ((string region, JsonNode? used) in data["region"]!.AsObject())
    {
        string? code = used!
            .AsArray()
            .SelectMany(static entry => entry!.AsObject())
            .Where(static pair =>
                pair.Value!["_to"] is null && (string?)pair.Value["_tender"] != "false"
            )
            .OrderByDescending(static pair => (string?)pair.Value!["_from"], StringComparer.Ordinal)
            .Select(static pair => pair.Key)
            .LastOrDefault();
        if (code is not null)
        {
            result[region] = code;
        }
    }

    return result;
}

IEnumerable<string> Shared()
{
    foreach ((string code, JsonNode? fraction) in supplemental["fractions"]!.AsObject())
    {
        if (current.Contains(code) && (string?)fraction!["_digits"] is { } digits && digits != "2")
        {
            yield return $"d\t{code}\t{digits}";
        }
    }

    foreach (
        (string region, string code) in regionCurrencies.OrderBy(
            static pair => pair.Key,
            StringComparer.Ordinal
        )
    )
    {
        yield return $"g\t{region}\t{code}";
    }

    foreach (string language in data.Keys.Order(StringComparer.Ordinal))
    {
        if ((string?)likely[language] is { } full)
        {
            yield return $"l\t{language}\t{full.Split('-')[^1]}";
        }
    }

    // zh-TW is written in the script of zh-Hant, and es-MX speaks like es-419.
    foreach ((string tag, JsonNode? full) in likely.AsObject())
    {
        if (
            tag.Split('-') is [var language, { Length: 2 }]
            && ((string)full!).Split('-') is [_, var script, _]
            && data.ContainsKey($"{language}-{script}")
        )
        {
            yield return $"t\t{tag}\t{language}-{script}";
        }
    }

    foreach ((string tag, JsonNode? parent) in parents.AsObject())
    {
        if (tag.Split('-') is [_, { Length: 2 }] && data.ContainsKey((string)parent!))
        {
            yield return $"t\t{tag}\t{parent}";
        }
    }
}

static ILookup<string, string> Words(string path) =>
    File.ReadLines(path)
        .Where(static line => line.Length > 0 && line[0] != '#')
        .Select(static line => line.Split('|', StringSplitOptions.TrimEntries))
        .ToLookup(
            static part => part[0],
            static part =>
                part[1] switch
                {
                    "link" or "dot" => $"n\t{part[1]}\t{part[3]}",
                    "percent" => $"n\tpercent\tother={part[3]}",
                    "millions" => $"n\tmillions\t{part[3]};{part[^1]}",
                    "feminine" => $"f\t{part[3]}",
                    "minor" =>
                        $"m\t{part[2]}\t{(part.Length > 4 ? $"one={part[3]};other={part[4]}" : $"other={part[3]}")}",
                    "abbreviation" => $"a\t{part[2]}\t{part[3]}",
                    _ => throw new InvalidDataException(string.Join('|', part)),
                },
            StringComparer.Ordinal
        );

long Write(string name, IEnumerable<string> lines)
{
    byte[] text = Encoding.UTF8.GetBytes(string.Join('\n', lines));
    using MemoryStream packed = new();
    using (BrotliStream brotli = new(packed, CompressionLevel.SmallestSize, leaveOpen: true))
    {
        brotli.Write(text);
    }

    File.WriteAllBytes(Path.Combine(output, $"{name}.br"), packed.ToArray());
    return packed.Length;
}

async Task<JsonNode?> Json(string package, string path) =>
    await Text(package, path) is { } text ? JsonNode.Parse(text) : null;

async Task<string?> Text(string package, string path)
{
    using HttpResponseMessage response = await http.GetAsync(
        $"https://cdn.jsdelivr.net/npm/{package}@{version}/{path}"
    );
    return response.StatusCode is HttpStatusCode.NotFound
        ? null
        : await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
}
