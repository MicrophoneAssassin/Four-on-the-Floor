using System.Text.Json;
using System.Text.Json.Serialization;

namespace FourOnTheFloor.Core;

/// <summary>Eight patterns kept in one file. Never use it from the audio thread, because it works with files.</summary>
public sealed class PatternBook
{
    public const int Slots = 8;

    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private readonly string _path;
    private readonly Lock _saving = new();
    private readonly Pattern[] _patterns;
    private string _saved = "";

    private sealed record SavedPattern(Dictionary<string, int[]> Steps, string[] Muted, int? Bpm = null, int? Swing = null,
        float? FilterOpen = null, int? Pump = null, int? Echo = null, int? Reverb = null);

    // Older files had one tempo, swing and pump for every pattern, which are only read, never written. They shared the echo
    // and reverb too, but those are left behind, so that what was turned up for one pattern doesn't stay on all of them.
    private sealed record SavedBook(SavedPattern[] Patterns, int? Bpm = null, int? Swing = null, int? Pump = null, bool HasStarterBeats = false);

    private PatternBook(string path, Pattern[] patterns) => (_path, _patterns) = (path, patterns);

    public Pattern this[int slot] => _patterns[slot];

    /// <summary>Opens the file, or starts a new book if there isn't one.</summary>
    /// <param name="problem">Set if the file couldn't be understood. It's kept under this name, and a new book is started.</param>
    public static PatternBook Open(string path, out string? problem)
    {
        problem = null;
        var patterns = Enumerable.Range(0, Slots).Select(slot => StarterBeats.For(slot)).ToArray();
        if (File.Exists(path))
        {
            var text = File.ReadAllText(path);
            try
            {
                // The first version saved only a list of patterns.
                var saved = text.TrimStart().StartsWith('[')
                    ? new(JsonSerializer.Deserialize<SavedPattern[]>(text)!)
                    : JsonSerializer.Deserialize<SavedBook>(text);
                if (saved?.Patterns is null) throw new JsonException();
                var read = saved.Patterns.Take(Slots).Select(pattern => Read(pattern, saved)).ToArray();
                // Slots 2 to 8 used to start as a plain kick. Ones still like that get their beat, but only the first time,
                // so a plain kick someone makes later is left alone.
                // The first beats those slots got are replaced once too: files from then have no tempo in each pattern.
                for (var slot = 0; slot < read.Length; slot++)
                {
                    var plain = !saved.HasStarterBeats && read[slot].Matches(new());
                    var retired = saved.Patterns[slot].Bpm is null && StarterBeats.IsRetired(slot, read[slot]);
                    if (!plain && !retired) patterns[slot] = read[slot];
                }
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
            var text = JsonSerializer.Serialize(new SavedBook([.. _patterns.Select(Write)], HasStarterBeats: true), Format);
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
            [.. tracks.Where(pattern.IsMuted).Select(track => track.ToString())],
            pattern.Bpm, pattern.Swing, pattern.FilterOpen, pattern.Pump, pattern.Echo, pattern.Reverb);
    }

    private static Pattern Read(SavedPattern? saved, SavedBook book)
    {
        if (saved?.Steps is null || saved.Muted is null) throw new JsonException();
        var pattern = new Pattern
        {
            Bpm = saved.Bpm ?? book.Bpm ?? Groovebox.DefaultBpm,
            Swing = saved.Swing ?? book.Swing ?? Groovebox.Straight,
            FilterOpen = saved.FilterOpen ?? 1,
            Pump = saved.Pump ?? book.Pump ?? Groovebox.DefaultPump,
            Echo = saved.Echo ?? 0,
            Reverb = saved.Reverb ?? 0,
        };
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
