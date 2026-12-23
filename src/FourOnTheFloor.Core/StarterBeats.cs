namespace FourOnTheFloor.Core;

/// <summary>The ready-made beats a new book starts with, one for each slot.</summary>
public static class StarterBeats
{
    // One character per step, where x is a hit. Where both hats fall on a step, only the open one plays.
    private sealed record Beat(string Kick, string Clap, string ClosedHat, string OpenHat, (int Step, int Root)[] Chords,
        int Bpm = Groovebox.DefaultBpm, int Swing = Groovebox.Straight,
        int Filter = 100, int Pump = Groovebox.DefaultPump, int Echo = 0, int Reverb = 0);

    // The echo repeats every 3 steps. Chords sound clean over it when they repeat the first chord on those steps, and when a
    // change either waits for a gap or moves by a fourth or fifth. Roots stay low, because high ones sound shrill.
    private static readonly Beat[] Beats =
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

    /// <summary>A fresh copy of the beat for a slot, from 0.</summary>
    public static Pattern For(int slot) => Make(Beats[slot]);

    /// <summary>Whether a pattern is still the beat its slot used to start with, before that was replaced.</summary>
    public static bool IsRetired(int slot, Pattern pattern) => slot > 0 && pattern.Matches(Make(Retired[slot - 1]));

    private static Pattern Make(Beat beat)
    {
        var pattern = new Pattern
        {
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
