using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using Timer = CounterStrikeSharp.API.Modules.Timers.Timer;

namespace HNSFreeze;

/// <summary>
/// Tracks frozen players by slot. Freezing is applied once when it starts and reverted once when
/// it ends (via a timer), so there is no per-tick work.
/// </summary>
internal sealed class FreezeManager(BasePlugin plugin)
{
    private sealed class FreezeState
    {
        public required Timer Timer;
        public required bool PreviousTakesDamage;
    }

    private readonly Dictionary<int, FreezeState> _frozen = new();

    /// <summary>Freezes the player, or restarts the freeze timer if already frozen.</summary>
    public bool TryFreeze(CCSPlayerController player, float duration, bool invulnerable)
    {
        var pawn = player.PlayerPawn.Value;
        if (pawn is null || !pawn.IsValid || !player.PawnIsAlive)
            return false;

        var slot = player.Slot;

        if (_frozen.TryGetValue(slot, out var existing))
        {
            existing.Timer.Kill();
            existing.Timer = StartUnfreezeTimer(slot, duration);
            return true;
        }

        _frozen[slot] = new FreezeState
        {
            PreviousTakesDamage = pawn.TakesDamage,
            Timer = StartUnfreezeTimer(slot, duration),
        };

        SetMoveType(pawn, MoveType_t.MOVETYPE_OBSOLETE);
        // Kill momentum so the player stops instantly instead of sliding.
        pawn.Teleport(null, null, new CounterStrikeSharp.API.Modules.Utils.Vector(0f, 0f, 0f));

        if (invulnerable)
            pawn.TakesDamage = false;

        return true;
    }

    /// <summary>Unfreezes the player in <paramref name="slot"/> and restores pawn state if it still exists.</summary>
    public void Unfreeze(int slot) => Release(slot, killTimer: true, restorePawn: true);

    public void UnfreezeAll()
    {
        foreach (var slot in _frozen.Keys.ToArray())
            Unfreeze(slot);
    }

    /// <summary>Drops tracking for a disconnecting player without touching the pawn.</summary>
    public void Forget(int slot) => Release(slot, killTimer: true, restorePawn: false);

    /// <summary>
    /// Clears all state after a map change. The map change already destroyed the
    /// STOP_ON_MAPCHANGE timers and pawns, so neither is touched.
    /// </summary>
    public void ResetForNewMap() => _frozen.Clear();

    private void Release(int slot, bool killTimer, bool restorePawn)
    {
        if (!_frozen.Remove(slot, out var state))
            return;

        if (killTimer)
            state.Timer.Kill();

        if (!restorePawn)
            return;

        var pawn = Utilities.GetPlayerFromSlot(slot)?.PlayerPawn.Value;
        if (pawn is null || !pawn.IsValid)
            return;

        SetMoveType(pawn, MoveType_t.MOVETYPE_WALK);
        pawn.TakesDamage = state.PreviousTakesDamage;
    }

    private Timer StartUnfreezeTimer(int slot, float duration) =>
        plugin.AddTimer(duration, () => Release(slot, killTimer: false, restorePawn: true), TimerFlags.STOP_ON_MAPCHANGE);

    private static void SetMoveType(CBasePlayerPawn pawn, MoveType_t moveType)
    {
        pawn.MoveType = moveType;
        pawn.ActualMoveType = moveType;
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_MoveType");
    }
}
