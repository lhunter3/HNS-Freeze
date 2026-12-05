using System.Numerics;

namespace HNSFreeze.Tests;

public class FreezeZoneTests
{
    private static readonly FreezeZone Zone = new(new Vector3(100, 200, 0), 200);

    [Theory]
    [InlineData(100, 200, 0, true)]
    [InlineData(299, 200, 0, true)]
    [InlineData(100, 200, 199, true)]
    [InlineData(300, 200, 0, false)]
    [InlineData(100, 200, 250, false)]
    public void Contains_UsesSphericalDistance(float x, float y, float z, bool expected) =>
        Assert.Equal(expected, Zone.Contains(new Vector3(x, y, z)));

    [Fact]
    public void BuildRingSegments_SpansBandOnHorizontalPlane()
    {
        var segments = Zone.BuildRingSegments(360);

        Assert.Equal(360, segments.Length);
        foreach (var (start, end) in segments)
        {
            Assert.Equal(Zone.Radius - FreezeZone.RingThickness, Vector3.Distance(Zone.Center, start), 3);
            Assert.Equal(Zone.Radius, Vector3.Distance(Zone.Center, end), 3);
            Assert.Equal(Zone.Center.Z, start.Z);
            Assert.Equal(Zone.Center.Z, end.Z);
        }
    }

    [Fact]
    public void BuildRingSegments_FirstSegmentPointsAlongPositiveX()
    {
        var (start, end) = Zone.BuildRingSegments(4)[0];

        Assert.Equal(new Vector3(275, 200, 0), start);
        Assert.Equal(new Vector3(300, 200, 0), end);
    }

    [Fact]
    public void BuildRingSegments_RejectsNonPositiveCount() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Zone.BuildRingSegments(0));
}
