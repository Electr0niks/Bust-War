using System.Reflection;
using System.Text.Json;
using BustWars.Core.Config;

namespace BustWars.Core.Tests;

public class BalanceConfigTests
{
    [Fact]
    public void Every_json_key_maps_to_a_config_field()
    {
        // JsonUtility silently ignores unknown keys: a typo in balance.json would go unnoticed in Unity.
        using var doc = JsonDocument.Parse(File.ReadAllText(TestConfig.JsonPath));
        var missing = new List<string>();
        CheckObject(doc.RootElement, typeof(BalanceConfig), "", missing);
        Assert.Empty(missing);
    }

    [Fact]
    public void Every_config_field_is_present_in_json()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(TestConfig.JsonPath));
        var missing = new List<string>();
        CheckFields(doc.RootElement, typeof(BalanceConfig), "", missing);
        Assert.Empty(missing);
    }

    [Fact]
    public void Loads_starting_values_from_the_gdd()
    {
        BalanceConfig cfg = TestConfig.Load();
        Assert.Equal(35f, cfg.bust.fallAngleDeg);
        Assert.Equal(5, cfg.player.inventorySlots);
        Assert.Equal(20, cfg.shop.reinforcedPedestal);
        Assert.Equal(new[] { "bomb", "bowlingBall", "magnet", "swapBall" }, cfg.rareItems.pool);
    }

    private static void CheckObject(JsonElement json, Type type, string path, List<string> missing)
    {
        foreach (JsonProperty prop in json.EnumerateObject())
        {
            FieldInfo? field = type.GetField(prop.Name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null)
            {
                missing.Add(path + prop.Name);
                continue;
            }
            if (prop.Value.ValueKind == JsonValueKind.Object)
            {
                CheckObject(prop.Value, field.FieldType, path + prop.Name + ".", missing);
            }
        }
    }

    private static void CheckFields(JsonElement json, Type type, string path, List<string> missing)
    {
        foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!json.TryGetProperty(field.Name, out JsonElement value))
            {
                missing.Add(path + field.Name);
                continue;
            }
            bool isConfigClass = field.FieldType.IsClass && field.FieldType != typeof(string) && !field.FieldType.IsArray;
            if (isConfigClass) CheckFields(value, field.FieldType, path + field.Name + ".", missing);
        }
    }
}
