using System.Text.Json;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class SurpriseTests
{
    private readonly Groovebox _box = new(48000);
    private readonly PatternDeck _deck;
    private readonly Remote _remote;

    public SurpriseTests()
    {
        // Nothing here saves, so this file is never made.
        _deck = new(_box, PatternBook.Open(Path.Combine(Path.GetTempPath(), $"fotf-{Guid.NewGuid()}"), out _));
        _deck.GoTo(Genre.House);
        _remote = new(_box, _deck);
    }

    private static int[] Roots(Pattern pattern) =>
        [.. Enumerable.Range(0, Pattern.Steps).Select(step => pattern[Track.Chord, step]).Where(root => root != 0)];

    [Fact]
    public void KeepsItHouseAndKeepsTheSettings()
    {
        var random = new Random(1);
        var pattern = StarterBeats.For(1);
        pattern.ToggleMute(Track.Clap);
        for (var i = 0; i < 500; i++)
        {
            var next = Variation.Of(pattern, 57, random);
            Assert.False(next.Matches(pattern));
            Assert.All(new[] { 0, 4, 8, 12 }, step => Assert.Equal(Pattern.On, next[Track.Kick, step]));
            Assert.All(new[] { 4, 12 }, step => Assert.Equal(Pattern.On, next[Track.Clap, step]));
            Assert.NotEmpty(Roots(next));
            Assert.All(Roots(next), root => Assert.InRange(root, 50, 61));
            // The first chord stays put, so many surprises in a row stay in key.
            Assert.Equal(53, Roots(next)[0]);
            Assert.Equal((pattern.Bpm, pattern.Swing, pattern.FilterOpen, pattern.Pump, pattern.Echo, pattern.Reverb),
                (next.Bpm, next.Swing, next.FilterOpen, next.Pump, next.Echo, next.Reverb));
            Assert.True(next.IsMuted(Track.Clap));
            pattern = next;
        }
    }

    [Fact]
    public void BuildsOnTheChordGivenWhenThePatternHasNone()
    {
        var empty = new Pattern();
        empty.Clear();
        Assert.Equal(52, Roots(Variation.Of(empty, 64, new Random(1)))[0]);
    }

    [Fact]
    public void GoesBackToTheirBeatAndForwardAgain()
    {
        var theirs = _deck[0].Copy();
        Assert.False(_remote.Handle("back 0"));
        Assert.True(_remote.Handle("surprise 0"));
        var first = _deck[0].Copy();
        _remote.Handle("surprise 0");
        var second = _deck[0].Copy();

        _remote.Handle("back 0");
        Assert.True(_deck[0].Matches(first));
        _remote.Handle("back 0");
        Assert.True(_deck[0].Matches(theirs));
        Assert.False(_remote.Handle("back 0"));
        _remote.Handle("forward 0");
        _remote.Handle("forward 0");
        Assert.True(_deck[0].Matches(second));
        Assert.False(_remote.Handle("forward 0"));
    }

    [Fact]
    public void KeepsChangesMadeByHandAfterASurprise()
    {
        var theirs = _deck[0].Copy();
        _remote.Handle("surprise 0");
        _deck[0].Clear(Track.Kick);
        var edited = _deck[0].Copy();
        _remote.Handle("back 0");
        _remote.Handle("back 0");
        Assert.True(_deck[0].Matches(theirs));
        _remote.Handle("forward 0");
        _remote.Handle("forward 0");
        Assert.True(_deck[0].Matches(edited));
    }

    [Fact]
    public void GoingBackLeavesTheSettingsAndMutesAsTheyAreNow()
    {
        var theirs = _deck[0].Copy();
        _remote.Handle("surprise 0");
        _remote.Handle("tempo 0 130");
        _remote.Handle("filter 0 40");
        _remote.Handle("mute 0 1");
        _remote.Handle("back 0");
        Assert.Equal((130, 0.4f, true), (_deck[0].Bpm, _deck[0].FilterOpen, _deck[0].IsMuted(Track.Clap)));
        _deck[0].ToggleMute(Track.Clap);
        Assert.True(_deck[0].Matches(theirs));
        Assert.False(_remote.Handle("back 0"));
    }

    [Fact]
    public void TwoPlayersShareTheWayBack()
    {
        var other = new Remote(_box, _deck);
        var theirs = _deck[2].Copy();
        _remote.Handle("surprise 2");
        Assert.True(other.Handle("back 2"));
        Assert.True(_deck[2].Matches(theirs));
    }

    [Fact]
    public void EachPatternHasItsOwnHistory()
    {
        var untouched = _deck[1].Copy();
        _remote.Handle("surprise 0");
        Assert.True(_deck[1].Matches(untouched));
        Assert.False(_remote.Handle("back 1"));
    }

    [Fact]
    public void NeverDropsTheFirstBeat()
    {
        var theirs = _deck[0].Copy();
        for (var i = 0; i < SurpriseHistory.Most * 2; i++) _remote.Handle("surprise 0");
        var taps = 0;
        while (_remote.Handle("back 0")) taps++;
        Assert.Equal(SurpriseHistory.Most - 1, taps);
        Assert.True(_deck[0].Matches(theirs));
    }

    [Fact]
    public void TellsThePageWhichWaysItCanGo()
    {
        Assert.Equal((false, false), Ways());
        _remote.Handle("surprise 0");
        Assert.Equal((true, false), Ways());
        _remote.Handle("back 0");
        Assert.Equal((false, true), Ways());

        (bool, bool) Ways()
        {
            var state = JsonDocument.Parse(_remote.Describe()).RootElement;
            return (state.GetProperty("back").GetBoolean(), state.GetProperty("forward").GetBoolean());
        }
    }
}
