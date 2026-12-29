using System.Buffers;
using System.Collections.Frozen;

namespace TTSTextNormalization.Tests;

[TestClass]
public sealed class TextNormalizerTests
{
    private static readonly SearchValues<char> _signsOfRules = SearchValues.Create("<>=%[]$|");

    [TestMethod]
    [DataRow(
        "en",
        "OMG!!! that stream was 🔥🔥🔥 $10.50 www.example.com",
        "oh my god! that stream was fire ten US dollars fifty cents link"
    )]
    [DataRow(
        "en",
        "GG, 1st place with 1,234 points lol",
        "good game, first place with one thousand two hundred and thirty-four points laughing out loud"
    )]
    [DataRow(
        "de",
        "Danke für 5,50 € ❤️ mega krassss, 21 Leute!!!",
        "Danke für fünf Euro fünfzig Cent rotes Herz mega krass, einundzwanzig Leute!"
    )]
    [DataRow(
        "fr",
        "Le 2e don : 100 € 😂 mdr",
        "Le deuxième don: cent euros visage riant aux larmes mort de rire"
    )]
    [DataRow("es", "21 € x https://a.es 👍", "veintiún euros x enlace pulgar hacia arriba")]
    [DataRow(
        "pl",
        "Dzięki za 5 zł i 22 zł",
        "Dzięki za pięć złotych polskich i dwadzieścia dwa złote polskie"
    )]
    [DataRow("ja", "1500円ありがとう", "千五百円ありがとう")]
    public void Normalize_ChatMessage_IsSpokenInItsLanguage(
        string language,
        string text,
        string expected
    ) => AssertNormalized(language, text, expected);

    [TestMethod]
    [DataRow("")]
    [DataRow(" \t\r\n ")]
    [DataRow("\u200B\uFEFF\u0007")]
    public void Normalize_NothingToSay_IsEmpty(string text) => AssertNormalized("en", text, "");

    [TestMethod]
    [DataRow("No change here", "No change here")]
    [DataRow("  a \t b\r\nc  ", "a b c")]
    [DataRow("Hello !", "Hello!")]
    [DataRow("Test   :   Okay", "Test: Okay")]
    [DataRow("Hello!World, Okay.Next", "Hello! World, Okay. Next")]
    [DataRow("e.g. U.S.A. :D", "e.g. U.S.A. :D")]
    [DataRow("a\u200Bb\u0000c\u202Ed", "abcd")]
    [DataRow("“Smart” ‘quotes’ «here» Em—Dash", "\"Smart\" 'quotes' \"here\" Em-Dash")]
    [DataRow("𝓗𝓮𝓵𝓵𝓸 Ｈｉ", "Hello Hi")]
    public void Normalize_OddCharacters_AreTidied(string text, string expected) =>
        AssertNormalized("en", text, expected);

    // Not a DataRow: an attribute's text is stored as UTF-8, which has no half pairs.
    [TestMethod]
    public void Normalize_HalfASurrogatePair_IsDropped() =>
        AssertNormalized("en", "a\uD83Db c\uDE00", "ab c");

    [TestMethod]
    [DataRow("What??? No!!! Wait......", "What? No! Wait.")]
    [DataRow("Really!?!?", "Really!?!?")]
    [DataRow("soooo heLLLLo Hmmmmm Bookkeeper", "soo heLLo Hmm Bookkeeper")]
    [DataRow("World War III", "World War III")]
    public void Normalize_Repetition_IsCut(string text, string expected) =>
        AssertNormalized("en", text, expected);

    [TestMethod]
    [DataRow("see http://example.com.", "see link.")]
    [DataRow("(https://example.com/a?b=c#d)", "( link )")]
    [DataRow("WWW.EXAMPLE.COM now", "link now")]
    [DataRow("twitch.tv/name, hi", "link, hi")]
    [DataRow("mail test@www.example.com", "mail test@www. example. com")]
    [DataRow("file.txt and/or www. x", "file. txt and/or www. x")]
    public void Normalize_WebAddress_IsReplaced(string text, string expected) =>
        AssertNormalized("en", text, expected);

