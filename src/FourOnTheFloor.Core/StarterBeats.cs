namespace FourOnTheFloor.Core;

/// <summary>The ready-made beats a new book starts with, one for each slot of each genre.</summary>
public static partial class StarterBeats
{
    // One character per step, where x is a hit. Where both hats fall on a step, only the open one plays.
    private sealed record Beat(string Kick, string Clap, string ClosedHat, string OpenHat, (int Step, int Root)[] Chords,
        int Bpm = Groovebox.DefaultBpm, int Swing = Groovebox.Straight,
        int Filter = 100, int Pump = Groovebox.DefaultPump, int Echo = 0, int Reverb = 0);

    // A bass line has a word for each step: how far it is from A in semitones, then ! for an accent and ~ for a slide.
    private static Beat Line(string kick, string clap, string closedHat, string openHat, string notes,
        int bpm, int swing, int filter, int pump, int echo, int reverb)
    {
        var steps = notes.Split(' ', StringSplitOptions.RemoveEmptyEntries).Index().Where(step => step.Item != ".").Select(step => (step.Index,
            57 + int.Parse(step.Item.TrimEnd('!', '~'))
            + (step.Item.Contains('!') ? Pattern.Accent : 0) + (step.Item.Contains('~') ? Pattern.Slide : 0)));
        return new(kick, clap, closedHat, openHat, [.. steps], bpm, swing, filter, pump, echo, reverb);
    }

