using System.Drawing;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Core.Translations;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Extensions;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;
using GameTimer = CounterStrikeSharp.API.Modules.Timers.Timer;
using NumVector3 = System.Numerics.Vector3;

namespace HNSFreeze;

[MinimumApiVersion(381)]
public sealed class HNSFreeze : BasePlugin, IPluginConfig<FreezeConfig>
{
    public override string ModuleName => "HNS Freeze";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "lhunter3";
    public override string ModuleDescription => "Freeze grenade (decoy), no-flash and no-smoke for Hide and Seek.";

    /// <summary>Beam is lifted slightly off the ground so it does not z-fight with the floor.</summary>
    private const float RingHeightOffset = 4f;

    private sealed class FrozenPlayer
    {
        public required GameTimer Timer;
        public required Color OriginalRender;
        public required bool OriginalTakesDamage;
    }

    /// <summary>Frozen players keyed by controller slot (stable for the lifetime of a connection).</summary>
    private readonly Dictionary<int, FrozenPlayer> _frozen = new();

    /// <summary>Beam entities currently alive, so they can be cleaned up on unload.</summary>
    private readonly HashSet<CBeam> _beams = new();

    public FreezeConfig Config { get; set; } = new();

    public void OnConfigParsed(FreezeConfig config)
    {
        foreach (var warning in config.Normalize())
            Logger.LogWarning("Config: {Warning}", warning);

        if (config.Version < new FreezeConfig().Version)
            Logger.LogWarning("Config version {Old} is outdated; delete it to regenerate with new options.", config.Version);

        Config = config;
    }

    public override void Load(bool hotReload)
    {
        RegisterListener<Listeners.OnMapEnd>(OnMapEnd);
        RegisterListener<Listeners.OnClientDisconnect>(slot => ClearFrozen(slot, restore: false));
        Logger.LogInformation("{Name} {Version} loaded.", ModuleName, ModuleVersion);
    }

    public override void Unload(bool hotReload)
    {
        UnfreezeAll();
        RemoveAllBeams();
    }

    // ------------------------------------------------------------------
    // Events
    // ------------------------------------------------------------------

