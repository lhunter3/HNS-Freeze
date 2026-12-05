using System.Drawing;
using System.Numerics;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace HNSFreeze;

/// <summary>Spherical area of effect of a freeze decoy.</summary>
internal readonly record struct FreezeZone(Vector3 Center, float Radius)
{
    internal const float RingThickness = 25f;

    public bool Contains(Vector3 point) => Vector3.DistanceSquared(Center, point) < Radius * Radius;

    /// <summary>Radial segments from the inner to the outer edge of the ring band.</summary>
    public (Vector3 Start, Vector3 End)[] BuildRing(int count)
    {
        var inner = MathF.Max(Radius - RingThickness, 0f);
        var ring = new (Vector3, Vector3)[count];
        for (var i = 0; i < count; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / count);
            var direction = new Vector3(cos, sin, 0f);
            ring[i] = (Center + direction * inner, Center + direction * Radius);
        }

        return ring;
    }

    /// <summary>Draws the ring with beam entities and removes them after <paramref name="duration"/> seconds.</summary>
    public void Draw(BasePlugin plugin, int segments, float duration)
    {
        var beams = new List<CBeam>(segments);
        foreach (var (start, end) in BuildRing(segments))
        {
            var beam = Utilities.CreateEntityByName<CBeam>("beam");
            if (beam is null)
            {
                break;
            }

            beam.Render = Color.Blue;
            beam.Width = 3f;
            beam.Teleport(new Vector(start.X, start.Y, start.Z), new QAngle(0, 0, 0), new Vector(0, 0, 0));
            beam.EndPos.X = end.X;
            beam.EndPos.Y = end.Y;
            beam.EndPos.Z = end.Z;
            beam.DispatchSpawn();
            beams.Add(beam);
        }

        plugin.AddTimer(duration, () => beams.ForEach(b => { if (b.IsValid) { b.Remove(); } }), TimerFlags.STOP_ON_MAPCHANGE);
    }
}
