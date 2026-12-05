using System.Text.Json;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze.Tests;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("hnsfreeze-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void GetPath_MatchesCounterStrikeSharpLayout()
    {
        var path = ConfigStore.GetPath("/srv/counterstrikesharp/plugins/HNSFreeze", "HNSFreeze");

        Assert.Equal(
            Path.GetFullPath("/srv/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json"),
            path);
    }

    [Fact]
    public void NeedsUpgrade_FalseForCompleteCurrentFile()
    {
        var json = JsonSerializer.Serialize(new PluginConfig());

        Assert.False(ConfigStore.NeedsUpgrade(json));
    }

    [Fact]
    public void NeedsUpgrade_TrueWhenKeyMissing() =>
        Assert.True(ConfigStore.NeedsUpgrade("""{ "FreezeTime": 3, "ConfigVersion": 2 }"""));

    [Fact]
    public void NeedsUpgrade_TrueWhenVersionOlder()
    {
        var json = JsonSerializer.Serialize(new PluginConfig { Version = 1 });

        Assert.True(ConfigStore.NeedsUpgrade(json));
    }

    [Fact]
    public void NeedsUpgrade_FalseForInvalidJson() =>
        Assert.False(ConfigStore.NeedsUpgrade("{ not json"));

    [Fact]
    public void SaveThenLoad_KeepsUserValuesAndFillsMissingKeys()
    {
        var path = Path.Combine(_dir, "configs", "HNSFreeze.json");
        File.WriteAllText(Path.Combine(_dir, "partial.json"), """{ "FreezeTime": 7.5, /* comment */ "RemoveSmoke": true, }""");

        var config = ConfigStore.Load(Path.Combine(_dir, "partial.json"));
        ConfigStore.Save(config, path);
        var saved = File.ReadAllText(path);

        Assert.False(ConfigStore.NeedsUpgrade(saved));
        var reloaded = ConfigStore.Load(path);
        Assert.Equal(7.5f, reloaded.FreezeTime);
        Assert.True(reloaded.RemoveSmoke);
        Assert.Equal(200f, reloaded.FreezeRadius);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void ApplyLegacy_MapsOldSchema()
    {
        const string legacy = """
            {
              "HELP": "Team 2 is Terrorist, Team 3 is CT",
              "FreezeTeam": 2,
              "FreezeTime": 6,
              "FreezeRadius": 150,
              "DisableFreeze": 1,
              "NoFlashTeam": 3,
              "DisableNoFlash": 1,
              "DisableSmoke": 1
            }
            """;
        var config = new PluginConfig();

        Assert.True(ConfigStore.ApplyLegacy(legacy, config));

        Assert.Equal(CsTeam.Terrorist, config.FreezeTeam);
        Assert.Equal(6f, config.FreezeTime);
        Assert.Equal(150f, config.FreezeRadius);
        Assert.False(config.FreezeEnabled);
        Assert.Equal(CsTeam.CounterTerrorist, config.NoFlashTeam);
        Assert.False(config.NoFlashEnabled);
        Assert.True(config.RemoveSmoke);
    }

    [Fact]
    public void ApplyLegacy_LeavesAbsentKeysUnchanged()
    {
        var config = new PluginConfig { FreezeTime = 9 };

        Assert.True(ConfigStore.ApplyLegacy("""{ "FreezeRadius": 300 }""", config));

        Assert.Equal(9f, config.FreezeTime);
        Assert.Equal(300f, config.FreezeRadius);
    }
}
