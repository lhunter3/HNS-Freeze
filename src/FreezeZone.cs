using System.Numerics;

namespace HNSFreeze;

/// <summary>Pure geometry for the freeze area. No game-engine dependencies, so it is cheap and testable.</summary>
public static class FreezeZone
{
    /// <summary>Approximate standing player height in Hammer units.</summary>
    public const float PlayerHeight = 72f;

    /// <summary>
    /// True when any point of the player's vertical body segment (feet to head) lies within
    /// <paramref name="radius"/> of <paramref name="center"/>. Avoids missing players standing
    /// slightly above or below the grenade, which a feet-only distance check does.
    /// </summary>
    public static bool Contains(Vector3 center, float radius, Vector3 playerFeet, float playerHeight = PlayerHeight)
    {
        var closestZ = Math.Clamp(center.Z, playerFeet.Z, playerFeet.Z + playerHeight);
        var closest = new Vector3(playerFeet.X, playerFeet.Y, closestZ);
        return Vector3.DistanceSquared(center, closest) <= radius * radius;
    }

    /// <summary>Evenly spaced points on a horizontal circle.</summary>
    public static Vector3[] CirclePoints(Vector3 center, float radius, int segments)
    {
        var points = new Vector3[segments];
        var step = MathF.Tau / segments;

        for (var i = 0; i < segments; i++)
        {
            var (sin, cos) = MathF.SinCos(step * i);
            points[i] = new Vector3(center.X + radius * cos, center.Y + radius * sin, center.Z);
        }

        return points;
    }
}