    // The echo repeats every 3 steps. Chords sound clean over it when they repeat the first chord on those steps, and when a
    // change either waits for a gap or moves by a fourth or fifth. Roots stay low, because high ones sound shrill.
    private static readonly Beat[] House =
    [
        // House
        new("x...x...x...x...",
            "....x.......x...",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(0, 57), (3, 57), (6, 57), (10, 60), (13, 55)]),
        // Deep: slower, with a gap in the middle
        new("x...x...x...x...",
            "....x.......x...",
            "...x...x...x...x",
            "..x...x...x...x.",
            [(0, 53), (3, 53), (10, 53), (13, 58)], Bpm: 120, Swing: 54, Filter: 80, Pump: 55, Echo: 20, Reverb: 25),
        // Garage: a shuffle
        new("x...x...x...x...",
            "....x.......x...",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(0, 55), (3, 55), (6, 55), (10, 55), (13, 60)], Bpm: 126, Swing: 57, Pump: 30, Reverb: 15),
        // Stripped back: one low chord and few hats
        new("x...x...x...x...",
            "....x.......x...",
            "..x...x...x..x..",
            "..............x.",
            [(0, 54), (3, 54), (6, 54), (14, 54)], Bpm: 122, Filter: 85, Pump: 45, Echo: 55, Reverb: 60),
        // Disco: a chord on every offbeat
        new("x...x...x...x...",
            "....x.......x...",
            "x...x...x...x...",
            "..x...x...x...x.",
            [(2, 57), (6, 57), (10, 62), (14, 57)], Bpm: 128, Pump: 70, Reverb: 20),
        // Dub: lots of room for the echo
        new("x...x...x...x...",
            "....x.......x...",
            "..x...x.......x.",
            "..........x.....",
            [(3, 58), (6, 58), (11, 53)], Bpm: 118, Filter: 75, Pump: 35, Echo: 60, Reverb: 45),
        // Jacking: busy chords, and a clap into the next bar
        new("x...x...x...x...",
            "....x.......x..x",
            "x...x.x.x...x.x.",
            "..x.......x.....",
            [(0, 55), (3, 55), (6, 55), (8, 55), (11, 60), (14, 55)], Bpm: 125, Swing: 54, Filter: 95, Pump: 25, Reverb: 10),
        // Late: fast, with chords rolling across the beat
        new("x...x...x...x...",
            "....x.......x...",
            "x...x..xx...x..x",
            "..x...x...x...x.",
            [(0, 57), (3, 57), (6, 57), (9, 57), (12, 52)], Bpm: 130, Filter: 90, Pump: 80, Echo: 25, Reverb: 30),
    ];

    // An organ bass in a basement: everything swings, and each accent is a minor stab.
    private static readonly Beat[] Nineties =
    [
        // Basement
        Line("x...x...x...x...",
             "....x.......x...",
             "x.xxx.xxx.xxx.xx",
             "..x...x...x...x.",
             "0! . . 0 . . 0! . . 0 . 3 . . -2 0",
             bpm: 124, swing: 57, filter: 45, pump: 20, echo: 0, reverb: 15),
        // Tunnel: one note
        Line("x...x...x...x...",
             "............x...",
             "xxxxxxxxxxxxxxxx",
             "..x...x...x...x.",
             "0 . 0 0! . 0 0 . 0 . 0! 0 . 0 12 .",
             bpm: 125, swing: 55, filter: 35, pump: 30, echo: 15, reverb: 15),
        // Warehouse stabs
        Line("x...x...x...x...",
             "....x.......x.x.",
             "x.x.x.x.x.x.x.x.",
             "..x...x...x...x.",
             "0! . 0! . . 0 0! . . 0 . 0! . 3~ 0! .",
             bpm: 128, swing: 53, filter: 58, pump: 45, echo: 0, reverb: 20),
        // Garage skip
        Line("x...x...x...x..x",
             "....x..x....x...",
             "xx.xxx.xxx.xxx.x",
             "..x...x...x...x.",
             "0! . 12 . . 0! . 0 . . 0! . 12~ 0 . 3",
             bpm: 126, swing: 62, filter: 55, pump: 5, echo: 0, reverb: 10),
        // Jersey bounce
        Line("x...x...x...x...",
             "....x.......x...",
             "..xx..x...xx..x.",
             "..x...x...x...x.",
             "0 . . 0! . 0 12~ 0 . 0! . 0 . . 10~ 12",
             bpm: 122, swing: 58, filter: 52, pump: 15, echo: 0, reverb: 15),
        // After hours: room for the echo
        Line("x...x...x...x...",
             "....x.......x...",
             "x..x..x.xx.x..x.",
             "..............x.",
             "0! . . . . . 0 . . . 0! . . 0 . .",
             bpm: 119, swing: 60, filter: 38, pump: 35, echo: 55, reverb: 35),
        // Peak time
        Line("x...x...x...x...",
             "....x.......x..x",
             "x..xx..xx..xx..x",
             "..x...x...x...x.",
             "0 0! . 0 0 . 0! 0 . 0 0! . 0 0! 3 5",
             bpm: 127, swing: 54, filter: 60, pump: 40, echo: 0, reverb: 15),
        // Dark shuffle, with a flat second
        Line("x...x...x...x...",
             "....x.......x...",
             ".x.xx.x..x.xx.x.",
             "......x.......x.",
             "0! . 0 . -2~ 0 . . 0! . 0 . . 1~ 0 .",
             bpm: 121, swing: 61, filter: 40, pump: 25, echo: 25, reverb: 20),
    ];

    // Mostly drum machine and one bass line. The filter starts part shut, to leave somewhere to go.
    private static readonly Beat[] AcidHouse =
    [
        // Classic squelch
        Line("x...x...x...x...",
             "....x.......x...",
             "x.x.x.x.x.x.x.x.",
             "..x...x...x...x.",
             "0! 0 12~ 0 . 0 3! 0 0~ 12! 0 . 10 0~ 12! 0",
             bpm: 124, swing: 50, filter: 45, pump: 10, echo: 0, reverb: 0),
        // Hypnotic: one note, moved only by accents and octaves
        Line("x...x...x...x...",
             "............x...",
             "xxxxxxxxxxxxxxxx",
             "..x...x...x...x.",
             "0! 0 0 0! 0 0 0! 0 0 0! 0 0 12!~ 0 0! 12",
             bpm: 126, swing: 50, filter: 35, pump: 15, echo: 0, reverb: 10),
        // Dark, with a flat second
        Line("x...x...x...x...",
             "....x.......x...",
             "..x...x...x...x.",
             "..............x.",
             "0! . 0 1~ 0 . 0! . 0 . 12! 1~ 0 . -2 .",
             bpm: 122, swing: 50, filter: 40, pump: 20, echo: 30, reverb: 20),
        // Chicago jack
        Line("x...x...x...x..x",
             "....x..x....x...",
             "x.xxx.xxx.xxx.xx",
             "..x.......x.....",
             "0 . 12! 0 . 0! . 3~ 5! . 3 0 . 0~ 12! .",
             bpm: 123, swing: 55, filter: 50, pump: 5, echo: 0, reverb: 5),
        // Slow and sliding
        Line("x...x...x...x...",
             "....x.......x...",
             "...x...x...x...x",
             "..x...x...x...x.",
             "0~ 12!~ 0 . . 0~ 7~ 0! . 0 . 10~ 12! . 0~ 3",
             bpm: 118, swing: 53, filter: 48, pump: 25, echo: 25, reverb: 25),
        // Warehouse: fast and busy
        Line("x...x...x...x...",
             "....x.......x.x.",
             "xx.xxx.xxx.xxx.x",
             "..x...x...x...x.",
             "0! 12 0 0~ 3! 0 12 0 0! 10~ 12 0 7! 0 3~ 0",
             bpm: 130, swing: 50, filter: 55, pump: 0, echo: 0, reverb: 15),
        // Room for the echo
        Line("x...x...x...x...",
             "....x.......x...",
             "..x...x...x..x..",
             "......x.......x.",
             "0! . . 0~ 12 . . . 0! . . 3~ 0 . . .",
             bpm: 121, swing: 50, filter: 42, pump: 30, echo: 60, reverb: 30),
        // Screamer
        Line("x...x...x...x...",
             "....x.......x...",
             "x...x...x...x...",
             "..x...x...x...x.",
             "0! 0~ 12! 0 10!~ 12 0 0! . 12!~ 15 12 0! 0 10~ 7",
             bpm: 128, swing: 50, filter: 70, pump: 35, echo: 15, reverb: 10),
    ];

    // One fuzzed riff each: mostly straight, pumping hard, with the filter part shut and waiting to be opened.
    private static readonly Beat[] FrenchHouse =
    [
        // Rolling
        Line("x...x...x...x...",
             "....x.......x...",
             "x.x.x.x.x.x.x.x.",
             "..x...x...x...x.",
             "0! . 0 0 . 0 . 0 0! . 0 0 . 3~ 0 .",
             bpm: 122, swing: 50, filter: 42, pump: 80, echo: 0, reverb: 10),
        // One note, all filter
        Line("x...x...x...x...",
             "....x.......x...",
             "xxxxxxxxxxxxxxxx",
             "..x...x...x...x.",
             "0! 0 0 0 0! 0 0 0 0! 0 0 0 0! 0 0 12",
             bpm: 126, swing: 50, filter: 30, pump: 95, echo: 0, reverb: 15),
        // Street riff: slow, with a strut
        Line("x...x...x...x...",
             "....x.......x...",
             "x.x.x.x.x.x.x.x.",
             "......x.......x.",
             "0! . . 0 . 12~ 10 . 0! . . 3~ 5 . 3 .",
             bpm: 112, swing: 54, filter: 52, pump: 55, echo: 0, reverb: 5),
        // Rubber
        Line("x...x...x...x...",
             "....x.......x...",
             "..x...x...x...x.",
             "..............x.",
             "0 . 12!~ 0 . . 0~ 12 . 0 . 12!~ 0 . . -2",
             bpm: 124, swing: 52, filter: 50, pump: 45, echo: 0, reverb: 10),
        // Burner: fast and busy
        Line("x...x...x...x...",
             "....x.......x..x",
             "x.xxx.xxx.xxx.xx",
             "..x...x...x...x.",
             "0! 0 . 0~ 12 . 0! 0 . 0 12!~ 10 . 7~ 5 3",
             bpm: 128, swing: 50, filter: 60, pump: 70, echo: 0, reverb: 10),
        // Underwater
        Line("x...x...x...x...",
             "....x.......x...",
             "...x...x...x...x",
             "......x.......x.",
             "0!~ 0 . . . . 0 . 0!~ 0 . . . . -2 .",
             bpm: 118, swing: 50, filter: 22, pump: 85, echo: 30, reverb: 35),
        // Slow and heavy
        Line("x...x...x...x...",
             "....x.......x...",
             "x...x...x...x...",
             "..............x.",
             "0! . 0 . . 3~ 0 . 0! . 0 . 6~ 5 3 .",
             bpm: 108, swing: 53, filter: 48, pump: 60, echo: 0, reverb: 15),
        // Midnight loop
        Line("x...x...x...x...",
             "....x.......x...",
             ".x.x.x.x.x.x.x.x",
             "..x...x...x...x.",
             "0! . 0 . 0 . . 0 0! . 0 . 3 . 0~ 12",
             bpm: 120, swing: 50, filter: 40, pump: 75, echo: 10, reverb: 10),
    ];

    // A bass that stays out of the kick's way.
    private static readonly Beat[] TechHouse =
    [
        // Rolling
        Line("x...x...x...x...",
             "....x.......x...",
             "x.x.x.x.x.x.x.x.",
             "..x...x...x...x.",
             ". . 0! 0 . . 0 0 . . 0! 0 . . 3 0",
             bpm: 126, swing: 50, filter: 45, pump: 30, echo: 0, reverb: 5),
        // Bouncing octaves
        Line("x...x...x...x...",
             "....x.......x...",
             "..x...x...x...x.",
             "..............x.",
             ". . 0! . . 12 0 . . . 0! . . 12 0 .",
             bpm: 125, swing: 54, filter: 40, pump: 40, echo: 0, reverb: 10),
        // Slinky
        Line("x...x...x...x...",
             "....x.......x...",
             ".x.x.x.x.x.x.x.x",
             "..x.......x.....",
             ". 0 0! . . 3~ . 0 . 0 0! . . -2~ 0 .",
             bpm: 124, swing: 56, filter: 50, pump: 25, echo: 10, reverb: 10),
        // One-note growl
        Line("x...x...x...x...",
             "............x...",
             "xx.xxx.xxx.xxx.x",
             "..x...x...x...x.",
             ". . 0!~ 0 . . 0 0! . . 0!~ 0 . 0 0! 0",
             bpm: 127, swing: 50, filter: 35, pump: 45, echo: 0, reverb: 5),
        // Dark roller
        Line("x...x...x...x...",
             "....x.......x...",
             "x..xx..xx..xx..x",
             "......x.......x.",
             "0 . . 0! . . 0 . . . 1! 0 . . -2~ 0",
             bpm: 123, swing: 52, filter: 42, pump: 20, echo: 20, reverb: 20),
        // Late-night dub
        Line("x...x...x...x...",
             "....x.......x...",
             "...x...x...x...x",
             "..x...x...x...x.",
             ". . 0! . . . 7 . . . 0! . . 10 . .",
             bpm: 122, swing: 53, filter: 38, pump: 35, echo: 45, reverb: 25),
        // Jacking
        Line("x...x...x...x..x",
             "....x..x....x...",
             "x.xxx.xxx.xxx.xx",
             "..x.......x.....",
             ". 0! . 0 . 0 12! . . 0! . 0 . 7 5 3",
             bpm: 126, swing: 55, filter: 52, pump: 15, echo: 0, reverb: 10),
        // Peak time
        Line("x...x...x...x...",
             "....x.......x..x",
             "xxxxxxxxxxxxxxxx",
             "..x...x...x...x.",
             ". 0 0! 0~ . 3 0! 0 . 0 0! 0~ . 12! 10 7",
             bpm: 129, swing: 50, filter: 60, pump: 50, echo: 0, reverb: 10),
    ];

    // Beats that don't use their genre's own sounds throughout.
    private static readonly Dictionary<(Genre, int), (Track, Sound)[]> Dressed = new()
    {
        [(Genre.Nineties, 1)] = [(Track.ClosedHat, Sound.Hat909), (Track.Kick, Sound.DeepKick)],
        [(Genre.Nineties, 2)] = [(Track.OpenHat, Sound.Ride)],
        [(Genre.Nineties, 3)] = [(Track.Clap, Sound.Snare)],
        [(Genre.Nineties, 4)] = [(Track.ClosedHat, Sound.Conga)],
        [(Genre.Nineties, 5)] = [(Track.ClosedHat, Sound.Conga), (Track.Clap, Sound.Rim), (Track.Kick, Sound.DeepKick)],
        [(Genre.Nineties, 6)] = [(Track.OpenHat, Sound.Ride)],
        [(Genre.French, 2)] = [(Track.Clap, Sound.Snare)],
        [(Genre.French, 5)] = [(Track.Kick, Sound.DeepKick)],
        [(Genre.French, 6)] = [(Track.Clap, Sound.Snare)],
        [(Genre.Tech, 1)] = [(Track.Chord, Sound.FmBass), (Track.ClosedHat, Sound.Shaker)],
        [(Genre.Tech, 2)] = [(Track.Clap, Sound.Rim)],
        [(Genre.Tech, 4)] = [(Track.ClosedHat, Sound.MetalHat)],
        [(Genre.Tech, 5)] = [(Track.Chord, Sound.SubBass), (Track.Clap, Sound.Rim)],
        [(Genre.Tech, 6)] = [(Track.Chord, Sound.FmBass)],
        [(Genre.Tech, 7)] = [(Track.Kick, Sound.HardKick), (Track.OpenHat, Sound.Ride)],
    };

    private static readonly Beat[][] Beats = [House, Nineties, AcidHouse, FrenchHouse, TechHouse];

    // What slots 2 to 8 held at first. They sounded bad, so saved books that still have them get the new ones.
    private static readonly Beat[] Retired =
    [
        new("x...x...x...x...",
            "....x.......x..x",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(2, 62), (5, 62), (10, 57), (13, 60)]),
        new("x.........x.....",
            "....x.......x...",
            "x.xx..xxx.x..xx.",
            "......x.......x.",
            [(0, 60), (3, 60), (7, 58), (11, 55), (14, 58)]),
        new("x...x...x...x...",
            "....x.......x.x.",
            ".xxx.xxx.xxx.xxx",
            "..........x.....",
            [(3, 64), (6, 64), (15, 67)]),
        new("x...x...x...x...",
            "....x.......x...",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(2, 57), (6, 60), (10, 62), (14, 64)]),
        new("x...x...x...x...",
            "............x...",
            "..x...x...x...x.",
            "..............x.",
            [(3, 57), (11, 53)]),
        new("x...x...x...x..x",
            "....x..x....x.x.",
            "x.x.x.x.x.x.x.x.",
            "..x.......x.....",
            [(0, 55), (3, 55), (6, 58), (8, 55), (11, 60), (14, 58)]),
        new("x..x..x...x..x..",
            "....x.......x...",
            "x.x.x.xxx.x.x.x.",
            "......x........x",
            [(0, 62), (6, 65), (9, 64), (12, 60)]),
    ];

    // Which beat each slot holds, numbered from 1 as they're written above. Mellow and squelchy ones take turns, starting
    // with a mellow one, going by how loud the whistle of the filter came out when each was measured.
    private static readonly Dictionary<Genre, int[]> Order = new()
    {
        [Genre.Acid] = [4, 1, 2, 3, 8, 7, 5, 6],
        [Genre.Tech] = [1, 7, 3, 8, 2, 5, 4, 6],
        [Genre.Nineties] = [1, 5, 8, 7, 6, 4, 2, 3],
        [Genre.French] = [8, 3, 6, 7, 1, 4, 2, 5],
    };

    /// <summary>Which beat, as <see cref="For"/> counts them, a slot of the book holds.</summary>
    internal static int Written(int slot) =>
        Order.TryGetValue(PatternBook.GenreOf(slot), out var order) ? slot - slot % PatternBook.Slots + order[slot % PatternBook.Slots] - 1 : slot;

    /// <summary>A fresh copy of a beat, counting from 0 through every genre in the order they're written.</summary>
    public static Pattern For(int slot)
    {
        var (genre, at) = (PatternBook.GenreOf(slot), slot % PatternBook.Slots);
        var pattern = Make(Beats[(int)genre][at], genre);
        foreach (var (track, sound) in Dressed.GetValueOrDefault((genre, at), [])) pattern.Choose(track, sound);
        return pattern;
    }

    /// <summary>Whether a House pattern is still the beat its slot used to start with, before that was replaced.</summary>
    public static bool IsRetired(int slot, Pattern pattern) => slot > 0 && pattern.Matches(Make(Retired[slot - 1], Genre.House));

    private static Pattern Make(Beat beat, Genre genre)
    {
        var pattern = new Pattern
        {
            Genre = genre,
            Bpm = beat.Bpm,
            Swing = beat.Swing,
            FilterOpen = beat.Filter / 100f,
            Pump = beat.Pump,
            Echo = beat.Echo,
            Reverb = beat.Reverb,
        };
        Fill(Track.Kick, beat.Kick);
        Fill(Track.Clap, beat.Clap);
        Fill(Track.ClosedHat, beat.ClosedHat);
        Fill(Track.OpenHat, beat.OpenHat);
        foreach (var (step, root) in beat.Chords) pattern[Track.Chord, step] = root;
        return pattern;

        void Fill(Track track, string hits)
        {
            for (var step = 0; step < Pattern.Steps; step++) pattern[track, step] = hits[step] == 'x' ? Pattern.On : 0;
        }
    }
}
