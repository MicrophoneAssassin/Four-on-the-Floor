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
}

public static class Genres
{
    public static readonly Genre[] All = Enum.GetValues<Genre>();

    /// <summary>What a new book opens on.</summary>
    public const Genre First = Genre.Nineties;

    public static string Name(this Genre genre) => genre switch
    {
        Genre.Nineties => "90s house",
        Genre.Acid => "Acid house",
        _ => "House",
    };
}
