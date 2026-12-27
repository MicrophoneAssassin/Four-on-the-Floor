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
        box.Aftershock(Twist.Threes);
        Play(box, 0.45);
        Assert.Equal((0, true, BuildState.Off), (box.Drops, box.IsShocking, box.Build));
        Play(box, 0.1);
        Assert.Equal((1, 1f, 0), (box.Drops, box.DropSize, box.Rolls));
    }

    [Fact]
    public void JustAfterABeatItLandsStraightAway()
    {
        var box = Playing(4 + 0.03 / Beat);
        box.Aftershock(Twist.Threes);
        Play(box, 0.01);
        Assert.Equal(1, box.Drops);
    }

    [Fact]
    public void ItStaysOnUntilPressedAgainAndLeavesThePatternAlone()
    {
        var pattern = Acid();
        var before = pattern.Copy();
        var (box, plain) = (Playing(3.5, pattern), Playing(3.5, before));
        box.Aftershock(Twist.Threes);
        Play(box, 16);
        Play(plain, 16);
        // The filter has long settled, so what's left is the bass line.
        var (shocked, usual) = (Play(box, 4), Play(plain, 4));
        Assert.True(Loudness(shocked.Zip(usual, (a, b) => a - b)) > 0.3 * Loudness(usual));
        Assert.True(box.IsOn(Twist.Threes));
        Assert.True(pattern.Matches(before));
        Assert.Equal(before.FilterOpen, box.FilterOpen);

        box.Aftershock(Twist.Threes);
        Play(box, 4);
        Play(plain, 4);
        Assert.Equal((1, false), (box.Drops, box.IsShocking));
        Assert.InRange(Loudness(Play(box, 4)) / Loudness(Play(plain, 4)), 0.97, 1.03);
    }

    [Fact]
    public void PressingAgainBeforeItLandsCallsItOff()
    {
        var box = Playing(4.5);
        box.Aftershock(Twist.Threes);
        Play(box, 0.1);
        box.Aftershock(Twist.Threes);
        Play(box, 2);
        Assert.Equal((0, false), (box.Drops, box.IsShocking));
    }

    [Fact]
    public void EveryMixOfThemSoundsDifferent()
    {
        var mixes = Enumerable.Range(0, 1 << Twists.All.Count).Select(mix =>
        {
            var box = Playing(3.5);
            foreach (var twist in Twists.All) if ((mix >> (int)twist & 1) != 0) box.Aftershock(twist);
            Play(box, 12); // Long enough for the filter to settle.
            foreach (var twist in Twists.All) Assert.Equal((mix >> (int)twist & 1) != 0, box.IsOn(twist));
            return Play(box, 4);
        }).ToArray();
        for (var i = 0; i < mixes.Length; i++)
            for (var j = 0; j < i; j++)
                Assert.True(Loudness(mixes[i].Zip(mixes[j], (a, b) => a - b)) > 0.1 * Loudness(mixes[j]), $"{i} sounds like {j}");
    }

    [Fact]
    public void TurningOneOffLeavesTheOthersOn()
    {
        var box = Playing(4.5);
        foreach (var twist in Twists.All) box.Aftershock(twist);
        Play(box, 2);
        box.Aftershock(Twist.Threes);
        Play(box, 2);
        Assert.Equal((1, true, false, true), (box.Drops, box.IsOn(Twist.OctaveJumps), box.IsOn(Twist.Threes), box.IsOn(Twist.Rolling)));
    }

    [Fact]
    public void ABigDropLeavesItOn()
    {
        var box = Playing(0.5);
        box.Aftershock(Twist.Threes);
        Play(box, 2);
        box.HoldBigBuild(Hand.Keys, true);
        Play(box, 2);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, 12);
        Assert.Equal((2, true, false), (box.Drops, box.IsOn(Twist.Threes), box.IsOn(Twist.Rolling)));
    }

    [Fact]
    public void PressingTheOneABigDropMadeTurnsItOff()
    {
        var box = Playing(0.5);
        box.HoldBigBuild(Hand.Keys, true);
        Play(box, 8);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, 1);
        box.Aftershock(Twists.All.Single(box.IsOn));
        Play(box, 1);
        Assert.Equal((1, false), (box.Drops, box.IsShocking));
    }

    [Fact]
    public void EachMakesItsOwnChangeEveryTime()
    {
        var plain = Twists.All.Select(twist => Shocked(twist, 0)).ToArray();
        for (var i = 0; i < plain.Length; i++)
        {
            Assert.True(Difference(plain[i], Shocked((Twist)i, 1)) < 0.05);
            Assert.True(Difference(plain[i], plain[(i + 1) % plain.Length]) > 0.3);
        }

        static double Difference(float[] one, float[] other) => Loudness(one.Zip(other, (a, b) => a - b)) / Loudness(one);

        // How many kicks came before mustn't matter.
        static float[] Shocked(Twist twist, int kicks)
        {
            var pattern = Acid();
            pattern[Track.Chord, 6] = 0; // A gap for Rolling to fill.
            var box = new Groovebox(Rate, pattern);
            for (var i = 0; i < kicks; i++) box.HitKick(1);
            Play(box, 8);
            box.ToggleLoop();
            Play(box, 0.5);
            box.Aftershock(twist);
            var sound = Play(box, 8);
            Assert.True(box.IsOn(twist));
            return sound;
        }
    }

    [Fact]
    public void ItStartsWithOnlyAKick()
    {
        // With the loop stopped there's nothing else to hear, so any boom or crash would show.
        var (box, kick) = (new Groovebox(Rate, Acid()), new Groovebox(Rate, Acid()));
        box.Aftershock(Twist.Threes);
        kick.HitKick(1);
        Assert.Equal(Play(kick, 4), Play(box, 4));
    }

    [Fact]
    public void ItTakesOverFromABuildUp()
    {
        var box = Playing(0.5);
        box.HoldBuild(Hand.Keys, true);
        Play(box, 2);
        box.Aftershock(Twist.Threes);
        Play(box, 1);
        box.HoldBuild(Hand.Keys, false); // Too late to drop it again.
        Play(box, 2);
        Assert.Equal((BuildState.Off, 1, 1f), (box.Build, box.Drops, box.DropSize));
    }

    [Fact]
    public void ResettingTurnsItOff()
    {
        var box = Playing(4.5);
        box.Aftershock(Twist.Threes);
        Play(box, 2);
        box.Reset();
        Play(box, 1);
        Assert.False(box.IsShocking);
    }

    [Fact]
    public void ItStaysOnWhileTheLoopIsStopped()
    {
        var box = Playing(4.5);
        box.Aftershock(Twist.Threes);
        Play(box, 0.1);
        box.ToggleLoop();
        Play(box, 1);
        Assert.Equal((0, true), (box.Drops, box.IsOn(Twist.Threes)));
        box.ToggleLoop();
        Play(box, 1);
        Assert.Equal((0, true), (box.Drops, box.IsOn(Twist.Threes)));
    }

    [Fact]
    public void WithTheLoopStoppedItIsHeardStraightAway()
    {
        var box = new Groovebox(Rate, Acid());
        box.Aftershock(Twist.Threes);
        Assert.True(Loudness(Play(box, 0.5)) > 0.05);
        Assert.Equal((1, true), (box.Drops, box.IsShocking));
    }

    [Fact]
    public void ItNeverAllocates()
    {
        var box = Playing(0.5);
        var buffer = new float[Rate / 100];
        box.Aftershock(Twist.Threes);
        box.Read(buffer, 1);
        Assert.Equal(0, Allocations.In(600, () => box.Read(buffer, 1)));
    }
}
