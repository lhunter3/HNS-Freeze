using System.Numerics;

namespace HNSFreeze.Tests;

public class FreezeZoneTests
{
    private static readonly FreezeZone Zone = new(new Vector3(100, 200, 0), 200);

    [Theory]
    [InlineData(299, 200, 0, true)]
    [InlineData(100, 200, 199, true)]
    [InlineData(300, 200, 0, false)]
    [InlineData(100, 200, 250, false)]
    public void Contains_UsesSphericalDistance(float x, float y, float z, bool expected) =>
        Assert.Equal(expected, Zone.Contains(new Vector3(x, y, z)));

    [Fact]
    public void BuildRing_SpansBandOnHorizontalPlane()
    {
        var ring = Zone.BuildRing(360);

        Assert.Equal(360, ring.Length);
        Assert.Equal((new Vector3(275, 200, 0), new Vector3(300, 200, 0)), ring[0]);
        Assert.All(ring, s =>
        {
            Assert.Equal(Zone.Radius - FreezeZone.RingThickness, Vector3.Distance(Zone.Center, s.Start), 3);
            Assert.Equal(Zone.Radius, Vector3.Distance(Zone.Center, s.End), 3);
            Assert.Equal(0, s.End.Z);
        });
    }
}
