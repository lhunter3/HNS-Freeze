using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>Settings stored in <c>configs/plugins/HNSFreeze/HNSFreeze.json</c>. Teams: 2 = T, 3 = CT.</summary>
public sealed class PluginConfig : BasePluginConfig
{
    internal const int CurrentVersion = 2;
    internal const float MinRadius = 32f;
    internal const int MinRingSegments = 8;
    internal const int MaxRingSegments = 360;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static readonly PropertyInfo[] Settings = typeof(PluginConfig)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

    public bool FreezeEnabled { get; set; } = true;
    public CsTeam FreezeTeam { get; set; } = CsTeam.CounterTerrorist;
    public float FreezeTime { get; set; } = 4f;
    public float FreezeRadius { get; set; } = 200f;
    public int FreezeRingSegments { get; set; } = MaxRingSegments;
    public bool NoFlashEnabled { get; set; } = true;
    public CsTeam NoFlashTeam { get; set; } = CsTeam.Terrorist;
    public bool RemoveSmoke { get; set; }

    public PluginConfig() => Version = CurrentVersion;

    /// <summary>Replaces invalid values with safe ones and returns a message per correction.</summary>
    internal List<string> Normalize()
    {
        var issues = new List<string>();

        if (FreezeTeam is not (CsTeam.Terrorist or CsTeam.CounterTerrorist))
        {
            issues.Add($"FreezeTeam must be 2 or 3, was {(int)FreezeTeam}.");
            FreezeTeam = CsTeam.CounterTerrorist;
        }

        if (NoFlashTeam is not (CsTeam.Terrorist or CsTeam.CounterTerrorist))
        {
            issues.Add($"NoFlashTeam must be 2 or 3, was {(int)NoFlashTeam}.");
            NoFlashTeam = CsTeam.Terrorist;
        }

        if (!(FreezeTime > 0f))
        {
            issues.Add($"FreezeTime must be positive, was {FreezeTime}.");
            FreezeTime = 4f;
        }

        if (!(FreezeRadius >= MinRadius))
        {
            issues.Add($"FreezeRadius must be at least {MinRadius}, was {FreezeRadius}.");
            FreezeRadius = MinRadius;
        }

        if (FreezeRingSegments is < MinRingSegments or > MaxRingSegments)
        {
            issues.Add($"FreezeRingSegments must be {MinRingSegments}-{MaxRingSegments}, was {FreezeRingSegments}.");
            FreezeRingSegments = Math.Clamp(FreezeRingSegments, MinRingSegments, MaxRingSegments);
        }

        return issues;
    }

    /// <summary>Config file path under the CounterStrikeSharp configs directory.</summary>
    internal static string PathFor(string moduleDirectory)
    {
        var name = Path.GetFileName(moduleDirectory);
        return Path.GetFullPath(Path.Combine(moduleDirectory, "..", "..", "configs", "plugins", name, $"{name}.json"));
    }

    /// <summary>
    /// Writes the config when the file is missing or differs from it, which adds missing
    /// settings, upgrades <c>ConfigVersion</c> and persists corrections.
    /// </summary>
    /// <returns>True when the file was written.</returns>
    internal bool SaveIfChanged(string path)
    {
        Version = CurrentVersion;
        var json = JsonSerializer.Serialize(this, JsonOptions);
        if (File.Exists(path) && File.ReadAllText(path) == json)
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", json);
        File.Move(path + ".tmp", path, overwrite: true);
        return true;
    }

    /// <summary>Copies values from a 0.0.x <c>config.json</c>.</summary>
    internal void ApplyLegacy(string json)
    {
        var legacy = JsonSerializer.Deserialize<LegacyConfig>(json);
        if (legacy is null)
        {
            return;
        }

        FreezeTeam = (CsTeam?)legacy.FreezeTeam ?? FreezeTeam;
        FreezeTime = legacy.FreezeTime ?? FreezeTime;
        FreezeRadius = legacy.FreezeRadius ?? FreezeRadius;
        NoFlashTeam = (CsTeam?)legacy.NoFlashTeam ?? NoFlashTeam;
        FreezeEnabled = legacy.DisableFreeze is { } df ? df == 0 : FreezeEnabled;
        NoFlashEnabled = legacy.DisableNoFlash is { } dn ? dn == 0 : NoFlashEnabled;
        RemoveSmoke = legacy.DisableSmoke is { } ds ? ds != 0 : RemoveSmoke;
    }

    /// <summary>Current settings as <c>name = json value</c> lines.</summary>
    internal IEnumerable<string> Describe() =>
        Settings.Select(p => $"{p.Name} = {JsonSerializer.Serialize(p.GetValue(this))}");

    /// <summary>Sets one setting from its JSON value (e.g. <c>true</c>, <c>3</c>, <c>2.5</c>). Invalid input changes nothing.</summary>
    internal bool TrySet(string name, string value, out string error)
    {
        var property = Array.Find(Settings, p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (property is null)
        {
            error = $"Unknown setting '{name}'. Settings: {string.Join(", ", Settings.Select(p => p.Name))}.";
            return false;
        }

        object? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize(value, property.PropertyType);
        }
        catch (JsonException)
        {
            error = $"'{value}' is not a valid {property.PropertyType.Name} for {property.Name}.";
            return false;
        }

        var previous = property.GetValue(this);
        property.SetValue(this, parsed);
        var issues = Normalize();
        if (issues.Count > 0)
        {
            property.SetValue(this, previous);
            error = issues[0];
            return false;
        }

        error = string.Empty;
        return true;
    }

    private sealed record LegacyConfig(
        int? FreezeTeam,
        float? FreezeTime,
        float? FreezeRadius,
        int? DisableFreeze,
        int? NoFlashTeam,
        int? DisableNoFlash,
        int? DisableSmoke);
}
