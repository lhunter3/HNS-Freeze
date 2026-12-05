using System.Numerics;

namespace HNSFreeze;

/// <summary>
/// Spherical area of effect of a freeze decoy. Engine-independent so it can be unit tested.
/// </summary>
internal readonly record struct FreezeZone(Vector3 Center, float Radius)
{
    /// <summary>Thickness, in world units, of the rendered ring band.</summary>
    internal const float RingThickness = 25f;

    /// <summary>Returns true when <paramref name="point"/> is strictly inside the sphere.</summary>
    public bool Contains(Vector3 point) =>
        Vector3.DistanceSquared(Center, point) < Radius * Radius;

    /// <summary>
    /// Builds the radial beam segments forming the ring band on the zone's horizontal plane.
    /// Each segment runs from the inner edge to the outer edge of the band.
    /// </summary>
    public (Vector3 Start, Vector3 End)[] BuildRingSegments(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        var inner = MathF.Max(Radius - RingThickness, 0f);
        var segments = new (Vector3, Vector3)[count];
        var step = MathF.Tau / count;

        for (var i = 0; i < count; i++)
        {
            var (sin, cos) = MathF.SinCos(step * i);
            var direction = new Vector3(cos, sin, 0f);
            segments[i] = (Center + direction * inner, Center + direction * Radius);
        }

        return segments;
    }
}
