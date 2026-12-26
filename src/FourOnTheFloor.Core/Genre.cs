namespace FourOnTheFloor.Core;

/// <summary>
/// A style of house, with its own eight patterns. It also decides which <see cref="Sound"/>s a <see cref="Pattern"/> starts with,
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

    /// <summary>Whether the filter knob moves only the chord row, whatever its sound, so the drums keep going.</summary>
    public static bool FiltersOnlyChords(this Genre genre) => genre is Genre.Acid or Genre.Tech or Genre.French;
}
