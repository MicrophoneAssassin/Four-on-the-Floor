using System.Text.Json;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class GenreTests : IDisposable
{
    private const int Rate = 48000;
    private const double Step = 60.0 / Groovebox.DefaultBpm / 4;

    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;
    private readonly Groovebox _box = new(Rate);

    private string FilePath => Path.Combine(_folder, "patterns.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private PatternBook Open()
    {
        var book = PatternBook.Open(FilePath, out var problem);
        Assert.Null(problem);
        return book;
    }

    private static Pattern Line(params int[] notes)
    {
        var pattern = new Pattern { Genre = Genre.Acid, Pump = 0 };
        pattern.Clear();
        for (var step = 0; step < notes.Length; step++) pattern[Track.Chord, step] = notes[step];
        return pattern;
    }

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        box.Read(sound, 1);
        return sound;
    }

    private static float[] Loop(Pattern pattern, double steps)
    {
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        return Play(box, steps * Step);
    }

    private static double Loudness(IEnumerable<float> sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    private static float[] During(float[] sound, double from, double to) => sound[(int)(from * Step * Rate)..(int)(to * Step * Rate)];

    private static double Strength(float[] sound, double note)
    {
        var hertz = 440 * Math.Pow(2, (note - 69) / 12);
        double re = 0, im = 0;
        for (var i = 0; i < sound.Length; i++)
        {
            re += sound[i] * Math.Cos(Math.Tau * hertz * i / Rate);
            im += sound[i] * Math.Sin(Math.Tau * hertz * i / Rate);
        }
        return Math.Sqrt(re * re + im * im) / sound.Length;
    }

    /// <summary>How rough the sound is: more high notes make bigger jumps from one sample to the next.</summary>
    private static double Brightness(float[] sound) => Loudness(sound.Skip(1).Zip(sound, (now, before) => now - before)) / Loudness(sound);

    [Fact]
    public void AlwaysOpensOnAcidHouse()
    {
        var book = Open();
        var deck = new PatternDeck(_box, book);
        Assert.Equal(Genre.Acid, _box.Pattern.Genre);
        deck.GoTo(Genre.House);
        book.Save();
        _ = new PatternDeck(_box, Open());
        Assert.Equal(Genre.Acid, _box.Pattern.Genre);
    }

    [Fact]
    public void EveryGenreIsSavedAndAllButTheOldHouseAreShown()
    {
        Assert.Equal(Genres.All.Except([Genre.House]), Genres.Shown.Order());
        var book = Open();
        foreach (var genre in Genres.All) book[(int)genre * PatternBook.Slots + 3].Bpm = 101 + (int)genre;
        book.Save();
        var again = Open();
        Assert.All(Genres.All, genre => Assert.Equal(101 + (int)genre, again[(int)genre * PatternBook.Slots + 3].Bpm));
    }

    [Fact]
    public void AFileFromBeforeGenresKeepsItsPatternsInHouse()
    {
        File.WriteAllText(FilePath, """{"Patterns":[{"Steps":{"Clap":[0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0]},"Muted":[],"Bpm":119}],"HasStarterBeats":true}""");
        var book = Open();
        Assert.Equal((Genre.House, 119, Pattern.On), (book[0].Genre, book[0].Bpm, book[0][Track.Clap, 1]));
        for (var slot = 8; slot < PatternBook.Count; slot++) Assert.True(book[slot].Original!.Matches(StarterBeats.For(StarterBeats.Written(slot))));
    }

    [Fact]
    public void SwitchingKeepsTheNumberTheStepAndEveryPattern()
    {
        var deck = new PatternDeck(_box, Open());
        deck.GoTo(3);
        deck[3][Track.Chord, 9] = 61;
        var before = Enumerable.Range(0, PatternBook.Count).Select(slot => deck[slot].Copy()).ToArray();
        _box.ToggleLoop();
        Play(_box, 0.7);
        var step = _box.PlayingStep;
        deck.GoTo(Genre.Acid);
        Play(_box, 0.001);
        Assert.Equal((19, step), (deck.Slot, _box.PlayingStep));
        deck.GoTo(Genre.House);
        Assert.Equal(3, deck.Slot);
        Assert.All(Enumerable.Range(0, PatternBook.Count), slot => Assert.True(deck[slot].Matches(before[slot])));
    }

    [Fact]
    public void AccentsSlidesAndPastedSoundsAreSaved()
    {
        var book = Open();
        book[16][Track.Chord, 2] = 60 + Pattern.Accent + Pattern.Slide;
        book[9].Become(book[16]);
        book.Save();
        var again = Open();
        Assert.Equal(60 + Pattern.Accent + Pattern.Slide, again[9][Track.Chord, 2]);
        Assert.Equal(Genre.Acid, again[9].Genre);
        new PatternDeck(_box, again).Clear(9);
        Assert.Equal(Genre.Nineties, again[9].Genre);
    }

    [Fact]
    public void FeelGoesRoundAndNeedsANote()
    {
        var pattern = Line(60, 0);
        int[] expected = [60 + Pattern.Accent, 60 + Pattern.Slide, 60 + Pattern.Accent + Pattern.Slide, 60];
        foreach (var value in expected)
        {
            pattern.ChangeFeel(0);
            Assert.Equal(value, pattern[Track.Chord, 0]);
        }
        pattern.ChangeFeel(1);
        Assert.Equal(0, pattern[Track.Chord, 1]);
    }

    [Fact]
    public void AcidPlaysOneNoteTwoOctavesDown()
    {
        _box.Pattern = Line();
        _box.PlayChord(57, 0.8f);
        var sound = Play(_box, 0.18);
        Assert.True(Strength(sound, 33) > 10 * Strength(sound, 36));
        Play(_box, 0.3);
        Assert.True(Play(_box, 0.1).Max(Math.Abs) < 1e-6); // It lets go by itself.
    }

    [Fact]
    public void AnAccentIsLouder() =>
        Assert.True(Loudness(Loop(Line(57 + Pattern.Accent), 1)) > 1.2 * Loudness(Loop(Line(57), 1)));

    [Fact]
    public void ASlideRunsIntoTheNextNoteWithoutAGap()
    {
        var apart = Loop(Line(57, 69), 2);
        var slid = Loop(Line(57 + Pattern.Slide, 69), 2);
        Assert.True(Loudness(During(apart, 0.85, 0.98)) < 0.1 * Loudness(During(slid, 0.85, 0.98)));
        // It gets there.
        Assert.True(Strength(During(slid, 1.2, 1.55), 45) > 3 * Strength(During(slid, 1.2, 1.55), 33));
        // With nothing to run into, it ends.
        Assert.True(Loudness(During(Loop(Line(57 + Pattern.Slide), 3), 1.6, 2.5)) < 0.001);
    }

    [Theory]
    [InlineData(Genre.Acid)]
    [InlineData(Genre.French)]
    [InlineData(Genre.Tech)]
    [InlineData(Genre.BigBeat)]
    [InlineData(Genre.Nineties)]
    public void TheFilterKnobMovesTheLeadAndLeavesTheDrumsAlone(Genre genre)
    {
        var lead = Line(57);
        lead.Genre = genre;
        Assert.InRange(Brightness(Shut(lead, 1)) / Brightness(Shut(lead, 0.1f)), 2, 100);
        var drums = StarterBeats.For((int)genre * PatternBook.Slots);
        drums.Clear(Track.Chord);
        Assert.Equal(Shut(drums, 1), Shut(drums, 0));

        static float[] Shut(Pattern pattern, float open)
        {
            pattern.FilterOpen = open;
            var box = new Groovebox(Rate, pattern);
            Play(box, 0.2);
            box.ToggleLoop();
            return Play(box, 0.5);
        }
    }

    [Theory]
    [InlineData(Genre.Acid)]
    [InlineData(Genre.French)]
    [InlineData(Genre.Tech)]
    [InlineData(Genre.BigBeat)]
    [InlineData(Genre.Nineties)]
    public void EveryBeatCanBeSweptAllTheWayAndDropped(Genre genre)
    {
        for (var number = 0; number < PatternBook.Slots; number++)
        {
            var pattern = StarterBeats.For((int)genre * PatternBook.Slots + number);
            var box = new Groovebox(Rate, pattern);
            box.ToggleLoop();
            for (var i = 0; i <= 20; i++)
            {
                pattern.FilterOpen = i / 20f;
                Assert.InRange(Play(box, 0.2).Max(Math.Abs), 0, 0.98);
            }
            box.HoldBuild(Hand.Keys, true);
            Play(box, 2);
            box.HoldBuild(Hand.Keys, false);
            Assert.InRange(Play(box, 1).Max(Math.Abs), 0.5, 1);
            Assert.Equal(BuildState.Off, box.Build);
            box.ToggleLoop();
            Play(box, 5);
            Assert.True(Play(box, 0.1).Max(Math.Abs) < 0.001);
        }
    }

    [Fact]
    public void OrganChordsHaveTheirOwnSoundAndTheSameNotes()
    {
        _box.PlayChord(57, 1);
        var saws = Play(_box, 0.4);
        var pattern = new Pattern();
        pattern.Choose(Track.Chord, Sound.Organ);
        var other = new Groovebox(Rate, pattern);
        other.PlayChord(57, 1);
        var organ = Play(other, 0.4);
        Assert.InRange(Loudness(organ) / Loudness(saws), 0.6, 1.7);
        Assert.NotEqual(saws, organ);
        var wrong = new[] { 1, 4, 6, 9 }.Max(n => Strength(organ, 57 + n));
        Assert.All(new[] { 0, 3, 7, 10, 14 }, n => Assert.True(Strength(organ, 57 + n) > 2 * wrong, $"{n} semitones up"));
    }

    [Fact]
    public void FrenchAndNinetiesHaveNoSoundInCommonToStartWith() =>
        Assert.All(Enum.GetValues<Track>(), track =>
            Assert.NotEqual(Sounds.Fitting(Genre.French, track)[0], Sounds.Fitting(Genre.Nineties, track)[0]));

    [Fact]
    public void TheBigPianoIsMajorAndTheTalkBoxMinor()
    {
        Assert.InRange(Third(Sound.BigPiano, 4) / Third(Sound.BigPiano, 3), 2, 1000);
        Assert.InRange(Third(Sound.TalkBox, 3) / Third(Sound.TalkBox, 4), 2, 1000);

        static double Third(Sound sound, int up)
        {
            var pattern = new Pattern();
            pattern.Choose(Track.Chord, sound);
            var box = new Groovebox(Rate, pattern);
            box.PlayChord(57, 0.8f);
            return Strength(Play(box, 0.2), 57 + up);
        }
    }

    [Theory]
    [InlineData(Genre.Nineties)]
    [InlineData(Genre.Acid)]
    [InlineData(Genre.French)]
    [InlineData(Genre.Tech)]
    [InlineData(Genre.BigBeat)]
    public void ReadingDoesNotAllocate(Genre genre)
    {
        var box = new Groovebox(Rate, StarterBeats.For((int)genre * PatternBook.Slots));
        var buffer = new float[256];
        box.ToggleLoop();
        box.PlayChord(60, 1);
        for (var i = 0; i < 1000; i++) box.Read(buffer, 2); // The first hit of each sound sets it up.
        Assert.Equal(0, Allocations.In(1000, () => box.Read(buffer, 2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5f)]
    [InlineData(1)]
    public void ALongAcidJamStaysInRangeAndCanStop(float open)
    {
        var pattern = StarterBeats.For(21);
        for (var i = 0; i < 20; i++)
        {
            pattern = Variation.Of(pattern, 57, new Random(i));
            pattern.FilterOpen = open;
            _box.Pattern = pattern;
            if (i == 0) _box.ToggleLoop();
            Assert.All(Play(_box, 1), s => Assert.InRange(s, -1, 1));
        }
        _box.ToggleLoop();
        Play(_box, 4);
        Assert.True(Play(_box, 0.1).Max(Math.Abs) < 0.001);
    }

    [Theory]
    [InlineData(Genre.Nineties)]
    [InlineData(Genre.Acid)]
    [InlineData(Genre.French)]
    [InlineData(Genre.Tech)]
    [InlineData(Genre.BigBeat)]
    public void SurprisesStayInTheGenreAndOnTheRoot(Genre genre)
    {
        var random = new Random(1);
        var pattern = StarterBeats.For((int)genre * PatternBook.Slots);
        var root = Enumerable.Range(0, Pattern.Steps).Select(step => Pattern.NoteOf(pattern[Track.Chord, step])).First(note => note != 0);
        for (var i = 0; i < 300; i++)
        {
            pattern = Variation.Of(pattern, 60, random);
            Assert.Equal(genre, pattern.Genre);
            var steps = Enumerable.Range(0, Pattern.Steps).Select(step => pattern[Track.Chord, step]).Where(value => value != 0).ToArray();
            Assert.Equal(root, Pattern.NoteOf(steps[0]));
            Assert.All(steps, value => Assert.InRange(Pattern.NoteOf(value), 48, 73));
            if (!pattern.SoundOf(Track.Chord).IsBass()) Assert.All(steps, value => Assert.InRange(value, 50, 61));
        }
    }

    [Fact]
    public void JungleIsFastBrokenBeatsAndStaysThatWayWhenSurprised()
    {
        var random = new Random(1);
        for (var slot = (int)Genre.Nineties * PatternBook.Slots; PatternBook.GenreOf(slot) == Genre.Nineties; slot++)
        {
            var pattern = StarterBeats.For(slot);
            Assert.InRange(pattern.Bpm, 160, Groovebox.FastestBpm);
            for (var i = 0; i < 20; i++)
            {
                Assert.Contains(new[] { 4, 8, 12 }, step => pattern[Track.Kick, step] == 0);
                Assert.All(new[] { 4, 12 }, step => Assert.Equal(Pattern.On, pattern[Track.Clap, step]));
                pattern = Variation.Of(pattern, 57, random, wholeNew: true);
            }
        }
    }

    [Fact]
    public void AFileFromBeforeBigBeatGetsItAsInANewBookAndKeepsTheRest()
    {
        var book = Open();
        book[17].Bpm = 111;
        book.Save();
        var file = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        file.AsObject().Remove("BigBeat");
        File.WriteAllText(FilePath, file.ToJsonString());
        var again = Open();
        Assert.Equal(111, again[17].Bpm);
        for (var slot = (int)Genre.BigBeat * PatternBook.Slots; slot < PatternBook.Count; slot++)
        {
            Assert.Equal(Genre.BigBeat, again[slot].Genre);
            Assert.Equal(2, again[slot].Bars);
            Assert.True(again[slot].Matches(PatternBook.Default(slot)));
        }
    }

    [Fact]
    public void BigBeatKeepsItsSnareOnTwoAndFourWhenSurprised()
    {
        var random = new Random(1);
        var pattern = StarterBeats.For((int)Genre.BigBeat * PatternBook.Slots);
        for (var i = 0; i < 50; i++)
        {
            pattern = Variation.Of(pattern, 57, random, wholeNew: true);
            Assert.All(new[] { 4, 12 }, step => Assert.Equal(Pattern.On, pattern[Track.Clap, step]));
            Assert.Contains(new[] { 4, 8, 12 }, step => pattern[Track.Kick, step] == 0);
        }
    }

    [Fact]
    public void APhoneCanSwitchAndEachGenreHasItsOwnWayBack()
    {
        var deck = new PatternDeck(_box, Open());
        var remote = new Remote(_box, deck);
        Assert.True(remote.Handle("go 16"));
        var state = JsonDocument.Parse(remote.Describe()).RootElement;
        Assert.Equal((16, true), (state.GetProperty("slot").GetInt32(), state.GetProperty("bass").GetBoolean()));
        var before = deck[16].Copy();
        Assert.True(remote.Handle("surprise 16"));
        Assert.False(remote.Handle("back 0"));
        Assert.True(remote.Handle("back 16"));
        Assert.True(deck[16].Matches(before));
    }
}
