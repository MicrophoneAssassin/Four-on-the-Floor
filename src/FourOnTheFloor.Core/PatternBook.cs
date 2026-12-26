using System.Text.Json;
using System.Text.Json.Serialization;

namespace FourOnTheFloor.Core;

/// <summary>Eight patterns for each <see cref="Genre"/>, kept in one file and numbered straight through from 0. Never use it from the audio thread, because it works with files.</summary>
public sealed class PatternBook
{
    /// <summary>How many patterns each genre has.</summary>
    public const int Slots = 8;

    /// <summary>How many patterns there are altogether.</summary>
    public static readonly int Count = Slots * Genres.All.Length;

    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private readonly string _path;
    private readonly Lock _saving = new();
    private readonly Pattern[] _patterns;
    private string _saved = "";

    private sealed record SavedPattern(Dictionary<string, int[]> Steps, string[] Muted, int? Bpm = null, int? Swing = null,
        float? FilterOpen = null, int? Pump = null, int? Echo = null, int? Reverb = null, string? Genre = null, Dictionary<string, string>? Sounds = null, int? Squelch = null, int? Bars = null, SavedPattern? Original = null);

    // Older files had one tempo, swing and pump for every pattern, which are only read, never written. They shared the echo
    // and reverb too, but those are left behind, so that what was turned up for one pattern doesn't stay on all of them.
    // Edition is missing from before 90s and French house got their own sounds, 2 from when French house was a disco record,
    // 3 from when patterns started with one bar, 4 from when the beats were in the order they're written, 5 from when
    // 90s and French house were about chords, 6 from when they were an organ bass and a fuzzed riff, and
    // 7 from when 90s house was a warping bass instead of jungle, and 8 from when some big beat patterns had an acid line.
    // They also had only the House patterns, which is why those are the ones called just Patterns.
    private sealed record SavedBook(SavedPattern[] Patterns, int? Bpm = null, int? Swing = null, int? Pump = null, bool HasStarterBeats = false,
        SavedPattern[]? Nineties = null, SavedPattern[]? Acid = null, SavedPattern[]? French = null, SavedPattern[]? Tech = null, SavedPattern[]? BigBeat = null, int? Edition = null);

    private PatternBook(string path, Pattern[] patterns) => (_path, _patterns) = (path, patterns);

    public Pattern this[int slot] => _patterns[slot];

    /// <summary>Which genre's patterns a slot is among.</summary>
    public static Genre GenreOf(int slot) => (Genre)(slot / Slots);

    /// <summary>The number a slot is shown with, from 1 in each genre.</summary>
    public static int NumberOf(int slot) => slot % Slots + 1;

