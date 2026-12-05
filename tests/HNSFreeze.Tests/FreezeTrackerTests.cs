namespace HNSFreeze.Tests;

public class FreezeTrackerTests
{
    [Fact]
    public void RemoveExpired_ReturnsOnlyExpiredSlots()
    {
        var tracker = new FreezeTracker();
        tracker.Freeze(1, 10f);
        tracker.Freeze(2, 20f);
        var expired = new List<int>();

        tracker.RemoveExpired(10f, expired);

        Assert.Equal([1], expired);
        Assert.False(tracker.IsFrozen(1));
        Assert.True(tracker.IsFrozen(2));
    }

    [Fact]
    public void Freeze_NeverShortensExistingFreeze()
    {
        var tracker = new FreezeTracker();
        tracker.Freeze(1, 20f);
        tracker.Freeze(1, 10f);
        var expired = new List<int>();

        tracker.RemoveExpired(15f, expired);

        Assert.Empty(expired);
        Assert.True(tracker.IsFrozen(1));
    }

    [Fact]
    public void Freeze_ExtendsExistingFreeze()
    {
        var tracker = new FreezeTracker();
        tracker.Freeze(1, 10f);
        tracker.Freeze(1, 20f);
        var expired = new List<int>();

        tracker.RemoveExpired(15f, expired);

        Assert.True(tracker.IsFrozen(1));
    }

    [Fact]
    public void RemoveAndClear_DropTrackedSlots()
    {
        var tracker = new FreezeTracker();
        tracker.Freeze(1, 10f);
        tracker.Freeze(2, 10f);

        Assert.True(tracker.Remove(1));
        Assert.False(tracker.Remove(1));
        Assert.Equal(1, tracker.Count);

        tracker.Clear();
        Assert.Equal(0, tracker.Count);
    }
}
