namespace FourOnTheFloor.Core;

// The beats 90s and French house had before. First they were too alike, and then too much about chords to sweep and drop
// like a bass line. Saved books that still have them get the new ones.
public static partial class StarterBeats
{
    private static readonly Beat[] OldNineties =
    [
        // Garage organ
        new("x...x...x...x...",
            "....x.......x...",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(0, 57), (3, 57), (6, 57), (10, 55), (13, 57)], Bpm: 122, Swing: 56, Pump: 30, Reverb: 20),
        // Piano-house push
        new("x...x...x...x...",
            "....x.......x...",
            ".x.x.x.x.x.x.x.x",
            "..x...x...x...x.",
            [(0, 53), (3, 53), (6, 53), (8, 55), (11, 55), (14, 55)], Bpm: 124, Swing: 53, Pump: 40, Reverb: 25),
        // Deep and late
        new("x...x...x...x...",
            "....x.......x...",
            "...x...x...x..xx",
            "..x...x...x.....",
            [(2, 60), (5, 60), (10, 55), (13, 55)], Bpm: 120, Swing: 57, Filter: 85, Pump: 45, Echo: 25, Reverb: 40),
        // Swinging New Jersey
        new("x...x...x...x..x",
            "....x.......x...",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(0, 55), (3, 55), (7, 55), (10, 58), (13, 53)], Bpm: 123, Swing: 60, Pump: 25, Reverb: 15),
        // Big room: a stab on every offbeat
        new("x...x...x...x...",
            "....x.......x...",
            "x...x...x...x...",
            "..x...x...x...x.",
            [(2, 57), (6, 57), (10, 53), (14, 55)], Bpm: 126, Pump: 60, Reverb: 30),
        // Chicago: a clap that rolls into the next bar
        new("x...x...x...x...",
            "....x.......x.xx",
            "x.x.x.x.x.x.x.x.",
            "......x.......x.",
            [(0, 52), (3, 52), (6, 52), (10, 52), (12, 55)], Bpm: 121, Swing: 54, Pump: 20, Echo: 20, Reverb: 10),
        // Dub: two stabs and their echo
        new("x...x...x...x...",
            "....x.......x...",
            "..x..x....x..x..",
            "..............x.",
            [(3, 54), (6, 54)], Bpm: 122, Swing: 55, Filter: 80, Pump: 35, Echo: 65, Reverb: 45),
        // Peak time
        new("x...x...x...x.x.",
            "....x..x....x...",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (5, 57), (8, 60), (10, 60), (13, 55)], Bpm: 127, Swing: 53, Pump: 50, Reverb: 20),
    ];

    private static readonly Beat[] OldFrench =
    [
        // Rolling loop
        new("x...x...x...x...",
            "....x.......x...",
            "x.x.x.x.x.x.x.x.",
            "..x...x...x...x.",
            [(2, 57), (5, 57), (10, 53), (13, 55)], Bpm: 124, Filter: 45, Pump: 80, Reverb: 10),
        // One chord, all filter
        new("x...x...x...x...",
            "....x.......x...",
            "x.xxx.xxx.xxx.xx",
            "..x...x...x...x.",
            [(0, 57), (3, 57), (6, 57), (8, 57), (11, 57), (14, 57)], Bpm: 126, Filter: 30, Pump: 90, Reverb: 15),
        // Offbeats
        new("x...x...x...x...",
            "....x.......x...",
            "x...x...x...x...",
            "..x...x...x...x.",
            [(2, 55), (6, 55), (10, 60), (14, 58)], Bpm: 125, Swing: 53, Filter: 50, Pump: 70, Echo: 10, Reverb: 10),
        // Slow and heavy
        new("x...x...x...x...",
            "....x.......x...",
            "..x...x...x...x.",
            "..............x.",
            [(0, 53), (3, 53), (6, 53), (10, 58), (14, 55)], Bpm: 118, Swing: 55, Filter: 42, Pump: 95, Reverb: 20),
        // Disco cut-up
        new("x...x...x...x...",
            "....x.......x..x",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(2, 57), (4, 57), (6, 60), (10, 55), (12, 55), (14, 53)], Bpm: 127, Swing: 52, Filter: 55, Pump: 65, Reverb: 10),
        // Underwater
        new("x...x...x...x...",
            "....x.......x...",
            "...x...x...x...x",
            "......x.......x.",
            [(2, 54), (10, 59)], Bpm: 121, Filter: 25, Pump: 75, Echo: 35, Reverb: 40),
        // Late lift
        new("x...x...x...x...",
            "....x.......x...",
            ".x.x.x.x.x.x.x.x",
            "..x...x...x...x.",
            [(0, 55), (3, 55), (6, 58), (10, 53), (13, 53)], Bpm: 123, Swing: 54, Filter: 48, Pump: 60, Echo: 20, Reverb: 25),
        // Peak time
        new("x...x...x...x...",
            "....x.......x.x.",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (5, 57), (8, 55), (10, 55), (13, 52)], Bpm: 129, Filter: 60, Pump: 85, Reverb: 15),
    ];

    // French house as a disco record, with a tambourine and a talk box. It sounded cheesy.
    private static readonly Beat[] DiscoFrench =
    [
        // Rolling loop
        new("x...x...x...x...",
            "....x.......x...",
            "x.x.x.x.x.x.x.x.",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (5, 57), (7, 57), (8, 53), (10, 53), (13, 55), (15, 55)], Bpm: 124, Filter: 45, Pump: 80, Reverb: 10),
        // One chord, all filter
        new("x...x...x...x...",
            "....x.......x...",
            "xxxxxxxxxxxxxxxx",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (4, 57), (6, 57), (8, 57), (10, 57), (12, 57), (14, 57)], Bpm: 127, Filter: 30, Pump: 90, Reverb: 15),
        // Robot: a talk box on the offbeats
        new("x...x...x...x...",
            "....x.......x...",
            "x...x...x...x...",
            "..x...x...x...x.",
            [(2, 57), (5, 57), (6, 60), (10, 55), (14, 52)], Bpm: 123, Filter: 40, Pump: 70, Echo: 10, Reverb: 10),
        // Slow and heavy
        new("x...x...x...x...",
            "....x.......x...",
            "..x...x...x...x.",
            "..............x.",
            [(0, 53), (3, 53), (6, 53), (8, 58), (11, 58), (14, 55)], Bpm: 116, Filter: 42, Pump: 95, Reverb: 20),
        // Disco cut-up
        new("x...x...x...x...",
            "....x.......x..x",
            "x.xxx.xxx.xxx.xx",
            "..x...x...x...x.",
            [(0, 57), (1, 57), (4, 57), (6, 60), (8, 55), (9, 55), (12, 53), (14, 53)], Bpm: 128, Filter: 55, Pump: 65, Reverb: 10),
        // Underwater
        new("x...x...x...x...",
            "....x.......x...",
            "...x...x...x...x",
            "......x.......x.",
            [(2, 54), (10, 59)], Bpm: 120, Filter: 25, Pump: 75, Echo: 35, Reverb: 40),
        // Machine choir: long talking chords
        new("x...x...x...x...",
            "....x.......x...",
            ".x.x.x.x.x.x.x.x",
            "..x...x...x...x.",
            [(0, 57), (4, 57), (8, 53), (12, 55)], Bpm: 122, Filter: 50, Pump: 85, Reverb: 25),
        // Peak time
        new("x...x...x...x...",
            "....x.......x.x.",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (3, 57), (6, 57), (8, 55), (10, 55), (11, 55), (14, 52)], Bpm: 130, Filter: 60, Pump: 100, Reverb: 15),
    ];

    // 90s house as pianos and a bouncing organ. Bright pianos in major chords, and a bouncing organ bass. Everything swings and little pumps.
    private static readonly Beat[] PianoNineties =
    [
        // Piano anthem
        new("x...x...x...x...",
            "....x.......x...",
            "x.xxx.xxx.xxx.xx",
            "..x...x...x...x.",
            [(0, 60), (3, 60), (6, 58), (8, 58), (11, 53), (14, 55)], Bpm: 124, Swing: 56, Filter: 80, Pump: 15, Reverb: 25),
        // Organ bounce
        Line("x...x...x...x...",
             "....x.......x...",
             "..xx..x...xx..x.",
             "..x...x...x...x.",
             "0! . . 0 . . 3! . . 0 . 0 . . -2 .",
             bpm: 122, swing: 58, filter: 70, pump: 10, echo: 0, reverb: 10),
        // Hands up: the piano answers the beat
        new("x...x...x...x...",
            "....x.......x...",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(2, 53), (5, 53), (7, 55), (10, 57), (13, 60)], Bpm: 126, Swing: 54, Filter: 75, Pump: 25, Reverb: 30),
        // Garage skip
        Line("x...x...x...x..x",
             "....x..x....x...",
             "xx.xxx.xxx.xxx.x",
             "..x...x...x...x.",
             "0! . 12 . . 0! . 0 . . 7! . 5 . 3 .",
             bpm: 125, swing: 62, filter: 75, pump: 5, echo: 0, reverb: 15),
        // Sunday morning: congas and a slow piano
        new("x...x...x...x...",
            "....x.......x...",
            "x..x..x.xx.x..x.",
            "..x...x...x...x.",
            [(0, 53), (6, 53), (10, 58), (13, 60)], Bpm: 119, Swing: 59, Filter: 70, Pump: 20, Reverb: 45),
        // Basement organ
        new("x...x...x...x...",
            "....x.......x.xx",
            ".x.xx.x..x.xx.x.",
            "......x.......x.",
            [(0, 57), (3, 57), (6, 57), (10, 55), (13, 57)], Bpm: 121, Swing: 57, Filter: 70, Pump: 30, Echo: 20, Reverb: 20),
        // After hours: a deep bass with room for the echo
        Line("x...x...x...x...",
             "....x.......x...",
             "x..x..x.xx.x..x.",
             "..............x.",
             "0! . . 0 . . . . 5! . . 3 . . . .",
             bpm: 120, swing: 60, filter: 55, pump: 35, echo: 50, reverb: 30),
        // Peak time
        new("x...x...x...x...",
            "....x.......x.x.",
            "x.x.x.x.x.x.x.x.",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (4, 57), (7, 55), (9, 55), (11, 53), (14, 55)], Bpm: 128, Swing: 53, Filter: 85, Pump: 40, Reverb: 20),
    ];

    // French house as one dark loop of chords: straight, pumping hard, with the filter part shut and waiting to be opened. The chords are all minor, so
    // they only move by a fourth or fifth: other moves leave the key and sound like a jingle.
    private static readonly Beat[] LoopFrench =
    [
        // Rolling loop
        new("x...x...x...x...",
            "....x.......x...",
            "x.x.x.x.x.x.x.x.",
            "..x...x...x...x.",
            [(0, 57), (3, 57), (6, 57), (8, 57), (11, 57), (14, 50)], Bpm: 124, Filter: 45, Pump: 80, Reverb: 10),
        // One chord, all filter
        new("x...x...x...x...",
            "....x.......x...",
            "xxxxxxxxxxxxxxxx",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (4, 57), (6, 57), (8, 57), (10, 57), (12, 57), (14, 57)], Bpm: 127, Filter: 30, Pump: 90, Reverb: 15),
        // Offbeats
        new("x...x...x...x...",
            "....x.......x...",
            "x...x...x...x...",
            "..x...x...x...x.",
            [(2, 57), (6, 57), (10, 57), (13, 50), (14, 50)], Bpm: 123, Filter: 40, Pump: 70, Echo: 10, Reverb: 10),
        // Slow and heavy
        new("x...x...x...x...",
            "....x.......x...",
            "..x...x...x...x.",
            "..............x.",
            [(0, 53), (3, 53), (6, 53), (10, 53), (14, 58)], Bpm: 116, Filter: 42, Pump: 95, Reverb: 20),
        // Cut-up
        new("x...x...x...x...",
            "....x.......x..x",
            "x.xxx.xxx.xxx.xx",
            "..x...x...x...x.",
            [(0, 57), (1, 57), (4, 57), (7, 57), (8, 57), (9, 57), (12, 52), (14, 52)], Bpm: 128, Filter: 55, Pump: 65, Reverb: 10),
        // Underwater
        new("x...x...x...x...",
            "....x.......x...",
            "...x...x...x...x",
            "......x.......x.",
            [(2, 54), (10, 54)], Bpm: 120, Filter: 25, Pump: 75, Echo: 35, Reverb: 40),
        // Long chords, rolling over slowly
        new("x...x...x...x...",
            "....x.......x...",
            ".x.x.x.x.x.x.x.x",
            "..x...x...x...x.",
            [(0, 57), (4, 57), (8, 50), (12, 50)], Bpm: 122, Filter: 50, Pump: 85, Reverb: 25),
        // Peak time
        new("x...x...x...x...",
            "....x.......x.x.",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(0, 57), (2, 57), (3, 57), (6, 57), (8, 57), (10, 57), (11, 57), (14, 50)], Bpm: 130, Filter: 60, Pump: 100, Reverb: 15),
    ];

    // What those chose instead of their genre's own sounds.
    private static readonly Dictionary<(Genre, int), (Track, Sound)[]> ChordsDressed = new()
    {
        [(Genre.Nineties, 1)] = [(Track.Chord, Sound.OrganBass), (Track.ClosedHat, Sound.Conga)],
        [(Genre.Nineties, 3)] = [(Track.Chord, Sound.OrganBass), (Track.Clap, Sound.Snare)],
        [(Genre.Nineties, 4)] = [(Track.ClosedHat, Sound.Conga), (Track.Kick, Sound.DeepKick)],
        [(Genre.Nineties, 5)] = [(Track.Chord, Sound.Organ)],
        [(Genre.Nineties, 6)] = [(Track.Chord, Sound.OrganBass), (Track.ClosedHat, Sound.Conga), (Track.Clap, Sound.Rim), (Track.Kick, Sound.DeepKick)],
        [(Genre.Nineties, 7)] = [(Track.OpenHat, Sound.Ride)],
        [(Genre.French, 2)] = [(Track.Chord, Sound.LoopedChord)],
        [(Genre.French, 4)] = [(Track.Clap, Sound.Snare)],
        [(Genre.French, 6)] = [(Track.Chord, Sound.LoopedChord)],
        [(Genre.French, 7)] = [(Track.Kick, Sound.HardKick)],
    };

    /// <summary>What rows sounded like when nobody had chosen, up to when 90s and French house became bass lines.</summary>
    private static readonly (Genre Genre, Track Track, Sound Sound)[] ChordFirsts =
    [
        (Genre.Nineties, Track.Chord, Sound.BigPiano),
        (Genre.French, Track.Kick, Sound.DeepKick),
        (Genre.French, Track.Chord, Sound.DiscoLoop),
    ];

    private static readonly Dictionary<int, (Track, Sound)[]> DiscoDressed = new()
    {
        [2] = [(Track.Chord, Sound.TalkBox)],
        [4] = [(Track.Clap, Sound.Snare)],
        [6] = [(Track.Chord, Sound.TalkBox)],
        [7] = [(Track.Kick, Sound.HardKick)],
    };

    private static readonly Dictionary<(Genre, int), (Track, Sound)[]> OldDressed = new()
    {
        [(Genre.Nineties, 1)] = [(Track.Chord, Sound.Piano)],
        [(Genre.Nineties, 2)] = [(Track.Kick, Sound.DeepKick)],
        [(Genre.Nineties, 3)] = [(Track.Clap, Sound.Snare)],
        [(Genre.Nineties, 4)] = [(Track.Chord, Sound.Piano)],
        [(Genre.Nineties, 7)] = [(Track.Chord, Sound.Rave), (Track.OpenHat, Sound.Ride)],
        [(Genre.French, 3)] = [(Track.Kick, Sound.DeepKick)],
        [(Genre.French, 4)] = [(Track.Clap, Sound.Snare)],
        [(Genre.French, 5)] = [(Track.Chord, Sound.Piano), (Track.ClosedHat, Sound.Shaker)],
        [(Genre.French, 7)] = [(Track.Kick, Sound.HardKick), (Track.OpenHat, Sound.Ride)],
    };

    /// <summary>What rows sounded like when nobody had chosen, where that has changed since.</summary>
    private static readonly (Genre Genre, Track Track, Sound Sound)[] OldFirsts =
    [
        (Genre.Nineties, Track.Clap, Sound.BigClap),
        (Genre.Nineties, Track.Chord, Sound.Organ),
        (Genre.French, Track.Kick, Sound.Kick909),
        (Genre.French, Track.ClosedHat, Sound.Hat909),
        (Genre.French, Track.OpenHat, Sound.Splash),
        (Genre.French, Track.Chord, Sound.LoopedChord),
    ];

    /// <summary>
    /// Brings a pattern saved before those beats were replaced up to date. One nobody has edited becomes the slot's new beat.
    /// Any other keeps the sounds it had.
    /// </summary>
    /// <param name="hasSounds">Whether it was saved with a choice of sounds. Before that, there was nothing to choose.</param>
    internal static void Renew(int slot, Pattern pattern, bool hasSounds)
    {
        var (genre, at) = (PatternBook.GenreOf(slot), slot % PatternBook.Slots);
        if (pattern.Genre == genre && genre is Genre.Nineties or Genre.French)
        {
            var old = Make((genre == Genre.French ? OldFrench : OldNineties)[at], genre);
            foreach (var (track, sound) in OldDressed.GetValueOrDefault((genre, at), [])) old.Choose(track, sound);
            if (pattern.Matches(old) && (!hasSounds || SameSounds(pattern, old)))
            {
                pattern.Become(WithChords(slot));
                return;
            }
        }
        foreach (var (from, track, sound) in OldFirsts)
            if (pattern.Genre == from && pattern.ChosenSound(track) == Sound.Own) pattern.Choose(track, sound);
    }

    /// <summary>Replaces a disco French beat with the slot's new one, unless its steps or sounds have been edited.</summary>
    /// <param name="slot">Counting from 0 through every genre.</param>
    internal static void RenewDisco(int slot, Pattern pattern)
    {
        if (PatternBook.GenreOf(slot) != Genre.French || pattern.Genre != Genre.French) return;
        var at = slot % PatternBook.Slots;
        var old = Make(DiscoFrench[at], Genre.French);
        foreach (var (track, sound) in DiscoDressed.GetValueOrDefault(at, [])) old.Choose(track, sound);
        if (pattern.Matches(old) && SameSounds(pattern, old)) pattern.Become(WithChords(slot));
    }

    /// <summary>The beat a slot of 90s or French house had while they were about chords, with every sound chosen.</summary>
    private static Pattern WithChords(int slot)
    {
        var (genre, at) = (PatternBook.GenreOf(slot), slot % PatternBook.Slots);
        var pattern = Make((genre == Genre.French ? LoopFrench : PianoNineties)[at], genre);
        foreach (var (track, sound) in ChordsDressed.GetValueOrDefault((genre, at), [])) pattern.Choose(track, sound);
        KeepChordSounds(pattern);
        return pattern;
    }

    private static void KeepChordSounds(Pattern pattern)
    {
        foreach (var (from, track, sound) in ChordFirsts)
            if (pattern.Genre == from && pattern.ChosenSound(track) == Sound.Own) pattern.Choose(track, sound);
    }

    /// <summary>
    /// Replaces a 90s or French beat from when they were about chords, unless its first bar or sounds have been edited. The
    /// second bar doesn't count, because it was made up. Any other pattern keeps the sounds it had.
    /// </summary>
    /// <param name="slot">Counting from 0 through every genre, as <see cref="For"/> does.</param>
    /// <returns>Whether it was replaced.</returns>
    internal static bool RenewChords(int slot, Pattern pattern)
    {
        KeepChordSounds(pattern);
        if (pattern.Original is { } original) KeepChordSounds(original);
        var genre = PatternBook.GenreOf(slot);
        if (pattern.Genre != genre || genre is not (Genre.Nineties or Genre.French)) return false;
        var old = WithChords(slot);
        if (!SameSounds(pattern, old) || !Enum.GetValues<Track>().All(track =>
            Enumerable.Range(0, Pattern.Steps).All(step => pattern[track, step] == old[track, step]))) return false;
        var bars = pattern.HasSecondBar ? pattern.Bars : Pattern.MostBars;
        pattern.Become(For(slot));
        pattern.Original = null; // It was the old beat.
        pattern.ChangeBars(2, new Random(slot));
        pattern.Bars = bars;
        return true;
    }

    private static bool SameSounds(Pattern a, Pattern b) => Enum.GetValues<Track>().All(track => a.ChosenSound(track) == b.ChosenSound(track));
}
