using System.Text;
using TTSTextNormalization;

Console.OutputEncoding = Encoding.UTF8;

// The language as the first argument, the text after it; without arguments, a few chat messages.
if (args is [var language, _, ..])
{
    Show(language, string.Join(' ', args[1..]));
    return;
}

Show("en", "OMG!!! that stream was 🔥🔥🔥 $10.50 www.example.com");
Show("en", "GG, 1st place with 1,234 points, 75% of the vote at 20:30 lol");
Show("de", "Danke für 5,50 € ❤️ das war mega krassss, 21 Leute!!!");
Show("fr", "Le 2e don : 100 € 😂 mdr");
Show("ja", "1500円ありがとう😂 www");
Show("pl", "Dzięki za 5 zł i 22 zł 👍");

static void Show(string language, string text) =>
    Console.WriteLine(
        $"{language}: {text}\n    {new TextNormalizer(new TextNormalizationOptions { Language = language }).Normalize(text)}"
    );
