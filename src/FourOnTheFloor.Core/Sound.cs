namespace FourOnTheFloor.Core;

/// <summary>What a row of a <see cref="Pattern"/> can sound like. The names are in saved files.</summary>
public enum Sound
{
    /// <summary>Whatever the pattern's genre starts with.</summary>
    Own,
    Kick909, Kick808, HardKick, DeepKick,
    Clap, Snare, Rim, BigClap,
    Hat909, MetalHat, Shaker, Tick,
    Open909, OpenMetal, Ride, Splash,
    SawChord, Organ, Piano, Rave, LoopedChord,
    Acid, SquareAcid, RollingBass, FmBass, SubBass,
}

public static class Sounds
{
    private static readonly Sound[][] ByTrack =
    [
        [Sound.Kick909, Sound.Kick808, Sound.HardKick, Sound.DeepKick],
        [Sound.Clap, Sound.Snare, Sound.Rim, Sound.BigClap],
        [Sound.Hat909, Sound.MetalHat, Sound.Shaker, Sound.Tick],
        [Sound.Open909, Sound.OpenMetal, Sound.Ride, Sound.Splash],
        [Sound.Acid, Sound.SquareAcid, Sound.RollingBass, Sound.FmBass, Sound.SubBass,
            Sound.LoopedChord, Sound.Piano, Sound.Organ, Sound.Rave, Sound.SawChord],
    ];

    // The best fits for each genre and row. The first is what the genre starts with.
    private static readonly Sound[][][] ByGenre =
    [
        // House
        [[Sound.Kick909, Sound.DeepKick, Sound.Kick808], [Sound.Clap, Sound.Rim, Sound.Snare], [Sound.Hat909, Sound.Shaker], [Sound.Open909, Sound.Ride],
            [Sound.SawChord, Sound.Organ, Sound.Piano, Sound.LoopedChord, Sound.SubBass]],
        // 90s house
        [[Sound.Kick909, Sound.DeepKick], [Sound.BigClap, Sound.Clap, Sound.Snare], [Sound.Shaker, Sound.Hat909], [Sound.Open909, Sound.Ride],
            [Sound.Organ, Sound.Piano, Sound.Rave, Sound.FmBass, Sound.SawChord]],
        // Acid house
        [[Sound.Kick909, Sound.Kick808, Sound.HardKick], [Sound.Clap, Sound.Snare, Sound.Rim], [Sound.MetalHat, Sound.Hat909, Sound.Tick], [Sound.Open909, Sound.OpenMetal, Sound.Ride],
            [Sound.Acid, Sound.SquareAcid, Sound.FmBass, Sound.Rave]],
        // French house
        [[Sound.Kick909, Sound.HardKick, Sound.DeepKick], [Sound.BigClap, Sound.Clap, Sound.Snare], [Sound.Hat909, Sound.Shaker], [Sound.Splash, Sound.Open909, Sound.Ride],
            [Sound.LoopedChord, Sound.Piano, Sound.SawChord, Sound.RollingBass]],
        // Tech house
        [[Sound.DeepKick, Sound.Kick909, Sound.HardKick], [Sound.Clap, Sound.Rim, Sound.BigClap], [Sound.Tick, Sound.Hat909, Sound.Shaker, Sound.MetalHat], [Sound.Open909, Sound.Ride, Sound.OpenMetal],
            [Sound.RollingBass, Sound.FmBass, Sound.SubBass, Sound.SquareAcid, Sound.Rave]],
    ];

    /// <summary>Every sound a row can have.</summary>
    public static IReadOnlyList<Sound> For(Track track) => ByTrack[(int)track];

    /// <summary>The sounds that suit a genre, starting with the one it has if nobody chooses.</summary>
    public static IReadOnlyList<Sound> Fitting(Genre genre, Track track) => ByGenre[(int)genre][(int)track];

    internal static Sound First(Genre genre, Track track) => ByGenre[(int)genre][(int)track][0];

    public static bool Fits(this Sound sound, Track track) => Array.IndexOf(ByTrack[(int)track], sound) >= 0;

    public static string Name(this Sound sound) => sound switch
    {
        Sound.Kick909 => "909",
        Sound.Kick808 => "808 boom",
        Sound.HardKick => "Hard",
        Sound.DeepKick => "Deep",
        Sound.Clap => "Clap",
        Sound.Snare => "Snare",
        Sound.Rim => "Rim",
        Sound.BigClap => "Big clap",
        Sound.Hat909 => "909",
        Sound.MetalHat => "Metal",
        Sound.Shaker => "Shaker",
        Sound.Tick => "Tick",
        Sound.Open909 => "909",
        Sound.OpenMetal => "Metal",
        Sound.Ride => "Ride",
        Sound.Splash => "Splash",
        Sound.SawChord => "Saw chord",
        Sound.Organ => "Organ",
        Sound.Piano => "Piano",
        Sound.Rave => "Rave stab",
        Sound.LoopedChord => "Loop chord",
        Sound.Acid => "Acid",
        Sound.SquareAcid => "Square acid",
        Sound.RollingBass => "Growl bass",
        Sound.FmBass => "FM bass",
        Sound.SubBass => "Sub bass",
        _ => "",
    };

    /// <summary>Whether it plays single bass notes, which can have accents and slides, instead of chords.</summary>
    public static bool IsBass(this Sound sound) =>
        sound is Sound.Acid or Sound.SquareAcid or Sound.RollingBass or Sound.FmBass or Sound.SubBass;

    /// <summary>Whether the filter knob is built into the sound, so it always leaves the drums alone.</summary>
    public static bool HasOwnFilter(this Sound sound) => sound == Sound.LoopedChord || sound.IsBass();

    /// <summary>What the chord row is called.</summary>
    public static string RowName(this Sound sound) => sound is Sound.Acid or Sound.SquareAcid ? "Acid" : sound.IsBass() ? "Bass" : "Chord";

    /// <summary>What goes after a note's name: nothing for a bass, or the kind of chord.</summary>
    public static string ChordName(this Sound sound) => sound.IsBass() ? "" : sound == Sound.Rave ? "m" : "m9";
}
