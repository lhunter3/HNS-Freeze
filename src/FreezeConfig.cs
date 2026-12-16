using System.Drawing;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;

namespace HNSFreeze;

/// <summary>
/// Plugin configuration. Generated on first load at
/// <c>addons/counterstrikesharp/configs/plugins/HNSFreeze/HNSFreeze.json</c>.
/// Team values: 0 = both teams, 2 = Terrorists, 3 = Counter-Terrorists.
/// </summary>
public sealed class FreezeConfig : BasePluginConfig
{
    // ---- Freeze grenade (decoy) ----

    [JsonPropertyName("FreezeEnabled")]
    public bool FreezeEnabled { get; set; } = true;

    [JsonPropertyName("FreezeTeam")]
    public int FreezeTeam { get; set; } = 3;

    [JsonPropertyName("FreezeDuration")]
    public float FreezeDuration { get; set; } = 4.0f;

    [JsonPropertyName("FreezeRadius")]
    public float FreezeRadius { get; set; } = 200.0f;

    [JsonPropertyName("FreezeGodMode")]
    public bool FreezeGodMode { get; set; } = true;

    [JsonPropertyName("FreezeTintEnabled")]
    public bool FreezeTintEnabled { get; set; } = true;

    [JsonPropertyName("FreezeTintColor")]
    public string FreezeTintColor { get; set; } = "#3FA9FF";

    [JsonPropertyName("FreezeAnnounce")]
    public bool FreezeAnnounce { get; set; } = true;

    [JsonPropertyName("RemoveDecoyOnDetonate")]
    public bool RemoveDecoyOnDetonate { get; set; } = true;

    // ---- Freeze area ring effect ----

    [JsonPropertyName("RingEnabled")]
    public bool RingEnabled { get; set; } = true;

    [JsonPropertyName("RingColor")]
    public string RingColor { get; set; } = "#1E90FF";

    [JsonPropertyName("RingWidth")]
    public float RingWidth { get; set; } = 2.5f;

    [JsonPropertyName("RingSegments")]
    public int RingSegments { get; set; } = 48;

    // ---- No flash ----

    [JsonPropertyName("NoFlashEnabled")]
    public bool NoFlashEnabled { get; set; } = true;

    [JsonPropertyName("NoFlashTeam")]
    public int NoFlashTeam { get; set; } = 2;

    // ---- No smoke ----

    [JsonPropertyName("NoSmokeEnabled")]
    public bool NoSmokeEnabled { get; set; } = false;

    [JsonIgnore] public Color ParsedTintColor { get; private set; } = Color.FromArgb(255, 63, 169, 255);
    [JsonIgnore] public Color ParsedRingColor { get; private set; } = Color.FromArgb(255, 30, 144, 255);

    public FreezeConfig()
    {
        Version = 2;
    }

    /// <summary>Clamps out-of-range values and parses colours. Returns human-readable warnings.</summary>
    public List<string> Normalize()
    {
        var warnings = new List<string>();

        FreezeTeam = NormalizeTeam(FreezeTeam, nameof(FreezeTeam), 3, warnings);
        NoFlashTeam = NormalizeTeam(NoFlashTeam, nameof(NoFlashTeam), 2, warnings);

        if (FreezeDuration <= 0f || FreezeDuration > 60f)
        {
            warnings.Add($"{nameof(FreezeDuration)} {FreezeDuration} out of range (0, 60]; using 4.");
            FreezeDuration = 4f;
        }

        if (FreezeRadius <= 0f || FreezeRadius > 2000f)
        {
            warnings.Add($"{nameof(FreezeRadius)} {FreezeRadius} out of range (0, 2000]; using 200.");
            FreezeRadius = 200f;
        }

        RingSegments = Math.Clamp(RingSegments, 8, 128);
        RingWidth = Math.Clamp(RingWidth, 0.5f, 32f);

        ParsedTintColor = ParseColor(FreezeTintColor, ParsedTintColor, nameof(FreezeTintColor), warnings);
        ParsedRingColor = ParseColor(RingColor, ParsedRingColor, nameof(RingColor), warnings);

        return warnings;
    }

    private static int NormalizeTeam(int value, string name, int fallback, List<string> warnings)
    {
        if (value is 0 or 2 or 3) return value;
        warnings.Add($"{name} {value} is invalid (use 0, 2 or 3); using {fallback}.");
        return fallback;
    }

    private static Color ParseColor(string value, Color fallback, string name, List<string> warnings)
    {
        try
        {
            var color = ColorTranslator.FromHtml(value.Trim());
            if (!color.IsEmpty) return Color.FromArgb(255, color.R, color.G, color.B);
        }
        catch (Exception)
        {
            // fall through
        }

        warnings.Add($"{name} '{value}' is not a valid colour (e.g. #1E90FF or Blue); using default.");
        return fallback;
    }
}
