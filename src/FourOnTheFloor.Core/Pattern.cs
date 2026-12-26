namespace FourOnTheFloor.Core;

public enum Track { Kick, Clap, ClosedHat, OpenHat, Chord }

/// <summary>
/// One or two bars of 16 steps for each track, with its own tempo, swing, filter, squelch, pump, echo and reverb. It can be changed while it plays: every cell is a single number,
/// so the audio thread reads it without waiting.
/// </summary>
public sealed class Pattern
{
    /// <summary>How many steps a bar has.</summary>
    public const int Steps = 16;

    public const int MostBars = 2, MostSteps = MostBars * Steps;

    /// <summary>What a drum step holds when it's on. A chord step holds its root note instead.</summary>
    public const int On = 1;

    /// <summary>
    /// Added to a note on the chord row. They're only heard if its sound <see cref="Sounds.IsBass"/>: an accent is louder and brighter, and
    /// a slide holds the note until the next step, which it runs into if there's a note there.
    /// </summary>
    public const int Accent = 128, Slide = 256;

    public static readonly int TrackCount = Enum.GetValues<Track>().Length;

    private readonly int[] _cells = new int[TrackCount * MostSteps];
    private readonly bool[] _muted = new bool[TrackCount];
    private int _bars = 1;
    private Pattern? _original;
    private int _bpm = Groovebox.DefaultBpm;
    private int _swing = Groovebox.Straight;
    private float _filterOpen = 1;
    private int _squelch = Groovebox.DefaultSquelch;
    private int _pump = Groovebox.DefaultPump;
    private int _echo;
    private int _reverb;
    private int _genre;
    private readonly int[] _sounds = new int[TrackCount];

    /// <summary>Starts with a kick on every beat.</summary>
    public Pattern()
    {
        for (var step = 0; step < Steps; step += 4) this[Track.Kick, step] = On;
    }

    /// <summary>0 is off. Otherwise <see cref="On"/>, or the note on the chord track, with any <see cref="Accent"/> and <see cref="Slide"/>.</summary>
    public int this[Track track, int step]
    {
        get => Volatile.Read(ref _cells[(int)track * MostSteps + step]);
        set => Volatile.Write(ref _cells[(int)track * MostSteps + step], value);
    }

    /// <summary>How many bars it plays before going round, 1 or 2. The second bar's steps are kept while there's only one.</summary>
    public int Bars
    {
        get => Volatile.Read(ref _bars);
        set => Volatile.Write(ref _bars, Math.Clamp(value, 1, MostBars));
    }

    /// <summary>How many steps it plays before going round.</summary>
    public int Length => Bars * Steps;

    /// <summary>
    /// Changes how many bars it plays, for a player. An empty second bar is written from the first, which stays as it
    /// was: see <see cref="Variation.Expand"/>. Going back to one bar only hides the second.
    /// </summary>
    /// <param name="random">What the second bar is made up from. Left out, it's different every time.</param>
    public void ChangeBars(int bars, Random? random = null)
    {
        if (bars > Bars)
        {
            KeepOriginal();
            if (!HasSecondBar) Variation.Expand(this, random ?? Random.Shared, canRepeat: false);
        }
        Bars = bars;
    }

    /// <summary>
    /// How it was before its first surprise or second bar, or null if it hasn't had either. It's saved with the pattern
    /// and never replaced. A copy doesn't take it along. Players can't bring it back: they have Defaults instead.
    /// </summary>
    public Pattern? Original
    {
        get => Volatile.Read(ref _original);
        internal set => Volatile.Write(ref _original, value);
    }

    /// <summary>Remembers the pattern as its <see cref="Original"/>, unless it already has one.</summary>
    internal void KeepOriginal() => Original ??= Copy();

    internal bool IsEmpty => Enum.GetValues<Track>().All(track => Enumerable.Range(0, MostSteps).All(step => this[track, step] == 0));

    /// <summary>Whether there's anything in the second bar, even if it isn't being played.</summary>
    internal bool HasSecondBar => Enum.GetValues<Track>().Any(track => Enumerable.Range(Steps, Steps).Any(step => this[track, step] != 0));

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

