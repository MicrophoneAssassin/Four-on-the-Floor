using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class SetupFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;

    private string Name => Path.Combine(_folder, "new", "midi-setup.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ReadsBackWhatWasSavedUntilItIsDeleted()
    {
        Assert.Null(new SetupFile(Name).Read());
        var chosen = new Dictionary<SetupStep, ChosenControl>
        {
            [SetupStep.KickRow] = new(MidiKind.NoteOn, 10, 36),
            [SetupStep.Bpm] = new(MidiKind.Control, 1, 8),
            [SetupStep.StickLeft] = new(MidiKind.Bend, 1, 0, Low: true),
        };
        new SetupFile(Name).Save(chosen);
        var file = new SetupFile(Name);
        Assert.Equal(chosen, file.Read());
        file.Delete();
        Assert.Null(file.Read());
        file.Save(chosen); // Even though it's the same as before.
        Assert.Equal(chosen, new SetupFile(Name).Read());
    }

    [Fact]
    public void SavesPadsAndKnobsByNumberSoWhatTheyDoCanChange()
    {
        new SetupFile(Name).Save(new Dictionary<SetupStep, ChosenControl> { [SetupStep.Rolling] = new(MidiKind.NoteOn, 10, 43), [SetupStep.Filter] = new(MidiKind.Control, 1, 1) });
        var text = File.ReadAllText(Name);
        Assert.Contains("\"Pad8\"", text);
        Assert.Contains("\"Knob1\"", text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"Pad1\": 3 }")]
    [InlineData("{ \"Banana\": { \"Kind\": \"NoteOn\", \"Channel\": 1, \"Number\": 2 } }")]
    [InlineData("{ \"Done\": { \"Kind\": \"NoteOn\", \"Channel\": 1, \"Number\": 2 } }")]
    public void AFileItCannotReadMeansSettingUpAgain(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Name)!);
        File.WriteAllText(Name, text);
        Assert.Null(new SetupFile(Name).Read());
    }
}
