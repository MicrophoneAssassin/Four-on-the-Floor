namespace FourOnTheFloor.Core.Tests;

/// <summary>
/// Measures what code allocates while other tests run. A garbage collection, which any test can set off, sometimes adds up to
/// about 8 KB to this thread's count even if it's only doing sums. So each call is measured by itself, and one that a
/// collection interrupted isn't counted.
/// </summary>
internal static class Allocations
{
    /// <summary>How many bytes this thread allocates while making a call many times.</summary>
    public static long In(int times, Action call)
    {
        var (total, counted) = (0L, 0);
        for (var i = 0; i < times; i++)
        {
            var paused = GC.GetTotalPauseDuration();
            var before = GC.GetAllocatedBytesForCurrentThread();
            call();
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            if (GC.GetTotalPauseDuration() != paused) continue;
            total += bytes;
            counted++;
        }
        // Or it could pass by hardly measuring anything.
        Assert.InRange(counted, times / 2, times);
        return total;
    }
}

public class AllocationsTests
{
    [Fact]
    public void NoticesEvenAFewSmallOnes()
    {
        var calls = 0;
        // 24 bytes each, in 10 of the calls. Allows for collections during a few.
        Assert.InRange(Allocations.In(1000, () => { if (++calls % 100 == 0) GC.KeepAlive(new object()); }), 24, 240);
    }
}
