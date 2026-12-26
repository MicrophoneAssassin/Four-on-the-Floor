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

    // Jungle plays pieces of a breakbeat, which only work together. The claps off the second and fourth beats are ghost notes.
    private static readonly (string Kick, string Clap)[] Breaks =
    [
        ("x.x.......xx....", "....x..x.x..x..x"),
        ("x.x...x...x.....", "....x..x.x..x..."),
        ("x.........x.....", "....x..x....x..x"),
        ("x..x..x...x.....", "....x....x..x.x."),
        ("x.x.......x..x..", "....x..x..x.x..x"),
        ("x......x..x.....", "....x.x..x..x..."),
    ];

    private static readonly string[] BreakHats =
    [
        "x.x.x.x.x.x.x.x.",
        "x.x.x.x.x.x.x.x.",
        "x.x.x.xxx.x.x.x.",
        "x.xxx.x.x.xxx.x.",
        "xxxxxxxxxxxxxxxx",
    ];

    // Big beat's breaks are slower and simpler, so the kick has room to swing.
    private static readonly (string Kick, string Clap)[] FatBreaks =
    [
        ("x.x.......x..x..", "....x..x.x..x..."),
        ("x..x..x...x.....", "....x..x....x..x"),
        ("x......x..x.....", "....x.......x..x"),
        ("x.x...x...x..x..", "....x..x.x..x..."),
        ("x.x.....x.x.....", "....x.......x.x."),
        ("x.x...x...x.....", "....x....x..x..x"),
    ];

    // A riff that starts hard on the first step, then answers itself.
    private static readonly string[] RiffRhythms =
    [
        "x..x.xx..x.xx.xx",
        "xx.x.xx.xx.x.xx.",
        "x.xx.xx.x.xx.x..",
        "x..x..x.xx.x..xx",
        "xx....xx.xx..xx.",
    ];

    private static readonly int[] RiffNotes = [0, 0, 0, 0, 12, 3, 5, 10, 7, -2];

    // Its bass comes in bunches, to be tied into long notes, with holes for the break to be heard through.
    private static readonly string[] JungleRhythms =
    [
        "xxxxxx..xxx.xxx.",
        "xxx...xx......xx",
        "xxxx..xx..xxx..x",
        "xx..x.xx..xx.xx.",
        "xxxxxxx.xxxxx.xx",
    ];

    // A French loop is chopped into long and short pieces, and always comes in on the first step.
    private static readonly string[] FilterLoopRhythms =
    [
        "x.xx.xx.x.xx.xx.",
        "xx.x.xx.xx.x.xx.",
        "x..xx.x.x..xx.xx",
        "x.x..x.xx.x.x.x.",
        "xxx.x.x.xxx.x.xx",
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
    /// The kick stays on every beat and the clap on two and four, except in jungle and big beat, which get another breakbeat. With two bars, the first is left
    /// alone and only the second is new: see <see cref="Expand"/>.
    /// </summary>
    /// <param name="root">The chord to build on if the pattern has none.</param>
    /// <param name="wholeNew">Makes a new first bar too, and expands that into the second.</param>
    public static Pattern Of(Pattern current, int root, Random random, bool wholeNew = false)
    {
        for (var step = current.Length - 1; step >= 0; step--)
            if (current[Track.Chord, step] != 0) root = Pattern.NoteOf(current[Track.Chord, step]);
        // Every chord in the result is built from the first, so surprising again and again doesn't wander off key.
        while (root > HighestRoot) root -= 12;
        while (root < LowestRoot) root += 12;

        var next = current.Copy();
        if (!wholeNew && current.Bars > 1 && Rows(current).Length > 0)
        {
            // Now and then there's nothing else it could be, such as when every step is taken.
            for (var tries = 0; tries < 50 && next.Matches(current); tries++) Expand(next, random, canRepeat: true);
            return next;
        }
        // Also empties a second bar that isn't playing, because it belonged with the old steps.
        foreach (var track in Enum.GetValues<Track>()) next.Clear(track);
        do
        {
            Drums();
            Lead();
            if (next.Bars > 1) Expand(next, random, canRepeat: false);
        }
        while (next.Matches(current));
        return next;

        void Drums()
        {
            if (current.Genre is Genre.Nineties or Genre.BigBeat)
            {
                var (kick, clap) = Pick(current.Genre == Genre.BigBeat ? FatBreaks : Breaks);
                Fill(Track.Kick, kick);
                Fill(Track.Clap, clap);
                Fill(Track.ClosedHat, Pick(BreakHats));
                Fill(Track.OpenHat, Pick(OpenHats[3..])); // An open hat on every offbeat would make it house again.
                return;
            }
            Fill(Track.Kick, "x...x...x...x...");
            if (random.Next(3) == 0) next[Track.Kick, Pick([7, 10, 14, 15])] = Pattern.On;
            Fill(Track.Clap, "....x.......x...");
            if (random.Next(4) == 0) next[Track.Clap, Pick([7, 14, 15])] = Pattern.On;
            Fill(Track.ClosedHat, Pick(ClosedHats));
            Fill(Track.OpenHat, Pick(OpenHats));
        }

        void Lead()
        {
            if (!current.SoundOf(Track.Chord).IsBass()) Chords();
            else if (current.Genre == Genre.Acid || current.Genre == Genre.BigBeat && current.SoundOf(Track.Chord) is Sound.Acid or Sound.SquareAcid) AcidLine();
            else if (current.Genre == Genre.Nineties) JungleLine();
            else BassLine();
        }

        void Chords()
        {
            var rhythm = Pick(current.Genre switch { Genre.Nineties => OrganRhythms, Genre.French => LoopRhythms, _ => ChordRhythms });
            var move = Pick(current.Genre == Genre.French ? LoopMoves : Moves);
            var moved = root + move;
            if (moved > HighestRoot) moved -= 12;
            if (moved < LowestRoot) moved += 12;
            for (var step = 0; step < Pattern.Steps; step++)
                next[Track.Chord, step] = rhythm[step] != 'x' ? 0 : step < 10 ? root : moved;
        }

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

        void JungleLine()
        {
            var rhythm = Pick(JungleRhythms);
            var note = root;
            for (var step = 0; step < Pattern.Steps; step++)
            {
                if (rhythm[step] != 'x')
                {
                    next[Track.Chord, step] = 0;
                    continue;
                }
                // Each bunch is mostly one long note.
                var isNew = step > 0 && (rhythm[step - 1] != 'x' || random.Next(4) == 0);
                if (isNew) note = root + Pick(BassNotes);
                var value = note;
                if ((isNew || step == 0) && random.Next(3) == 0) value += Pattern.Accent;
                if (step + 1 < Pattern.Steps && rhythm[step + 1] == 'x' && random.Next(5) > 0) value += Pattern.Slide;
                next[Track.Chord, step] = value;
            }
        }

        void BassLine()
        {
            var rhythm = Pick(current.Genre switch { Genre.French => FilterLoopRhythms, Genre.BigBeat => RiffRhythms, _ => BassRhythms });
            var notes = current.Genre == Genre.BigBeat ? RiffNotes : BassNotes;
            var started = false;
            for (var step = 0; step < Pattern.Steps; step++)
            {
                var note = rhythm[step] != 'x' ? 0 : started ? root + Pick(notes) : root;
                started |= note != 0;
                if (note != 0 && random.Next(4) == 0) note += Pattern.Accent;
                if (note != 0 && random.Next(6) == 0) note += Pattern.Slide;
                next[Track.Chord, step] = note;
            }
        }

        T Pick<T>(T[] from) => Variation.Pick(from, random);

        void Fill(Track track, string hits)
        {
            for (var step = 0; step < Pattern.Steps; step++) next[track, step] = hits[step] == 'x' ? Pattern.On : 0;
        }
    }

    /// <summary>
    /// Writes the second bar from the first, which it never changes: the same groove with a different ending, a small
    /// drum fill or both. It uses only the rows and, for a bass, the notes that are already there.
    /// </summary>
    /// <param name="canRepeat">Whether it may sometimes be a plain repeat.</param>
    public static void Expand(Pattern pattern, Random random, bool canRepeat)
    {
        const int second = Pattern.Steps;
        foreach (var track in Enum.GetValues<Track>())
            for (var step = 0; step < Pattern.Steps; step++) pattern[track, second + step] = pattern[track, step];
        if (canRepeat && random.Next(6) == 0) return;

        // Changes to a row that's off wouldn't be heard, unless they all are.
        var rows = Rows(pattern);
        if (rows.Any(track => !pattern.IsMuted(track))) rows = [.. rows.Where(track => !pattern.IsMuted(track))];
        var fills = Fills.Where(hit => rows.Contains(hit.Track) && pattern[hit.Track, hit.Step] == 0).ToArray();
        var hasLead = rows.Contains(Track.Chord);
        var newEnding = hasLead && (fills.Length == 0 || random.Next(3) > 0);
        if (newEnding && pattern.SoundOf(Track.Chord).IsBass()) EndBass();
        else if (newEnding) EndChords();
        if (fills.Length > 0 && (!newEnding || random.Next(2) == 0))
        {
            var (track, step) = Pick(fills, random);
            pattern[track, second + step] = Pattern.On;
        }

        // Two or three of the last six steps get another of the line's own notes, or lose theirs.
        void EndBass()
        {
            var notes = Enumerable.Range(0, Pattern.Steps).Select(step => pattern[Track.Chord, step]).Where(note => note != 0).ToArray();
            var steps = Enumerable.Range(10, 6).ToArray();
            random.Shuffle(steps);
            foreach (var step in steps.Take(random.Next(2, 4)))
            {
                var old = pattern[Track.Chord, step];
                int[] choices = [.. notes.Append(old == 0 ? notes[0] : 0).Where(note => note != old)];
                pattern[Track.Chord, second + step] = Pick(choices, random);
            }
        }

        // The last chord moves a fourth, or comes again just before the first bar returns.
        void EndChords()
        {
            var last = Enumerable.Range(0, Pattern.Steps).Last(step => pattern[Track.Chord, step] != 0);
            var chord = Pattern.NoteOf(pattern[Track.Chord, last]);
            int[] gaps = [.. new[] { 13, 14, 15 }.Where(step => step > last + 1)];
            if (gaps.Length > 0 && random.Next(2) == 0) pattern[Track.Chord, second + Pick(gaps, random)] = chord;
            else pattern[Track.Chord, second + last] = chord + 5 <= HighestRoot || chord <= 5 ? chord + 5 : chord - 5;
        }
    }

    // Where one more hit near the end of the bar leads back round to the start.
    private static readonly (Track Track, int Step)[] Fills =
    [
        (Track.Kick, 10), (Track.Kick, 14), (Track.Kick, 15), (Track.Clap, 14), (Track.Clap, 15),
        (Track.ClosedHat, 13), (Track.ClosedHat, 15), (Track.OpenHat, 14),
    ];

    /// <summary>The rows with anything in the first bar.</summary>
    private static Track[] Rows(Pattern pattern) =>
        [.. Enum.GetValues<Track>().Where(track => Enumerable.Range(0, Pattern.Steps).Any(step => pattern[track, step] != 0))];

    private static T Pick<T>(T[] from, Random random) => from[random.Next(from.Length)];
}

