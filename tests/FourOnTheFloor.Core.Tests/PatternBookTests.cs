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
        for (var slot = 0; slot < PatternBook.Slots; slot++)
            for (var other = 0; other < slot; other++) Assert.False(book[slot].Matches(book[other]));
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
        Assert.True(book[1].Matches(StarterBeats.For(1)));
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
    public void ComesBackAsItWas()
    {
        var book = Open();
        book[0].Clear(Track.Kick);
        book[7][Track.Chord, 15] = 62;
        book[7].ToggleMute(Track.OpenHat);
        (book.Bpm, book.Swing, book.Pump) = (128, 58, 0);
        (book.Echo, book.Reverb) = (35, 70);
        book.Save();

        var again = Open();
        Assert.Equal((128, 58, 0), (again.Bpm, again.Swing, again.Pump));
        Assert.Equal((35, 70), (again.Echo, again.Reverb));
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
        Assert.Equal((Groovebox.DefaultBpm, Groovebox.Straight), (book.Bpm, book.Swing));
    }

    [Fact]
    public void OpensFilesFromBeforeThePumpAndEffectsWereSaved()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, """{"Bpm":128,"Swing":58,"Patterns":[]}""");
        var book = Open();
        Assert.Equal((128, 58, Groovebox.DefaultPump), (book.Bpm, book.Swing, book.Pump));
        Assert.Equal((0, 0), (book.Echo, book.Reverb));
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
        var copy = first.Copy();
        first.Clear(Track.Chord);
        var other = new Pattern();
        other.ToggleMute(Track.Kick);
        other.Become(copy);
        Assert.Equal(57, other[Track.Chord, 0]);
        Assert.True(other.IsMuted(Track.Clap));
        Assert.False(other.IsMuted(Track.Kick));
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
