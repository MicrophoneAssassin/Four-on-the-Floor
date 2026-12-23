using System.Text.Json;

namespace FourOnTheFloor.Core;

/// <summary>Eight patterns kept in one file. Never use it from the audio thread, because it works with files.</summary>
public sealed class PatternBook
{
    public const int Slots = 8;

    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true };

    private readonly string _path;
    private readonly Lock _saving = new();
    private readonly Pattern[] _patterns;
    private string _saved = "";

    private sealed record SavedPattern(Dictionary<string, int[]> Steps, string[] Muted);

    private PatternBook(string path, Pattern[] patterns) => (_path, _patterns) = (path, patterns);

    public Pattern this[int slot] => _patterns[slot];

    /// <summary>Opens the file, or starts a new book if there isn't one.</summary>
    /// <param name="problem">Set if the file couldn't be understood. It's kept under this name, and a new book is started.</param>
    public static PatternBook Open(string path, out string? problem)
    {
        problem = null;
        var patterns = Enumerable.Range(0, Slots).Select(slot => slot == 0 ? Pattern.House() : new Pattern()).ToArray();
        if (File.Exists(path))
        {
            var text = File.ReadAllText(path);
            try
            {
                var saved = JsonSerializer.Deserialize<SavedPattern[]>(text) ?? throw new JsonException();
                var read = saved.Take(Slots).Select(Read).ToArray();
                read.CopyTo(patterns, 0);
                return new(path, patterns) { _saved = text };
            }
            catch (JsonException)
            {
                problem = $"{path}.broken-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Move(path, problem);
            }
        }
        return new(path, patterns);
    }

    /// <summary>Writes the file if anything has changed.</summary>
    public void Save()
    {
        lock (_saving)
        {
            var text = JsonSerializer.Serialize(_patterns.Select(Write), Format);
            if (text == _saved) return;
            if (Path.GetDirectoryName(Path.GetFullPath(_path)) is { } folder) Directory.CreateDirectory(folder);
            // Written beside the old file and then swapped in, so a crash halfway can't lose both.
            var fresh = _path + ".new";
            File.WriteAllText(fresh, text);
            File.Move(fresh, _path, overwrite: true);
            _saved = text;
        }
    }

    private static SavedPattern Write(Pattern pattern)
    {
        var tracks = Enum.GetValues<Track>();
        return new(
            tracks.ToDictionary(track => track.ToString(), track => Enumerable.Range(0, Pattern.Steps).Select(step => pattern[track, step]).ToArray()),
            [.. tracks.Where(pattern.IsMuted).Select(track => track.ToString())]);
    }

    private static Pattern Read(SavedPattern? saved)
    {
        if (saved?.Steps is null || saved.Muted is null) throw new JsonException();
        var pattern = new Pattern();
        foreach (var track in Enum.GetValues<Track>())
        {
            pattern.Clear(track);
            if (saved.Muted.Contains(track.ToString())) pattern.ToggleMute(track);
            if (!saved.Steps.TryGetValue(track.ToString(), out var steps)) continue; // Saved before this track existed.
            if (steps is not { Length: Pattern.Steps } || steps.Any(value => value is < 0 or > 127)) throw new JsonException();
            for (var step = 0; step < Pattern.Steps; step++) pattern[track, step] = steps[step];
        }
        return pattern;
    }
}
