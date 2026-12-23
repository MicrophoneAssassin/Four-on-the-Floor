using System.Text.Json;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class RemoteTests
{
    private const int Rate = 48000;

    private readonly Groovebox _box = new(Rate);

    private float Peak()
    {
        var sound = new float[Rate / 5];
        _box.Read(sound, 1);
        return sound.Max(Math.Abs);
    }

    [Theory]
    [InlineData("kick")]
    [InlineData("chord 60")]
    [InlineData("play")]
    public void MakesSound(string message)
    {
        Assert.True(Remote.Handle(_box, message));
        Assert.True(Peak() > 0.05);
    }

    [Fact]
    public void PutsTheLastChordInTheGridAndTakesItOut()
    {
        Remote.Handle(_box, "chord 62");
        Remote.Handle(_box, "step 4 3");
        Assert.Equal(62, _box.Pattern[Track.Chord, 3]);
        Remote.Handle(_box, "step 4 3");
        Assert.Equal(0, _box.Pattern[Track.Chord, 3]);
        Remote.Handle(_box, "step 1 15");
        Assert.Equal(Pattern.On, _box.Pattern[Track.Clap, 15]);
    }

    [Fact]
    public void TurnsRowsAndKnobs()
    {
        foreach (var message in new[] { "mute 2", "filter 40", "pump 10", "echo 20", "reverb 999" }) Assert.True(Remote.Handle(_box, message));
        Assert.True(_box.Pattern.IsMuted(Track.ClosedHat));
        Assert.Equal(0.4f, _box.FilterOpen, 0.001f);
        Assert.Equal((10, 20, 100), (_box.Pump, _box.Echo, _box.Reverb));
    }

    [Theory]
    [InlineData("")]
    [InlineData("dance")]
    [InlineData("kick 1")]
    [InlineData("chord")]
    [InlineData("chord 0")]
    [InlineData("chord 128")]
    [InlineData("chord x")]
    [InlineData("mute 5")]
    [InlineData("mute -1")]
    [InlineData("step 0 16")]
    [InlineData("step 0 -1")]
    [InlineData("step 5 0")]
    [InlineData("filter 99999999999")]
    public void RefusesNonsense(string message)
    {
        var before = Remote.Describe(_box);
        Assert.False(Remote.Handle(_box, message));
        Assert.Equal(before, Remote.Describe(_box));
        Assert.Equal(0, Peak());
    }

    [Fact]
    public void DescribesWhatThePageShows()
    {
        _box.Pattern.ToggleMute(Track.Clap);
        _box.PlayChord(65, 1);
        var state = JsonDocument.Parse(Remote.Describe(_box)).RootElement;
        Assert.Equal(-1, state.GetProperty("playing").GetInt32());
        Assert.Equal(65, state.GetProperty("chord").GetInt32());
        Assert.Equal(100, state.GetProperty("filter").GetInt32());
        Assert.True(state.GetProperty("muted")[1].GetBoolean());
        Assert.Equal(1, state.GetProperty("steps")[0][4].GetInt32());
        Assert.Equal(16, state.GetProperty("steps")[4].GetArrayLength());
    }
}
