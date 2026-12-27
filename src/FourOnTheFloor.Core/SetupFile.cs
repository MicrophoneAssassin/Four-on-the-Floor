using System.Text.Json;
using System.Text.Json.Serialization;

namespace FourOnTheFloor.Core;

/// <summary>
/// Keeps the MIDI setup between runs, so the pads, knobs and stick are only asked for once. Pads and knobs are saved by
/// their number, so a later version can change what one does without asking again.
/// </summary>
public sealed class SetupFile(string path)
{
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    private static readonly Dictionary<string, SetupStep> Steps =
        Enum.GetValues<SetupStep>().Where(step => step != SetupStep.Done).ToDictionary(NameOf);

    private string? _saved;

    /// <summary>
    /// The saved setup, or null if there isn't one that can be read: doing it again is easier than mending it. Throws an
    /// IOException or UnauthorizedAccessException if the file can't be opened.
    /// </summary>
    public IReadOnlyDictionary<SetupStep, ChosenControl>? Read()
    {
        if (!File.Exists(path)) return null;
        var text = File.ReadAllText(path);
        try
        {
            var chosen = JsonSerializer.Deserialize<Dictionary<string, ChosenControl>>(text, Format);
            if (chosen is null || !chosen.Keys.All(Steps.ContainsKey)) return null;
            _saved = text;
            return chosen.ToDictionary(each => Steps[each.Key], each => each.Value);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Writes the file if anything has changed. Throws an IOException or UnauthorizedAccessException if it can't.</summary>
    public void Save(IReadOnlyDictionary<SetupStep, ChosenControl> chosen)
    {
        var text = JsonSerializer.Serialize(chosen.ToDictionary(each => NameOf(each.Key), each => each.Value), Format);
        if (text == _saved) return;
        if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder) Directory.CreateDirectory(folder);
        var fresh = path + ".new";
        File.WriteAllText(fresh, text);
        File.Move(fresh, path, overwrite: true);
        _saved = text;
    }

    private static string NameOf(SetupStep step) =>
        step.IsPad() ? $"Pad{step.Number()}" : step.IsKnob() ? $"Knob{step.Number()}" : step.ToString();

    /// <summary>Forgets the setup. Throws an IOException or UnauthorizedAccessException if it can't.</summary>
    public void Delete()
    {
        File.Delete(path);
        _saved = null;
    }
}
