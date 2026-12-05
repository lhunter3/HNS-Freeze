using System.Numerics;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>
/// Decoy freeze, no-flash and no-smoke for the Hide and Seek game mode.
/// </summary>
[MinimumApiVersion(298)]
public sealed class HNSFreezePlugin : BasePlugin, IPluginConfig<PluginConfig>
{
    private const string ConfigPermission = "@css/config";
    private static readonly string ChatPrefix = $" {ChatColors.Blue}[Freeze]{ChatColors.White}";

    private readonly FreezeService _freeze = new();
    private FreezeZoneRenderer? _renderer;
    private bool _configNeedsSave;

    /// <inheritdoc />
    public override string ModuleName => "HNS Freeze";

    /// <inheritdoc />
    public override string ModuleVersion =>
        typeof(HNSFreezePlugin).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <inheritdoc />
    public override string ModuleAuthor => "lhunter3";

    /// <inheritdoc />
    public override string ModuleDescription => "Decoy freeze, no-flash and no-smoke for the HNS game mode.";

    /// <inheritdoc />
    public PluginConfig Config { get; set; } = new();

    /// <inheritdoc />
    public void OnConfigParsed(PluginConfig config)
    {
        foreach (var issue in config.Normalize())
        {
            Log.ConfigIssue(Logger, issue);
            _configNeedsSave = true;
        }

        Config = config;
    }

    private string ConfigPath => ConfigStore.GetPath(ModuleDirectory, Path.GetFileName(ModuleDirectory));

    /// <inheritdoc />
    public override void Load(bool hotReload)
    {
        _renderer = new FreezeZoneRenderer(this);
        SyncConfigFile();

        RegisterListener<Listeners.OnTick>(_freeze.OnTick);
        RegisterListener<Listeners.OnClientDisconnect>(_freeze.Release);
        RegisterListener<Listeners.OnMapEnd>(_freeze.ReleaseAll);

        RegisterEventHandler<EventDecoyStarted>(OnDecoyStarted);
        RegisterEventHandler<EventPlayerBlind>(OnPlayerBlind);
        RegisterEventHandler<EventSmokegrenadeDetonate>(OnSmokeDetonate);
        RegisterEventHandler<EventRoundStart>(OnRoundStart);
    }

    /// <inheritdoc />
    public override void Unload(bool hotReload) => _freeze.ReleaseAll();

    private HookResult OnDecoyStarted(EventDecoyStarted @event, GameEventInfo info)
    {
        if (!Config.FreezeEnabled)
        {
            return HookResult.Continue;
        }

        var zone = new FreezeZone(new Vector3(@event.X, @event.Y, @event.Z), Config.FreezeRadius);
        _renderer?.Draw(zone, Config.FreezeRingSegments, Config.FreezeTime);

        RemoveEntity(@event.Entityid);

        foreach (var player in Utilities.GetPlayers())
        {
            if (player is not { IsValid: true, PawnIsAlive: true, Connected: PlayerConnectedState.PlayerConnected }
                || player.Team != Config.FreezeTeam)
            {
                continue;
            }

            var origin = player.PlayerPawn.Value?.AbsOrigin;
            if (origin is null || !zone.Contains(new Vector3(origin.X, origin.Y, origin.Z)))
            {
                continue;
            }

            _freeze.Freeze(player, Config.FreezeTime);
            Server.PrintToChatAll(
                $"{ChatPrefix} {ChatColors.Green}{player.PlayerName}{ChatColors.White} is frozen for {ChatColors.Red}{Config.FreezeTime:0.#}{ChatColors.White} seconds");
            Log.PlayerFrozen(Logger, player.PlayerName, Config.FreezeTime);
        }

        return HookResult.Continue;
    }

    private HookResult OnPlayerBlind(EventPlayerBlind @event, GameEventInfo info)
    {
        if (!Config.NoFlashEnabled)
        {
            return HookResult.Continue;
        }

        var player = @event.Userid;
        if (player is { IsValid: true } && player.Team == Config.NoFlashTeam && player.PlayerPawn.Value is { } pawn)
        {
            pawn.BlindUntilTime = Server.CurrentTime;
        }

        return HookResult.Continue;
    }

    private HookResult OnSmokeDetonate(EventSmokegrenadeDetonate @event, GameEventInfo info)
    {
        if (Config.RemoveSmoke)
        {
            RemoveEntity(@event.Entityid);
        }

        return HookResult.Continue;
    }

    private HookResult OnRoundStart(EventRoundStart @event, GameEventInfo info)
    {
        _freeze.ReleaseAll();
        return HookResult.Continue;
    }

