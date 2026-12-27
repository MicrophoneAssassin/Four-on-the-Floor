using System.Text.Json;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class RemoteTests
{
    private const int Rate = 48000;

    private readonly Groovebox _box = new(Rate);
    private readonly PatternDeck _deck;
    private readonly Remote _remote;

    public RemoteTests()
    {
        // Nothing here saves, so this file is never made.
        _deck = new(_box, PatternBook.Open(Path.Combine(Path.GetTempPath(), $"fotf-{Guid.NewGuid()}"), out _));
        _deck.GoTo(Genre.House);
        _remote = new(_box, _deck);
    }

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
        Assert.True(_remote.Handle(message));
        Assert.True(Peak() > 0.05);
    }

    [Fact]
    public void PutsTheLastChordInTheGridAndTakesItOut()
    {
        _remote.Handle("chord 62");
        _remote.Handle("step 0 4 2");
        Assert.Equal(62, _box.Pattern[Track.Chord, 2]);
        _remote.Handle("step 0 4 2");
        Assert.Equal(0, _box.Pattern[Track.Chord, 2]);
        _remote.Handle("step 0 1 15");
        Assert.Equal(Pattern.On, _box.Pattern[Track.Clap, 15]);
    }

    [Fact]
    public void DuringAChainNothingIsClearedOrPastedAndSettingsAreTemporary()
    {
        _remote.Handle("copy 7");
        var before = Enumerable.Range(0, PatternBook.Slots).Select(slot => _deck[slot].Copy()).ToArray();
        _deck.PlayChain([0, 1]);
        Assert.True(Chained());
        foreach (var message in new[] { "clear 0", "clear 0 1", "clear 5", "paste 0" }) Assert.False(_remote.Handle(message));
        foreach (var message in new[] { "filter -1 26", "tempo -1 101", "swing -1 100", "pump -1 1", "echo -1 77", "reverb -1 78" }) Assert.True(_remote.Handle(message));
        Assert.Equal(0.26f, _box.FilterOpen, 0.001f);
        Assert.Equal((101, Groovebox.MostSwing, 1, 77, 78), (_box.Bpm, _box.Swing, _box.Pump, _box.Echo, _box.Reverb));
        Same();

        _deck.EndChain();
        Assert.False(Chained());
        // Sent just before the page heard that the chain had ended.
        Assert.False(_remote.Handle("filter -1 10"));
        Same();
        Assert.True(_remote.Handle("paste 0"));
        Assert.True(_deck[0].Matches(before[7]));
        Assert.True(_remote.Handle("clear 1"));
        Assert.False(_deck[1].Matches(before[1]));

        bool Chained() => JsonDocument.Parse(_remote.Describe()).RootElement.GetProperty("chained").GetBoolean();

        void Same()
        {
            for (var slot = 0; slot < before.Length; slot++)
            {
                Assert.True(_deck[slot].Matches(before[slot]));
                Assert.Equal(Settings(before[slot]), Settings(_deck[slot]));
            }
        }

        static object Settings(Pattern p) => (p.Bpm, p.Swing, p.FilterOpen, p.Pump, p.Echo, p.Reverb);
    }

    [Fact]
    public void TurnsRowsAndKnobs()
    {
        foreach (var message in new[] { "mute 0 2", "filter 0 40", "pump 0 10", "echo 0 20", "reverb 0 999", "echo 1 30" }) Assert.True(_remote.Handle(message));
        Assert.True(_box.Pattern.IsMuted(Track.ClosedHat));
        Assert.Equal(0.4f, _box.FilterOpen, 0.001f);
        Assert.Equal((10, 20, 100), (_box.Pump, _box.Echo, _box.Reverb));
        Assert.True(_remote.Handle("go 1"));
        Assert.Equal(30, _box.Echo);
        Assert.True(_remote.Handle("go 0"));
    }

    [Fact]
    public void SetsTempoAndSwing()
    {
        Assert.True(_remote.Handle("tempo 0 128"));
        Assert.True(_remote.Handle("swing 0 35"));
        Assert.Equal((128, 57, 35), (_box.Bpm, _box.Swing, _box.SwingPercent));
        _remote.Handle("tempo 0 999");
        _remote.Handle("swing 0 2147483647");
        Assert.Equal((Groovebox.FastestBpm, Groovebox.MostSwing), (_box.Bpm, _box.Swing));
        _remote.Handle("tempo 3 101"); // Not the one playing.
        Assert.Equal(101, _deck[3].Bpm);
        Assert.Equal(Groovebox.FastestBpm, _box.Bpm);
        var state = JsonDocument.Parse(_remote.Describe()).RootElement;
        Assert.Equal(Groovebox.FastestBpm, state.GetProperty("tempo").GetInt32());
        Assert.Equal(100, state.GetProperty("swing").GetInt32());
    }

    [Fact]
    public void SwitchesCopiesPastesAndClears()
    {
        _remote.Handle("copy 0");
        _box.Pattern.Clear(Track.Clap); // After the copy, so it isn't in it.
        _deck[5].Become(new());
        _remote.Handle("go 5");
        Assert.Equal(5, _deck.Slot);
        Assert.Same(_deck[5], _box.Pattern);
        Assert.Equal(0, _box.Pattern[Track.Clap, 4]);
        _remote.Handle("paste 5");
        Assert.Equal(Pattern.On, _box.Pattern[Track.Clap, 4]);
        _remote.Handle("clear 5 0");
        Assert.All(Enumerable.Range(0, Pattern.Steps), step => Assert.Equal(0, _box.Pattern[Track.Kick, step]));
        _remote.Handle("clear 5");
        Assert.Equal(0, _box.Pattern[Track.Clap, 4]);
        Assert.Equal(Pattern.On, _deck[0][Track.Kick, 0]);
    }

    [Fact]
    public void EachPlayerKeepsTheirOwnCopy()
    {
        var other = new Remote(_box, _deck);
        _remote.Handle("copy 0");
        Assert.False(other.Handle("paste 1"));
        _deck[2].Clear(Track.Kick);
        other.Handle("copy 2");
        _remote.Handle("paste 3");
        other.Handle("paste 4");
        Assert.Equal(Pattern.On, _deck[3][Track.Kick, 0]);
        Assert.Equal(0, _deck[4][Track.Kick, 0]);
    }

    [Fact]
    public void ChangesThePatternThePlayerSawEvenIfSomeoneSwitched()
    {
        _deck[3].Become(new());
        _deck.GoTo(3);
        _remote.Handle("clear 0 0");
        _remote.Handle("mute 0 1");
        _remote.Handle("step 0 2 1");
        Assert.Equal(0, _deck[0][Track.Kick, 0]);
        Assert.True(_deck[0].IsMuted(Track.Clap));
        Assert.Equal(Pattern.On, _deck[0][Track.ClosedHat, 1]);
        Assert.Equal(Pattern.On, _deck[3][Track.Kick, 0]);
        Assert.False(_deck[3].IsMuted(Track.Clap));
        Assert.Equal(0, _deck[3][Track.ClosedHat, 1]);
    }

    [Fact]
    public void GoesRoundAtEitherEnd()
    {
        foreach (var first in new[] { 0, 8, 16, 24, 32 })
        {
            _deck.GoTo(first);
            _deck.Move(-1);
            Assert.Equal(first + 7, _deck.Slot);
            _deck.Move(1);
            Assert.Equal(first, _deck.Slot);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("dance")]
    [InlineData("kick 1")]
    [InlineData("chord")]
    [InlineData("chord 0")]
    [InlineData("chord 128")]
    [InlineData("chord x")]
    [InlineData("mute 0 5")]
    [InlineData("mute 0 -1")]
    [InlineData("mute 48 0")]
    [InlineData("go 48")]
    [InlineData("go -1")]
    [InlineData("copy 48")]
    [InlineData("paste 0")] // Nothing has been copied.
    [InlineData("clear 48")]
    [InlineData("clear 0 5")]
    [InlineData("clear 48 0")]
    [InlineData("step 0 0 32")]
    [InlineData("step 0 0 -1")]
    [InlineData("step 0 5 0")]
    [InlineData("filter 0 99999999999")]
    [InlineData("echo 20")]
    [InlineData("echo 48 20")]
    [InlineData("tempo 48 120")]
    [InlineData("swing 0")]
    [InlineData("surprise")]
    [InlineData("surprise 48")]
    [InlineData("back 0")] // Nothing to go back to.
    [InlineData("forward 0")]
    [InlineData("back -1")]
    [InlineData("stutter")]
    [InlineData("stutter 2")]
    [InlineData("build -1")]
    [InlineData("big 1 1")]
    [InlineData("effect 1")]
    [InlineData("effect 4 1")]
    [InlineData("effect -1 1")]
    [InlineData("effect 0 2")]
    [InlineData("squelch 48 20")]
    [InlineData("squelch -1 20")] // No chain is playing.
    public void RefusesNonsense(string message)
    {
        var before = _remote.Describe();
        Assert.False(_remote.Handle(message));
        Assert.Equal(before, _remote.Describe());
        Assert.Equal(0, Peak());
    }

    [Theory]
    [InlineData("effect 0", Effect.TapeStop)]
    [InlineData("effect 1", Effect.EchoOut)]
    [InlineData("effect 2", Effect.Jet)]
    [InlineData("effect 3", Effect.Crush)]
    public void HoldsEffects(string message, Effect effect)
    {
        Assert.True(_remote.Handle(message + " 1"));
        Peak();
        Assert.True(_box.IsOn(effect));
        Assert.True(State().GetProperty("effects")[(int)effect].GetBoolean());
        Assert.True(_remote.Handle(message + " 0"));
        Peak();
        Assert.False(_box.IsOn(effect));
    }

    [Fact]
    public void HoldsAStutter()
    {
        _remote.Handle("stutter 1");
        Peak();
        Assert.True(State().GetProperty("stuttering").GetBoolean());
        _remote.Handle("stutter 0");
        Peak();
        Assert.False(State().GetProperty("stuttering").GetBoolean());
    }

    [Theory]
    [InlineData("build", false)]
    [InlineData("big", true)]
    public void BuildsUpAndDrops(string message, bool big)
    {
        _remote.Handle(message + " 1");
        _remote.Handle(message + " 1"); // Said twice, it isn't a second press.
        for (var i = 0; i < 5; i++) Peak();
        var state = State();
        Assert.Equal((int)BuildState.Building, state.GetProperty("build").GetInt32());
        Assert.Equal(big, state.GetProperty("big").GetBoolean());
        Assert.InRange(state.GetProperty("level").GetInt32(), 5, 40);
        _remote.Handle(message + " 0");
        Peak();
        Assert.Equal(BuildState.Off, _box.Build);
        Assert.Equal(1, _box.Drops);
    }

    [Fact]
    public void SetsOffAnAftershock()
    {
        Assert.Equal([false, false, false], Shocking());
        Assert.False(_remote.Handle("aftershock 3"));
        Assert.True(_remote.Handle("aftershock 2"));
        Peak();
        Assert.Equal((1, 1f), (_box.Drops, _box.DropSize));
        _remote.Handle("aftershock 0");
        Peak();
        Assert.Equal([true, false, true], Shocking());

        bool[] Shocking() => [.. State().GetProperty("shocking").EnumerateArray().Select(on => on.GetBoolean())];
    }

    [Fact]
    public void OnePhoneLettingGoLeavesAnothersHold()
    {
        var other = new Remote(_box, _deck);
        _remote.Handle("effect 3 1");
        other.Handle("effect 3 1");
        _remote.LetGo();
        Peak();
        Assert.True(_box.IsOn(Effect.Crush));
        other.Handle("effect 3 0");
        Peak();
        Assert.False(_box.IsOn(Effect.Crush));
    }

    [Fact]
    public void APageThatLeavesHoldsNothing()
    {
        var visit = _remote.Arrive();
        foreach (var message in new[] { "stutter 1", "build 1", "effect 2 1", "effect 3 1" }) Assert.True(_remote.Handle(message, visit));
        for (var i = 0; i < 4; i++) Peak(); // Over a beat, so letting go of the build drops it.
        _remote.Leave(visit);
        Peak();
        Assert.Equal((false, false, false), (_box.Stuttering, _box.IsOn(Effect.Jet), _box.IsOn(Effect.Crush)));
        Assert.Equal(BuildState.Off, _box.Build);
    }

    [Fact]
    public void AnOldConnectionClosingLateLeavesTheNewOneAlone()
    {
        var old = _remote.Arrive();
        _remote.Handle("effect 2 1", old);
        var fresh = _remote.Arrive();
        Peak();
        Assert.False(_box.IsOn(Effect.Jet));
        Assert.False(_remote.Handle("effect 2 1", old));
        Assert.True(_remote.Handle("effect 3 1", fresh));
        _remote.Leave(old);
        Peak();
        Assert.Equal((false, true), (_box.IsOn(Effect.Jet), _box.IsOn(Effect.Crush)));
    }

    [Fact]
    public void SetsSquelch()
    {
        Assert.True(_remote.Handle("squelch 0 80"));
        Assert.Equal(80, _box.Squelch);
        Assert.Equal(80, State().GetProperty("squelch").GetInt32());
        _remote.Handle("squelch 0 999");
        Assert.Equal(100, _box.Squelch);
        _deck.PlayChain([0, 1]);
        Assert.True(_remote.Handle("squelch -1 20"));
        Assert.Equal(20, _box.Squelch);
        _deck.EndChain();
        Assert.Equal(100, _box.Squelch);
    }

    private JsonElement State() => JsonDocument.Parse(_remote.Describe()).RootElement;

    [Fact]
    public void DescribesWhatThePageShows()
    {
        _box.Pattern.ToggleMute(Track.Clap);
        _box.PlayChord(65, 1);
        var state = JsonDocument.Parse(_remote.Describe()).RootElement;
        Assert.Equal(0, state.GetProperty("slot").GetInt32());
        Assert.False(state.GetProperty("copied").GetBoolean());
        Assert.Equal(-1, state.GetProperty("playing").GetInt32());
        Assert.Equal(65, state.GetProperty("chord").GetInt32());
        Assert.Equal(100, state.GetProperty("filter").GetInt32());
        Assert.Equal(Groovebox.DefaultSquelch, state.GetProperty("squelch").GetInt32());
        Assert.False(state.GetProperty("stuttering").GetBoolean());
        Assert.False(state.GetProperty("big").GetBoolean());
        Assert.Equal((0, 0), (state.GetProperty("build").GetInt32(), state.GetProperty("level").GetInt32()));
        Assert.Equal(Effects.All.Length, state.GetProperty("effects").GetArrayLength());
        Assert.True(state.GetProperty("muted")[1].GetBoolean());
        Assert.Equal(1, state.GetProperty("steps")[0][4].GetInt32());
        Assert.Equal(32, state.GetProperty("steps")[4].GetArrayLength());
    }
}
