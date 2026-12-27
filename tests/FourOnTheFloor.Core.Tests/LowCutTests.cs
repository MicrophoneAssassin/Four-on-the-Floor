using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class LowCutTests
{
    private const int Rate = 48000;

    /// <summary>How loud a steady tone comes out, compared with how it went in.</summary>
    private static double Gain(float pitch, float amount)
    {
        var cut = new LowCut(Rate);
        double before = 0, after = 0;
        for (var i = 0; i < Rate; i++)
        {
            var sample = MathF.Sin(2 * MathF.PI * pitch * i / Rate);
            var heard = cut.Next(sample, amount);
            if (i < Rate / 2) continue; // Settling.
            before += sample * sample;
            after += heard * heard;
        }
        return Math.Sqrt(after / before);
    }

    [Fact]
    public void TakesOutTheLowEndAndLeavesTheHats()
    {
        Assert.InRange(Gain(60, 1), 0, 0.01);
        Assert.InRange(Gain(8000, 1), 0.9, 1.1);
        Assert.InRange(Gain(60, 0.5f), 0.02, 0.4);
        Assert.InRange(Gain(1000, 0.5f), 0.9, 1.1);
    }

    [Fact]
    public void AtZeroItChangesNothing()
    {
        var cut = new LowCut(Rate);
        for (var i = 0; i < 1000; i++) cut.Next(MathF.Sin(i * 0.01f), 1);
        for (var i = 0; i < Rate; i++) cut.Next(MathF.Sin(i * 0.01f), 0);
        for (var i = 0; i < 1000; i++) Assert.Equal(MathF.Sin(i * 0.3f), cut.Next(MathF.Sin(i * 0.3f), 0));
    }

    [Fact]
    public void TurningItUpDoesNotClick()
    {
        var cut = new LowCut(Rate);
        float Tone(int i) => MathF.Sin(2 * MathF.PI * 50 * i / Rate);
        var last = 0f;
        for (var i = 0; i < Rate; i++)
        {
            var heard = cut.Next(Tone(i), i < Rate / 2 ? 0 : 1);
            Assert.InRange(heard - last, -0.03f, 0.03f); // The tone itself moves up to 0.007 each time.
            last = heard;
        }
    }

    [Fact]
    public void StaysWhenThePatternChangesUntilEverythingIsReset()
    {
        var box = new Groovebox(Rate) { LowCut = 140 };
        Assert.Equal(100, box.LowCut);
        box.Pattern = new();
        Assert.Equal(100, box.LowCut);
        box.Reset();
        Assert.Equal(0, box.LowCut);
    }

    [Fact]
    public void NeverAllocates()
    {
        var box = new Groovebox(Rate) { LowCut = 60 };
        box.ToggleLoop();
        var buffer = new float[480];
        box.Read(buffer, 1);
        Assert.Equal(0, Allocations.In(300, () => box.Read(buffer, 1)));
    }
}
