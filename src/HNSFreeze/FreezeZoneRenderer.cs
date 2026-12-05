using System.Drawing;
using System.Numerics;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace HNSFreeze;

/// <summary>
/// Draws the freeze zone as a ring of beam entities for a limited time.
/// </summary>
internal sealed class FreezeZoneRenderer(BasePlugin plugin)
{
    private const float BeamWidth = 3f;
    private static readonly Color BeamColor = Color.Blue;

    public void Draw(FreezeZone zone, int segmentCount, float duration)
    {
        var segments = zone.BuildRingSegments(segmentCount);
        var beams = new List<CBeam>(segments.Length);

        foreach (var (start, end) in segments)
        {
            var beam = Utilities.CreateEntityByName<CBeam>("beam");
            if (beam is null)
            {
                break;
            }

            beam.Render = BeamColor;
            beam.Width = BeamWidth;
            beam.Teleport(ToVector(start), new QAngle(0, 0, 0), new Vector(0, 0, 0));
            beam.EndPos.X = end.X;
            beam.EndPos.Y = end.Y;
            beam.EndPos.Z = end.Z;
            beam.DispatchSpawn();
            beams.Add(beam);
        }

        if (beams.Count == 0)
        {
            return;
        }

        // One timer per zone instead of one per beam.
        plugin.AddTimer(duration, () =>
        {
            foreach (var beam in beams)
            {
                if (beam.IsValid)
                {
                    beam.Remove();
                }
            }
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    private static Vector ToVector(Vector3 v) => new(v.X, v.Y, v.Z);
}
