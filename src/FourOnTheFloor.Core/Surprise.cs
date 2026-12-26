using System.Runtime.CompilerServices;

namespace FourOnTheFloor.Core;

/// <summary>Makes up variations of a pattern, in its own genre.</summary>
public static class Variation
{
    // One character per step, where x is a hit.
    private static readonly string[] ClosedHats =
    [
        "x..xx..xx..xx..x",
        "...x...x...x...x",
        "x...x...x...x...",
        "xx.xxx.xxx.xxx.x",
        ".x.x.x.x.x.x.x.x",
        "x..x..x.x..x..x.",
        "..x...x...x..x..",
    ];

    private static readonly string[] OpenHats =
    [
        "..x...x...x...x.",
        "..x...x...x...x.",
        "..x...x...x...x.",
        "..x.......x.....",
        "......x.......x.",
        "..............x.",
    ];

    // Each starts on the first step, or close to it, and leaves room between hits.
    private static readonly string[] ChordRhythms =
    [
        "x..x..x...x..x..",
        "x..x......x..x..",
        "..x...x...x...x.",
        "...x..x....x....",
        "x..x..x..x..x...",
        "x.....x...x...x.",
        "..x.......x..x..",
    ];

    // Piano and organ stabs that push against the beat.
    private static readonly string[] OrganRhythms =
    [
        "x..x..x...x..x..",
        "x..x...x..x..x..",
        "x..x..x..x..x.x.",
        "..x..x....x..x..",
        "x.x..x..x.x..x..",
        "...x..x...x...x.",
    ];

    // Looped chords that roll across the beat, leaving room for the pump.
    private static readonly string[] LoopRhythms =
    [
        "..x..x....x..x..",
        "x..x..x.x..x..x.",
        "..x...x...x...x.",
        "x..x..x...x...x.",
        "..x.x.x...x.x.x.",
    ];

    // Between the kicks, where a tech house bass rolls.
    private static readonly string[] BassRhythms =
    [
        "..xx..xx..xx..xx",
        "..x..xx...x..xx.",
        ".xx..x.x.xx..xx.",
        "..xx.x....xx.xx.",
        "x..x..x...xx..x.",
    ];

    // An organ bass bounces off the beat, with gaps to swing in.
    private static readonly string[] OrganBassRhythms =
    [
        "x..x..x...x..x..",
        "x..x..x.x..x..x.",
        "x.x..x..x..x..x.",
        "..x..x....x..x.x",
        "x...x..x..x..x..",
    ];

    private static readonly int[] BassNotes = [0, 0, 0, 0, 12, 3, -2, 7];

    // How far each note of an acid line is from the first: mostly the same note and its octave.
    private static readonly int[] AcidNotes = [0, 0, 0, 0, 0, 12, 12, 3, 10, 7, -2, 1];

    // How far the end of the bar may move from the first chord, in semitones: mostly by fourths and fifths.
    private static readonly int[] Moves = [0, 5, -5, 7, -2, 3];

    // French house only goes to the other minor chords of its key, a fourth or fifth away.
    private static readonly int[] LoopMoves = [0, 0, 5, -5];

    // Roots outside this range are moved by octaves, because high ones sound shrill and very low ones muddy.
    private const int LowestRoot = 50, HighestRoot = 61;

    /// <summary>
    /// A new pattern with different steps and the same tempo, swing, filter, pump, echo, reverb and mutes.
    /// The kick stays on every beat and the clap on two and four.
    /// </summary>
    /// <param name="root">The chord to build on if the pattern has none.</param>
    public static Pattern Of(Pattern current, int root, Random random)
    {
        for (var step = Pattern.Steps - 1; step >= 0; step--)
            if (current[Track.Chord, step] != 0) root = Pattern.NoteOf(current[Track.Chord, step]);
        // Every chord in the result is built from the first, so surprising again and again doesn't wander off key.
        while (root > HighestRoot) root -= 12;
        while (root < LowestRoot) root += 12;

        var next = current.Copy();
        do
        {
            Fill(Track.Kick, "x...x...x...x...");
            if (random.Next(3) == 0) next[Track.Kick, Pick([7, 10, 14, 15])] = Pattern.On;
            Fill(Track.Clap, "....x.......x...");
            if (random.Next(4) == 0) next[Track.Clap, Pick([7, 14, 15])] = Pattern.On;
            Fill(Track.ClosedHat, Pick(ClosedHats));
            Fill(Track.OpenHat, Pick(OpenHats));

            if (current.SoundOf(Track.Chord).IsBass())
            {
                if (current.Genre == Genre.Acid) AcidLine();
                else BassLine();
                continue;
            }
            var rhythm = Pick(current.Genre switch { Genre.Nineties => OrganRhythms, Genre.French => LoopRhythms, _ => ChordRhythms });
            var move = Pick(current.Genre == Genre.French ? LoopMoves : Moves);
            var moved = root + move;
            if (moved > HighestRoot) moved -= 12;
            if (moved < LowestRoot) moved += 12;
            for (var step = 0; step < Pattern.Steps; step++)
                next[Track.Chord, step] = rhythm[step] != 'x' ? 0 : step < 10 ? root : moved;
        }
        while (next.Matches(current));
        return next;

        void AcidLine()
        {
            for (var step = 0; step < Pattern.Steps; step++)
            {
                // It starts on the root, and about a quarter of the rest are gaps.
                var note = step == 0 ? root : random.Next(4) == 0 ? 0 : root + Pick(AcidNotes);
                if (note != 0 && random.Next(3) == 0) note += Pattern.Accent;
                if (note != 0 && random.Next(4) == 0) note += Pattern.Slide;
                next[Track.Chord, step] = note;
            }
        }

        void BassLine()
        {
            var rhythm = Pick(current.Genre == Genre.Nineties ? OrganBassRhythms : BassRhythms);
            var started = false;
            for (var step = 0; step < Pattern.Steps; step++)
            {
                var note = rhythm[step] != 'x' ? 0 : started ? root + Pick(BassNotes) : root;
                started |= note != 0;
                if (note != 0 && random.Next(4) == 0) note += Pattern.Accent;
                if (note != 0 && random.Next(6) == 0) note += Pattern.Slide;
                next[Track.Chord, step] = note;
            }
        }

        T Pick<T>(T[] from) => from[random.Next(from.Length)];

        void Fill(Track track, string hits)
        {
            for (var step = 0; step < Pattern.Steps; step++) next[track, step] = hits[step] == 'x' ? Pattern.On : 0;
        }
    }
}

