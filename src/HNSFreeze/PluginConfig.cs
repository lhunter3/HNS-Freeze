using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>
/// Plugin configuration. Generated and loaded by CounterStrikeSharp from
/// <c>addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json</c>.
/// Team values: 2 = Terrorist, 3 = Counter-Terrorist.
/// </summary>
public sealed class PluginConfig : BasePluginConfig
{
    internal const int CurrentVersion = 2;
    internal const float MinRadius = 32f;
    internal const int MinRingSegments = 8;
    internal const int MaxRingSegments = 360;

    /// <summary>Decoys freeze players of <see cref="FreezeTeam"/> inside the radius.</summary>
    [JsonPropertyName("FreezeEnabled")]
    public bool FreezeEnabled { get; set; } = true;

    /// <summary>Team affected by freeze decoys.</summary>
    [JsonPropertyName("FreezeTeam")]
    public CsTeam FreezeTeam { get; set; } = CsTeam.CounterTerrorist;

    /// <summary>Freeze duration in seconds.</summary>
    [JsonPropertyName("FreezeTime")]
    public float FreezeTime { get; set; } = 4f;

    /// <summary>Freeze radius in world units.</summary>
    [JsonPropertyName("FreezeRadius")]
    public float FreezeRadius { get; set; } = 200f;

    /// <summary>Number of beams used to draw the freeze zone. Lower values reduce entity usage.</summary>
    [JsonPropertyName("FreezeRingSegments")]
    public int FreezeRingSegments { get; set; } = MaxRingSegments;

    /// <summary>Players of <see cref="NoFlashTeam"/> are immune to flashbangs.</summary>
    [JsonPropertyName("NoFlashEnabled")]
    public bool NoFlashEnabled { get; set; } = true;

    /// <summary>Team immune to flashbangs.</summary>
    [JsonPropertyName("NoFlashTeam")]
    public CsTeam NoFlashTeam { get; set; } = CsTeam.Terrorist;

    /// <summary>Smoke grenades are removed on detonation.</summary>
    [JsonPropertyName("RemoveSmoke")]
    public bool RemoveSmoke { get; set; }

    /// <summary>Initializes a configuration with defaults for HNS.</summary>
    public PluginConfig() => Version = CurrentVersion;

    /// <summary>
    /// Clamps invalid values to safe defaults.
    /// </summary>
    /// <returns>One message per corrected value.</returns>
    internal IReadOnlyList<string> Normalize()
    {
        var issues = new List<string>();

        if (!IsPlayableTeam(FreezeTeam))
        {
            issues.Add($"FreezeTeam '{(int)FreezeTeam}' is not 2 or 3; using {(int)CsTeam.CounterTerrorist}.");
            FreezeTeam = CsTeam.CounterTerrorist;
        }

        if (!IsPlayableTeam(NoFlashTeam))
        {
            issues.Add($"NoFlashTeam '{(int)NoFlashTeam}' is not 2 or 3; using {(int)CsTeam.Terrorist}.");
            NoFlashTeam = CsTeam.Terrorist;
        }

        if (!(FreezeTime > 0f))
        {
            issues.Add($"FreezeTime '{FreezeTime}' must be positive; using 4.");
            FreezeTime = 4f;
        }

        if (!(FreezeRadius >= MinRadius))
        {
            issues.Add($"FreezeRadius '{FreezeRadius}' must be at least {MinRadius}; using {MinRadius}.");
            FreezeRadius = MinRadius;
        }

        if (FreezeRingSegments is < MinRingSegments or > MaxRingSegments)
        {
            var clamped = Math.Clamp(FreezeRingSegments, MinRingSegments, MaxRingSegments);
            issues.Add($"FreezeRingSegments '{FreezeRingSegments}' must be {MinRingSegments}-{MaxRingSegments}; using {clamped}.");
            FreezeRingSegments = clamped;
        }

        return issues;
    }

    private static bool IsPlayableTeam(CsTeam team) =>
        team is CsTeam.Terrorist or CsTeam.CounterTerrorist;
}
