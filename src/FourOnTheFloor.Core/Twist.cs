namespace FourOnTheFloor.Core;

/// <summary>The ways an aftershock or a big drop can change the bass line for a while.</summary>
public enum Twist
{
    /// <summary>The note halfway through each beat goes up an octave.</summary>
    OctaveJumps,

    /// <summary>Every third step is accented and up an octave.</summary>
    Threes,

    /// <summary>The gaps are filled with the note before, up an octave.</summary>
    Rolling,
}

public static class Twists
{
    public static IReadOnlyList<Twist> All { get; } = Enum.GetValues<Twist>();

    public static string Name(this Twist twist) => twist == Twist.OctaveJumps ? "Octave jumps" : twist.ToString();
}
