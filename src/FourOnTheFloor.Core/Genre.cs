namespace FourOnTheFloor.Core;

/// <summary>
/// A style of house, with its own eight patterns. It also decides what a <see cref="Pattern"/>'s chord row sounds like,
/// and what "Surprise me" makes up for it.
/// </summary>
/// <remarks>The order is also the order of the patterns in a <see cref="PatternBook"/>, and the names are in saved files.</remarks>
public enum Genre
{
    /// <summary>The first patterns the app had: saw chords.</summary>
    House,
    /// <summary>90s house: organ chords.</summary>
    Nineties,
    /// <summary>Acid house: a squelchy bass line of single notes instead of chords.</summary>
    Acid,
    /// <summary>French house: looped, pumping chords through a filter of their own.</summary>
    French,
    /// <summary>Tech house: a growling, rolling bass of single notes.</summary>
    Tech,
}

public static class Genres
{
    public static readonly Genre[] All = Enum.GetValues<Genre>();

    /// <summary>The order players see them in. The ones that live on the filter knob come first, and the app opens on the first.</summary>
    public static readonly Genre[] Shown = [Genre.Acid, Genre.French, Genre.Tech, Genre.Nineties, Genre.House];

    public static string Name(this Genre genre) => genre switch
    {
        Genre.Nineties => "90s house",
        Genre.Acid => "Acid house",
        Genre.French => "French house",
        Genre.Tech => "Tech house",
        _ => "House",
    };

    /// <summary>What the chord row is called.</summary>
    public static string RowName(this Genre genre) => genre switch
    {
        Genre.Acid => "Acid",
        Genre.Tech => "Bass",
        _ => "Chord",
    };

    /// <summary>Whether the chord row plays single bass notes, which can have accents and slides, instead of chords.</summary>
    public static bool IsBass(this Genre genre) => genre is Genre.Acid or Genre.Tech;

    /// <summary>Whether the filter knob moves only the chord row, leaving the drums alone, or everything.</summary>
    public static bool FiltersOnlyChords(this Genre genre) => genre is Genre.Acid or Genre.Tech or Genre.French;
}
