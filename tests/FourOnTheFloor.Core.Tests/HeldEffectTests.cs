using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

/// <summary>Tape stop, echo out, jet sweep and crush.</summary>
public class HeldEffectTests
{
    private const int Rate = 48000;
    private const double Beat = 60.0 / Groovebox.DefaultBpm;

    public static TheoryData<Effect> Every => [.. Effects.All];

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)Math.Round(Rate * seconds)];
        for (var i = 0; i < sound.Length; i += 128) box.Read(sound.AsSpan(i, Math.Min(128, sound.Length - i)), 1);
        return sound;
    }

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    private static double Bass(float[] sound)
    {
        double re = 0, im = 0;
        for (var i = 0; i < sound.Length; i++)
        {
            re += sound[i] * Math.Cos(Math.Tau * 55 * i / Rate);
            im += sound[i] * Math.Sin(Math.Tau * 55 * i / Rate);
        }
        return Math.Sqrt(re * re + im * im) / sound.Length;
    }

    private static Groovebox Looping()
    {
        var box = new Groovebox(Rate);
        box.ToggleLoop();
        return box;
    }

    [Theory, MemberData(nameof(Every))]
    public void ChangesTheSoundThenComesBackExactlyInTime(Effect effect)
    {
        var (box, plain) = (Looping(), Looping());
        Play(box, Beat * 2.5);
        Play(plain, Beat * 2.5);
        box.HoldEffect(effect, Hand.Keys, true);
        Assert.NotEqual(Play(plain, Beat), Play(box, Beat));
        Assert.True(box.IsOn(effect));
        box.HoldEffect(effect, Hand.Keys, false);
        Play(box, Beat);
        Play(plain, Beat);
        Assert.False(box.IsOn(effect));
        Assert.Equal(Play(plain, Beat * 4), Play(box, Beat * 4));
    }

    [Theory]
    [InlineData(Effect.TapeStop, true)]
    [InlineData(Effect.EchoOut, true)]
    [InlineData(Effect.Jet, false)]
    [InlineData(Effect.Crush, false)]
    public void OnlyTheOnesThatTakeTheBeatAwayWaitForABeat(Effect effect, bool waits)
    {
        var box = Looping();
        box.HoldEffect(effect, Hand.Keys, true);
        Play(box, Beat * 2.5);
        box.HoldEffect(effect, Hand.Keys, false);
        Play(box, Beat * 0.45);
        Assert.Equal(waits, box.IsOn(effect));
        Play(box, Beat * 0.1);
        Assert.False(box.IsOn(effect));
    }

    [Fact]
    public void LettingGoJustAfterABeatCountsAsOnIt()
    {
        var box = Looping();
        box.HoldEffect(Effect.TapeStop, Hand.Keys, true);
        Play(box, Beat * 4 + 0.05);
        box.HoldEffect(Effect.TapeStop, Hand.Keys, false);
        Play(box, 0.001);
        Assert.False(box.IsOn(Effect.TapeStop));
    }

    [Fact]
    public void ATapJustAfterABeatStillLastsUntilTheNext()
    {
        var box = Looping();
        Play(box, Beat * 4 + 0.01);
        box.HoldEffect(Effect.TapeStop, Hand.Keys, true);
        Play(box, 0.05);
        box.HoldEffect(Effect.TapeStop, Hand.Keys, false);
        Play(box, Beat / 2);
        Assert.True(box.IsOn(Effect.TapeStop));
        Play(box, Beat / 2);
        Assert.False(box.IsOn(Effect.TapeStop));
    }

    [Fact]
    public void TapeStopIsSilentAfterABeat()
    {
        var box = Looping();
        box.HoldEffect(Effect.TapeStop, Hand.Keys, true);
        Assert.True(Loudness(Play(box, Beat * 1.01)) > 0.02);
        Assert.All(Play(box, Beat * 3), s => Assert.Equal(0, s));
    }

    [Fact]
    public void EchoOutFadesAway()
    {
        var box = Looping();
        Play(box, Beat * 4.5);
        box.HoldEffect(Effect.EchoOut, Hand.Keys, true);
        var first = Loudness(Play(box, Beat * 1.5));
        Play(box, Beat * 3);
        var later = Loudness(Play(box, Beat * 1.5));
        Assert.True(first > 0.02, $"first {first}");
        Assert.True(later < first / 2, $"later {later}, first {first}");
        Assert.True(later > 0.0005, $"later {later}");
    }

    [Fact]
    public void TheJetTakesTheBassOut()
    {
        var box = Looping();
        var before = Bass(Play(box, Beat));
        box.HoldEffect(Effect.Jet, Hand.Keys, true);
        var during = Bass(Play(box, Beat));
        Assert.True(during < 0.7 * before, $"during {during}, before {before}");
    }

    [Theory]
    [InlineData(Effect.TapeStop)]
    [InlineData(Effect.EchoOut)]
    public void TheDropEndsTheOnesThatWouldHideIt(Effect effect)
    {
        var box = Looping();
        box.HoldBuild(Hand.Keys, true);
        box.HoldEffect(effect, Hand.Window, true);
        Play(box, Beat * 3.5);
        box.HoldBuild(Hand.Keys, false);
        Play(box, Beat);
        Assert.Equal((BuildState.Off, false), (box.Build, box.IsOn(effect)));
    }

    [Theory, MemberData(nameof(Every))]
    public void GoesOnWhileAnyHandHoldsIt(Effect effect)
    {
        var box = Looping();
        box.HoldEffect(effect, Hand.Keys, true);
        box.HoldEffect(effect, Hand.Window, true);
        box.HoldEffect(effect, Hand.Keys, false);
        Play(box, Beat * 2);
        Assert.True(box.IsOn(effect));
        box.HoldEffect(effect, Hand.Window, false);
        Play(box, Beat);
        Assert.False(box.IsOn(effect));
    }

    [Theory, MemberData(nameof(Every))]
    public void StartsAndEndsWithoutAClick(Effect effect)
    {
        // A held bass-like tone has no sudden jumps of its own, so any here come from the effect.
        // Crush is made of jumps, so it only has to stay in range.
        if (effect == Effect.Crush) return;
        var (tape, echo, jet) = (new TapeStop(Rate, Groovebox.SlowestBpm), new EchoOut(Rate, Groovebox.SlowestBpm), new Jet(Rate));
        var (last, biggest) = (0f, 0f);
        for (var i = 0; i < Rate * 3; i++)
        {
            var tone = 0.5f * MathF.Sin(MathF.Tau * 110 * i / Rate);
            var on = i is > 50123 and < 71357;
            var heard = effect switch
            {
                Effect.TapeStop => tape.Next(tone, on, 23000),
                Effect.EchoOut => echo.Next(tone, on, 23000),
                _ => jet.Next(tone, on, 23000),
            };
            biggest = MathF.Max(biggest, MathF.Abs(heard - last));
            last = heard;
        }
        Assert.True(biggest < 0.03f, $"jumped by {biggest}");
    }
}
