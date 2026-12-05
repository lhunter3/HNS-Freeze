using System.Text.Json;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze.Tests;

public class PluginConfigTests
{
    [Fact]
    public void Defaults_AreValidForHns()
    {
        var config = new PluginConfig();

        Assert.Empty(config.Normalize());
        Assert.Equal(CsTeam.CounterTerrorist, config.FreezeTeam);
        Assert.Equal(CsTeam.Terrorist, config.NoFlashTeam);
        Assert.Equal(PluginConfig.CurrentVersion, config.Version);
    }

    [Fact]
    public void Normalize_CorrectsInvalidValues()
    {
        var config = new PluginConfig
        {
            FreezeTeam = CsTeam.Spectator,
            NoFlashTeam = CsTeam.None,
            FreezeTime = 0,
            FreezeRadius = float.NaN,
            FreezeRingSegments = 1000,
        };

        var issues = config.Normalize();

        Assert.Equal(5, issues.Count);
        Assert.Equal(CsTeam.CounterTerrorist, config.FreezeTeam);
        Assert.Equal(CsTeam.Terrorist, config.NoFlashTeam);
        Assert.True(config.FreezeTime > 0);
        Assert.Equal(PluginConfig.MinRadius, config.FreezeRadius);
        Assert.Equal(PluginConfig.MaxRingSegments, config.FreezeRingSegments);
    }

    [Fact]
    public void Deserialize_ReadsNumericTeams()
    {
        const string json = """
            { "FreezeTeam": 2, "NoFlashTeam": 3, "FreezeTime": 2.5, "RemoveSmoke": true, "ConfigVersion": 2 }
            """;

        var config = JsonSerializer.Deserialize<PluginConfig>(json)!;

        Assert.Equal(CsTeam.Terrorist, config.FreezeTeam);
        Assert.Equal(CsTeam.CounterTerrorist, config.NoFlashTeam);
        Assert.Equal(2.5f, config.FreezeTime);
        Assert.True(config.RemoveSmoke);
        Assert.Equal(2, config.Version);
    }
}
