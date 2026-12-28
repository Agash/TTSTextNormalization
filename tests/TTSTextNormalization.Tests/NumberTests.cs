namespace TTSTextNormalization.Tests;

[TestClass]
public sealed class NumberTests
{
    [TestMethod]
    [DataRow("0", "zero")]
    [DataRow("21", "twenty-one")]
    [DataRow("101", "one hundred and one")]
    [DataRow("1,234", "one thousand two hundred and thirty-four")]
    [DataRow("1'000", "one thousand")]
    [DataRow("1000000", "one million")]
    [DataRow("0.25", "zero point two five")]
    [DataRow("10.0", "ten point zero")]
    [DataRow("-5", "minus five")]
    [DataRow("007", "zero zero seven")]
    [DataRow("1.2.3", "one point two point three")]
    [DataRow("1,2,3", "one, two, three")]
    [DataRow("1st, 2ND 103rd", "first, second one hundred and third")]
    [DataRow("75% 100 %", "seventy-five percent one hundred percent")]
    [DataRow("20:30 12:05 3:15pm", "twenty thirty twelve zero five three fifteen pm")]
    [DataRow("(5) \"5\" #1", "(five) \"five\" #one")]
    [DataRow("3-year", "three-year")]
    [DataRow("Item1 Item-123 1stPlace 5-10 2024-05-06", "Item1 Item-123 1stPlace 5-10 2024-05-06")]
    [DataRow("99999999999999999999", "99999999999999999999")]
    [DataRow("١٢٣", "one hundred and twenty-three")]
    public void Normalize_Number_IsWrittenOut(string text, string expected) =>
        AssertNormalized("en", text, expected);

    [TestMethod]
    [DataRow(
        "de",
        "1,5 1.500 1.2.3",
        "eins Komma fünf eintausendfünfhundert eins Punkt zwei Punkt drei"
    )]
    [DataRow("fr", "71 80 1 000", "soixante-et-onze quatre-vingts mille")]
    [DataRow("fr-BE", "71", "septante-et-un")]
    [DataRow("fr", "1er 1ère 2ème 3e", "premier première deuxième troisième")]
    [DataRow("es", "1º 1ª 3er", "primero primera tercer")]
    [DataRow("sv", "1:a 2:a", "förste andre")]
    [DataRow("nl", "1e", "eerste")]
    [DataRow("ru", "1,25", "одна целая двадцать пять сотых")]
    [DataRow("pl", "3,05", "trzy przecinek zero pięć")]
    [DataRow("lt", "3,25", "trys ir dvidešimt penkios šimtosios")]
    [DataRow("tr", "%50", "yüzde elli")]
    [DataRow("ko", "3번 50%", "삼번 오십 퍼센트")]
    [DataRow("zh", "第3名 50% 1.5", "第三名 百分之五十 一点五")]
    [DataRow("ja", "3人 1.5", "三人 一点五")]
    [DataRow("ar", "٣٫٢٥", "ثلاثة فاصل إثنان خمسة")]
    [DataRow("eu", "21 5%", "21 5%")]
    public void Normalize_OtherLanguage_FollowsItsRules(
        string language,
        string text,
        string expected
    ) => AssertNormalized(language, text, expected);

    private static void AssertNormalized(string language, string text, string expected) =>
        Assert.AreEqual(
            expected,
            new TextNormalizer(new TextNormalizationOptions { Language = language }).Normalize(text)
        );
}
