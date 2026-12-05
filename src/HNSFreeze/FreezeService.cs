using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;

namespace HNSFreeze;

/// <summary>Tracks frozen players by slot and locks their movement every tick until the freeze expires.</summary>
internal sealed class FreezeService
{
    private readonly Dictionary<int, float> _frozenUntil = [];
    private readonly List<int> _released = [];

    /// <summary>Freezes a player; never shortens an active freeze.</summary>
    public void Freeze(int slot, float duration)
    {
        var until = Server.CurrentTime + duration;
        if (!_frozenUntil.TryGetValue(slot, out var current) || until > current)
        {
            _frozenUntil[slot] = until;
        }
    }

    public void OnTick()
    {
        if (_frozenUntil.Count == 0)
        {
            return;
        }

        var now = Server.CurrentTime;
        foreach (var (slot, until) in _frozenUntil)
        {
            var pawn = GetPawn(slot, out var alive);
            if (pawn is not null && alive && until > now)
            {
                Lock(pawn, now);
                continue;
            }

            if (pawn is not null)
            {
                Unlock(pawn);
            }

            _released.Add(slot);
        }

        foreach (var slot in _released)
        {
            _frozenUntil.Remove(slot);
        }

        _released.Clear();
    }

    public void Release(int slot)
    {
        if (_frozenUntil.Remove(slot) && GetPawn(slot, out _) is { } pawn)
        {
            Unlock(pawn);
        }
    }

    public void ReleaseAll()
    {
        foreach (var slot in _frozenUntil.Keys)
        {
            if (GetPawn(slot, out _) is { } pawn)
            {
                Unlock(pawn);
            }
        }

        _frozenUntil.Clear();
    }

    private static CCSPlayerPawn? GetPawn(int slot, out bool alive)
    {
        var player = Utilities.GetPlayerFromSlot(slot);
        alive = player is { IsValid: true, PawnIsAlive: true };
        return player is { IsValid: true } && player.PlayerPawn.Value is { IsValid: true } pawn ? pawn : null;
    }

    private static void Lock(CCSPlayerPawn pawn, float now)
    {
        pawn.Velocity.X = pawn.Velocity.Y = pawn.Velocity.Z = -999999f;
        pawn.Friction = 999999f;
        pawn.MoveType = MoveType_t.MOVETYPE_CUSTOM;
        pawn.MoveDoneTime = now;
        pawn.TakesDamage = false;
    }

    private static void Unlock(CCSPlayerPawn pawn)
    {
        pawn.Velocity.X = pawn.Velocity.Y = pawn.Velocity.Z = 1f;
        pawn.Friction = 1f;
        pawn.MoveType = MoveType_t.MOVETYPE_WALK;
        pawn.TakesDamage = true;
    }
}
