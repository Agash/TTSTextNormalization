namespace TTSTextNormalization.Tests;

[TestClass]
public sealed class EmojiTests
{
    [TestMethod]
    [DataRow("👍", "thumbs up", DisplayName = "One")]
    [DataRow("👍🏽", "thumbs up", DisplayName = "Skin tone")]
    [DataRow("❤️ ❤", "red heart", DisplayName = "With and without the emoji style")]
    [DataRow("🍕👍", "pizza thumbs up", DisplayName = "Side by side")]
    [DataRow("hi🔥hi", "hi fire hi", DisplayName = "Inside a text")]
    [DataRow("🇬🇧", "flag United Kingdom", DisplayName = "Flag")]
    [DataRow("🏴󠁧󠁢󠁥󠁮󠁧󠁿", "flag England", DisplayName = "Flag of tags")]
    [DataRow("🧑🏽‍💻", "technologist", DisplayName = "Joined, with a skin tone")]
    [DataRow("👨‍👩‍👧", "family man, woman, girl", DisplayName = "Family")]
    [DataRow(
        "😂😂 😂 👍 😂",
        "face with tears of joy thumbs up face with tears of joy",
        DisplayName = "Row said once"
    )]
    [DataRow("© 2 ™", "© two ™", DisplayName = "Signs stay")]
    public void Normalize_Emoji_IsNamed(string text, string expected) =>
        Assert.AreEqual(expected, new TextNormalizer().Normalize(text));

    [TestMethod]
    [DataRow("de", "Gesicht mit Freudentränen")]
    [DataRow("pt-PT", "cara com lágrimas de felicidade")]
    [DataRow("zh-TW", "感動")]
    [DataRow("nn", "gledestårer")]
    public void Normalize_OtherLanguage_NamesTheEmojiInIt(string language, string expected) =>
        Assert.AreEqual(
            expected,
            new TextNormalizer(new TextNormalizationOptions { Language = language }).Normalize("😂")
        );

    [TestMethod]
    public void Normalize_PrefixAndSuffix_AreSaidAroundTheName()
    {
        TextNormalizer normalizer = new(
            new TextNormalizationOptions
            {
                EmojiPrefix = "emoji",
                EmojiSuffix = "end",
                CollapseEmojis = false,
            }
        );

        Assert.AreEqual("emoji fire end emoji fire end", normalizer.Normalize("🔥🔥"));
    }
}
