using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using BustWars.Core.Building;
using BustWars.Core.Inventory;
using BustWars.Core.Localization;
using BustWars.Core.Match;

namespace BustWars.Core.Tests;

public class LocalizationTests
{
    private static readonly string[] Languages = { "fr", "en" };

    private static LanguageFile Load(string language)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Localization", language + ".json");
        var options = new JsonSerializerOptions { IncludeFields = true };
        return JsonSerializer.Deserialize<LanguageFile>(File.ReadAllText(path), options)!;
    }

    private static Dictionary<string, string> Texts(string language) =>
        Load(language).entries.ToDictionary(e => e.key, e => e.text);

    [Fact]
    public void Both_languages_have_exactly_the_same_keys()
    {
        var fr = Texts("fr").Keys.ToHashSet();
        var en = Texts("en").Keys.ToHashSet();
        Assert.Empty(fr.Except(en));
        Assert.Empty(en.Except(fr));
    }

    [Fact]
    public void No_duplicate_keys()
    {
        foreach (string lang in Languages)
        {
            var keys = Load(lang).entries.Select(e => e.key).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
        }
    }

    [Fact]
    public void No_empty_text_except_silent_keys()
    {
        foreach (string lang in Languages)
        {
            var empty = Texts(lang).Where(kv => kv.Value.Length == 0 && kv.Key != "placement.Ok").Select(kv => kv.Key);
            Assert.Empty(empty);
        }
    }

    [Fact]
    public void Placeholders_match_between_languages()
    {
        var fr = Texts("fr");
        var en = Texts("en");
        var mismatches = fr.Keys.Where(k => Placeholders(fr[k]) != Placeholders(en[k])).ToList();
        Assert.Empty(mismatches);
    }

    [Fact]
    public void Every_player_facing_enum_value_has_a_text()
    {
        var keys = Texts("fr").Keys.ToHashSet();
        var missing = new List<string>();
        Check<PlacementResult>("placement", keys, missing);
        Check<EndTitle>("title", keys, missing);
        Check<MatchPhase>("phase", keys, missing);
        Assert.Empty(missing);
    }

    [Fact]
    public void Every_item_has_a_name()
    {
        var keys = Texts("fr").Keys.ToHashSet();
        var ids = typeof(ItemIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!);
        Assert.Empty(ids.Where(id => !keys.Contains("item." + id)));
    }

    [Fact]
    public void Falls_back_then_shows_the_key_and_formats_placeholders()
    {
        var fr = new LanguageFile { language = "fr", entries = new[] { new LocalizedEntry { key = "a", text = "Il manque {0} or" } } };
        var en = new LanguageFile { language = "en", entries = new[] { new LocalizedEntry { key = "b", text = "English only" } } };
        var table = new LocalizationTable(fr, en);
        Assert.Equal("Il manque 7 or", table.Format("a", 7));
        Assert.Equal("English only", table.Get("b"));
        Assert.Equal("missing.key", table.Get("missing.key"));
        Assert.Equal("placement.TooHigh", LocalizationTable.KeyFor("placement", PlacementResult.TooHigh));
    }

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).OrderBy(v => v));

    private static void Check<TEnum>(string prefix, HashSet<string> keys, List<string> missing) where TEnum : struct, Enum
    {
        foreach (TEnum value in Enum.GetValues<TEnum>())
        {
            string key = LocalizationTable.KeyFor(prefix, value);
            if (!keys.Contains(key)) missing.Add(key);
        }
    }
}
