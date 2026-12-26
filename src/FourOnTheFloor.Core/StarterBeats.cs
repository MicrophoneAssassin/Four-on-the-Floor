namespace FourOnTheFloor.Core;

/// <summary>The ready-made beats a new book starts with, one for each slot of each genre.</summary>
public static class StarterBeats
{
    // One character per step, where x is a hit. Where both hats fall on a step, only the open one plays.
    private sealed record Beat(string Kick, string Clap, string ClosedHat, string OpenHat, (int Step, int Root)[] Chords,
        int Bpm = Groovebox.DefaultBpm, int Swing = Groovebox.Straight,
        int Filter = 100, int Pump = Groovebox.DefaultPump, int Echo = 0, int Reverb = 0);

    // A bass line has a word for each step: how far it is from A in semitones, then ! for an accent and ~ for a slide.
    private static Beat Acid(string kick, string clap, string closedHat, string openHat, string line,
        int bpm, int swing, int filter, int pump, int echo, int reverb)
    {
        var notes = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Index().Where(step => step.Item != ".").Select(step => (step.Index,
            57 + int.Parse(step.Item.TrimEnd('!', '~'))
            + (step.Item.Contains('!') ? Pattern.Accent : 0) + (step.Item.Contains('~') ? Pattern.Slide : 0)));
        return new(kick, clap, closedHat, openHat, [.. notes], bpm, swing, filter, pump, echo, reverb);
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

    // Organ stabs, shuffled hats and offbeat open hats.
    private static readonly Beat[] Nineties =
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

    // Mostly drum machine and one bass line. The filter starts part shut, to leave somewhere to go.
    private static readonly Beat[] AcidHouse =
    [
        // Classic squelch
        Acid("x...x...x...x...",
             "....x.......x...",
             "x.x.x.x.x.x.x.x.",
             "..x...x...x...x.",
             "0! 0 12~ 0 . 0 3! 0 0~ 12! 0 . 10 0~ 12! 0",
             bpm: 124, swing: 50, filter: 45, pump: 10, echo: 0, reverb: 0),
        // Hypnotic: one note, moved only by accents and octaves
        Acid("x...x...x...x...",
             "............x...",
             "xxxxxxxxxxxxxxxx",
             "..x...x...x...x.",
             "0! 0 0 0! 0 0 0! 0 0 0! 0 0 12!~ 0 0! 12",
             bpm: 126, swing: 50, filter: 35, pump: 15, echo: 0, reverb: 10),
        // Dark, with a flat second
        Acid("x...x...x...x...",
             "....x.......x...",
             "..x...x...x...x.",
             "..............x.",
             "0! . 0 1~ 0 . 0! . 0 . 12! 1~ 0 . -2 .",
             bpm: 122, swing: 50, filter: 40, pump: 20, echo: 30, reverb: 20),
        // Chicago jack
        Acid("x...x...x...x..x",
             "....x..x....x...",
             "x.xxx.xxx.xxx.xx",
             "..x.......x.....",
             "0 . 12! 0 . 0! . 3~ 5! . 3 0 . 0~ 12! .",
             bpm: 123, swing: 55, filter: 50, pump: 5, echo: 0, reverb: 5),
        // Slow and sliding
        Acid("x...x...x...x...",
             "....x.......x...",
             "...x...x...x...x",
             "..x...x...x...x.",
             "0~ 12!~ 0 . . 0~ 7~ 0! . 0 . 10~ 12! . 0~ 3",
             bpm: 118, swing: 53, filter: 48, pump: 25, echo: 25, reverb: 25),
        // Warehouse: fast and busy
        Acid("x...x...x...x...",
             "....x.......x.x.",
             "xx.xxx.xxx.xxx.x",
             "..x...x...x...x.",
             "0! 12 0 0~ 3! 0 12 0 0! 10~ 12 0 7! 0 3~ 0",
             bpm: 130, swing: 50, filter: 55, pump: 0, echo: 0, reverb: 15),
        // Room for the echo
        Acid("x...x...x...x...",
             "....x.......x...",
             "..x...x...x..x..",
             "......x.......x.",
             "0! . . 0~ 12 . . . 0! . . 3~ 0 . . .",
             bpm: 121, swing: 50, filter: 42, pump: 30, echo: 60, reverb: 30),
        // Screamer
        Acid("x...x...x...x...",
             "....x.......x...",
             "x...x...x...x...",
             "..x...x...x...x.",
             "0! 0~ 12! 0 10!~ 12 0 0! . 12!~ 15 12 0! 0 10~ 7",
             bpm: 128, swing: 50, filter: 70, pump: 35, echo: 15, reverb: 10),
    ];

    private static readonly Beat[][] Beats = [House, Nineties, AcidHouse];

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

    /// <summary>A fresh copy of the beat for a slot, counting from 0 through every genre.</summary>
    public static Pattern For(int slot) =>
        Make(Beats[slot / PatternBook.Slots][slot % PatternBook.Slots], PatternBook.GenreOf(slot));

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
