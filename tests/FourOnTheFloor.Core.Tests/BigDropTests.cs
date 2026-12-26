using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

/// <summary>The big drop and the squelch.</summary>
public class BigDropTests
{
    private const int Rate = 48000;
    private const double Beat = 60.0 / Groovebox.DefaultBpm;

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)Math.Round(Rate * seconds)];
        for (var i = 0; i < sound.Length; i += 128) box.Read(sound.AsSpan(i, Math.Min(128, sound.Length - i)), 1);
        return sound;
    }

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    private static Groovebox Building(double beats, Pattern? pattern = null)
    {
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        box.HoldBigBuild(Hand.Keys, true);
        Play(box, Beat * beats);
        return box;
    }

    /// <summary>An acid line on every other step, with the filter partly open.</summary>
    private static Pattern Acid()
    {
        var pattern = new Pattern { Genre = Genre.Acid, FilterOpen = 0.3f };
        for (var step = 0; step < Pattern.Steps; step += 2) pattern[Track.Chord, step] = 57;
        return pattern;
    }

    [Fact]
    public void ItGoesSilentForABeatAndThenDrops()
    {
        var box = Building(4.5);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, Beat * 0.4);
        Assert.Equal(BuildState.Dropping, box.Build);
        Assert.False(box.IsSilence);
        Play(box, Beat * 0.2); // Into the next beat.
        Assert.True(box.IsSilence);
        Assert.Equal(0, Loudness(Play(box, Beat * 0.85)));
        Assert.Equal(0, box.Drops);
        var drop = Play(box, Beat * 0.5);
        Assert.Equal(1, box.Drops);
        Assert.Equal(BuildState.Off, box.Build);
        Assert.False(box.IsSilence);
        Assert.True(Loudness(drop) > 0.1);
    }

    [Fact]
    public void LettingGoJustAfterABeatIsSilentStraightAway()
    {
        var box = Building(4 + 0.03 / Beat);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, 0.01);
        Assert.True(box.IsSilence);
        box.HoldBigBuild(Hand.Window, true); // Pressing during it changes nothing.
        Play(box, 0.01);
        Assert.True(box.IsSilence);
        Play(box, Beat);
        Assert.Equal(1, box.Drops);
    }

    [Fact]
    public void ItIsBiggerTheLongerItBuilds()
    {
        var sizes = new[] { 2.5, 8.5, 20.5 }.Select(beats =>
        {
            var box = Building(beats);
            box.HoldBigBuild(Hand.Keys, false);
            Play(box, Beat * 2);
            return box.DropSize;
        }).ToArray();
        Assert.True(sizes[0] > 0 && sizes[0] < sizes[1] && sizes[1] < sizes[2]);
        Assert.Equal(1, sizes[2]);
    }

    [Fact]
    public void TheUsualDropHasNoSilenceOrSize()
    {
        var box = new Groovebox(Rate);
        box.ToggleLoop();
        box.HoldBuild(Hand.Keys, true);
        Play(box, Beat * 4.5);
        Assert.False(box.IsBigBuild);
        box.HoldBuild(Hand.Keys, false);
        Play(box, Beat * 0.6);
        Assert.Equal((1, 0f, false), (box.Drops, box.DropSize, box.IsSilence));
    }

    [Fact]
    public void TheRollSpeedsUp()
    {
        var pattern = new Pattern();
        pattern.Clear();
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        box.HoldBigBuild(Hand.Keys, true);
        var hits = new List<int>();
        for (var bar = 0; bar < 4; bar++)
        {
            var before = box.Rolls;
            Play(box, Beat * 4);
            hits.Add(box.Rolls - before);
        }
        Assert.InRange(hits[0], 4, 5);
        Assert.InRange(hits[1], 8, 9);
        Assert.InRange(hits[2], 16, 17);
        Assert.InRange(hits[3], 31, 33);
    }

    [Fact]
    public void ItNeverChangesThePatternAndWearsOff()
    {
        var pattern = Acid();
        var before = pattern.Copy();
        var box = Building(16.5, pattern);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, Beat * 12);
        Assert.True(pattern.Matches(before));
        Assert.Equal(before.FilterOpen, box.FilterOpen);

        // Two bars after the drop it's back to what the pattern would sound like on its own.
        var plain = new Groovebox(Rate, before);
        plain.ToggleLoop();
        Play(plain, Beat * 40);
        Play(box, Beat * 11.5);
        Assert.InRange(Loudness(Play(box, Beat * 4)) / Loudness(Play(plain, Beat * 4)), 0.97, 1.03);
    }

    [Fact]
    public void StoppingTheLoopEndsItWithoutADrop()
    {
        var box = Building(4.5);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, Beat);
        Assert.True(box.IsSilence);
        box.ToggleLoop();
        Play(box, 0.01);
        Assert.Equal((BuildState.Off, false, 0), (box.Build, box.IsSilence, box.Drops));
    }

    [Fact]
    public void WithTheLoopStoppedItDropsStraightAway()
    {
        var box = new Groovebox(Rate);
        box.HoldBigBuild(Hand.Keys, true);
        Play(box, Beat * 2);
        box.HoldBigBuild(Hand.Keys, false);
        Play(box, 0.01);
        Assert.Equal((BuildState.Off, 1), (box.Build, box.Drops));
    }

    public static TheoryData<Sound> Leads => [.. Sounds.For(Track.Chord)];

    [Theory, MemberData(nameof(Leads))]
    public void SquelchChangesEverySoundAndStaysSafe(Sound lead)
    {
        float[] With(int squelch)
        {
            var pattern = Acid();
            pattern.Clear(Track.Kick);
            pattern.Pump = 0;
            pattern.Squelch = squelch;
            pattern.Choose(Track.Chord, lead);
            var box = new Groovebox(Rate, pattern);
            box.ToggleLoop();
            Play(box, 0.1); // The knobs glide to where they start.
            // Sweeps the filter all the way, where a strong whistle is most likely to go wrong.
            var sound = new List<float>();
            for (var i = 0; i <= 10; i++)
            {
                box.FilterOpen = i / 10f;
                sound.AddRange(Play(box, 0.05));
            }
            return [.. sound];
        }
        var (least, usual, most) = (With(0), With(50), With(100));
        Assert.All(most, s => Assert.InRange(s, -1, 1));
        Assert.True(Loudness(most.Zip(usual, (a, b) => a - b)) > 0.05 * Loudness(usual));
        Assert.True(Loudness(least.Zip(usual, (a, b) => a - b)) > 0.05 * Loudness(usual));
        Assert.InRange(Loudness(most) / Loudness(usual), 0.5, 3);
    }

    [Fact]
    public void SquelchIsSavedCopiedAndHeldByAChain()
    {
        var path = Path.Combine(Path.GetTempPath(), $"squelch-{Guid.NewGuid()}.json");
        try
        {
            var book = PatternBook.Open(path, out _);
            Assert.Equal(Groovebox.DefaultSquelch, book[16].Squelch);
            book[16].Squelch = 90;
            book.Save();
            Assert.Equal(90, PatternBook.Open(path, out _)[16].Squelch);
            Assert.Equal(90, book[16].Copy().Squelch);
        }
        finally
        {
            File.Delete(path);
        }
        var pattern = new Pattern();
        var box = new Groovebox(Rate, pattern);
        box.PlayChain([pattern]);
        box.Squelch = 80;
        Assert.Equal((80, 50), (box.Squelch, pattern.Squelch));
        box.EndChain();
        Assert.Equal(50, box.Squelch);
    }

    [Fact]
    public void MakingABigDropNeverAllocates()
    {
        var box = Building(1, Acid());
        var buffer = new float[Rate / 100];
        box.Read(buffer, 1);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 800; i++) box.Read(buffer, 1);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
