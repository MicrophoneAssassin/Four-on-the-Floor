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

    /// <summary>Empties every row and turns them all on, so whatever is added next can be heard.</summary>
    public void Clear()
    {
        foreach (var track in Enum.GetValues<Track>())
        {
            Clear(track);
            if (IsMuted(track)) ToggleMute(track);
        }
    }

    /// <summary>Whether every step and mute is the same as another pattern's.</summary>
    public bool Matches(Pattern other) => Enum.GetValues<Track>().All(track =>
        IsMuted(track) == other.IsMuted(track) && Enumerable.Range(0, Steps).All(step => this[track, step] == other[track, step]));
}
