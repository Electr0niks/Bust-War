using System.Text.Json;
using BustWars.Core.Config;

namespace BustWars.Core.Tests;

/// <summary>Loads the real balance.json, the same file Unity reads.</summary>
internal static class TestConfig
{
    public static string JsonPath => Path.Combine(AppContext.BaseDirectory, "balance.json");

    public static BalanceConfig Load()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        return JsonSerializer.Deserialize<BalanceConfig>(File.ReadAllText(JsonPath), options)!;
    }
}
