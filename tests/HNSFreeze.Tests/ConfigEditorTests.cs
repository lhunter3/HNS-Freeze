using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze.Tests;

public class ConfigEditorTests
{
    [Fact]
    public void Keys_ExcludeManagedVersion()
    {
        var keys = ConfigEditor.Keys.ToList();

        Assert.Contains("FreezeTime", keys);
        Assert.Contains("RemoveSmoke", keys);
        Assert.DoesNotContain("ConfigVersion", keys);
    }

    [Theory]
    [InlineData("FreezeTime", "2.5")]
    [InlineData("freezetime", "2.5")]
    public void TrySet_ParsesFloatCaseInsensitiveKey(string key, string value)
    {
        var config = new PluginConfig();

        Assert.True(ConfigEditor.TrySet(config, key, value, out _));
        Assert.Equal(2.5f, config.FreezeTime);
    }

    [Theory]
    [InlineData("ct", CsTeam.CounterTerrorist)]
    [InlineData("2", CsTeam.Terrorist)]
    [InlineData("Terrorist", CsTeam.Terrorist)]
    public void TrySet_ParsesTeams(string value, CsTeam expected)
    {
        var config = new PluginConfig();

        Assert.True(ConfigEditor.TrySet(config, "NoFlashTeam", value, out _));
        Assert.Equal(expected, config.NoFlashTeam);
    }

    [Theory]
    [InlineData("off", false)]
    [InlineData("0", false)]
    [InlineData("true", true)]
    public void TrySet_ParsesBooleans(string value, bool expected)
    {
        var config = new PluginConfig { FreezeEnabled = !expected };

        Assert.True(ConfigEditor.TrySet(config, "FreezeEnabled", value, out _));
        Assert.Equal(expected, config.FreezeEnabled);
    }

    [Theory]
    [InlineData("FreezeTime", "abc")]
    [InlineData("FreezeTime", "-1")]
    [InlineData("FreezeTeam", "1")]
    [InlineData("FreezeRingSegments", "2")]
    [InlineData("Unknown", "1")]
    public void TrySet_RejectsInvalidAndKeepsPreviousValue(string key, string value)
    {
        var config = new PluginConfig();
        var before = ConfigEditor.List(config).ToList();

        Assert.False(ConfigEditor.TrySet(config, key, value, out var error));
        Assert.NotEmpty(error);
        Assert.Equal(before, ConfigEditor.List(config).ToList());
    }

    [Fact]
    public void Reset_RestoresDefaults()
    {
        var config = new PluginConfig { FreezeTime = 9, RemoveSmoke = true };

        Assert.True(ConfigEditor.TryReset(config, "FreezeTime"));
        Assert.Equal(4f, config.FreezeTime);
        Assert.True(config.RemoveSmoke);

        ConfigEditor.ResetAll(config);
        Assert.False(config.RemoveSmoke);
        Assert.False(ConfigEditor.TryReset(config, "Unknown"));
    }
}
