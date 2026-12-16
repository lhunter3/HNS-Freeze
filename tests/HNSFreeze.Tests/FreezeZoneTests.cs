using System.Numerics;
using HNSFreeze;
using Xunit;

namespace HNSFreeze.Tests;

public class FreezeZoneTests
{
    private static readonly Vector3 Center = new(100f, 100f, 0f);

    [Fact]
    public void PlayerAtCenter_IsInside() =>
        Assert.True(FreezeZone.Contains(Center, 200f, Center));

    [Fact]
    public void PlayerJustInsideRadius_IsInside() =>
        Assert.True(FreezeZone.Contains(Center, 200f, Center + new Vector3(199.9f, 0f, 0f)));

    [Fact]
    public void PlayerOutsideRadius_IsOutside() =>
        Assert.False(FreezeZone.Contains(Center, 200f, Center + new Vector3(200.1f, 0f, 0f)));

    [Fact]
    public void GrenadeAtChestHeight_CountsPlayerBody()
    {
        // Feet are 150u horizontally and 50u below the grenade: feet distance ~158 but body segment passes through Z.
        var feet = Center + new Vector3(150f, 0f, -50f);
        Assert.True(FreezeZone.Contains(Center, 155f, feet));
    }

    [Fact]
    public void GrenadeAboveHead_UsesHeadDistance()
    {
        var feet = Center + new Vector3(0f, 0f, -300f);
        // Head is at -228 relative to center, outside a 200u radius.
        Assert.False(FreezeZone.Contains(Center, 200f, feet));
        Assert.True(FreezeZone.Contains(Center, 230f, feet));
    }

    [Theory]
    [InlineData(8)]
    [InlineData(48)]
    [InlineData(128)]
    public void CirclePoints_LieOnCircle(int segments)
    {
        var points = FreezeZone.CirclePoints(Center, 200f, segments);

        Assert.Equal(segments, points.Length);
        Assert.All(points, p =>
        {
            Assert.Equal(200f, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(Center.X, Center.Y)), 3);
            Assert.Equal(Center.Z, p.Z);
        });
    }
}
