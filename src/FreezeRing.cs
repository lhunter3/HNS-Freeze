using System.Drawing;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace HNSFreeze;

/// <summary>Draws a temporary horizontal ring of beams marking the freeze area.</summary>
internal static class FreezeRing
{
    private static readonly Color RingColor = Color.Blue;

    public static void Draw(BasePlugin plugin, Vector center, float radius, int segments, float width, float duration)
    {
        if (segments <= 0)
            return;

        var beams = new List<CBeam>(segments);
        var step = MathF.Tau / segments;
        var start = PointOnCircle(center, radius, 0f);

        for (var i = 1; i <= segments; i++)
        {
            var end = PointOnCircle(center, radius, step * i);

            var beam = Utilities.CreateEntityByName<CBeam>("beam");
            if (beam is null)
                break;

            beam.Render = RingColor;
            beam.Width = width;
            beam.Teleport(start, new QAngle(0f, 0f, 0f), new Vector(0f, 0f, 0f));
            beam.EndPos.X = end.X;
            beam.EndPos.Y = end.Y;
            beam.EndPos.Z = end.Z;
            beam.DispatchSpawn();

            beams.Add(beam);
            start = end;
        }

        // One timer for the whole ring rather than one per beam.
        plugin.AddTimer(duration, () =>
        {
            foreach (var beam in beams)
            {
                if (beam.IsValid)
                    beam.Remove();
            }
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    private static Vector PointOnCircle(Vector center, float radius, float theta) =>
        new(center.X + radius * MathF.Cos(theta), center.Y + radius * MathF.Sin(theta), center.Z);
}
