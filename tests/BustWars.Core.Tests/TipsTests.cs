using System.Text.Json;
using System.Text.RegularExpressions;
using BustWars.Core.Config;
using BustWars.Core.Localization;
using BustWars.Core.Match;

namespace BustWars.Core.Tests;

public class TipsTests
{
    private readonly BalanceConfig _cfg = TestConfig.Load();

    private static Dictionary<string, string> Texts(string language)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Localization", language + ".json");
        var file = JsonSerializer.Deserialize<LanguageFile>(File.ReadAllText(path), new JsonSerializerOptions { IncludeFields = true })!;
        return file.entries.ToDictionary(e => e.key, e => e.text);
    }

    [Fact]
    public void Every_tip_has_a_text_with_one_placeholder_per_number()
    {
        foreach (string lang in new[] { "fr", "en" })
        {
            var texts = Texts(lang);
            foreach (Tip tip in Tips.All(_cfg))
            {
                Assert.True(texts.ContainsKey(tip.Key), $"{lang}: {tip.Key}");
                int placeholders = Regex.Matches(texts[tip.Key], @"\{\d+\}").Select(m => m.Value).Distinct().Count();
                Assert.Equal(tip.Args.Length, placeholders);
            }
        }
    }

    [Fact]
    public void Tip_numbers_follow_the_balance_file()
    {
        Tip pickaxe = Tips.All(_cfg).Single(t => t.Key == "tip.pickaxe");
        Assert.Equal(3, pickaxe.Args[0]); // 15 / 0.8 s against 10 / 1.5 s: about 3 times faster (GDD section 9)
        Tip mallet = Tips.All(_cfg).Single(t => t.Key == "tip.malletTop");
        Assert.Equal((int)_cfg.bust.malletTopDeg, mallet.Args[0]);
    }

    [Fact]
    public void French_numbers_use_a_comma()
    {
        var fr = new LanguageFile { language = "fr", entries = new[] { new LocalizedEntry { key = "a", text = "×{0}" } } };
        var en = new LanguageFile { language = "en", entries = new[] { new LocalizedEntry { key = "a", text = "×{0}" } } };
        Assert.Equal("×1,5", new LocalizationTable(fr, en).Format("a", 1.5f));
        Assert.Equal("×1.5", new LocalizationTable(en, en).Format("a", 1.5f));
        Assert.Equal("12,5", new LocalizationTable(fr, en).Number(12.5f, "0.0"));
        Assert.Equal("12.5", new LocalizationTable(en, en).Number(12.5f, "0.0"));
    }

    [Fact]
    public void Deck_shows_every_tip_once_per_round_and_never_twice_in_a_row()
    {
        Tip[] tips = Tips.All(_cfg);
        var deck = new TipDeck(tips, new Random(7));
        string? previous = null;
        for (int round = 0; round < 20; round++)
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < tips.Length; i++)
            {
                string key = deck.Next().Key;
                Assert.NotEqual(previous, key);
                Assert.True(seen.Add(key));
                previous = key;
            }
        }
    }
}
