namespace FourOnTheFloor.Core;

/// <summary>
/// A style of house, with its own eight patterns. It also decides which <see cref="Sound"/>s a <see cref="Pattern"/> starts with,
/// and what "Surprise me" makes up for it.
/// </summary>
/// <remarks>The order is also the order of the patterns in a <see cref="PatternBook"/>, and the names are in saved files.</remarks>
public enum Genre
{
    /// <summary>The first patterns the app had: saw chords. No longer shown, but kept so that nobody's saved patterns are lost.</summary>
    House,
    /// <summary>Jungle: fast, chopped breakbeats over a dark, detuned bass. It was 90s house, and saved files still call it that.</summary>
    Nineties,
    /// <summary>Acid house: a squelchy bass line of single notes instead of chords.</summary>
    Acid,
    /// <summary>French house: a heavy filtered loop of power chords that pumps hard.</summary>
    French,
    /// <summary>Tech house: a growling, rolling bass of single notes.</summary>
    Tech,
    /// <summary>Big beat: fat, funky breakbeats under a riff that could be lifted from an old funk record.</summary>
    BigBeat,
}

public static class Genres
{
    public static readonly Genre[] All = Enum.GetValues<Genre>();

    /// <summary>The order players see them in. The app opens on the first.</summary>
    public static readonly Genre[] Shown = [Genre.Acid, Genre.Tech, Genre.Nineties, Genre.French, Genre.BigBeat];

    public static string Name(this Genre genre) => genre switch
    {
        Genre.Nineties => "Jungle",
        Genre.Acid => "Acid house",
        Genre.French => "French house",
        Genre.Tech => "Tech house",
        Genre.BigBeat => "Big beat",
        _ => "House",
    };

    /// <summary>Whether the filter knob moves only the chord row, whatever its sound, so the drums keep going.</summary>
    public static bool FiltersOnlyChords(this Genre genre) => genre != Genre.House;
}
