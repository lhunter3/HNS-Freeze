using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;

namespace HNSFreeze;

/// <summary>
/// Applies and releases the freeze effect on player pawns.
/// </summary>
internal sealed class FreezeService
{
    // Movement-lock values; the lock is re-applied every tick while a player is frozen.
    private const float LockedVelocity = -999999f;
    private const float LockedFriction = 999999f;
    private const float ReleasedVelocity = 1f;
    private const float ReleasedFriction = 1f;

    private readonly FreezeTracker _tracker = new();
    private readonly List<int> _expiredBuffer = [];
    private readonly List<int> _invalidBuffer = [];

    public void Freeze(CCSPlayerController player, float duration) =>
        _tracker.Freeze(player.Slot, Server.CurrentTime + duration);

    /// <summary>Called every server tick.</summary>
    public void OnTick()
    {
        if (_tracker.Count == 0)
        {
            return;
        }

        _expiredBuffer.Clear();
        _tracker.RemoveExpired(Server.CurrentTime, _expiredBuffer);
        foreach (var slot in _expiredBuffer)
        {
            Release(GetAlivePawn(slot));
        }

        _invalidBuffer.Clear();
        foreach (var slot in _tracker.Slots)
        {
            var pawn = GetAlivePawn(slot);
            if (pawn is null)
            {
                _invalidBuffer.Add(slot);
                continue;
            }

            Lock(pawn);
        }

        // Players who died or left while frozen are dropped so they do not respawn frozen.
        foreach (var slot in _invalidBuffer)
        {
            _tracker.Remove(slot);
        }
    }

    /// <summary>Releases a single player, e.g. on disconnect.</summary>
    public void Release(int slot)
    {
        if (_tracker.Remove(slot))
        {
            Release(GetAlivePawn(slot));
        }
    }

    /// <summary>Releases every frozen player.</summary>
    public void ReleaseAll()
    {
        foreach (var slot in _tracker.Slots)
        {
            Release(GetAlivePawn(slot));
        }

        _tracker.Clear();
    }

    private static CCSPlayerPawn? GetAlivePawn(int slot)
    {
        var player = Utilities.GetPlayerFromSlot(slot);
        if (player is not { IsValid: true, PawnIsAlive: true })
        {
            return null;
        }

        var pawn = player.PlayerPawn.Value;
        return pawn is { IsValid: true } ? pawn : null;
    }

    private static void Lock(CCSPlayerPawn pawn)
    {
        var velocity = pawn.Velocity;
        velocity.X = LockedVelocity;
        velocity.Y = LockedVelocity;
        velocity.Z = LockedVelocity;
        pawn.Friction = LockedFriction;
        pawn.MoveType = MoveType_t.MOVETYPE_CUSTOM;
        pawn.MoveDoneTime = Server.CurrentTime;
        pawn.TakesDamage = false;
    }

    private static void Release(CCSPlayerPawn? pawn)
    {
        if (pawn is null)
        {
            return;
        }

        var velocity = pawn.Velocity;
        velocity.X = ReleasedVelocity;
        velocity.Y = ReleasedVelocity;
        velocity.Z = ReleasedVelocity;
        pawn.Friction = ReleasedFriction;
        pawn.MoveType = MoveType_t.MOVETYPE_WALK;
        pawn.TakesDamage = true;
    }
}
