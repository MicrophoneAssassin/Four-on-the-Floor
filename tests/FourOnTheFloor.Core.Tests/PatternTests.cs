using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class PatternTests
{
    private const int Rate = 48000;
    private const double Step = 60 / Groovebox.Bpm / 4;

    private static Pattern Only(Track track, int step, int value = Pattern.On)
    {
        var pattern = new Pattern();
        pattern.Clear(Track.Kick);
        pattern[track, step] = value;
        return pattern;
    }

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        box.Read(sound, 1);
        return sound;
    }

    private static float[] Loop(Pattern pattern, double seconds)
    {
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        return Play(box, seconds);
    }

    private static float Peak(IEnumerable<float> sound) => sound.Max(Math.Abs);

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    [Theory]
    [InlineData(Track.Kick, 1)]
    [InlineData(Track.Clap, 1)]
    [InlineData(Track.ClosedHat, 1)]
    [InlineData(Track.OpenHat, 1)]
    [InlineData(Track.Chord, 60)]
    public void EachTrackPlaysOnItsStep(Track track, int value)
    {
        var sound = Loop(Only(track, 5, value), 8 * Step);
        var at = (int)(5 * Step * Rate);
        Assert.Equal(0, Peak(sound[..(at - 2)]));
        Assert.True(Peak(sound[at..(at + 960)]) > 0.05);
    }

    [Fact]
    public void RepeatsEveryBar()
    {
        var sound = Loop(Only(Track.Clap, 15), 32 * Step);
        Assert.True(Peak(sound[(int)(31 * Step * Rate)..]) > 0.05);
        Assert.Equal(0, Peak(sound[(int)(20 * Step * Rate)..(int)(30.9 * Step * Rate)]));
    }

    [Fact]
    public void MutedTracksAreSilentUntilUnmuted()
    {
        var pattern = new Pattern();
        pattern.ToggleMute(Track.Kick);
        Assert.Equal(0, Peak(Loop(pattern, 1)));
        pattern.ToggleMute(Track.Kick);
        Assert.True(Peak(Loop(pattern, 1)) > 0.3);
    }

    [Fact]
    public void CanBeChangedWhilePlaying()
    {
        var box = new Groovebox(Rate, Only(Track.Clap, 0, 0));
        box.ToggleLoop();
        Assert.Equal(0, Peak(Play(box, 4 * Step)));
        box.Pattern[Track.Clap, 6] = Pattern.On;
        Assert.True(Peak(Play(box, 4 * Step)) > 0.05);
    }

    [Fact]
    public void ClosedHatCutsTheOpenHatShort()
    {
        var open = Loop(Only(Track.OpenHat, 0), 2 * Step);
        var pattern = Only(Track.OpenHat, 0);
        pattern[Track.ClosedHat, 1] = Pattern.On;
        var cut = Loop(pattern, 2 * Step);
        var late = (int)(1.7 * Step * Rate);
        Assert.True(Loudness(cut[late..]) < 0.5 * Loudness(open[late..]));
    }

    [Fact]
    public void SaysWhichStepIsPlaying()
    {
        var box = new Groovebox(Rate);
        Assert.Equal(-1, box.PlayingStep);
        box.ToggleLoop();
        Play(box, 3.5 * Step);
        Assert.Equal(3, box.PlayingStep);
        Play(box, 14 * Step);
        Assert.Equal(1, box.PlayingStep);
        box.ToggleLoop();
        Play(box, 0.01);
        Assert.Equal(-1, box.PlayingStep);
    }

    [Fact]
    public void HouseBeatStaysClearOfTheLimit() =>
        // The peak rounding starts to be heard as distortion close to 1.
        Assert.InRange(Peak(Loop(Pattern.House(), 4)), 0.5, 0.95);
}