/// <summary>
/// The steps each pattern has had by way of surprises, so none of them is lost: there's no other undo. Only steps are
/// kept, so going back leaves the tempo, the other settings and the mutes as the players have them now.
/// Everyone playing from one deck shares it, because they share the patterns. It lasts until the app closes.
/// </summary>
public sealed class SurpriseHistory
{
    /// <summary>How many versions of each pattern are kept. The first is never dropped.</summary>
    public const int Most = 100;

    private static readonly ConditionalWeakTable<PatternDeck, SurpriseHistory> Shared = [];

    private sealed class Line
    {
        public readonly List<Pattern> Versions = [];
        public int At;
    }

    // Patterns are changed in place and never replaced, so each one is its own key.
    private readonly Dictionary<Pattern, Line> _lines = [];
    private readonly Lock _turn = new();

    public static SurpriseHistory For(PatternDeck deck) => Shared.GetValue(deck, _ => new());

    /// <summary>Changes the pattern to a new variation, keeping what it was.</summary>
    public void Surprise(Pattern pattern, int root)
    {
        lock (_turn)
        {
            var line = LineOf(pattern);
            Keep(line, pattern);
            var next = Variation.Of(pattern, root, Random.Shared);
            Add(line, next);
            Restore(pattern, next);
        }
    }

    /// <summary>Goes to the version before. Returns false if there isn't one.</summary>
    public bool Back(Pattern pattern)
    {
        lock (_turn)
        {
            var line = LineOf(pattern);
            if (!CanGoBack(line, pattern)) return false;
            Keep(line, pattern);
            Restore(pattern, line.Versions[--line.At]);
            return true;
        }
    }

    /// <summary>Returns to the version that <see cref="Back"/> left. Returns false if there isn't one.</summary>
    public bool Forward(Pattern pattern)
    {
        lock (_turn)
        {
            var line = LineOf(pattern);
            if (line.At >= line.Versions.Count - 1) return false;
            Keep(line, pattern);
            Restore(pattern, line.Versions[++line.At]);
            return true;
        }
    }

    /// <summary>Whether <see cref="Back"/> and <see cref="Forward"/> would do anything.</summary>
    public (bool Back, bool Forward) Ways(Pattern pattern)
    {
        lock (_turn)
        {
            var line = LineOf(pattern);
            return (CanGoBack(line, pattern), line.At < line.Versions.Count - 1);
        }
    }

    private Line LineOf(Pattern pattern)
    {
        if (!_lines.TryGetValue(pattern, out var line)) _lines[pattern] = line = new();
        return line;
    }

    private static bool CanGoBack(Line line, Pattern pattern) =>
        line.Versions.Count > 0 && (line.At > 0 || !SameSteps(line.Versions[0], pattern));

    /// <summary>Makes sure the steps as they are now can be returned to, in case someone has changed them.</summary>
    private static void Keep(Line line, Pattern pattern)
    {
        if (line.Versions.Count == 0 || !SameSteps(line.Versions[line.At], pattern)) Add(line, pattern.Copy());
    }

    /// <summary>Puts a version after the one showing, ahead of any that <see cref="Back"/> left, and moves to it.</summary>
    private static void Add(Line line, Pattern version)
    {
        line.At = line.Versions.Count == 0 ? 0 : line.At + 1;
        line.Versions.Insert(line.At, version);
        if (line.Versions.Count <= Most) return;
        // Drops the oldest after the first, unless that's the one being left behind or gone to.
        var drop = line.At > 2 ? 1 : line.Versions.Count - 1;
        line.Versions.RemoveAt(drop);
        if (drop < line.At) line.At--;
    }

    private static void Restore(Pattern pattern, Pattern version)
    {
        foreach (var track in Enum.GetValues<Track>())
            for (var step = 0; step < Pattern.Steps; step++) pattern[track, step] = version[track, step];
    }

    private static bool SameSteps(Pattern a, Pattern b) => Enum.GetValues<Track>().All(track =>
        Enumerable.Range(0, Pattern.Steps).All(step => a[track, step] == b[track, step]));
}