    /// <summary>Opens the file, or starts a new book if there isn't one.</summary>
    /// <param name="problem">Set if the file couldn't be understood. It's kept under this name, and a new book is started.</param>
    public static PatternBook Open(string path, out string? problem)
    {
        problem = null;
        var patterns = Enumerable.Range(0, Count).Select(StarterBeats.For).ToArray();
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
                // In the order of the genres.
                SavedPattern[]?[] lists = [saved.Patterns, saved.Nineties, saved.Acid, saved.French, saved.Tech, saved.BigBeat];
                for (var slot = Slots; slot < Count; slot++)
                    if (lists[slot / Slots]?.Length > slot % Slots) patterns[slot] = Read(From(slot), saved);
                // From before rows had a choice of sounds. Beats nobody has changed get the ones they start with now.
                for (var slot = 0; slot < Count; slot++)
                {
                    var starter = StarterBeats.For(slot);
                    if (From(slot) is { Sounds: null } && patterns[slot].Genre == starter.Genre && patterns[slot].Matches(starter))
                        foreach (var track in Enum.GetValues<Track>()) patterns[slot].Choose(track, starter.ChosenSound(track));
                }
                if (saved.Edition is null)
                    for (var slot = 0; slot < Count; slot++)
                        if (From(slot) is { } from) StarterBeats.Renew(slot, patterns[slot], from.Sounds is not null);
                if (saved.Edition == 2)
                    for (var slot = 0; slot < Count; slot++) StarterBeats.RenewDisco(slot, patterns[slot]);
                if (saved.Edition is null or < 8)
                {
                    var replaced = false;
                    for (var slot = 0; slot < Count; slot++)
                        if (From(slot) is not null)
                            replaced |= StarterBeats.Replace(saved.Edition >= 5 ? StarterBeats.Written(slot) : slot, patterns[slot], saved.Edition);
                    // Someone may have wanted a second bar that went with an old beat.
                    if (replaced) File.Copy(path, Unused($"{path}.before-new-beats"));
                }
                if (saved.Edition is null or < 4) GiveSecondBars(patterns);
                if (saved.Edition is null or < 5) patterns = MixUp(patterns);
                if (saved.Edition == 8)
                    for (var slot = 0; slot < Count; slot++) StarterBeats.DropAcid(slot, patterns[slot]);
                // A genre newer than the file starts as it would in a new book.
                for (var slot = Slots; slot < Count; slot++)
                    if (lists[slot / Slots] is null) patterns[slot] = Default(slot);
                return new(path, patterns) { _saved = text };

                // What the file has for a slot, or null if it's from before that genre.
                SavedPattern? From(int slot) => lists[slot / Slots]?.ElementAtOrDefault(slot % Slots);
            }
            catch (JsonException)
            {
                problem = $"{path}.broken-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Move(path, problem);
            }
        }
        GiveSecondBars(patterns);
        return new(path, MixUp(patterns));
    }

    /// <summary>Moves whole patterns, with whatever has been changed in them, into the order beats are in now.</summary>
    private static Pattern[] MixUp(Pattern[] patterns) => [.. Enumerable.Range(0, Count).Select(slot => patterns[StarterBeats.Written(slot)])];

    /// <summary>
    /// Makes two bars the usual, keeping each pattern as it was as its <see cref="Pattern.Original"/>. Leaves alone empty
    /// ones, and any that someone has already put back to one bar. A beat gets the same second bar in every new book.
    /// </summary>
    private static void GiveSecondBars(Pattern[] patterns)
    {
        foreach (var (slot, pattern) in patterns.Index())
            if (!pattern.IsEmpty && !pattern.HasSecondBar) pattern.ChangeBars(2, new Random(slot));
    }

    /// <summary>A fresh copy of what a slot holds in a new book.</summary>
    public static Pattern Default(int slot)
    {
        var beat = StarterBeats.Written(slot);
        var pattern = StarterBeats.For(beat);
        pattern.ChangeBars(2, new Random(beat));
        return pattern;
    }

    /// <summary>Saves, then copies the file beside itself. Returns the copy's path. Throws an IOException or UnauthorizedAccessException if it can't.</summary>
    public string BackUp()
    {
        Save();
        lock (_saving)
        {
            var copy = Unused($"{_path}.before-defaults-{DateTime.Now:yyyyMMdd-HHmmss}");
            File.Copy(_path, copy);
            return copy;
        }
    }

    /// <summary>The name, with a number after it if there's already a file called that, so no copy is ever written over.</summary>
    private static string Unused(string name)
    {
        var unused = name;
        for (var i = 2; File.Exists(unused); i++) unused = $"{name}-{i}";
        return unused;
    }

    /// <summary>Writes the file if anything has changed.</summary>
    public void Save()
    {
        lock (_saving)
        {
            var text = JsonSerializer.Serialize(new SavedBook(Of(Genre.House), HasStarterBeats: true, Nineties: Of(Genre.Nineties), Acid: Of(Genre.Acid), French: Of(Genre.French), Tech: Of(Genre.Tech), BigBeat: Of(Genre.BigBeat), Edition: 9), Format);
            if (text == _saved) return;
            if (Path.GetDirectoryName(Path.GetFullPath(_path)) is { } folder) Directory.CreateDirectory(folder);
            // Written beside the old file and then swapped in, so a crash halfway can't lose both.
            var fresh = _path + ".new";
            File.WriteAllText(fresh, text);
            File.Move(fresh, _path, overwrite: true);
            _saved = text;
        }

        SavedPattern[] Of(Genre genre) => [.. _patterns.Skip((int)genre * Slots).Take(Slots).Select(Write)];
    }

    private static SavedPattern Write(Pattern pattern)
    {
        var tracks = Enum.GetValues<Track>();
        // The second bar is only written once there's something in it.
        var steps = pattern.Bars > 1 || pattern.HasSecondBar ? Pattern.MostSteps : Pattern.Steps;
        return new(
            tracks.ToDictionary(track => track.ToString(), track => Enumerable.Range(0, steps).Select(step => pattern[track, step]).ToArray()),
            [.. tracks.Where(pattern.IsMuted).Select(track => track.ToString())],
            pattern.Bpm, pattern.Swing, pattern.FilterOpen, pattern.Pump, pattern.Echo, pattern.Reverb, pattern.Genre.ToString(),
            tracks.Where(track => pattern.ChosenSound(track) != Sound.Own).ToDictionary(track => track.ToString(), track => pattern.ChosenSound(track).ToString()),
            pattern.Squelch, pattern.Bars > 1 ? pattern.Bars : null, pattern.Original is { } original ? Write(original) : null);
    }

    private static Genre ReadGenre(string? name) =>
        name is null ? Genre.House : Genres.All.Any(genre => genre.ToString() == name) ? Enum.Parse<Genre>(name) : throw new JsonException();

    private static Pattern Read(SavedPattern? saved, SavedBook book)
    {
        if (saved?.Steps is null || saved.Muted is null || saved.Bars is < 1 or > Pattern.MostBars) throw new JsonException();
        var pattern = new Pattern
        {
            Bpm = saved.Bpm ?? book.Bpm ?? Groovebox.DefaultBpm,
            Swing = saved.Swing ?? book.Swing ?? Groovebox.Straight,
            FilterOpen = saved.FilterOpen ?? 1,
            Squelch = saved.Squelch ?? Groovebox.DefaultSquelch,
            Pump = saved.Pump ?? book.Pump ?? Groovebox.DefaultPump,
            Echo = saved.Echo ?? 0,
            Reverb = saved.Reverb ?? 0,
            Genre = ReadGenre(saved.Genre),
            Bars = saved.Bars ?? 1,
            Original = saved.Original is null ? null : Read(saved.Original, book),
        };
        foreach (var track in Enum.GetValues<Track>())
        {
            pattern.Clear(track);
            if (saved.Sounds?.GetValueOrDefault(track.ToString()) is { } name)
            {
                if (Sounds.For(track).FirstOrDefault(sound => sound.ToString() == name) is var sound and not Sound.Own) pattern.Choose(track, sound);
                else throw new JsonException();
            }
            if (saved.Muted.Contains(track.ToString())) pattern.ToggleMute(track);
            if (!saved.Steps.TryGetValue(track.ToString(), out var steps)) continue; // Saved before this track existed.
            if (steps is not { Length: Pattern.Steps or Pattern.MostSteps } || !steps.All(value => IsStep(track, value))) throw new JsonException();
            for (var step = 0; step < steps.Length; step++) pattern[track, step] = steps[step];
        }
        return pattern;
    }

    private static bool IsStep(Track track, int value) => value is >= 0 and <= 127
        // An accent or slide needs a note to be on.
        || track == Track.Chord && value < 2 * Pattern.Slide && value > 0 && Pattern.NoteOf(value) != 0;
}
