namespace FourOnTheFloor.Core;

/// <summary>The ready-made beats a new book starts with, one for each slot.</summary>
public static class StarterBeats
{
    // One character per step, where x is a hit. Where both hats fall on a step, only the open one plays.
    private sealed record Beat(string Kick, string Clap, string ClosedHat, string OpenHat, (int Step, int Root)[] Chords);

    private static readonly Beat[] Beats =
    [
        // House
        new("x...x...x...x...",
            "....x.......x...",
            "x..xx..xx..xx..x",
            "..x...x...x...x.",
            [(0, 57), (3, 57), (6, 57), (10, 60), (13, 55)]),
        // Deep: chords that lean late, over busy hats
        new("x...x...x...x...",
            "....x.......x..x",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(2, 62), (5, 62), (10, 57), (13, 60)]),
        // Two-step garage: the kick skips beats 2 and 4
        new("x.........x.....",
            "....x.......x...",
            "x.xx..xxx.x..xx.",
            "......x.......x.",
            [(0, 60), (3, 60), (7, 58), (11, 55), (14, 58)]),
        // Stripped back: one stab, answered at the end of the bar
        new("x...x...x...x...",
            "....x.......x.x.",
            ".xxx.xxx.xxx.xxx",
            "..........x.....",
            [(3, 64), (6, 64), (15, 67)]),
        // Disco: a chord climbing on every offbeat
        new("x...x...x...x...",
            "....x.......x...",
            "xx.xxx.xxx.xxx.x",
            "..x...x...x...x.",
            [(2, 57), (6, 60), (10, 62), (14, 64)]),
        // Dub: lots of room for the echo
        new("x...x...x...x...",
            "............x...",
            "..x...x...x...x.",
            "..............x.",
            [(3, 57), (11, 53)]),
        // Jacking: an extra kick into the next bar, and a clap that talks back
        new("x...x...x...x..x",
            "....x..x....x.x.",
            "x.x.x.x.x.x.x.x.",
            "..x.......x.....",
            [(0, 55), (3, 55), (6, 58), (8, 55), (11, 60), (14, 58)]),
        // Broken beat
        new("x..x..x...x..x..",
            "....x.......x...",
            "x.x.x.xxx.x.x.x.",
            "......x........x",
            [(0, 62), (6, 65), (9, 64), (12, 60)]),
    ];

    /// <summary>A fresh copy of the beat for a slot, from 0.</summary>
    public static Pattern For(int slot)
    {
        var (pattern, beat) = (new Pattern(), Beats[slot]);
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
