namespace TTSTextNormalization.Tests;

[TestClass]
public sealed class CurrencyTests
{
    [TestMethod]
    [DataRow("$1", "one US dollar")]
    [DataRow("$1.00", "one US dollar")]
    [DataRow("$1.50", "one US dollar fifty cents")]
    [DataRow("$1.5", "one US dollar fifty cents")]
    [DataRow("$1.01", "one US dollar one cent")]
    [DataRow("$1,234.56", "one thousand two hundred and thirty-four US dollars fifty-six cents")]
    [DataRow("1.234,50 €", "one thousand two hundred and thirty-four euros fifty cents")]
    [DataRow("£0.50", "fifty pence")]
    [DataRow("£10", "ten British pounds")]
    [DataRow("¥500", "five hundred Japanese yen")]
    [DataRow("10 BRL", "ten Brazilian reals")]
    [DataRow("10 eur", "ten euros")]
    [DataRow("EUR 100", "one hundred euros")]
    [DataRow("$10 USD", "ten US dollars")]
    [DataRow("$10MXN", "ten Mexican pesos")]
    [DataRow(
        "A$5 NT$100 $20",
        "five Australian dollars one hundred New Taiwan dollars twenty US dollars"
    )]
    [DataRow("5$!", "five US dollars!")]
    [DataRow("-$5", "minus five US dollars")]
    [DataRow("$1.2345", "one point two three four five US dollars")]
    [DataRow("Send $10 now", "Send ten US dollars now")]
    [DataRow("10XYZ", "10XYZ")]
    [DataRow("¤10", "¤ ten")]
    [DataRow("$5k", "$5k")]
    [DataRow("TOP 10, 10 all", "TOP ten, ten all")]
    public void Normalize_Money_IsWrittenOut(string text, string expected) =>
        AssertNormalized("en", text, expected);

    [TestMethod]
    [DataRow("en-CA", "$5 US$5", "five Canadian dollars five US dollars")]
    [DataRow("en-IN", "₹1,00,000", "one lakh Indian rupees")]
    [DataRow("es-MX", "$20", "veinte pesos mexicanos")]
    [DataRow("pt-BR", "R$ 5,50", "cinco Reais brasileiros cinquenta centavos")]
    [DataRow("zh-TW", "$100", "一百 新台幣")]
    [DataRow("ja", "￥１００", "百円")]
    [DataRow("zh", "¥100", "一百人民币")]
    [DataRow("ar", "$5", "خمسة دولار أمريكي")]
    public void Normalize_SharedSymbol_IsTheRegionsCurrency(
        string language,
        string text,
        string expected
    ) => AssertNormalized(language, text, expected);

    [TestMethod]
    [DataRow("de", "1 €", "ein Euro")]
    [DataRow("de", "1 SEK", "eine Schwedische Krone")]
    [DataRow("de-CH", "CHF 5.50", "fünf Schweizer Franken fünfzig Rappen")]
    [DataRow("fr", "2 000 000 €", "deux millions d'euros")]
    [DataRow("es", "1.000.000 $", "un millón de dólares estadounidenses")]
    [DataRow("pl", "1,5 zł", "jeden przecinek pięć złotego polskiego")]
    [DataRow("ru", "22 ₽", "двадцать два российских рубля")]
    [DataRow("ru", "1 UAH", "одна украинская гривна")]
    [DataRow("sv", "5 kr", "fem svenska kronor")]
    [DataRow("my", "1 EUR", "ယူရို တစ်")]
    [DataRow("eu", "2,5 EUR", "2,5 euro")]
    public void Normalize_OtherLanguage_AgreesWithTheNumber(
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
