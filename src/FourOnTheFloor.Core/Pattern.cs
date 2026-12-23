namespace FourOnTheFloor.Core;

public enum Track { Kick, Clap, ClosedHat, OpenHat, Chord }

/// <summary>
/// One bar of 16 steps for each track, with its own tempo, swing, filter, pump, echo and reverb. It can be changed while it plays: every cell is a single number,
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
    private int _bpm = Groovebox.DefaultBpm;
    private int _swing = Groovebox.Straight;
    private float _filterOpen = 1;
    private int _pump = Groovebox.DefaultPump;
    private int _echo;
    private int _reverb;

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

    /// <summary>Beats per minute.</summary>
    public int Bpm
    {
        get => Volatile.Read(ref _bpm);
        set => Volatile.Write(ref _bpm, Math.Clamp(value, Groovebox.SlowestBpm, Groovebox.FastestBpm));
    }

    /// <summary>From <see cref="Groovebox.Straight"/> to <see cref="Groovebox.MostSwing"/>: more makes every second step later.</summary>
    public int Swing
    {
        get => Volatile.Read(ref _swing);
        set => Volatile.Write(ref _swing, Math.Clamp(value, Groovebox.Straight, Groovebox.MostSwing));
    }

    /// <summary>Where the filter is set: 0 is nearly shut, 1 is fully open.</summary>
    public float FilterOpen
    {
        get => Volatile.Read(ref _filterOpen);
        set => Volatile.Write(ref _filterOpen, Math.Clamp(value, 0, 1));
    }

    /// <summary>How far each kick turns the chords down, in percent. 0 is off, 100 is down to silence.</summary>
    public int Pump
    {
        get => Volatile.Read(ref _pump);
        set => Volatile.Write(ref _pump, Math.Clamp(value, 0, 100));
    }

    /// <summary>How much of the chords goes into the echo, in percent. 0 is off.</summary>
    public int Echo
    {
        get => Volatile.Read(ref _echo);
        set => Volatile.Write(ref _echo, Math.Clamp(value, 0, 100));
    }

    /// <summary>How much of the chords and clap goes into the reverb, in percent. 0 is off.</summary>
    public int Reverb
    {
        get => Volatile.Read(ref _reverb);
        set => Volatile.Write(ref _reverb, Math.Clamp(value, 0, 100));
    }

    public bool IsMuted(Track track) => Volatile.Read(ref _muted[(int)track]);

    public void ToggleMute(Track track) => Volatile.Write(ref _muted[(int)track], !IsMuted(track));

    public Pattern Copy()
    {
        var copy = new Pattern();
        copy.Become(this);
        return copy;
    }

    /// <summary>Changes every step, mute and setting to match another pattern.</summary>
    public void Become(Pattern other)
    {
        (Bpm, Swing) = (other.Bpm, other.Swing);
        (FilterOpen, Pump, Echo, Reverb) = (other.FilterOpen, other.Pump, other.Echo, other.Reverb);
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

    /// <summary>Empties every row and turns them all on, so whatever is added next can be heard. Keeps the settings, such as tempo.</summary>
    public void Clear()
    {
        foreach (var track in Enum.GetValues<Track>())
        {
            Clear(track);
            if (IsMuted(track)) ToggleMute(track);
        }
    }

    /// <summary>Whether every step and mute is the same as another pattern's, whatever their settings.</summary>
    public bool Matches(Pattern other) => Enum.GetValues<Track>().All(track =>
        IsMuted(track) == other.IsMuted(track) && Enumerable.Range(0, Steps).All(step => this[track, step] == other[track, step]));
}