    /// <summary>Lists every setting and its current value.</summary>
    /// <param name="caller">Player issuing the command, or null for the server console.</param>
    /// <param name="command">Command arguments.</param>
    [ConsoleCommand("css_freeze_config", "List HNS Freeze settings.")]
    [RequiresPermissions(ConfigPermission)]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    public void OnConfigCommand(CCSPlayerController? caller, CommandInfo command)
    {
        foreach (var (key, value) in ConfigEditor.List(Config))
        {
            command.ReplyToCommand($"{key} = {value}");
        }
    }

    /// <summary>Sets one setting live and saves it as the new default.</summary>
    /// <param name="caller">Player issuing the command, or null for the server console.</param>
    /// <param name="command">Command arguments.</param>
    [ConsoleCommand("css_freeze_set", "Change an HNS Freeze setting and save it as the default.")]
    [RequiresPermissions(ConfigPermission)]
    [CommandHelper(minArgs: 2, usage: "<setting> <value>", whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    public void OnSetCommand(CCSPlayerController? caller, CommandInfo command)
    {
        var key = command.GetArg(1);
        if (!ConfigEditor.TrySet(Config, key, command.GetArg(2), out var error))
        {
            command.ReplyToCommand(error);
            return;
        }

        SaveAndReply(command, $"{key} set to {command.GetArg(2)}.");
    }

    /// <summary>Resets one or all settings to the built-in default and saves.</summary>
    /// <param name="caller">Player issuing the command, or null for the server console.</param>
    /// <param name="command">Command arguments.</param>
    [ConsoleCommand("css_freeze_reset", "Reset an HNS Freeze setting, or all settings, to the built-in default.")]
    [RequiresPermissions(ConfigPermission)]
    [CommandHelper(minArgs: 1, usage: "<setting|all>", whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    public void OnResetCommand(CCSPlayerController? caller, CommandInfo command)
    {
        var key = command.GetArg(1);
        if (string.Equals(key, "all", StringComparison.OrdinalIgnoreCase))
        {
            ConfigEditor.ResetAll(Config);
        }
        else if (!ConfigEditor.TryReset(Config, key))
        {
            command.ReplyToCommand($"Unknown setting '{key}'. Settings: {string.Join(", ", ConfigEditor.Keys)}.");
            return;
        }

        SaveAndReply(command, $"{key} reset to default.");
    }

    /// <summary>Reloads settings from the config file.</summary>
    /// <param name="caller">Player issuing the command, or null for the server console.</param>
    /// <param name="command">Command arguments.</param>
    [ConsoleCommand("css_freeze_reload", "Reload HNS Freeze settings from the config file.")]
    [RequiresPermissions(ConfigPermission)]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    public void OnReloadCommand(CCSPlayerController? caller, CommandInfo command)
    {
        try
        {
            var config = ConfigStore.Load(ConfigPath);
            _configNeedsSave = false;
            OnConfigParsed(config);
            SyncConfigFile();
            command.ReplyToCommand("Config reloaded.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Log.ConfigIoFailed(Logger, ConfigPath, ex);
            command.ReplyToCommand($"Config reload failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Imports a 0.0.x config once, fills in settings missing from the file, upgrades the
    /// schema version and writes the result back. Values already in the file are kept.
    /// </summary>
    private void SyncConfigFile()
    {
        var path = ConfigPath;
        try
        {
            var legacyPath = Path.Combine(ModuleDirectory, ConfigStore.LegacyFileName);
            if (File.Exists(legacyPath) && ConfigStore.ApplyLegacy(File.ReadAllText(legacyPath), Config))
            {
                foreach (var issue in Config.Normalize())
                {
                    Log.ConfigIssue(Logger, issue);
                }

                File.Move(legacyPath, legacyPath + ConfigStore.MigratedSuffix, overwrite: true);
                Log.LegacyConfigImported(Logger, legacyPath);
                _configNeedsSave = true;
            }

            if (!File.Exists(path) || ConfigStore.NeedsUpgrade(File.ReadAllText(path)))
            {
                _configNeedsSave = true;
            }

            if (_configNeedsSave)
            {
                Config.Version = PluginConfig.CurrentVersion;
                ConfigStore.Save(Config, path);
                Log.ConfigWritten(Logger, path);
                _configNeedsSave = false;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.ConfigIoFailed(Logger, path, ex);
        }
    }

    private void SaveAndReply(CommandInfo command, string message)
    {
        try
        {
            ConfigStore.Save(Config, ConfigPath);
            command.ReplyToCommand($"{message} Saved as default.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.ConfigIoFailed(Logger, ConfigPath, ex);
            command.ReplyToCommand($"{message} Applied for this session only; saving failed: {ex.Message}");
        }
    }

    private static void RemoveEntity(int index)
    {
        var entity = Utilities.GetEntityFromIndex<CBaseEntity>(index);
        if (entity is { IsValid: true })
        {
            entity.Remove();
        }
    }
}
