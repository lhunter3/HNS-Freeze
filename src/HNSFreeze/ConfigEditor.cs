using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>
/// Reads and writes individual <see cref="PluginConfig"/> settings by their JSON key.
/// </summary>
internal static class ConfigEditor
{
    private static readonly PropertyInfo[] Settings = typeof(PluginConfig)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(p => p.CanWrite && p.GetCustomAttribute<JsonPropertyNameAttribute>() is not null)
        .ToArray();

    public static IEnumerable<string> Keys => Settings.Select(KeyOf);

    public static IEnumerable<(string Key, string Value)> List(PluginConfig config) =>
        Settings.Select(p => (KeyOf(p), Format(p.GetValue(config))));

    /// <summary>
    /// Sets one setting. The value is validated with <see cref="PluginConfig.Normalize"/>;
    /// an invalid value leaves the config unchanged.
    /// </summary>
    public static bool TrySet(PluginConfig config, string key, string value, out string error)
    {
        var property = Find(key);
        if (property is null)
        {
            error = $"Unknown setting '{key}'. Settings: {string.Join(", ", Keys)}.";
            return false;
        }

        if (!TryParse(property.PropertyType, value, out var parsed))
        {
            error = $"'{value}' is not a valid {Describe(property.PropertyType)} for {KeyOf(property)}.";
            return false;
        }

        var previous = property.GetValue(config);
        property.SetValue(config, parsed);

        var issues = config.Normalize();
        if (issues.Count > 0)
        {
            property.SetValue(config, previous);
            error = issues[0];
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>Restores one setting to its default value.</summary>
    public static bool TryReset(PluginConfig config, string key)
    {
        var property = Find(key);
        if (property is null)
        {
            return false;
        }

        property.SetValue(config, property.GetValue(new PluginConfig()));
        return true;
    }

    /// <summary>Restores every setting to its default value.</summary>
    public static void ResetAll(PluginConfig config)
    {
        var defaults = new PluginConfig();
        foreach (var property in Settings)
        {
            property.SetValue(config, property.GetValue(defaults));
        }
    }

    private static PropertyInfo? Find(string key) =>
        Array.Find(Settings, p => string.Equals(KeyOf(p), key, StringComparison.OrdinalIgnoreCase));

    private static string KeyOf(PropertyInfo property) =>
        property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name;

    private static bool TryParse(Type type, string text, out object? value)
    {
        text = text.Trim();
        value = null;

        if (type == typeof(bool))
        {
            switch (text.ToUpperInvariant())
            {
                case "1" or "TRUE" or "ON" or "YES":
                    value = true;
                    return true;
                case "0" or "FALSE" or "OFF" or "NO":
                    value = false;
                    return true;
                default:
                    return false;
            }
        }

        if (type == typeof(CsTeam))
        {
            value = text.ToUpperInvariant() switch
            {
                "2" or "T" or "TERRORIST" => CsTeam.Terrorist,
                "3" or "CT" or "COUNTERTERRORIST" => CsTeam.CounterTerrorist,
                _ => null,
            };
            return value is not null;
        }

        if (type == typeof(int) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
        {
            value = i;
            return true;
        }

        if (type == typeof(float) && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var f))
        {
            value = f;
            return true;
        }

        return false;
    }

    private static string Describe(Type type) =>
        type == typeof(bool) ? "true/false"
        : type == typeof(CsTeam) ? "team (2/T or 3/CT)"
        : type == typeof(int) ? "whole number"
        : "number";

    private static string Format(object? value) => value switch
    {
        CsTeam team => $"{(int)team} ({team})",
        bool b => b ? "true" : "false",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value?.ToString() ?? string.Empty,
    };
}
