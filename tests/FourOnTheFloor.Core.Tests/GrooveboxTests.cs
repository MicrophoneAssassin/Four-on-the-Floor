using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class GrooveboxTests
{
    private const int Rate = 48000;

    /// <summary>One channel, read in small pieces as a sound card would.</summary>
    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        for (var i = 0; i < sound.Length; i += 128) box.Read(sound.AsSpan(i, Math.Min(128, sound.Length - i)), 1);
        return sound;
    }

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    /// <summary>How much of one pitch is in the sound.</summary>
    private static double Strength(float[] sound, double hertz)
    {
        double re = 0, im = 0;
        for (var i = 0; i < sound.Length; i++)
        {
            re += sound[i] * Math.Cos(Math.Tau * hertz * i / Rate);
            im += sound[i] * Math.Sin(Math.Tau * hertz * i / Rate);
        }
        return Math.Sqrt(re * re + im * im) / sound.Length;
    }

    private static double Pitch(double note) => 440 * Math.Pow(2, (note - 69) / 12);

    [Fact]
    public void SilentUntilPlayed() => Assert.All(Play(new(Rate), 0.1), s => Assert.Equal(0, s));

    [Fact]
    public void KickIsHeardWithinTwoMilliseconds()
    {
        var box = new Groovebox(Rate);
        box.HitKick(1);
        Assert.True(Play(box, 0.002).Max(Math.Abs) > 0.1);
    }

    [Fact]
    public void KickStops()
    {
        var box = new Groovebox(Rate);
        box.HitKick(1);
        Play(box, 0.7);
        Assert.True(Play(box, 0.1).Max(Math.Abs) < 0.001);
    }

    [Fact]
    public void LoopKicksOnEveryBeatUntilStopped()
    {
        var box = new Groovebox(Rate);
        box.ToggleLoop();
        var beat = 60.0 / Groovebox.DefaultBpm;
        var sound = Play(box, beat * 64);
        for (var i = 1; i < 64; i++)
        {
            // Quiet just before each beat, loud just after, still true a minute's worth of beats later.
            var at = (int)(i * beat * Rate);
            Assert.True(Loudness(sound[(at + 10)..(at + 970)]) > 4 * Loudness(sound[(at - 970)..(at - 10)]), $"beat {i}");
        }

        box.ToggleLoop();
        Play(box, 1);
        Assert.True(Play(box, 1).Max(Math.Abs) < 0.001);
    }

    [Fact]
    public void ChordIsAMinorNinth()
    {
        var box = new Groovebox(Rate);
        box.PlayChord(57, 1);
        var sound = Play(box, 0.5);
        var wrong = new[] { 1, 4, 6, 9 }.Max(n => Strength(sound, Pitch(57 + n)));
        Assert.All(new[] { 0, 3, 7, 10, 14 }, n => Assert.True(Strength(sound, Pitch(57 + n)) > 2 * wrong, $"{n} semitones up"));
    }

    [Fact]
    public void ShuttingTheFilterTakesTheTopOff()
    {
        // Not overall loudness: the filter's resonance boosts notes near the cutoff, so half open can be the loudest.
        static double Top(float open)
        {
            var box = new Groovebox(Rate);
            box.SetFilter(open);
            Play(box, 0.2);
            box.PlayChord(60, 1);
            var sound = Play(box, 0.3);
            // The root's overtones from about 3 to 8 kHz.
            return Enumerable.Range(12, 19).Sum(n => Strength(sound, Pitch(60) * n));
        }
        double shut = Top(0), quarter = Top(0.25f), half = Top(0.5f), open = Top(1);
        Assert.True(open > 4 * half, $"open {open}, half {half}");
        Assert.True(half > 4 * quarter, $"half {half}, quarter {quarter}");
        Assert.True(quarter > 4 * shut, $"quarter {quarter}, shut {shut}");
    }

    /// <summary>A kick, then a chord some time after it.</summary>
    private static float[] KickThenChord(int pump, double wait, float velocity = 1)
    {
        var box = new Groovebox(Rate) { Pump = pump };
        Play(box, 0.1);
        if (velocity > 0) box.HitKick(velocity);
        Play(box, wait);
        box.PlayChord(72, 1);
        return Play(box, 0.1);
    }

    [Fact]
    public void KickTurnsTheChordsDown()
    {
        // The chord's fifth, which is well above the kick.
        static double Chord(int pump, float velocity) => Strength(KickThenChord(pump, 0.01, velocity), Pitch(79));
        double off = Chord(0, 1), half = Chord(50, 1), full = Chord(100, 1), soft = Chord(100, 0.3f);
        Assert.True(half < 0.75 * off, $"half {half}, off {off}");
        Assert.True(full < 0.5 * half, $"full {full}, half {half}");
        Assert.True(soft > 2 * full, $"soft {soft}, full {full}");
    }

    [Fact]
    public void ChordsAreBackBeforeTheNextBeatAtTheFastestTempo() =>
        Assert.Equal(KickThenChord(0, 60.0 / Groovebox.FastestBpm - 0.1), KickThenChord(100, 60.0 / Groovebox.FastestBpm - 0.1));

    [Fact]
    public void NoKickNoPump() => Assert.Equal(KickThenChord(0, 0.01, 0), KickThenChord(100, 0.01, 0));

    [Fact]
    public void PumpStaysInRange()
    {
        var box = new Groovebox(Rate) { Pump = -5 };
        Assert.Equal(0, box.Pump);
        box.Pump = 105;
        Assert.Equal(100, box.Pump);
    }

    [Fact]
    public void FilterStepsAddUpBeforeAnySoundIsRead()
    {
        var box = new Groovebox(Rate);
        for (var i = 0; i < 3; i++) box.SetFilter(box.FilterOpen - 0.05f);
        Assert.Equal(0.85, box.FilterOpen, 0.001);
    }

    [Fact]
    public void StaysInRangeWhenHammered()
    {
        var box = new Groovebox(Rate) { Echo = 100, Reverb = 100 };
        box.ToggleLoop();
        for (var i = 0; i < 200; i++)
        {
            box.HitKick(1);
            box.PlayChord(i % 128, 1);
            box.SetFilter(i % 2);
            Assert.All(Play(box, 0.02), s => Assert.InRange(s, -1, 1)); // Also fails if it isn't a number.
        }
    }

    [Fact]
    public void ReadingDoesNotAllocate()
    {
        var box = new Groovebox(Rate, StarterBeats.For(0)) { Echo = 50, Reverb = 50 };
        var buffer = new float[256];
        box.ToggleLoop();
        box.PlayChord(60, 1);
        box.Read(buffer, 2);
        for (var i = 0; i < 20; i++) box.PlayChord(60, 1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) box.Read(buffer, 2); // More than a whole bar.
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void OnlyTheFirstTwoChannelsGetSound()
    {
        var box = new Groovebox(Rate);
        var buffer = Enumerable.Repeat(9f, 6 * 100).ToArray();
        box.HitKick(1);
        box.Read(buffer, 6);
        Assert.NotEqual(0, buffer[6 * 50]);
        Assert.Equal(buffer[6 * 50], buffer[6 * 50 + 1]);
        Assert.Equal(new float[4], buffer[(6 * 50 + 2)..(6 * 51)]);
    }
}

public class MidiMessageTests
{
    [Theory]
    [InlineData(0x64_2C_99, MidiKind.NoteOn, 10, 44, 100)]
    [InlineData(0x00_2C_99, MidiKind.NoteOff, 10, 44, 0)]
    [InlineData(0x40_3C_80, MidiKind.NoteOff, 1, 60, 64)]
    [InlineData(0x7F_01_B0, MidiKind.Control, 1, 1, 127)]
    [InlineData(0x40_00_E0, MidiKind.Other, 1, 0, 64)]
    public void Reads(int raw, MidiKind kind, int channel, int number, int value) =>
        Assert.Equal(new MidiMessage(kind, channel, number, value), MidiMessage.Read(raw));
}
