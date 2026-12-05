using System.Numerics;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Modules.Utils;

namespace HNSFreeze;

/// <summary>
/// Decoy freeze, no-flash and no-smoke for the Hide and Seek game mode.
/// </summary>
[MinimumApiVersion(298)]
public sealed class HNSFreezePlugin : BasePlugin, IPluginConfig<PluginConfig>
{
    private static readonly string ChatPrefix = $" {ChatColors.Blue}[Freeze]{ChatColors.White}";

    private readonly FreezeService _freeze = new();
    private FreezeZoneRenderer? _renderer;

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
        if (config.Version < PluginConfig.CurrentVersion)
        {
            Log.OutdatedConfig(Logger, config.Version, PluginConfig.CurrentVersion);
        }

        foreach (var issue in config.Normalize())
        {
            Log.ConfigIssue(Logger, issue);
        }

        Config = config;
    }

    /// <inheritdoc />
    public override void Load(bool hotReload)
    {
        _renderer = new FreezeZoneRenderer(this);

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

    private static void RemoveEntity(int index)
    {
        var entity = Utilities.GetEntityFromIndex<CBaseEntity>(index);
        if (entity is { IsValid: true })
        {
            entity.Remove();
        }
    }
}
