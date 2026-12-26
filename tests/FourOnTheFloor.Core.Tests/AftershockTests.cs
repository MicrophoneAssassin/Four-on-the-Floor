using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

/// <summary>What follows a big drop, without the build-up.</summary>
public class AftershockTests
{
    private const int Rate = 48000;
    private const double Beat = 60.0 / Groovebox.DefaultBpm;

    private static float[] Play(Groovebox box, double beats)
    {
        var sound = new float[(int)Math.Round(Rate * Beat * beats)];
        for (var i = 0; i < sound.Length; i += 128) box.Read(sound.AsSpan(i, Math.Min(128, sound.Length - i)), 1);
        return sound;
    }

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    private static Pattern Acid()
    {
        var pattern = new Pattern { Genre = Genre.Acid, FilterOpen = 0.3f };
        for (var step = 0; step < Pattern.Steps; step += 2) pattern[Track.Chord, step] = 57;
        return pattern;
    }

    private static Groovebox Playing(double beats, Pattern? pattern = null)
    {
        var box = new Groovebox(Rate, pattern ?? Acid());
        box.ToggleLoop();
        Play(box, beats);
        return box;
    }

    [Fact]
    public void ItLandsOnTheNextBeatAtFullSizeWithNoBuildUp()
    {
        var box = Playing(4.5);
        box.Aftershock();
        Play(box, 0.45);
        Assert.Equal((0, true, BuildState.Off), (box.Drops, box.IsShocking, box.Build));
        Play(box, 0.1);
        Assert.Equal((1, 1f, 0), (box.Drops, box.DropSize, box.Rolls));
    }

    [Fact]
    public void JustAfterABeatItLandsStraightAway()
    {
        var box = Playing(4 + 0.03 / Beat);
        box.Aftershock();
        Play(box, 0.01);
        Assert.Equal(1, box.Drops);
    }

    [Fact]
    public void ItLastsTwoBarsAndLeavesThePatternAlone()
    {
        var pattern = Acid();
        var before = pattern.Copy();
        var (box, plain) = (Playing(3.5, pattern), Playing(3.5, before));
        box.Aftershock();
        var (shocked, usual) = (Play(box, 4), Play(plain, 4));
        Assert.True(Loudness(shocked.Zip(usual, (a, b) => a - b)) > 0.3 * Loudness(usual));
        Play(box, 4);
        Assert.True(box.IsShocking);
        Play(box, 1);
        Assert.False(box.IsShocking);
        Assert.True(pattern.Matches(before));
        Assert.Equal(before.FilterOpen, box.FilterOpen);

        Play(box, 3);
        Play(plain, 8);
        Assert.InRange(Loudness(Play(box, 4)) / Loudness(Play(plain, 4)), 0.97, 1.03);
    }

    [Fact]
    public void ItStartsWithOnlyAKick()
    {
        // With the loop stopped there's nothing else to hear, so any boom or crash would show.
        var (box, kick) = (new Groovebox(Rate, Acid()), new Groovebox(Rate, Acid()));
        box.Aftershock();
        kick.HitKick(1);
        Assert.Equal(Play(kick, 4), Play(box, 4));
    }

    [Fact]
    public void ItTakesOverFromABuildUp()
    {
        var box = Playing(0.5);
        box.HoldBuild(Hand.Keys, true);
        Play(box, 2);
        box.Aftershock();
        Play(box, 1);
        box.HoldBuild(Hand.Keys, false); // Too late to drop it again.
        Play(box, 2);
        Assert.Equal((BuildState.Off, 1, 1f), (box.Build, box.Drops, box.DropSize));
    }

    [Theory, InlineData(true), InlineData(false)]
    public void StoppingOrResettingFirstCallsItOff(bool stop)
    {
        var box = Playing(4.5);
        box.Aftershock();
        Play(box, 0.1);
        if (stop) box.ToggleLoop();
        else box.Reset();
        Play(box, 2);
        Assert.Equal((0, false), (box.Drops, box.IsShocking));
    }

    [Fact]
    public void WithTheLoopStoppedItIsHeardButNothingStaysOn()
    {
        var box = new Groovebox(Rate, Acid());
        box.Aftershock();
        Assert.True(Loudness(Play(box, 0.5)) > 0.05);
        Assert.Equal((1, false), (box.Drops, box.IsShocking));
    }

    [Fact]
    public void ItNeverAllocates()
    {
        var box = Playing(0.5);
        var buffer = new float[Rate / 100];
        box.Aftershock();
        box.Read(buffer, 1);
        Assert.Equal(0, Allocations.In(600, () => box.Read(buffer, 1)));
    }
}
