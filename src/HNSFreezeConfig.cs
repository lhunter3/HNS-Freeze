using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>
/// Plugin configuration. CounterStrikeSharp creates and loads it from
/// <c>addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json</c>.
/// Team values: 2 = Terrorist, 3 = Counter-Terrorist.
/// </summary>
public sealed class HNSFreezeConfig : BasePluginConfig
{
    public const int CurrentVersion = 2;

    [JsonPropertyName("ConfigVersion")]
    public override int Version { get; set; } = CurrentVersion;

    /// <summary>Decoys become freeze grenades.</summary>
    [JsonPropertyName("FreezeEnabled")]
    public bool FreezeEnabled { get; set; } = true;

    /// <summary>Team affected by freeze grenades.</summary>
    [JsonPropertyName("FreezeTeam")]
    public int FreezeTeam { get; set; } = (int)CsTeam.CounterTerrorist;

    /// <summary>Freeze duration in seconds.</summary>
    [JsonPropertyName("FreezeDuration")]
    public float FreezeDuration { get; set; } = 4f;

    /// <summary>Freeze radius in game units, measured from the detonation point.</summary>
    [JsonPropertyName("FreezeRadius")]
    public float FreezeRadius { get; set; } = 200f;

    /// <summary>Frozen players cannot take damage.</summary>
    [JsonPropertyName("FreezeInvulnerable")]
    public bool FreezeInvulnerable { get; set; } = true;

    /// <summary>Print a chat message to everyone when a player is frozen.</summary>
    [JsonPropertyName("FreezeAnnounce")]
    public bool FreezeAnnounce { get; set; } = true;

    /// <summary>Number of beam segments used to draw the freeze ring. 0 disables the ring.</summary>
    [JsonPropertyName("RingSegments")]
    public int RingSegments { get; set; } = 64;

    /// <summary>Beam width of the freeze ring.</summary>
    [JsonPropertyName("RingWidth")]
    public float RingWidth { get; set; } = 4f;

    /// <summary>Flashbangs do not blind the configured team.</summary>
    [JsonPropertyName("NoFlashEnabled")]
    public bool NoFlashEnabled { get; set; } = true;

    /// <summary>Team immune to flashbangs.</summary>
    [JsonPropertyName("NoFlashTeam")]
    public int NoFlashTeam { get; set; } = (int)CsTeam.Terrorist;

    /// <summary>Smoke grenades are removed on detonation.</summary>
    [JsonPropertyName("NoSmokeEnabled")]
    public bool NoSmokeEnabled { get; set; } = false;

    public const int MaxRingSegments = 256;

    /// <summary>Returns a list of problems; empty when the configuration is valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (!IsPlayableTeam(FreezeTeam))
            errors.Add($"FreezeTeam must be 2 (T) or 3 (CT), got {FreezeTeam}.");
        if (!IsPlayableTeam(NoFlashTeam))
            errors.Add($"NoFlashTeam must be 2 (T) or 3 (CT), got {NoFlashTeam}.");
        if (FreezeDuration <= 0f || !float.IsFinite(FreezeDuration))
            errors.Add($"FreezeDuration must be > 0, got {FreezeDuration}.");
        if (FreezeRadius <= 0f || !float.IsFinite(FreezeRadius))
            errors.Add($"FreezeRadius must be > 0, got {FreezeRadius}.");
        if (RingSegments is < 0 or > MaxRingSegments)
            errors.Add($"RingSegments must be between 0 and {MaxRingSegments}, got {RingSegments}.");
        if (RingWidth <= 0f || !float.IsFinite(RingWidth))
            errors.Add($"RingWidth must be > 0, got {RingWidth}.");

        return errors;
    }

    private static bool IsPlayableTeam(int team) =>
        team is (int)CsTeam.Terrorist or (int)CsTeam.CounterTerrorist;
}
