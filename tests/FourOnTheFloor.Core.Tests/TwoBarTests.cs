using System.Text.Json;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class TwoBarTests : IDisposable
{
    private const int Rate = 48000;

    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;
    private readonly Groovebox _box = new(Rate);
    private readonly PatternBook _book;
    private readonly PatternDeck _deck;
    private readonly Remote _remote;

    public TwoBarTests()
    {
        _book = Open();
        _deck = new(_box, _book);
        _remote = new(_box, _deck);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private PatternBook Open()
    {
        var book = PatternBook.Open(Path.Combine(_folder, "patterns.json"), out var problem);
        Assert.Null(problem);
        return book;
    }

    private static int[] Bar(Pattern pattern, int bar) =>
        [.. Enum.GetValues<Track>().SelectMany(track => Enumerable.Range(bar * Pattern.Steps, Pattern.Steps).Select(step => pattern[track, step]))];

    /// <summary>The steps the loop plays, in order.</summary>
    private List<int> Play(int count, Action<int>? after = null)
    {
        var steps = new List<int>();
        var buffer = new float[64];
        while (steps.Count < count)
        {
            _box.Read(buffer, 1);
            if (steps.Count > 0 && steps[^1] == _box.PlayingStep) continue;
            steps.Add(_box.PlayingStep);
            after?.Invoke(_box.PlayingStep);
        }
        return steps;
    }

    [Fact]
    public void PlaysBothBarsAndGoesRound()
    {
        _box.Pattern.ChangeBars(2);
        _box.ToggleLoop();
        Assert.Equal(Enumerable.Range(0, 32).Append(0), Play(33));
    }

    [Fact]
    public void LosingTheSecondBarWhileItPlaysKeepsThePlaceInTheBar()
    {
        _box.Pattern.ChangeBars(2);
        _box.ToggleLoop();
        var steps = Play(24, step => { if (step == 20) _box.Pattern.ChangeBars(1); });
        Assert.Equal([20, 5, 6, 7], steps[20..]);
    }

    [Fact]
    public void AChainPlaysBothBarsButStartsOnTheNextBar()
    {
        var (before, two, one) = (new Pattern(), new Pattern(), new Pattern());
        before.ChangeBars(2);
        two.ChangeBars(2);
        _box.Pattern = before;
        _box.ToggleLoop();
        var played = new List<Pattern>();
        var steps = Play(16 + 32 + 16 + 1, step =>
        {
            played.Add(_box.Pattern);
            if (step == 3 && played.Count == 4) _box.PlayChain([two, one]);
        });
        Assert.All(played[..16], pattern => Assert.Same(before, pattern));
        Assert.All(played[16..48], pattern => Assert.Same(two, pattern));
        Assert.All(played[48..64], pattern => Assert.Same(one, pattern));
        Assert.Same(two, played[64]);
        Assert.Equal(Enumerable.Range(0, 32), steps[16..48]);
    }

    [Fact]
    public void TheSecondBarExpandsTheFirstAndLeavesItAlone()
    {
        var random = new Random(1);
        for (var slot = 0; slot < PatternBook.Count; slot++)
        {
            for (var i = 0; i < 100; i++)
            {
                var pattern = StarterBeats.For(slot);
                var first = Bar(pattern, 0);
                pattern.Bars = 2;
                Variation.Expand(pattern, random, canRepeat: false);
                Assert.Equal(first, Bar(pattern, 0));
                var changed = first.Zip(Bar(pattern, 1)).Count(pair => pair.First != pair.Second);
                Assert.InRange(changed, 1, 4);
            }
        }
    }

    [Fact]
    public void SurprisesOnlyChangeTheSecondBarAndAreSometimesARepeat()
    {
        var random = new Random(1);
        var pattern = StarterBeats.For((int)Genre.Acid * PatternBook.Slots);
        pattern.ChangeBars(2);
        var first = Bar(pattern, 0);
        var repeats = 0;
        for (var i = 0; i < 300; i++)
        {
            var next = Variation.Of(pattern, 57, random);
            Assert.False(next.Matches(pattern));
            Assert.Equal(first, Bar(next, 0));
            if (first.SequenceEqual(Bar(next, 1))) repeats++;
            pattern = next;
        }
        Assert.InRange(repeats, 20, 100);
    }

    [Fact]
    public void AWholeNewGrooveChangesBothBarsAndBackReturnsThem()
    {
        var slot = _deck.Slot;
        var before = _deck[slot].Copy();
        Assert.True(_remote.Handle($"new {slot}"));
        var next = _deck[slot].Copy();
        Assert.Equal(2, next.Bars);
        Assert.NotEqual(Bar(before, 0), Bar(next, 0));
        // The second bar is made from the new first one.
        Assert.InRange(Bar(next, 0).Zip(Bar(next, 1)).Count(pair => pair.First != pair.Second), 1, 4);
        Assert.True(_remote.Handle($"back {slot}"));
        Assert.True(_deck[slot].Matches(before));
        Assert.False(_remote.Handle("new"));
        Assert.False(_remote.Handle("new -1"));
    }

    [Fact]
    public void AnEmptyOrFullPatternDoesNotHang()
    {
        var pattern = new Pattern();
        pattern.Clear();
        pattern.ChangeBars(2);
        Assert.All(Bar(pattern, 1), value => Assert.Equal(0, value));
        Assert.NotEqual(0, Variation.Of(pattern, 57, new Random(1))[Track.Kick, 0]);
        for (var step = 0; step < Pattern.Steps; step++) pattern[Track.Kick, step] = Pattern.On;
        pattern.ChangeBars(1);
        pattern.ChangeBars(2);
        Assert.Equal(Bar(pattern, 0), Bar(Variation.Of(pattern, 57, new Random(1)), 0));
    }

    [Fact]
    public void TheSecondBarIsKeptWhileOnlyOnePlays()
    {
        var pattern = new Pattern();
        pattern.ChangeBars(2);
        pattern[Track.Clap, 21] = Pattern.On;
        var second = Bar(pattern, 1);
        pattern.ChangeBars(1);
        pattern.ChangeBars(2);
        Assert.Equal(second, Bar(pattern, 1));
    }

    [Fact]
    public void PatternsStartWithTwoBarsThatAreTheSameInEveryNewBook()
    {
        var again = Open();
        for (var slot = 0; slot < PatternBook.Count; slot++)
        {
            Assert.Equal(2, _book[slot].Bars);
            Assert.True(_book[slot].Matches(again[slot]));
            Assert.Equal(Bar(StarterBeats.For(slot), 0), Bar(_book[slot], 0));
            Assert.True(_book[slot].Original!.Matches(StarterBeats.For(slot)));
        }
    }

    [Fact]
    public void SavedPatternsGetASecondBarOnce()
    {
        // As the version before saved them: one never given a second bar, one put back to one bar, and an empty one.
        const string kick = "1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0", clap = "0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,1", none = "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0";
        File.WriteAllText(Path.Combine(_folder, "patterns.json"), $$"""
            {"Patterns":[],"HasStarterBeats":true,"Edition":3,"Acid":[
            {"Steps":{"Kick":[{{kick}}],"Clap":[{{clap}}]},"Muted":["Clap"],"Bpm":111,"Genre":"Acid"},
            {"Steps":{"Kick":[{{kick}},{{clap}}]},"Muted":[],"Genre":"Acid"},
            {"Steps":{"Kick":[{{none}}]},"Muted":[],"Genre":"Acid"}]}
            """);
        var book = Open();
        Assert.Equal((2, 111, true), (book[16].Bars, book[16].Bpm, book[16].IsMuted(Track.Clap)));
        Assert.Equal(Bar(book[16].Original!, 0), Bar(book[16], 0));
        Assert.Equal((1, 111), (book[16].Original!.Bars, book[16].Original!.Bpm));
        Assert.Equal((1, 1), (book[17].Bars, book[18].Bars));

        var second = Bar(book[16], 1);
        book[19].ChangeBars(1);
        book.Save();
        book = Open();
        Assert.Equal(second, Bar(book[16], 1));
        Assert.Equal(1, book[19].Bars);
    }

    [Fact]
    public void ClearingGoesBackToOneBarSoANewBeatHasNoGap()
    {
        Assert.True(_remote.Handle("clear 16"));
        Assert.Equal(1, _book[16].Bars);
        _book[16][Track.Kick, 0] = Pattern.On;
        _book[16].ChangeBars(2);
        Assert.Equal(Pattern.On, _book[16][Track.Kick, 16]);
    }

    [Fact]
    public void TheOriginalIsSavedAndComesBackAfterARestart()
    {
        var original = StarterBeats.For(16);
        Assert.True(_remote.Handle("surprise 16"));
        _book[16].Choose(Track.Kick, Sound.Own);
        _book[16].Bpm = 101;
        var changed = _book[16].Copy();
        _book.Save();

        var book = Open();
        var remote = new Remote(_box, new(_box, book));
        Assert.True(book[16].Matches(changed));
        Assert.Equal(2, book[16].Bars);
        Assert.True(remote.Handle("original 16"));
        Assert.True(book[16].Matches(original));
        Assert.Equal((original.Bpm, original.SoundOf(Track.Kick)), (book[16].Bpm, book[16].SoundOf(Track.Kick)));
        Assert.True(remote.Handle("back 16"));
        Assert.True(book[16].Matches(changed));
        // Still there for next time.
        Assert.True(remote.Handle("original 16"));
        Assert.True(book[16].Matches(original));
    }

    [Fact]
    public void ThePageCanEditTheSecondBarOnlyWhenThereIsOne()
    {
        var slot = _deck.Slot;
        Assert.True(_remote.Handle($"bars {slot} 1"));
        Assert.False(_remote.Handle($"step {slot} 1 20"));
        Assert.False(_remote.Handle($"bars {slot} 3"));
        Assert.True(_remote.Handle($"bars {slot} 2"));
        var before = _deck[slot][Track.Clap, 17];
        Assert.True(_remote.Handle($"step {slot} 1 17"));
        Assert.NotEqual(before, _deck[slot][Track.Clap, 17]);
        Assert.False(_remote.Handle($"step {slot} 1 32"));
        var state = JsonDocument.Parse(_remote.Describe()).RootElement;
        Assert.Equal(2, state.GetProperty("bars").GetInt32());
        Assert.True(state.GetProperty("original").GetBoolean());
        Assert.All(state.GetProperty("steps").EnumerateArray(), row => Assert.Equal(32, row.GetArrayLength()));
    }

    [Fact]
    public void AChainTurnsOriginalOff()
    {
        _deck[16].ChangeBars(2);
        _deck.PlayChain([16, 17]);
        Assert.False(_deck.BringBackOriginal(16));
        Assert.Equal(2, _deck[16].Bars);
    }
}
