using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class EffectsTests
{
    private const int Rate = 48000;

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        box.Read(sound, 1);
        return sound;
    }

    private static float[] Chord(Groovebox box, double seconds)
    {
        Play(box, 0.2); // Lets the knobs settle.
        box.PlayChord(60, 1);
        return Play(box, seconds);
    }

    private static float Peak(IEnumerable<float> sound) => sound.Max(Math.Abs);

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    [Theory]
    [InlineData(100)]
    [InlineData(124)]
    [InlineData(140)]
    public void EchoRepeatsEveryThreeSteps(int bpm)
    {
        var dry = Chord(new(Rate) { Bpm = bpm }, 2);
        var wet = Chord(new(Rate) { Bpm = bpm, Echo = 100 }, 2);
        var echo = wet.Zip(dry, (w, d) => w - d).ToArray();
        var due = (int)(60.0 / bpm * 0.75 * Rate);
        Assert.Equal(0, Peak(echo[..(due - 2)]));
        Assert.True(Peak(echo[due..(due + 960)]) > 0.05);
    }

    [Fact]
    public void EachRepeatIsQuieterUntilThereAreNone()
    {
        var sound = Chord(new(Rate) { Echo = 100 }, 20);
        var gap = (int)(60.0 / Groovebox.DefaultBpm * 0.75 * Rate);
        // From the third repeat the chord itself has finished.
        var repeats = Enumerable.Range(3, 5).Select(i => Loudness(sound[(i * gap)..((i + 1) * gap)])).ToArray();
        for (var i = 1; i < repeats.Length; i++) Assert.InRange(repeats[i], 0.1 * repeats[i - 1], 0.7 * repeats[i - 1]);
        Assert.True(Peak(sound[(18 * Rate)..]) < 0.0001);
    }

    [Fact]
    public void ANewChordClearsAwayTheOldRepeats()
    {
        var gap = (int)(60.0 / Groovebox.DefaultBpm * 0.75 * Rate);
        // Just the echo, from when a second chord lands on the first one's repeat until the second's own repeat is due.
        double Echo(bool second)
        {
            float[] Sound(int amount)
            {
                var box = new Groovebox(Rate) { Echo = amount };
                Chord(box, (double)gap / Rate);
                if (second) box.PlayChord(60, 1);
                return Play(box, 0.2);
            }
            return Loudness(Sound(100).Zip(Sound(0), (wet, dry) => wet - dry));
        }
        Assert.True(Echo(second: true) < 0.35 * Echo(second: false));
    }

    [Fact]
    public void TurningTheEchoDownLetsTheRepeatsRingOut()
    {
        var box = new Groovebox(Rate) { Echo = 100 };
        Chord(box, 1);
        box.Echo = 0;
        Assert.True(Peak(Play(box, 0.5)) > 0.02);
        Play(box, 15);
        Assert.True(Peak(Chord(box, 2)[(int)(1.2 * Rate)..]) < 0.0001); // A new chord isn't repeated.
    }

    [Fact]
    public void ReverbLastsLongerThanTheChordThenFades()
    {
        var dry = Chord(new(Rate), 8);
        var wet = Chord(new(Rate) { Reverb = 100 }, 8);
        Assert.Equal(0, Peak(dry[Rate..]));
        Assert.True(Peak(wet[Rate..(Rate * 5 / 4)]) > 0.005);
        Assert.True(Peak(wet[(7 * Rate)..]) < 0.0001);
    }

    [Fact]
    public void TheKickStaysDry()
    {
        static float[] Kick(int amount)
        {
            var box = new Groovebox(Rate) { Echo = amount, Reverb = amount };
            box.HitKick(1);
            return Play(box, 2);
        }
        Assert.Equal(Kick(0), Kick(100));
    }

    [Fact]
    public void ChangingTempoWhileItRepeatsDoesNotClick()
    {
        static float Jump(bool change)
        {
            var box = new Groovebox(Rate) { Echo = 100 };
            Chord(box, 1);
            var biggest = 0f;
            for (var i = 0; i < 40; i++)
            {
                if (change) box.Bpm = i % 2 == 0 ? Groovebox.SlowestBpm : Groovebox.FastestBpm;
                var sound = Play(box, 0.05);
                for (var s = 1; s < sound.Length; s++) biggest = Math.Max(biggest, Math.Abs(sound[s] - sound[s - 1]));
            }
            return biggest;
        }
        Assert.True(Jump(true) < 1.5 * Jump(false));
    }

    [Fact]
    public void HouseBeatStaysClearOfTheLimitWithEffectsHalfUp()
    {
        var box = new Groovebox(Rate, StarterBeats.For(0)) { Echo = 50, Reverb = 50 };
        box.ToggleLoop();
        Assert.InRange(Peak(Play(box, 8)), 0.5, 0.95);
    }

    [Fact]
    public void AmountsStayInRange()
    {
        var box = new Groovebox(Rate) { Echo = -5, Reverb = 105 };
        Assert.Equal((0, 100), (box.Echo, box.Reverb));
    }
}