    [TestMethod]
    [DataRow("lol LOL, thx.", "laughing out loud laughing out loud, thanks.")]
    [DataRow("lollipop scrolling imo-test test-imo", "lollipop scrolling imo-test test-imo")]
    public void Normalize_Abbreviation_IsExpandedWhenItStandsAlone(string text, string expected) =>
        AssertNormalized("en", text, expected);

    [TestMethod]
    public void Normalize_OwnAbbreviations_WinOverTheBuiltIn()
    {
        Dictionary<string, string> own = new()
        {
            ["LOL"] = "lots of love",
            ["hype"] = "hype train",
        };

        TextNormalizer both = new(new TextNormalizationOptions { Abbreviations = own });
        TextNormalizer onlyOwn = new(
            new TextNormalizationOptions { Abbreviations = own, UseBuiltInAbbreviations = false }
        );

        Assert.AreEqual("lots of love hype train be right back", both.Normalize("lol hype brb"));
        Assert.AreEqual("lots of love hype train brb", onlyOwn.Normalize("lol hype brb"));
    }

    [TestMethod]
    [DataRow("$10 1 😂 lol www.a.b !!! soooo", "$10 1 😂 lol www. a.b!!! soooo")]
    public void Normalize_EverythingOff_OnlyTidiesSpaces(string text, string expected)
    {
        TextNormalizer normalizer = new(
            new TextNormalizationOptions
            {
                ReplaceLinks = false,
                SpeakEmojis = false,
                SpeakCurrencies = false,
                SpeakNumbers = false,
                ExpandAbbreviations = false,
                CollapsePunctuation = false,
                CollapseLetters = false,
            }
        );

        Assert.AreEqual(expected, normalizer.Normalize(text));
    }

    [TestMethod]
    public void Normalize_OwnSteps_RunBeforeAndAfter()
    {
        TextNormalizer normalizer = new(
            new TextNormalizationOptions
            {
                Before = static text => text.Replace("!cmd", "", StringComparison.Ordinal),
                After = static text => $"{text}   end",
                LinkText = "website",
            }
        );

        Assert.AreEqual("five website end", normalizer.Normalize("!cmd 5 www.example.com"));
    }

    [TestMethod]
    public void Normalize_UnknownLanguage_DoesWhatNeedsNoWords()
    {
        AssertNormalized("tlh", "$5 😂 soooo!!! www.example.com", "$5 😂 soo! link");
    }

    [TestMethod]
    public void Normalize_EveryLanguage_SpellsNumbersOrKeepsThem()
    {
        foreach (string language in TextNormalizer.Languages)
        {
            TextNormalizer normalizer = new(new TextNormalizationOptions { Language = language });
            foreach (
                string number in (string[])
                    [
                        "0",
                        "1",
                        "21",
                        "100",
                        "101",
                        "1999",
                        "1234567",
                        "3٫05",
                        "0٫5",
                        "999999999999999999",
                    ]
            )
            {
                string said = normalizer.Normalize(number);
                Assert.AreNotEqual("", said, $"{language} {number}");
                Assert.IsFalse(
                    said.AsSpan().ContainsAny(_signsOfRules),
                    $"{language} {number}: {said}"
                );
                if (said.Any(char.IsAsciiDigit) && number.Length < 10)
                {
                    Assert.AreEqual(number, said, language);
                }
            }

            Assert.AreNotEqual("😂", normalizer.Normalize("😂"), language);
        }
    }

    [TestMethod]
    public void Languages_ContainTheWidelySpokenOnes() =>
        Assert.IsTrue(
            TextNormalizer
                .Languages.ToFrozenSet(StringComparer.Ordinal)
                .IsSupersetOf([
                    "en",
                    "de",
                    "es",
                    "fr",
                    "it",
                    "ja",
                    "ko",
                    "pl",
                    "pt",
                    "ru",
                    "tr",
                    "zh",
                    "zh-Hant",
                ])
        );

    private static void AssertNormalized(string language, string text, string expected) =>
        Assert.AreEqual(
            expected,
            new TextNormalizer(new TextNormalizationOptions { Language = language }).Normalize(text)
        );
}