    [GameEventHandler]
    public HookResult OnDecoyStarted(EventDecoyStarted @event, GameEventInfo info)
    {
        if (!Config.FreezeEnabled) return HookResult.Continue;

        var center = new NumVector3(@event.X, @event.Y, @event.Z);

        if (Config.RemoveDecoyOnDetonate)
        {
            var decoy = Utilities.GetEntityFromIndex<CBaseEntity>(@event.Entityid);
            if (decoy is { IsValid: true }) decoy.Remove();
        }

        if (Config.RingEnabled) DrawRing(center);

        var frozenNames = new List<string>();

        foreach (var player in Utilities.GetPlayers())
        {
            if (!IsAlive(player, out var pawn) || !TeamMatches(player.TeamNum, Config.FreezeTeam)) continue;

            var origin = pawn.AbsOrigin;
            if (origin is null) continue;

            if (!FreezeZone.Contains(center, Config.FreezeRadius, new NumVector3(origin.X, origin.Y, origin.Z)))
                continue;

            Freeze(player, pawn, Config.FreezeDuration);
            frozenNames.Add(player.PlayerName);
        }

        if (Config.FreezeAnnounce && frozenNames.Count > 0)
        {
            var message = $" {Localizer["prefix"]} {Localizer["frozen", string.Join(", ", frozenNames), FormatSeconds(Config.FreezeDuration)]}";
            Server.PrintToChatAll(message.ReplaceColorTags());
        }

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerBlind(EventPlayerBlind @event, GameEventInfo info)
    {
        if (!Config.NoFlashEnabled) return HookResult.Continue;

        var player = @event.Userid;
        if (!IsAlive(player, out var pawn) || !TeamMatches(player!.TeamNum, Config.NoFlashTeam))
            return HookResult.Continue;

        pawn.BlindUntilTime = Server.CurrentTime;
        pawn.FlashDuration = 0f;
        Utilities.SetStateChanged(pawn, "CCSPlayerPawnBase", "m_flFlashDuration");

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnSmokeDetonate(EventSmokegrenadeDetonate @event, GameEventInfo info)
    {
        if (!Config.NoSmokeEnabled) return HookResult.Continue;

        var smoke = Utilities.GetEntityFromIndex<CBaseEntity>(@event.Entityid);
        if (smoke is { IsValid: true }) smoke.Remove();

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerDeath(EventPlayerDeath @event, GameEventInfo info)
    {
        // The pawn is reused on respawn in CS2, so state must be restored now.
        if (@event.Userid is { IsValid: true } player) ClearFrozen(player.Slot, restore: true);
        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnRoundStart(EventRoundStart @event, GameEventInfo info)
    {
        UnfreezeAll();
        return HookResult.Continue;
    }

    private void OnMapEnd()
    {
        // Timers flagged STOP_ON_MAPCHANGE are killed by the framework; entities are destroyed with the map.
        _frozen.Clear();
        _beams.Clear();
    }

    // ------------------------------------------------------------------
    // Commands
    // ------------------------------------------------------------------

    [ConsoleCommand("css_hnsfreeze_reload", "Reload the HNS Freeze configuration.")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    [RequiresPermissions("@css/config")]
    public void OnReloadCommand(CCSPlayerController? caller, CommandInfo command)
    {
        Config.Reload();
        OnConfigParsed(Config);
        command.ReplyToCommand(Localizer["reload.done"]);
    }

    // ------------------------------------------------------------------
    // Freeze logic
    // ------------------------------------------------------------------

    private void Freeze(CCSPlayerController player, CCSPlayerPawn pawn, float duration)
    {
        var slot = player.Slot;

        if (_frozen.TryGetValue(slot, out var existing))
        {
            // Already frozen: extend the freeze, keep the originally captured state.
            existing.Timer.Kill();
            existing.Timer = AddTimer(duration, () => ClearFrozen(slot, restore: true, killTimer: false), TimerFlags.STOP_ON_MAPCHANGE);
        }
        else
        {
            _frozen[slot] = new FrozenPlayer
            {
                Timer = AddTimer(duration, () => ClearFrozen(slot, restore: true, killTimer: false), TimerFlags.STOP_ON_MAPCHANGE),
                OriginalRender = pawn.Render,
                OriginalTakesDamage = pawn.TakesDamage,
            };
        }

        SetMoveType(pawn, MoveType_t.MOVETYPE_OBSOLETE);
        pawn.Teleport(null, null, NumVector3.Zero);

        if (Config.FreezeGodMode) pawn.TakesDamage = false;

        if (Config.FreezeTintEnabled) SetRender(pawn, Config.ParsedTintColor);

        player.PrintToCenter(Localizer["frozen.self", FormatSeconds(duration)]);
    }

    /// <param name="killTimer">False when invoked from the freeze timer itself (a one-shot timer must not kill itself).</param>
    private void ClearFrozen(int slot, bool restore, bool killTimer = true)
    {
        if (!_frozen.Remove(slot, out var state)) return;

        if (killTimer) state.Timer.Kill();
        if (!restore) return;

        var player = Utilities.GetPlayerFromSlot(slot);
        var pawn = player is { IsValid: true } ? player.PlayerPawn.Value : null;
        if (pawn is not { IsValid: true }) return;

        SetMoveType(pawn, MoveType_t.MOVETYPE_WALK);
        pawn.TakesDamage = state.OriginalTakesDamage;
        SetRender(pawn, state.OriginalRender);
    }

    private void UnfreezeAll()
    {
        foreach (var slot in _frozen.Keys.ToArray())
            ClearFrozen(slot, restore: true);
    }

    private static void SetMoveType(CCSPlayerPawn pawn, MoveType_t moveType)
    {
        pawn.MoveType = moveType;
        pawn.ActualMoveType = moveType;
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_MoveType");
    }

    private static void SetRender(CCSPlayerPawn pawn, Color color)
    {
        pawn.Render = color;
        Utilities.SetStateChanged(pawn, "CBaseModelEntity", "m_clrRender");
    }

    // ------------------------------------------------------------------
    // Visuals
    // ------------------------------------------------------------------

    /// <summary>
    /// Draws the freeze area outline as a closed ring of beam segments.
    /// Uses <see cref="FreezeConfig.RingSegments"/> entities (default 48) instead of one per degree.
    /// </summary>
    private void DrawRing(NumVector3 center)
    {
        var ringCenter = center with { Z = center.Z + RingHeightOffset };
        var points = FreezeZone.CirclePoints(ringCenter, Config.FreezeRadius, Config.RingSegments);
        var beams = new List<CBeam>(points.Length);

        for (var i = 0; i < points.Length; i++)
        {
            var start = points[i];
            var end = points[(i + 1) % points.Length];

            var beam = Utilities.CreateEntityByName<CBeam>("beam");
            if (beam is null) break;

            beam.Render = Config.ParsedRingColor;
            beam.Width = Config.RingWidth;
            beam.EndWidth = Config.RingWidth;

            beam.Teleport(start, null, null);
            beam.EndPos.X = end.X;
            beam.EndPos.Y = end.Y;
            beam.EndPos.Z = end.Z;
            beam.DispatchSpawn();

            beams.Add(beam);
            _beams.Add(beam);
        }

        AddTimer(Config.FreezeDuration, () =>
        {
            foreach (var beam in beams)
            {
                _beams.Remove(beam);
                if (beam.IsValid) beam.Remove();
            }
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    private void RemoveAllBeams()
    {
        foreach (var beam in _beams)
            if (beam.IsValid) beam.Remove();
        _beams.Clear();
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static bool IsAlive(CCSPlayerController? player, out CCSPlayerPawn pawn)
    {
        pawn = null!;
        if (player is not { IsValid: true, Connected: PlayerConnectedState.Connected, PawnIsAlive: true }) return false;

        var candidate = player.PlayerPawn.Value;
        if (candidate is not { IsValid: true }) return false;

        pawn = candidate;
        return true;
    }

    /// <summary>0 targets both teams; otherwise the team number must match exactly.</summary>
    private static bool TeamMatches(byte teamNum, int target) =>
        target == 0 ? teamNum is (byte)CsTeam.Terrorist or (byte)CsTeam.CounterTerrorist : teamNum == target;

    private static string FormatSeconds(float seconds) =>
        seconds % 1f == 0f ? ((int)seconds).ToString() : seconds.ToString("0.#");
}
