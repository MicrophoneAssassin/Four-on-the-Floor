using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class PatternBookTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;

    private string FilePath => Path.Combine(_folder, "new folder", "patterns.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private PatternBook Open()
    {
        var book = PatternBook.Open(FilePath, out var problem);
        Assert.Null(problem);
        return book;
    }

    [Fact]
    public void StartsWithADifferentBeatInEverySlot()
    {
        var book = Open();
        Assert.Equal(Pattern.On, book[0][Track.Clap, 4]);
        for (var slot = 0; slot < PatternBook.Count; slot++)
        {
            Assert.Equal(PatternBook.GenreOf(slot), book[slot].Genre);
            for (var other = 0; other < slot; other++)
            {
                Assert.False(book[slot].Matches(book[other]));
                if (book[slot].Genre == book[other].Genre) Assert.NotEqual(book[slot].Pump, book[other].Pump);
            }
        }
    }

    [Fact]
    public void FillsPlainKicksFromOlderFilesJustOnce()
    {
        const string off = "[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0]", kick = "[1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0]";
        var plain = $$"""{"Steps":{"Kick":{{kick}},"Clap":{{off}}},"Muted":[]}""";
        var edited = $$"""{"Steps":{"Kick":{{kick}},"Clap":{{kick}}},"Muted":[]}""";
        var muted = $$"""{"Steps":{"Kick":{{kick}}},"Muted":["Kick"]}""";
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, $$"""{"Bpm":121,"Swing":50,"Patterns":[{{edited}},{{plain}},{{muted}}]}""");

        var book = Open();
        Assert.Equal(Pattern.On, book[0][Track.Clap, 0]);
        Assert.True(book[1].Original!.Matches(StarterBeats.For(1)));
        Assert.True(book[2].IsMuted(Track.Kick));
        Assert.Equal(0, book[2][Track.Clap, 4]);

        book[1].Become(new());
        book[3].Clear();
        book.Save();
        var again = Open();
        Assert.True(again[1].Matches(new()));
        Assert.Equal(0, again[3][Track.Kick, 0]);
    }

    [Fact]
    public void ReplacesTheOldBeatsButKeepsEditedOnes()
    {
        // What slot 6 used to start with, then the same with one more clap. The files had one tempo for every pattern.
        string Dub(int clap) => $$"""
            {"Steps":{"Kick":[1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0],"Clap":[{{clap}},0,0,0,0,0,0,0,0,0,0,0,1,0,0,0],
            "ClosedHat":[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0],"OpenHat":[0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,0],
            "Chord":[0,0,0,57,0,0,0,0,0,0,0,53,0,0,0,0]},"Muted":[]}
            """;
        void Write(int clap) => File.WriteAllText(FilePath, $$"""
            {"Bpm":121,"Swing":52,"Patterns":[{{string.Join(",", Enumerable.Repeat(Dub(clap), 6))}}],"HasStarterBeats":true}
            """);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        Write(clap: 0);
        var book = Open();
        Assert.True(book[5].Original!.Matches(StarterBeats.For(5)));
        Assert.Equal(StarterBeats.For(5).Bpm, book[5].Bpm);
        Assert.Equal(57, book[4][Track.Chord, 3]); // Pasted into another slot, so someone wanted it.
        Assert.Equal((121, 52), (book[4].Bpm, book[4].Swing));

        Write(clap: 1);
        book = Open();
        Assert.Equal(Pattern.On, book[5][Track.Clap, 0]);
        Assert.Equal((121, 52), (book[5].Bpm, book[5].Swing));
    }

    [Fact]
    public void ComesBackAsItWas()
    {
        var book = Open();
        book[0].Clear(Track.Kick);
        book[7][Track.Chord, 15] = 62;
        book[7].ToggleMute(Track.OpenHat);
        (book[7].Bpm, book[7].Swing, book[7].Pump) = (133, 58, 0);
        (book[7].Echo, book[7].Reverb, book[7].FilterOpen) = (35, 70, 0.3f);
        book.Save();

        var again = Open();
        Assert.Equal((133, 58, 0), (again[7].Bpm, again[7].Swing, again[7].Pump));
        Assert.Equal((Groovebox.DefaultBpm, Groovebox.Straight), (again[0].Bpm, again[0].Swing));
        Assert.Equal((35, 70, 0.3f), (again[7].Echo, again[7].Reverb, again[7].FilterOpen));
        Assert.Equal(1, again[0].FilterOpen);
        Assert.Equal((Groovebox.DefaultPump, 0, 0), (again[0].Pump, again[0].Echo, again[0].Reverb));
        Assert.Equal(0, again[0][Track.Kick, 0]);
        Assert.Equal(Pattern.On, again[0][Track.Clap, 4]);
        Assert.Equal(62, again[7][Track.Chord, 15]);
        Assert.True(again[7].IsMuted(Track.OpenHat));
        Assert.False(again[7].IsMuted(Track.Kick));
        Assert.False(again[0].IsMuted(Track.OpenHat));
    }

    [Fact]
    public void OpensFilesFromBeforeTempoWasSaved()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """[{"Steps":{"Clap":[0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0]},"Muted":["Kick"]}]""");
        var book = Open();
        Assert.Equal(Pattern.On, book[0][Track.Clap, 1]);
        Assert.True(book[0].IsMuted(Track.Kick));
        Assert.Equal((Groovebox.DefaultBpm, Groovebox.Straight), (book[0].Bpm, book[0].Swing));
    }

    [Fact]
    public void OpensFilesFromBeforeThePumpAndEffectsWereSaved()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """{"Bpm":128,"Swing":58,"Patterns":[{"Steps":{"Clap":[0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0]},"Muted":[]}]}""");
        var book = Open();
        Assert.Equal((128, 58, Groovebox.DefaultPump), (book[0].Bpm, book[0].Swing, book[0].Pump));
        Assert.Equal((0, 0), (book[0].Echo, book[0].Reverb));
    }

    [Fact]
    public void LeavesBehindTheEchoAndReverbThatOlderFilesShared()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """{"Patterns":[{"Steps":{},"Muted":[],"Bpm":134,"Swing":54}],"Pump":43,"Echo":57,"Reverb":20,"HasStarterBeats":true}""");
        var book = Open();
        Assert.Equal((134, 43, 0, 0), (book[0].Bpm, book[0].Pump, book[0].Echo, book[0].Reverb));
    }

    [Fact]
    public void OnlyWritesWhenSomethingChanged()
    {
        var book = Open();
        book.Save();
        File.Delete(FilePath);
        book.Save();
        Assert.False(File.Exists(FilePath));
        book[0].ToggleMute(Track.Kick);
        book.Save();
        Assert.True(File.Exists(FilePath));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("{}")]
    [InlineData("""[{"Steps":{"Kick":[1,2]},"Muted":[]}]""")]
    [InlineData("""[{"Steps":{},"Muted":[],"Genre":"Polka"}]""")]
    [InlineData("""{"Patterns":[],"Acid":[null]}""")]
    [InlineData("""[{"Steps":{"Kick":[129,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0]},"Muted":[]}]""")]
    [InlineData("""[{"Steps":{"Chord":[128,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0]},"Muted":[]}]""")] // An accent on nothing.
    [InlineData("""[{"Steps":{"Chord":[999,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0]},"Muted":[]}]""")]
    public void KeepsAFileItCannotRead(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, text);
        var book = PatternBook.Open(FilePath, out var kept);
        Assert.Equal(text, File.ReadAllText(kept!));
        Assert.Equal(Pattern.On, book[0][Track.Clap, 4]);
    }

    [Fact]
    public void ACopyIsSeparateAndCanBePasted()
    {
        var first = StarterBeats.For(0);
        first.ToggleMute(Track.Clap);
        (first.Bpm, first.Swing, first.Echo) = (118, 60, 25);
        var copy = first.Copy();
        first.Clear(Track.Chord);
        var other = new Pattern();
        other.ToggleMute(Track.Kick);
        other.Become(copy);
        Assert.Equal(57, other[Track.Chord, 0]);
        Assert.True(other.IsMuted(Track.Clap));
        Assert.Equal((118, 60, 25), (other.Bpm, other.Swing, other.Echo));
        Assert.False(other.IsMuted(Track.Kick));
    }

    [Fact]
    public void SwappingPatternsSwapsTheSettings()
    {
        var box = new Groovebox(48000) { Bpm = 130 };
        var first = box.Pattern;
        (box.Echo, box.FilterOpen) = (57, 0.25f);
        box.Pattern = new() { Bpm = 118, Swing = 56, Pump = 10, Reverb = 20 };
        Assert.Equal((118, 56), (box.Bpm, box.Swing));
        Assert.Equal((10, 0, 20, 1), (box.Pump, box.Echo, box.Reverb, box.FilterOpen));
        box.Bpm++;
        Assert.Equal((130, 119, 57, 0.25f), (first.Bpm, box.Pattern.Bpm, first.Echo, first.FilterOpen));
    }

    [Fact]
    public void SwappingPatternsKeepsTheStep()
    {
        var box = new Groovebox(48000);
        box.ToggleLoop();
        var step = 60.0 / Groovebox.DefaultBpm / 4 * 48000;
        box.Read(new float[(int)(5.5 * step)], 1);
        box.Pattern = StarterBeats.For(0);
        box.Read(new float[(int)step], 1);
        Assert.Equal(6, box.PlayingStep);
    }
}
