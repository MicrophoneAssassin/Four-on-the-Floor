using System.Text.Json;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

/// <summary>Finds the slot a beat is in now, from the one it had when each genre was in the order it's written.</summary>
internal static class Slot
{
    public static int Of(int beat) => Enumerable.Range(0, PatternBook.Count).Single(slot => StarterBeats.Written(slot) == beat);
}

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
            var beat = StarterBeats.For(StarterBeats.Written(slot));
            Assert.Equal(Bar(beat, 0), Bar(_book[slot], 0));
            Assert.True(_book[slot].Original!.Matches(beat));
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
        Assert.Equal((2, 111, true), (book[Slot.Of(16)].Bars, book[Slot.Of(16)].Bpm, book[Slot.Of(16)].IsMuted(Track.Clap)));
        Assert.Equal(Bar(book[Slot.Of(16)].Original!, 0), Bar(book[Slot.Of(16)], 0));
        Assert.Equal((1, 111), (book[Slot.Of(16)].Original!.Bars, book[Slot.Of(16)].Original!.Bpm));
        Assert.Equal((1, 1), (book[Slot.Of(17)].Bars, book[Slot.Of(18)].Bars));

        var second = Bar(book[Slot.Of(16)], 1);
        book[Slot.Of(19)].ChangeBars(1);
        book.Save();
        book = Open();
        Assert.Equal(second, Bar(book[Slot.Of(16)], 1));
        Assert.Equal(1, book[Slot.Of(19)].Bars);
    }

    [Fact]
    public void SavedPatternsMoveWholeIntoTheNewOrderJustOnce()
    {
        static string Saved(int bpm) => $$"""{"Steps":{"Kick":[1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0]},"Muted":["Clap"],"Genre":"Acid","Squelch":{{bpm - 90}},"Bpm":{{bpm}},"Original":{"Steps":{},"Muted":[],"Bpm":{{bpm + 10}} } }""";
        File.WriteAllText(Path.Combine(_folder, "patterns.json"),
            $$"""{"Patterns":[],"HasStarterBeats":true,"Edition":4,"Acid":[{{string.Join(",", Enumerable.Range(101, 8).Select(Saved))}}]}""");
        for (var time = 0; time < 2; time++)
        {
            var book = Open();
            var acid = Enumerable.Range(16, 8).Select(slot => book[slot]).ToArray();
            Assert.Equal([104, 101, 102, 103, 108, 107, 105, 106], acid.Select(pattern => pattern.Bpm));
            Assert.All(acid, pattern => Assert.Equal((pattern.Bpm - 90, pattern.Bpm + 10, true), (pattern.Squelch, pattern.Original!.Bpm, pattern.IsMuted(Track.Clap))));
            book.Save();
        }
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
        var original = StarterBeats.For(StarterBeats.Written(16));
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
