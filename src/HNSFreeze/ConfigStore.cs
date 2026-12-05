using System.Text.Json;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>
/// Reads, upgrades and persists <see cref="PluginConfig"/> files.
/// </summary>
internal static class ConfigStore
{
    internal const string LegacyFileName = "config.json";
    internal const string MigratedSuffix = ".migrated";

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly HashSet<string> RequiredKeys = GetKeys(new PluginConfig());

    /// <summary>Path CounterStrikeSharp uses for this plugin's config.</summary>
    /// <param name="moduleDirectory">Plugin directory: <c>counterstrikesharp/plugins/&lt;name&gt;</c>.</param>
    /// <param name="moduleName">Plugin assembly name.</param>
    public static string GetPath(string moduleDirectory, string moduleName) =>
        Path.GetFullPath(Path.Combine(moduleDirectory, "..", "..", "configs", "plugins", moduleName, $"{moduleName}.json"));

    /// <summary>Writes the config atomically, creating the directory if needed.</summary>
    public static void Save(PluginConfig config, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(config, WriteOptions));
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Reads a config file; missing settings take their defaults.</summary>
    public static PluginConfig Load(string path) =>
        JsonSerializer.Deserialize<PluginConfig>(File.ReadAllText(path), ReadOptions) ?? new PluginConfig();

    /// <summary>True when the stored JSON lacks any current setting or has an older schema version.</summary>
    public static bool NeedsUpgrade(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return true;
            }

            var present = document.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            if (!RequiredKeys.IsSubsetOf(present))
            {
                return true;
            }

            return !document.RootElement.TryGetProperty("ConfigVersion", out var version)
                || !version.TryGetInt32(out var number)
                || number < PluginConfig.CurrentVersion;
        }
        catch (JsonException)
        {
            return false; // Leave unreadable files for the user to fix.
        }
    }

    /// <summary>
    /// Copies values from a 0.0.x <c>config.json</c> into <paramref name="target"/>.
    /// </summary>
    /// <returns>False when the JSON is not a readable object.</returns>
    public static bool ApplyLegacy(string legacyJson, PluginConfig target)
    {
        try
        {
            using var document = JsonDocument.Parse(legacyJson, DocumentOptions);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (TryGetInt(root, "FreezeTeam", out var freezeTeam))
            {
                target.FreezeTeam = (CsTeam)freezeTeam;
            }

            if (TryGetFloat(root, "FreezeTime", out var freezeTime))
            {
                target.FreezeTime = freezeTime;
            }

            if (TryGetFloat(root, "FreezeRadius", out var radius))
            {
                target.FreezeRadius = radius;
            }

            if (TryGetInt(root, "NoFlashTeam", out var noFlashTeam))
            {
                target.NoFlashTeam = (CsTeam)noFlashTeam;
            }

            if (TryGetInt(root, "DisableFreeze", out var disableFreeze))
            {
                target.FreezeEnabled = disableFreeze == 0;
            }

            if (TryGetInt(root, "DisableNoFlash", out var disableNoFlash))
            {
                target.NoFlashEnabled = disableNoFlash == 0;
            }

            if (TryGetInt(root, "DisableSmoke", out var disableSmoke))
            {
                target.RemoveSmoke = disableSmoke != 0;
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static HashSet<string> GetKeys(PluginConfig config)
    {
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(config));
        return document.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
    }

    private static bool TryGetInt(JsonElement root, string name, out int value)
    {
        value = 0;
        return root.TryGetProperty(name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out value);
    }

    private static bool TryGetFloat(JsonElement root, string name, out float value)
    {
        value = 0;
        return root.TryGetProperty(name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetSingle(out value);
    }
}
