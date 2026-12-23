namespace FourOnTheFloor.Core;

public enum Track { Kick, Clap, ClosedHat, OpenHat, Chord }

/// <summary>
/// One bar of 16 steps for each track. It can be changed while it plays: every cell is a single number,
/// so the audio thread reads it without waiting.
/// </summary>
public sealed class Pattern
{
    public const int Steps = 16;

    /// <summary>What a drum step holds when it's on. A chord step holds its root note instead.</summary>
    public const int On = 1;

    public static readonly int TrackCount = Enum.GetValues<Track>().Length;

    private readonly int[] _cells = new int[TrackCount * Steps];
    private readonly bool[] _muted = new bool[TrackCount];

    /// <summary>Starts with a kick on every beat.</summary>
    public Pattern()
    {
        for (var step = 0; step < Steps; step += 4) this[Track.Kick, step] = On;
    }

    /// <summary>0 is off. Otherwise <see cref="On"/>, or the root note on the chord track.</summary>
    public int this[Track track, int step]
    {
        get => Volatile.Read(ref _cells[(int)track * Steps + step]);
        set => Volatile.Write(ref _cells[(int)track * Steps + step], value);
    }

    /// <summary>A ready-made beat to start from.</summary>
    public static Pattern House()
    {
        var pattern = new Pattern();
        foreach (var step in (int[])[4, 12]) pattern[Track.Clap, step] = On;
        foreach (var step in (int[])[0, 3, 4, 7, 8, 11, 12, 15]) pattern[Track.ClosedHat, step] = On;
        foreach (var step in (int[])[2, 6, 10, 14]) pattern[Track.OpenHat, step] = On;
        foreach (var (step, root) in ((int, int)[])[(0, 57), (3, 57), (6, 57), (10, 60), (13, 55)]) pattern[Track.Chord, step] = root;
        return pattern;
    }

    public bool IsMuted(Track track) => Volatile.Read(ref _muted[(int)track]);

    public void ToggleMute(Track track) => Volatile.Write(ref _muted[(int)track], !IsMuted(track));

    public Pattern Copy()
    {
        var copy = new Pattern();
        copy.Become(this);
        return copy;
    }

    /// <summary>Changes every step and mute to match another pattern.</summary>
    public void Become(Pattern other)
    {
        foreach (var track in Enum.GetValues<Track>())
        {
            for (var step = 0; step < Steps; step++) this[track, step] = other[track, step];
            if (IsMuted(track) != other.IsMuted(track)) ToggleMute(track);
        }
    }

    public void Clear(Track track)
    {
        for (var step = 0; step < Steps; step++) this[track, step] = 0;
    }
}
