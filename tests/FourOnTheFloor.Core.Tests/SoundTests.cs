using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class SoundTests : IDisposable
{
    private const int Rate = 48000;

    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;

    private string FilePath => Path.Combine(_folder, "patterns.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    public static TheoryData<Track, Sound> Every
    {
        get
        {
            var all = new TheoryData<Track, Sound>();
            foreach (var track in Enum.GetValues<Track>()) foreach (var sound in Sounds.For(track)) all.Add(track, sound);
            return all;
        }
    }

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        box.Read(sound, 1);
        return sound;
    }

    private static double Loudness(float[] sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    /// <summary>One row alone, on every other step.</summary>
    private static Pattern Only(Track track, Sound sound)
    {
        var pattern = new Pattern { Pump = 0 };
        pattern.Clear();
        for (var step = 0; step < Pattern.Steps; step += 4) pattern[track, step] = track == Track.Chord ? 57 : Pattern.On;
        pattern.Choose(track, sound);
        return pattern;
    }

    private static float[] Loop(Pattern pattern, double seconds)
    {
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        return Play(box, seconds);
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void SitsAtAboutTheSameLevelAsTheRowsFirstAndEnds(Track track, Sound sound)
    {
        var first = Sounds.For(track)[0];
        var usual = Loop(Only(track, first), 2);
        var box = new Groovebox(Rate, Only(track, sound));
        box.ToggleLoop();
        var heard = Play(box, 2);
        // Peaks for drums, where short ones have little loudness, and loudness for the rest.
        var ratio = track == Track.Chord ? Loudness(heard) / Loudness(usual) : heard.Max(Math.Abs) / usual.Max(Math.Abs);
        Assert.InRange(ratio, 0.4, 2);
        if (sound != first) Assert.NotEqual(usual, heard);
        box.ToggleLoop();
        Play(box, 1.3);
        Assert.True(Play(box, 0.1).Max(Math.Abs) < 0.001);
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void WorksInEveryGenreWithoutAllocating(Track track, Sound sound)
    {
        // At the same time, because each is several seconds of sound.
        Parallel.ForEach(Genres.All, genre =>
        {
            var pattern = StarterBeats.For((int)genre * PatternBook.Slots);
            pattern.Choose(track, sound);
            foreach (var open in new[] { 0, 0.3f, 1 })
            {
                pattern.FilterOpen = open;
                Assert.InRange(Loop(pattern, 2).Max(Math.Abs), 0.05, 0.98);
            }
            var box = new Groovebox(Rate, pattern);
            var buffer = new float[256];
            box.ToggleLoop();
            for (var i = 0; i < 800; i++) box.Read(buffer, 2); // The first hit of each sound sets it up. The app does that before it opens.
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 800; i++) box.Read(buffer, 2);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        });
    }

    [Theory]
    [InlineData(Sound.Piano)]
    [InlineData(Sound.Rave)]
    [InlineData(Sound.Organ)]
    [InlineData(Sound.FmBass)]
    [InlineData(Sound.SubBass)]
    [InlineData(Sound.SquareAcid)]
    public void TheFilterSweepsEveryLeadInAcidAndLeavesTheDrums(Sound lead)
    {
        var pattern = Only(Track.Chord, lead);
        pattern.Genre = Genre.Acid;
        Assert.True(Rough(1) > 1.5 * Rough(0));

        double Rough(float open)
        {
            pattern.FilterOpen = open;
            var sound = Loop(pattern, 1)[(Rate / 5)..];
            return Loudness([.. sound.Skip(1).Zip(sound, (now, before) => now - before)]) / Loudness(sound);
        }
    }

    [Fact]
    public void ChoicesAreSavedCopiedAndPutBack()
    {
        var book = PatternBook.Open(FilePath, out _);
        book[16].Choose(Track.Kick, Sound.Kick808);
        book[16].Choose(Track.Chord, Sound.Piano);
        book.Save();
        var again = PatternBook.Open(FilePath, out var problem);
        Assert.Null(problem);
        Assert.Equal((Sound.Kick808, Sound.Piano, Sound.Clap), (again[16].SoundOf(Track.Kick), again[16].SoundOf(Track.Chord), again[16].SoundOf(Track.Clap)));
        Assert.Equal(Sound.Piano, again[16].Copy().SoundOf(Track.Chord));
        again[16].Choose(Track.Chord, Sound.Own);
        Assert.Equal(Sound.Acid, again[16].SoundOf(Track.Chord));
        Assert.Throws<ArgumentException>(() => again[16].Choose(Track.Kick, Sound.Piano));
    }

    [Theory]
    [InlineData("Kick", "Piano")]
    [InlineData("Kick", "Kazoo")]
    [InlineData("Chord", "Own")]
    public void AFileWithAWrongSoundIsKeptAside(string track, string sound)
    {
        File.WriteAllText(FilePath, $$$"""[{"Steps":{},"Muted":[],"Sounds":{"{{{track}}}":"{{{sound}}}"}}]""");
        PatternBook.Open(FilePath, out var kept);
        Assert.NotNull(kept);
    }

    [Fact]
    public void OnlyUntouchedBeatsFromOlderFilesGetNewSounds()
    {
        var book = PatternBook.Open(FilePath, out _);
        book[9][Track.Kick, 1] = Pattern.On;
        book.Save();
        // As it was saved before there were sounds.
        var old = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        foreach (var list in new[] { "Patterns", "Nineties", "Acid", "French", "Tech" })
            foreach (var pattern in old[list]!.AsArray()) pattern!.AsObject().Remove("Sounds");
        File.WriteAllText(FilePath, old.ToJsonString());
        var again = PatternBook.Open(FilePath, out _);
        Assert.Equal(Sound.Organ, again[9].SoundOf(Track.Chord));
        Assert.Equal(Sound.Piano, again[12].SoundOf(Track.Chord));
        // Once chosen, the genre's own sounds stay.
        again[12].Choose(Track.Chord, Sound.Own);
        again.Save();
        Assert.Equal(Sound.Organ, PatternBook.Open(FilePath, out _)[12].SoundOf(Track.Chord));
    }

    [Fact]
    public void GoesRoundEverySoundOnceStartingWithTheOnesThatFit()
    {
        foreach (var genre in Genres.All)
        foreach (var track in Enum.GetValues<Track>())
        {
            var fitting = Sounds.Fitting(genre, track);
            Assert.All(fitting, sound => Assert.True(sound.Fits(track)));
            var pattern = new Pattern { Genre = genre };
            var heard = new List<Sound>();
            for (var i = 0; i < Sounds.For(track).Count; i++)
            {
                heard.Add(pattern.SoundOf(track));
                pattern.ChangeSound(track, 1);
            }
            Assert.Equal(fitting, heard.Take(fitting.Count));
            Assert.Equal(Sounds.For(track).Order(), heard.Order());
            Assert.Equal(heard[0], pattern.SoundOf(track));
            pattern.ChangeSound(track, -1);
            Assert.Equal(heard[^1], pattern.SoundOf(track));
        }
    }

    [Fact]
    public void APhoneCanChooseButNotTheWrongRowsSound()
    {
        var box = new Groovebox(Rate);
        var deck = new PatternDeck(box, PatternBook.Open(FilePath, out _));
        var remote = new Remote(box, deck);
        Assert.True(remote.Handle($"sound 16 0 {(int)Sound.Kick808}"));
        Assert.Equal(Sound.Kick808, deck[16].SoundOf(Track.Kick));
        Assert.False(remote.Handle($"sound 16 0 {(int)Sound.Piano}"));
        Assert.False(remote.Handle("sound 16 0 0"));
        Assert.False(remote.Handle("sound 16 5 1"));
        Assert.Contains("\"chordName\":\"\"", remote.Describe());
    }
}