/// <summary>
/// The steps each pattern has had by way of surprises, so none of them is lost: there's no other undo. Only steps are
/// kept, and how many bars there are, so going back leaves the tempo, the other settings and the mutes as the players have them now.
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
    /// <param name="wholeNew">Changes the first bar too when there are two.</param>
    public void Surprise(Pattern pattern, int root, bool wholeNew = false)
    {
        lock (_turn)
        {
            pattern.KeepOriginal();
            var line = LineOf(pattern);
            Keep(line, pattern);
            var next = Variation.Of(pattern, root, Random.Shared, wholeNew);
            Add(line, next);
            Restore(pattern, next);
        }
    }

    /// <summary>
    /// Changes the pattern to match another, with its sounds and settings. <see cref="Back"/> then returns the steps it had.
    /// </summary>
    public void Replace(Pattern pattern, Pattern with)
    {
        lock (_turn)
        {
            var line = LineOf(pattern);
            Keep(line, pattern);
            if (!SameSteps(pattern, with)) Add(line, with.Copy());
            pattern.Become(with);
        }
    }

    /// <summary>Drops every version of every pattern, so there's nothing to go back or forward to.</summary>
    public void Forget()
    {
        lock (_turn) _lines.Clear();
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
            for (var step = 0; step < Pattern.MostSteps; step++) pattern[track, step] = version[track, step];
        pattern.Bars = version.Bars;
    }

    private static bool SameSteps(Pattern a, Pattern b) => a.Bars == b.Bars && Enum.GetValues<Track>().All(track =>
        Enumerable.Range(0, Pattern.MostSteps).All(step => a[track, step] == b[track, step]));
}