    /// <summary>How much the filter whistles, in percent. <see cref="Groovebox.DefaultSquelch"/> is how each sound was made to be.</summary>
    public int Squelch
    {
        get => Volatile.Read(ref _squelch);
        set => Volatile.Write(ref _squelch, Math.Clamp(value, 0, 100));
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

    /// <summary>Whose sounds it starts with. Kept by the pattern, so a copy sounds the same wherever it's pasted.</summary>
    public Genre Genre
    {
        get => (Genre)Volatile.Read(ref _genre);
        set => Volatile.Write(ref _genre, (int)value);
    }

    /// <summary>What a row sounds like: the one chosen, or else the genre's own.</summary>
    public Sound SoundOf(Track track) =>
        Volatile.Read(ref _sounds[(int)track]) is var chosen and not 0 ? (Sound)chosen : Sounds.First(Genre, track);

    /// <summary>The sound chosen for a row, or <see cref="Sound.Own"/> if nobody has.</summary>
    internal Sound ChosenSound(Track track) => (Sound)Volatile.Read(ref _sounds[(int)track]);

    /// <summary>Changes what a row sounds like. <see cref="Sound.Own"/> goes back to the genre's own.</summary>
    public void Choose(Track track, Sound sound)
    {
        if (sound != Sound.Own && !sound.Fits(track)) throw new ArgumentException($"{sound} isn't for the {track} row.");
        Volatile.Write(ref _sounds[(int)track], (int)sound);
    }

    /// <summary>Goes to the next sound for a row, or the one before: those that fit the genre, then the rest, and round again.</summary>
    public void ChangeSound(Track track, int by)
    {
        var all = Sounds.Fitting(Genre, track).Union(Sounds.For(track)).ToList();
        Choose(track, all[(all.IndexOf(SoundOf(track)) + by + all.Count) % all.Count]);
    }

    /// <summary>The note in a chord step, without any accent or slide.</summary>
    public static int NoteOf(int value) => value & 127;

    /// <summary>Goes round plain, accent, slide and both for a step of the chord row. Does nothing to an empty step.</summary>
    public void ChangeFeel(int step)
    {
        var value = this[Track.Chord, step];
        if (value != 0) this[Track.Chord, step] = (value + Accent) % (4 * Accent);
    }

    public bool IsMuted(Track track) => Volatile.Read(ref _muted[(int)track]);

    public void ToggleMute(Track track) => Volatile.Write(ref _muted[(int)track], !IsMuted(track));

    public Pattern Copy()
    {
        var copy = new Pattern();
        copy.Become(this);
        return copy;
    }

    /// <summary>Changes every step, mute, sound and setting to match another pattern.</summary>
    public void Become(Pattern other)
    {
        (Genre, Bpm, Swing) = (other.Genre, other.Bpm, other.Swing);
        (FilterOpen, Squelch, Pump, Echo, Reverb) = (other.FilterOpen, other.Squelch, other.Pump, other.Echo, other.Reverb);
        foreach (var track in Enum.GetValues<Track>())
        {
            for (var step = 0; step < MostSteps; step++) this[track, step] = other[track, step];
            Choose(track, other.ChosenSound(track));
            if (IsMuted(track) != other.IsMuted(track)) ToggleMute(track);
        }
        Bars = other.Bars;
    }

    public void Clear(Track track)
    {
        for (var step = 0; step < MostSteps; step++) this[track, step] = 0;
    }

    /// <summary>Empties every row and turns them all on, so whatever is added next can be heard. Keeps the settings, such as tempo.
    /// It goes back to one bar, so a new beat goes round without gaps until it's given a second.</summary>
    public void Clear()
    {
        foreach (var track in Enum.GetValues<Track>())
        {
            Clear(track);
            if (IsMuted(track)) ToggleMute(track);
        }
        Bars = 1;
    }

    /// <summary>Whether every step that plays and every mute is the same as another pattern's, whatever their settings.</summary>
    public bool Matches(Pattern other) => Bars == other.Bars && Enum.GetValues<Track>().All(track =>
        IsMuted(track) == other.IsMuted(track) && Enumerable.Range(0, Length).All(step => this[track, step] == other[track, step]));
}
