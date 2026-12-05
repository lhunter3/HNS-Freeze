using System.Numerics;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;

namespace HNSFreeze;

[MinimumApiVersion(298)]
public sealed class HNSFreezePlugin : BasePlugin, IPluginConfig<PluginConfig>
{
    private readonly FreezeService _freeze = new();

    public override string ModuleName => "HNS Freeze";
    public override string ModuleVersion => GetType().Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    public override string ModuleAuthor => "lhunter3";
    public override string ModuleDescription => "Decoy freeze, no-flash and no-smoke for the HNS game mode.";

    public PluginConfig Config { get; set; } = new();

    private string ConfigPath => PluginConfig.PathFor(ModuleDirectory);

    public void OnConfigParsed(PluginConfig config)
    {
        foreach (var issue in config.Normalize())
        {
            Logger.LogWarning("Config: {Issue}", issue);
        }

        Config = config;
    }

    public override void Load(bool hotReload)
    {
        SyncConfigFile();

        RegisterListener<Listeners.OnTick>(_freeze.OnTick);
        RegisterListener<Listeners.OnClientDisconnect>(_freeze.Release);
        RegisterListener<Listeners.OnMapEnd>(_freeze.ReleaseAll);

        RegisterEventHandler<EventDecoyStarted>(OnDecoyStarted);
        RegisterEventHandler<EventPlayerBlind>(OnPlayerBlind);
        RegisterEventHandler<EventSmokegrenadeDetonate>(OnSmokeDetonate);
        RegisterEventHandler<EventRoundStart>((_, _) =>
        {
            _freeze.ReleaseAll();
            return HookResult.Continue;
        });
    }

    public override void Unload(bool hotReload) => _freeze.ReleaseAll();

    /// <summary><c>css_freeze</c> lists settings; <c>css_freeze &lt;setting&gt; &lt;value&gt;</c> changes one and saves it as the default.</summary>
    [ConsoleCommand("css_freeze", "List or change HNS Freeze settings.")]
    [RequiresPermissions("@css/config")]
    [CommandHelper(usage: "[setting] [value]", whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    public void OnFreezeCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (command.ArgCount < 3)
        {
            foreach (var line in Config.Describe())
            {
                command.ReplyToCommand(line);
            }

            return;
        }

        if (!Config.TrySet(command.GetArg(1), command.GetArg(2), out var error))
        {
            command.ReplyToCommand(error);
            return;
        }

        SyncConfigFile();
        command.ReplyToCommand($"{command.GetArg(1)} = {command.GetArg(2)} (saved)");
    }

    /// <summary>Imports a 0.0.x config once, then writes the file if it is missing settings, outdated or corrected.</summary>
    private void SyncConfigFile()
    {
        try
        {
            var legacyPath = Path.Combine(ModuleDirectory, "config.json");
            if (File.Exists(legacyPath))
            {
                Config.ApplyLegacy(File.ReadAllText(legacyPath));
                OnConfigParsed(Config);
                File.Move(legacyPath, legacyPath + ".migrated", overwrite: true);
                Logger.LogInformation("Imported legacy config {Path}", legacyPath);
            }

            if (Config.SaveIfChanged(ConfigPath))
            {
                Logger.LogInformation("Config written to {Path}", ConfigPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Logger.LogError(ex, "Config sync failed for {Path}", ConfigPath);
        }
    }

    private HookResult OnDecoyStarted(EventDecoyStarted @event, GameEventInfo info)
    {
        if (!Config.FreezeEnabled)
        {
            return HookResult.Continue;
        }

        var zone = new FreezeZone(new Vector3(@event.X, @event.Y, @event.Z), Config.FreezeRadius);
        zone.Draw(this, Config.FreezeRingSegments, Config.FreezeTime);
        RemoveEntity(@event.Entityid);

        foreach (var player in Utilities.GetPlayers())
        {
            if (player is not { PawnIsAlive: true, Connected: PlayerConnectedState.PlayerConnected }
                || player.Team != Config.FreezeTeam
                || player.PlayerPawn.Value?.AbsOrigin is not { } origin
                || !zone.Contains(new Vector3(origin.X, origin.Y, origin.Z)))
            {
                continue;
            }

            _freeze.Freeze(player.Slot, Config.FreezeTime);
            Server.PrintToChatAll(
                $" {ChatColors.Blue}[Freeze] {ChatColors.Green}{player.PlayerName}{ChatColors.White} is frozen for {ChatColors.Red}{Config.FreezeTime:0.#}{ChatColors.White} seconds");
        }

        return HookResult.Continue;
    }

    private HookResult OnPlayerBlind(EventPlayerBlind @event, GameEventInfo info)
    {
        if (Config.NoFlashEnabled
            && @event.Userid is { IsValid: true } player
            && player.Team == Config.NoFlashTeam
            && player.PlayerPawn.Value is { } pawn)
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

    private static void RemoveEntity(int index)
    {
        if (Utilities.GetEntityFromIndex<CBaseEntity>(index) is { IsValid: true } entity)
        {
            entity.Remove();
        }
    }
}
