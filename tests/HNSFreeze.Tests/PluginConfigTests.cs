using System.Text.Json;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze.Tests;

public sealed class PluginConfigTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("hnsfreeze-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Defaults_AreValid() => Assert.Empty(new PluginConfig().Normalize());

    [Fact]
    public void Normalize_CorrectsEveryInvalidValue()
    {
        var config = new PluginConfig
        {
            FreezeTeam = CsTeam.Spectator,
            NoFlashTeam = CsTeam.None,
            FreezeTime = 0,
            FreezeRadius = float.NaN,
            FreezeRingSegments = 1000,
        };

        Assert.Equal(5, config.Normalize().Count);
        Assert.Empty(config.Normalize());
    }

    [Fact]
    public void PathFor_MatchesCounterStrikeSharpLayout() =>
        Assert.Equal(
            Path.GetFullPath("/css/configs/plugins/HNSFreeze/HNSFreeze.json"),
            PluginConfig.PathFor("/css/plugins/HNSFreeze"));

    [Fact]
    public void SaveIfChanged_FillsMissingKeysKeepsValuesAndIsIdempotent()
    {
        var path = Path.Combine(_dir, "cfg", "HNSFreeze.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """{ "FreezeTime": 7.5, "ConfigVersion": 1 }""");
        var config = JsonSerializer.Deserialize<PluginConfig>(File.ReadAllText(path))!;

        Assert.True(config.SaveIfChanged(path));
        Assert.False(config.SaveIfChanged(path));

        var saved = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
        Assert.Equal(7.5f, saved.GetProperty("FreezeTime").GetSingle());
        Assert.Equal(200f, saved.GetProperty("FreezeRadius").GetSingle());
        Assert.Equal(PluginConfig.CurrentVersion, saved.GetProperty("ConfigVersion").GetInt32());
    }

    [Fact]
    public void ApplyLegacy_MapsOldSchemaAndKeepsAbsentKeys()
    {
        var config = new PluginConfig { FreezeRadius = 123 };

        config.ApplyLegacy("""
            { "HELP": "x", "FreezeTeam": 2, "FreezeTime": 6, "DisableFreeze": 1,
              "NoFlashTeam": 3, "DisableNoFlash": 1, "DisableSmoke": 1 }
            """);

        Assert.Equal(CsTeam.Terrorist, config.FreezeTeam);
        Assert.Equal(6f, config.FreezeTime);
        Assert.Equal(123f, config.FreezeRadius);
        Assert.False(config.FreezeEnabled);
        Assert.Equal(CsTeam.CounterTerrorist, config.NoFlashTeam);
        Assert.False(config.NoFlashEnabled);
        Assert.True(config.RemoveSmoke);
    }

    [Theory]
    [InlineData("freezetime", "2.5")]
    [InlineData("FreezeTeam", "2")]
    [InlineData("RemoveSmoke", "true")]
    public void TrySet_AcceptsValidValues(string name, string value)
    {
        var config = new PluginConfig();

        Assert.True(config.TrySet(name, value, out _));
        Assert.Contains(config.Describe(), l => l.Equals($"{name} = {value}", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("FreezeTime", "abc")]
    [InlineData("FreezeTime", "-1")]
    [InlineData("FreezeTeam", "1")]
    [InlineData("ConfigVersion", "5")]
    [InlineData("Unknown", "1")]
    public void TrySet_RejectsInvalidAndChangesNothing(string name, string value)
    {
        var config = new PluginConfig();
        var before = config.Describe().ToList();

        Assert.False(config.TrySet(name, value, out var error));
        Assert.NotEmpty(error);
        Assert.Equal(before, config.Describe());
    }
}
