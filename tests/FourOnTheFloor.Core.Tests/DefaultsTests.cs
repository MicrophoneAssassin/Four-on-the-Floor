using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class DefaultsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;
    private readonly Groovebox _box = new(48000);
    private readonly PatternBook _book;
    private readonly PatternDeck _deck;

    public DefaultsTests() => _deck = new(_box, _book = Open("patterns.json"));

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private PatternBook Open(string name)
    {
        var book = PatternBook.Open(Path.Combine(_folder, name), out var problem);
        Assert.Null(problem);
        return book;
    }

    /// <summary>Changes something of every kind.</summary>
    private static void Mess(Pattern pattern)
    {
        pattern.Clear();
        pattern[Track.Chord, 3] = 61;
        pattern.ToggleMute(Track.Kick);
        pattern.Choose(Track.Chord, Sound.Piano);
        pattern.Genre = Genre.House;
        (pattern.Bpm, pattern.Swing, pattern.FilterOpen, pattern.Squelch, pattern.Pump, pattern.Echo, pattern.Reverb) = (101, 69, 0.01f, 99, 3, 97, 96);
        pattern.Original = null;
    }

    /// <summary>The whole file, which holds everything about every pattern.</summary>
    private string Saved()
    {
        _book.Save();
        return File.ReadAllText(Path.Combine(_folder, "patterns.json"));
    }

    [Fact]
    public void EverythingGoesBackToANewBookExceptTheHiddenGenreAndCanBeUndone()
    {
        for (var slot = 0; slot < PatternBook.Count; slot++) Mess(_book[slot]);
        var messy = Saved();
        _deck.PlayChain([16, 17]);
        var playing = _box.Pattern;
        _deck.SetAllToDefault();
        Assert.Empty(_deck.Chain);
        Assert.Same(playing, _box.Pattern);
        Assert.Equal(61, _book[0][Track.Chord, 3]);
        var tidy = Saved();

        var other = Open("new.json");
        for (var slot = 0; slot < PatternBook.Slots; slot++) Mess(other[slot]);
        other.Save();
        Assert.Equal(File.ReadAllText(Path.Combine(_folder, "new.json")), tidy);

        Assert.True(_deck.UndoDefaults());
        Assert.Equal(messy, Saved());
        Assert.False(_deck.CanUndoDefaults);
        Assert.False(_deck.UndoDefaults());
    }

    [Fact]
    public void OnePatternGoesBackAloneButNotDuringAChain()
    {
        var before = Saved();
        Mess(_book[17]);
        _deck.PlayChain([17, 18]);
        Assert.False(_deck.SetToDefault(17));
        _deck.EndChain();
        Mess(_book[18]);
        Assert.True(_deck.SetToDefault(17));
        Assert.Equal(101, _book[18].Bpm);
        Assert.True(_deck.SetToDefault(18));
        Assert.Equal(before, Saved());
    }

    [Fact]
    public void APhoneCanSetOneToDefaultAndGoBackToItsSteps()
    {
        var before = Saved();
        Mess(_book[17]);
        var messy = _book[17].Copy();
        var remote = new Remote(_box, _deck);
        Assert.True(remote.Handle("default 17"));
        Assert.Equal(before, Saved());
        Assert.True(remote.Handle("back 17"));
        for (var step = 0; step < Pattern.MostSteps; step++) Assert.Equal(messy[Track.Chord, step], _book[17][Track.Chord, step]);
        _deck.PlayChain([17, 18]);
        Assert.False(remote.Handle("default 17"));
    }

    [Fact]
    public void EverythingAlsoEndsABuildUpAndEffectsAndForgetsTheChordButKeepsPlaying()
    {
        var buffer = new float[4800];
        _box.ToggleLoop();
        _box.PlayChord(64, 1);
        _box.HoldBuild(Hand.Window, true);
        _box.HoldBuild(Hand.Window, false); // A tap, which leaves it building.
        foreach (var effect in Effects.All) _box.HoldEffect(effect, Hand.Window, true);
        _box.Read(buffer, 1);
        Assert.Equal(BuildState.Building, _box.Build);
        Assert.Contains(Effects.All, _box.IsOn);

        _deck.SetAllToDefault();
        _box.Read(buffer, 1);
        Assert.Equal((BuildState.Off, 0, Groovebox.FirstChord), (_box.Build, _box.Drops, _box.LastChord));
        Assert.DoesNotContain(Effects.All, _box.IsOn);
        Assert.True(_box.PlayingStep >= 0);
    }

    [Fact]
    public void EverythingForgetsCopiesAndEarlierStepsAndGoesToTheFirstPattern()
    {
        var remote = new Remote(_box, _deck);
        Assert.True(remote.Handle("surprise 20"));
        Assert.True(remote.Handle("copy 20"));
        _deck.GoTo(20);
        _deck.SetAllToDefault();
        Assert.Equal(16, _deck.Slot);
        Assert.False(remote.Handle("back 20"));
        Assert.False(remote.Handle("paste 17"));
        Assert.True(remote.Handle("copy 20"));
        Assert.True(remote.Handle("paste 17"));
    }

    [Fact]
    public void BackUpsHoldTheLatestChangesAndNeverReplaceEachOther()
    {
        _book[16].Bpm = 111;
        var first = _book.BackUp();
        var text = File.ReadAllText(first);
        _book[16].Bpm = 112;
        var second = _book.BackUp();
        Assert.NotEqual(first, second);
        Assert.Equal(text, File.ReadAllText(first));
        Assert.Contains("111", text);
        Assert.Equal(Saved(), File.ReadAllText(second));
    }
}
