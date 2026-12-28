# TTSTextNormalization

[![Build](https://img.shields.io/github/actions/workflow/status/Agash/TTSTextNormalization/dotnet-publish.yml?style=flat-square&logo=github&logoColor=white)](https://github.com/Agash/TTSTextNormalization/actions)
[![NuGet Version](https://img.shields.io/nuget/v/Agash.TTSTextNormalization.svg?style=flat-square&logo=nuget&logoColor=white)](https://www.nuget.org/packages/Agash.TTSTextNormalization/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=flat-square)](https://opensource.org/licenses/MIT)

Makes chat messages, donations and alerts readable for a speech engine. Emojis, money, numbers, links and chat
abbreviations become words of the language; shouted punctuation and stretched letters are cut.

| Language | Written | Spoken |
| --- | --- | --- |
| `en` | OMG!!! that stream was 🔥🔥🔥 $10.50 www.example.com | oh my god! that stream was fire ten US dollars fifty cents link |
| `de` | Danke für 5,50 € ❤️ mega krassss, 21 Leute!!! | Danke für fünf Euro fünfzig Cent rotes Herz mega krass, einundzwanzig Leute! |
| `fr` | Le 2e don : 100 € 😂 mdr | Le deuxième don: cent euros visage riant aux larmes mort de rire |
| `pl` | Dzięki za 5 zł i 22 zł | Dzięki za pięć złotych polskich i dwadzieścia dwa złote polskie |
| `ja` | 1500円ありがとう | 千五百円ありがとう |

For .NET 11 and .NET 10, without dependencies, Native AOT and trimming compatible.

```bash
dotnet add package Agash.TTSTextNormalization
```

## Use

```csharp
using TTSTextNormalization;

TextNormalizer normalizer = new(new TextNormalizationOptions { Language = "de" });
string spoken = normalizer.Normalize("21 Leute 😂"); // einundzwanzig Leute Gesicht mit Freudentränen
```

A `TextNormalizer` keeps no state between texts and can be shared between threads. A language's data is read once, when
its first normalizer is made. With dependency injection, register the interface:

```csharp
services.AddSingleton<ITextNormalizer>(new TextNormalizer(new TextNormalizationOptions { Language = "en-GB" }));
```

## What it does

In this order. Each step has an option in `TextNormalizationOptions`, and all are on by default.

| Step | Example (`en`) | Options |
| --- | --- | --- |
| Your own step on the original text | | `Before` |
| Control characters, invisible marks, fancy letters and quotes | `𝓗𝓮𝓵𝓵𝓸` → Hello | |
| Web addresses | `twitch.tv/name` → link | `ReplaceLinks`, `LinkText` |
| Emojis, with flags, families and any skin tone; a row of the same one is said once | `👍🏽` → thumbs up | `SpeakEmojis`, `EmojiPrefix`, `EmojiSuffix`, `CollapseEmojis` |
| Money by symbol or code, before or after the number | `$10 CAD` → ten Canadian dollars | `SpeakCurrencies` |
| Numbers, decimals, percentages, ordinals, times of day, versions | `1st` → first, `1.2.3` → one point two point three | `SpeakNumbers` |
| Chat abbreviations | `brb` → be right back | `ExpandAbbreviations`, `Abbreviations`, `UseBuiltInAbbreviations` |
| Repeated punctuation and letters | `soooo???` → soo? | `CollapsePunctuation`, `CollapseLetters` |
| Your own step on the result | | `After` |
| Spaces between words and around punctuation | | |

A number that is part of a name (`Item1`, `5k`, `2024-05-06`) stays as it is.

## Languages

`Language` takes a BCP 47 tag. `TextNormalizer.Languages` lists the languages with data: emoji and currency names are
there for all of them, rules for spelling numbers for most, and chat abbreviations for English, German, Spanish, French,
Italian, Dutch, Portuguese and Japanese. Where rules are missing, the digits stay. In a language without any data, only
the steps that need no words run.

- The region decides what a shared symbol means: `$` is the Canadian dollar in `en-CA` and the Mexican peso in `es-MX`.
- Numbers are read the way the language writes them: `1.500` is one thousand five hundred in German and a decimal number in English.
- The computer's own language settings are never used, so a text sounds the same everywhere, and
  `InvariantGlobalization` is fine.

The names and rules come from [Unicode CLDR](https://cldr.unicode.org). What CLDR does not have (chat abbreviations,
the word for a link, cents) is in [`data/words.txt`](data/words.txt), one line each: additions are welcome there. After a
change, or for a new CLDR version, write the data files again:

```bash
dotnet run scripts/update-language-data.cs
```

## Sample

```bash
dotnet run --project samples/TTSTextNormalization.Sample -- es "1.000.000 € 😂"
```

## License

MIT, see [LICENSE.txt](LICENSE.txt). The language data is under the
[Unicode License](src/TTSTextNormalization/THIRD-PARTY-NOTICES.txt).
