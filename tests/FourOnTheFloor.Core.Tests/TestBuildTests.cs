using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class TestBuildTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ANewBuildStartsFromTheDefaultsAndTheSameOneCarriesOn()
    {
        // A player's own patterns, one folder up.
        var own = Path.Combine(_folder, "patterns.json");
        File.WriteAllText(own, "mine");
        Assert.Equal(PatternBook.Default(16).Bpm, Open("one")[16].Bpm);
        var book = Open("one");
        book[16].Bpm = 101;
        book.Save();
        Assert.Equal(101, Open("one")[16].Bpm);
        Assert.Equal(PatternBook.Default(16).Bpm, Open("two")[16].Bpm);
        Assert.Equal("mine", File.ReadAllText(own));

        PatternBook Open(string build)
        {
            var opened = PatternBook.Open(TestBuild.PatternsFor(Path.Combine(_folder, "test"), build), out var problem);
            Assert.Null(problem);
            return opened;
        }
    }
}
