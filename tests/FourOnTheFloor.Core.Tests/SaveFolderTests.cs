using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class SaveFolderTests : IDisposable
{
    private readonly string _documents = Directory.CreateTempSubdirectory("fotf-").FullName;

    private string New => Path.Combine(_documents, "FourOnTheFloor");
    private string Old => Path.Combine(_documents, "Four on the Floor");

    public void Dispose() => Directory.Delete(_documents, true);

    [Fact]
    public void A_new_player_gets_the_new_name() => Assert.Equal(New, SaveFolder.In(_documents, move: true));

    [Fact]
    public void A_release_moves_everything_from_the_old_folder()
    {
        Write(Old, "patterns.json", "mine");
        Write(Path.Combine(Old, "Jams"), "jam.wav", "sound");

        Assert.Equal(New, SaveFolder.In(_documents, move: true));

        Assert.Equal("mine", File.ReadAllText(Path.Combine(New, "patterns.json")));
        Assert.Equal("sound", File.ReadAllText(Path.Combine(New, "Jams", "jam.wav")));
        Assert.False(Directory.Exists(Old));
    }

    [Fact]
    public void A_run_from_the_code_leaves_the_old_folder_alone()
    {
        Write(Old, "patterns.json", "mine");

        Assert.Equal(Old, SaveFolder.In(_documents, move: false));

        Assert.True(File.Exists(Path.Combine(Old, "patterns.json")));
        Assert.False(Directory.Exists(New));
    }

    [Fact]
    public void The_new_folder_wins_and_neither_is_changed()
    {
        Write(Old, "patterns.json", "old");
        Write(New, "patterns.json", "new");

        Assert.Equal(New, SaveFolder.In(_documents, move: true));

        Assert.Equal("old", File.ReadAllText(Path.Combine(Old, "patterns.json")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(New, "patterns.json")));
    }

    [Fact]
    public void A_folder_that_cannot_be_moved_is_still_used()
    {
        Write(Old, "patterns.json", "mine");
        using var open = new FileStream(Path.Combine(Old, "patterns.json"), FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.Equal(Old, SaveFolder.In(_documents, move: true));
    }

    private static void Write(string folder, string name, string text)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, name), text);
    }
}
