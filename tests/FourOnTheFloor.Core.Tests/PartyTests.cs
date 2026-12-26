using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

/// <summary>The build-up, its drop and the stutter.</summary>
public class PartyTests
{
    private const int Rate = 48000;
    private const double Beat = 60.0 / Groovebox.DefaultBpm;
    private const double Sixteenth = Beat / 4;

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)Math.Round(Rate * seconds)];
        for (var i = 0; i < sound.Length; i += 128) box.Read(sound.AsSpan(i, Math.Min(128, sound.Length - i)), 1);
        return sound;
    }

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    private static void Tap(Groovebox box, Hand hand = Hand.Keys)
    {
        box.HoldBuild(hand, true);
        box.HoldBuild(hand, false);
    }

    private static Groovebox Looping(Pattern? pattern = null)
    {
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        return box;
    }

    [Fact]
    public void HoldingThenLettingGoDropsOnTheNextBeat()
    {
        var box = Looping();
        box.HoldBuild(Hand.Keys, true);
        Play(box, Beat * 2.5);
        box.HoldBuild(Hand.Keys, false);
        Play(box, Beat * 0.45);
        Assert.Equal(BuildState.Dropping, box.Build);
        Play(box, Beat * 0.1); // Over the line into beat 4.
        Assert.Equal(BuildState.Off, box.Build);
        Assert.Equal(0, box.BuildLevel);
    }

    [Theory]
    [InlineData(0.01, true)]
    [InlineData(0.08, true)]
    [InlineData(0.1, false)]
    [InlineData(-0.01, false)] // Just before a beat still waits for it.
    public void LettingGoJustAfterABeatDropsStraightAway(double late, bool now)
    {
        var box = Looping();
        box.HoldBuild(Hand.Keys, true);
        Play(box, Beat * 4 + late);
        box.HoldBuild(Hand.Keys, false);
        Play(box, 0.001);
        Assert.Equal(now ? BuildState.Off : BuildState.Dropping, box.Build);
    }

    [Fact]
    public void ASecondTapJustAfterABeatDropsStraightAway()
    {
        var box = Looping();
        Tap(box);
        Play(box, Beat * 4 + 0.03);
        Tap(box);
        Play(box, 0.001);
        Assert.Equal(BuildState.Off, box.Build);
    }

    [Fact]
    public void ALateDropLeavesTheLoopInTime()
    {
        var box = Looping();
        box.HoldBuild(Hand.Keys, true);
        Play(box, Beat * 4 + 0.03);
        box.HoldBuild(Hand.Keys, false);
        Play(box, Beat - 0.04);
        Assert.Equal(3, box.PlayingStep);
        Play(box, 0.02);
        Assert.Equal(4, box.PlayingStep);
    }

    [Fact]
    public void ATapKeepsBuildingUntilTappedAgain()
    {
        var box = Looping();
        Tap(box);
        Play(box, Beat * 12.5); // Between beats, so the drop has to wait.
        Assert.Equal(BuildState.Building, box.Build);
        Assert.Equal(1, box.BuildLevel);
        Tap(box);
        Play(box, 0.01);
        Assert.Equal(BuildState.Dropping, box.Build);
        Play(box, Beat);
        Assert.Equal(BuildState.Off, box.Build);
    }

    [Fact]
    public void OnlyTheHandThatStartedItCanLetGo()
    {
        var box = Looping();
        box.HoldBuild(Hand.Midi, true);
        Play(box, Beat * 2.5);
        box.HoldBuild(Hand.Keys, false); // Such as the window losing the keyboard.
        Play(box, 0.01);
        Assert.Equal(BuildState.Building, box.Build);
        box.HoldBuild(Hand.Midi, false);
        Play(box, 0.01);
        Assert.Equal(BuildState.Dropping, box.Build);
    }

    [Fact]
    public void WithTheLoopStoppedItDropsStraightAway()
    {
        var box = new Groovebox(Rate);
        Tap(box);
        Play(box, 2);
        Tap(box);
        var sound = Play(box, 0.05);
        Assert.Equal(BuildState.Off, box.Build);
        Assert.True(sound.Max(Math.Abs) > 0.3);
    }

    [Fact]
    public void StoppingTheLoopEndsItWithoutADrop()
    {
        var box = Looping();
        Tap(box);
        Play(box, 2);
        box.ToggleLoop();
        Play(box, 0.05);
        Assert.Equal(BuildState.Off, box.Build);
        Play(box, 3);
        Assert.True(Play(box, 0.5).Max(Math.Abs) < 0.001);
    }

    [Fact]
    public void TheBuildTakesTheKickAwayAndTheDropBringsItBack()
    {
        // The strength of the bass in the first part of a beat.
        static double Bass(float[] sound)
        {
            double re = 0, im = 0;
            for (var i = 0; i < Rate / 10; i++)
            {
                re += sound[i] * Math.Cos(Math.Tau * 55 * i / Rate);
                im += sound[i] * Math.Sin(Math.Tau * 55 * i / Rate);
            }
            return Math.Sqrt(re * re + im * im) / (Rate / 10);
        }
        var box = Looping();
        var before = Bass(Play(box, Beat));
        Tap(box);
        Play(box, Beat * 11);
        var built = Bass(Play(box, Beat));
        Tap(box);
        Play(box, Beat); // Waits for the drop.
        var dropped = Bass(Play(box, Beat));
        Assert.True(built < 0.1 * before, $"built {built}, before {before}");
        Assert.True(dropped > 0.7 * before, $"dropped {dropped}, before {before}");
    }

    [Fact]
    public void TheRiserGrowsEvenWithNothingPlaying()
    {
        var box = new Groovebox(Rate) { FilterOpen = 0 };
        Tap(box);
        var early = Loudness(Play(box, Beat));
        Play(box, Beat * 7);
        var late = Loudness(Play(box, Beat));
        Assert.True(late > 0.02, $"late {late}");
        Assert.True(late > 4 * early, $"late {late}, early {early}");
    }

    [Fact]
    public void TheEffectsLeaveThePatternAlone()
    {
        var pattern = StarterBeats.For(0);
        var (was, settings) = (pattern.Copy(), Settings(pattern));
        var box = Looping(pattern);
        box.HoldStutter(Hand.Keys, true);
        Tap(box);
        Play(box, 3);
        Assert.Equal(settings, Settings(pattern));
        Tap(box);
        Play(box, 1);
        Assert.Equal(settings, Settings(pattern));
        Assert.True(pattern.Matches(was));

        static object Settings(Pattern p) => (p.Bpm, p.Swing, p.FilterOpen, p.Pump, p.Echo, p.Reverb);
    }

    [Fact]
    public void AfterTheDropTheBeatSoundsAsItDid()
    {
        var plain = Looping(StarterBeats.For(0));
        var played = Looping(StarterBeats.For(0));
        Play(plain, Beat);
        Play(played, Beat);
        Tap(played);
        Play(plain, Beat * 8);
        Play(played, Beat * 8);
        Tap(played);
        // Long enough for the crash and reverb to die away.
        Play(plain, Beat * 24);
        Play(played, Beat * 24);
        var (a, b) = (Play(plain, Beat * 4), Play(played, Beat * 4));
        // The hats are hiss, which carries on from wherever it was, so compare loudness.
        Assert.Equal(Loudness(a), Loudness(b), 0.01);
    }

    [Fact]
    public void StutterRepeatsASixteenthFromTheNextEighth()
    {
        var box = Looping(StarterBeats.For(0));
        var plain = Looping(StarterBeats.For(0));
        Play(box, Sixteenth * 0.5);
        Play(plain, Sixteenth * 0.5);
        box.HoldStutter(Hand.Keys, true);
        // Nothing changes until the eighth note, nor in the first pass, which is being recorded.
        var (before, clean) = (Play(box, Sixteenth * 2), Play(plain, Sixteenth * 2));
        Assert.Equal(clean, before);
        Play(box, Sixteenth * 0.5);
        var repeats = Play(box, Sixteenth * 4);
        var length = (int)(Rate * Beat / 4);
        Assert.Equal(repeats[..length], repeats[length..(2 * length)]);
        Assert.Equal(repeats[..length], repeats[(2 * length)..(3 * length)]);
        Assert.True(box.Stuttering);
    }

    [Fact]
    public void LettingGoOfTheStutterComesBackInTime()
    {
        var box = Looping();
        var plain = Looping();
        box.HoldStutter(Hand.Window, true);
        Play(box, Beat * 2);
        Play(plain, Beat * 2);
        box.HoldStutter(Hand.Window, false);
        Play(box, Beat);
        Play(plain, Beat);
        Assert.False(box.Stuttering);
        Assert.Equal(Play(plain, Beat * 4), Play(box, Beat * 4));
    }

    [Fact]
    public void ATappedStutterRepeatsOnceAndEnds()
    {
        var box = Looping();
        Play(box, Sixteenth * 0.5);
        box.HoldStutter(Hand.Keys, true);
        box.HoldStutter(Hand.Keys, false);
        Play(box, 0.01);
        Assert.True(box.Stuttering);
        Play(box, Beat * 2);
        Assert.False(box.Stuttering);
    }

    [Fact]
    public void StutterGoesOnWhileAnyHandHoldsIt()
    {
        var box = Looping();
        box.HoldStutter(Hand.Keys, true);
        box.HoldStutter(Hand.Midi, true);
        Play(box, Beat);
        box.HoldStutter(Hand.Keys, false);
        Play(box, Beat);
        Assert.True(box.Stuttering);
        box.HoldStutter(Hand.Midi, false);
        Play(box, Beat);
        Assert.False(box.Stuttering);
    }

    [Fact]
    public void TheDropEndsAStutter()
    {
        var box = Looping();
        Tap(box);
        box.HoldStutter(Hand.Window, true);
        Play(box, Beat * 4);
        Tap(box);
        Play(box, Beat);
        Assert.False(box.Stuttering);
    }

    [Fact]
    public void StaysInRangeAndDoesNotAllocate()
    {
        var box = new Groovebox(Rate, StarterBeats.For(0)) { Echo = 100, Reverb = 100 };
        var buffer = new float[256];
        box.ToggleLoop();
        box.Read(buffer, 2);
        var (allocated, peak) = (0L, 0f);
        for (var round = 0; round < 8; round++)
        {
            box.PlayChord(60, 1);
            box.HoldStutter(Hand.Keys, round % 2 == 0);
            foreach (var effect in Effects.All) box.HoldEffect(effect, Hand.Keys, (round >> (int)effect) % 2 == 0);
            Tap(box);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 700; i++)
            {
                box.Read(buffer, 2);
                foreach (var s in buffer) peak = MathF.Max(peak, MathF.Abs(s));
            }
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Assert.Equal(0, allocated);
        Assert.InRange(peak, 0.5, 1); // Also fails if it isn't a number.
    }
}
