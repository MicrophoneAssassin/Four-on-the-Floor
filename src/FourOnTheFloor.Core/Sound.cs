namespace FourOnTheFloor.Core;

/// <summary>What a row of a <see cref="Pattern"/> can sound like. The names are in saved files.</summary>
public enum Sound
{
    /// <summary>Whatever the pattern's genre starts with.</summary>
    Own,
    Kick909, Kick808, HardKick, DeepKick, ThumpKick, TightKick, BreakKick, FatKick,
    Clap, Snare, Rim, BigClap, Crack, DustyClap, BreakSnare, FatSnare,
    Hat909, MetalHat, Shaker, Tick, Tambourine, Conga, DustyHat, BreakHat,
    Open909, OpenMetal, Ride, Splash,
    SawChord, Organ, Piano, Rave, LoopedChord, BigPiano, DiscoLoop, TalkBox,
    Acid, SquareAcid, RollingBass, FmBass, SubBass, OrganBass, DarkOrgan, FuzzBass, WarpBass, FilterLoop, ReeseBass, TwangBass, SurfGuitar, Clavinet, Horns, Scratch,
}

public static class Sounds
{
    private static readonly Sound[][] ByTrack =
    [
        [Sound.Kick909, Sound.Kick808, Sound.HardKick, Sound.DeepKick, Sound.ThumpKick, Sound.TightKick, Sound.BreakKick, Sound.FatKick],
        [Sound.Clap, Sound.Snare, Sound.Rim, Sound.BigClap, Sound.Crack, Sound.DustyClap, Sound.BreakSnare, Sound.FatSnare],
        [Sound.Hat909, Sound.MetalHat, Sound.Shaker, Sound.Tick, Sound.Tambourine, Sound.Conga, Sound.DustyHat, Sound.BreakHat],
        [Sound.Open909, Sound.OpenMetal, Sound.Ride, Sound.Splash],
        [Sound.Acid, Sound.SquareAcid, Sound.RollingBass, Sound.FmBass, Sound.SubBass, Sound.OrganBass, Sound.DarkOrgan, Sound.FuzzBass,
            Sound.WarpBass, Sound.ReeseBass, Sound.TwangBass, Sound.SurfGuitar, Sound.Clavinet, Sound.Horns, Sound.Scratch, Sound.FilterLoop, Sound.DiscoLoop, Sound.TalkBox, Sound.BigPiano, Sound.LoopedChord, Sound.Piano, Sound.Organ, Sound.Rave, Sound.SawChord],
    ];

    // The best fits for each genre and row. The first is what the genre starts with.
    private static readonly Sound[][][] ByGenre =
    [
        // House
        [[Sound.Kick909, Sound.DeepKick, Sound.Kick808], [Sound.Clap, Sound.Rim, Sound.Snare], [Sound.Hat909, Sound.Shaker], [Sound.Open909, Sound.Ride],
            [Sound.SawChord, Sound.Organ, Sound.Piano, Sound.LoopedChord, Sound.SubBass]],
        // Jungle
        [[Sound.BreakKick, Sound.Kick808, Sound.ThumpKick], [Sound.BreakSnare, Sound.Snare, Sound.Crack, Sound.Rim], [Sound.BreakHat, Sound.Shaker, Sound.Conga], [Sound.Open909, Sound.Ride],
            [Sound.ReeseBass, Sound.SubBass, Sound.WarpBass, Sound.Rave]],
        // Acid house
        [[Sound.Kick909, Sound.Kick808, Sound.HardKick], [Sound.Clap, Sound.Snare, Sound.Rim], [Sound.MetalHat, Sound.Hat909, Sound.Tick], [Sound.Open909, Sound.OpenMetal, Sound.Ride],
            [Sound.Acid, Sound.SquareAcid, Sound.FmBass, Sound.Rave]],
        // French house
        [[Sound.TightKick, Sound.HardKick, Sound.DeepKick, Sound.Kick909], [Sound.DustyClap, Sound.BigClap, Sound.Snare, Sound.Clap], [Sound.DustyHat, Sound.Hat909, Sound.Shaker], [Sound.OpenMetal, Sound.Open909],
            [Sound.FilterLoop, Sound.FuzzBass, Sound.RollingBass, Sound.DiscoLoop, Sound.LoopedChord]],
        // Tech house
        [[Sound.DeepKick, Sound.Kick909, Sound.HardKick], [Sound.Clap, Sound.Rim, Sound.BigClap], [Sound.Tick, Sound.Hat909, Sound.Shaker, Sound.MetalHat], [Sound.Open909, Sound.Ride, Sound.OpenMetal],
            [Sound.RollingBass, Sound.FmBass, Sound.SubBass, Sound.SquareAcid, Sound.Rave]],
        // Big beat
        [[Sound.FatKick, Sound.BreakKick, Sound.ThumpKick, Sound.HardKick], [Sound.FatSnare, Sound.BreakSnare, Sound.Snare, Sound.BigClap], [Sound.BreakHat, Sound.Tambourine, Sound.Shaker, Sound.DustyHat], [Sound.Open909, Sound.Ride, Sound.Splash],
            [Sound.Clavinet, Sound.Horns, Sound.Scratch, Sound.TwangBass, Sound.SurfGuitar, Sound.Acid]],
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
        Sound.ThumpKick => "Thump",
        Sound.TightKick => "Tight",
        Sound.BreakKick => "Break",
        Sound.FatKick => "Fat",
        Sound.Clap => "Clap",
        Sound.Snare => "Snare",
        Sound.Rim => "Rim",
        Sound.BigClap => "Big clap",
        Sound.Crack => "Crack",
        Sound.DustyClap => "Dusty",
        Sound.BreakSnare => "Break",
        Sound.FatSnare => "Fat",
        Sound.Hat909 => "909",
        Sound.MetalHat => "Metal",
        Sound.Shaker => "Shaker",
        Sound.Tick => "Tick",
        Sound.Tambourine => "Tambourine",
        Sound.Conga => "Congas",
        Sound.DustyHat => "Dusty",
        Sound.BreakHat => "Break",
        Sound.Open909 => "909",
        Sound.OpenMetal => "Metal",
        Sound.Ride => "Ride",
        Sound.Splash => "Splash",
        Sound.SawChord => "Saw chord",
        Sound.Organ => "Organ",
        Sound.Piano => "Piano",
        Sound.Rave => "Rave stab",
        Sound.LoopedChord => "Loop chord",
        Sound.BigPiano => "Big piano",
        Sound.DiscoLoop => "Disco loop",
        Sound.TalkBox => "Talk box",
        Sound.Acid => "Acid",
        Sound.SquareAcid => "Square acid",
        Sound.RollingBass => "Growl bass",
        Sound.FmBass => "FM bass",
        Sound.SubBass => "Sub bass",
        Sound.OrganBass => "Organ bass",
        Sound.DarkOrgan => "Dark organ",
        Sound.FuzzBass => "Fuzz bass",
        Sound.WarpBass => "Warp bass",
        Sound.FilterLoop => "Filter loop",
        Sound.ReeseBass => "Reese bass",
        Sound.TwangBass => "Twang bass",
        Sound.SurfGuitar => "Surf guitar",
        Sound.Clavinet => "Clavinet",
        Sound.Horns => "Horns",
        Sound.Scratch => "Scratch",
        _ => "",
    };

    /// <summary>Whether it plays single bass notes, which can have accents and slides, instead of chords.</summary>
    public static bool IsBass(this Sound sound) =>
        sound is Sound.Acid or Sound.SquareAcid or Sound.RollingBass or Sound.FmBass or Sound.SubBass or Sound.OrganBass
            or Sound.DarkOrgan or Sound.FuzzBass or Sound.WarpBass or Sound.FilterLoop or Sound.ReeseBass or Sound.TwangBass or Sound.SurfGuitar
            or Sound.Clavinet or Sound.Horns or Sound.Scratch;

    /// <summary>Whether the filter knob is built into the sound, so it always leaves the drums alone.</summary>
    public static bool HasOwnFilter(this Sound sound) => sound.IsLoop() || sound.IsBass();

    /// <summary>Whether a chord is held until the next one, like a looped record, instead of dying away.</summary>
    internal static bool IsLoop(this Sound sound) => sound is Sound.LoopedChord or Sound.DiscoLoop or Sound.TalkBox;

    /// <summary>
    /// How hard a drum hits on a step. Everything plays at full, except the pieces of a breakbeat: a break or fat snare is a soft
    /// ghost note off the second and fourth beats, and a break hat is softer between eighth notes, as a drummer plays them.
    /// </summary>
    internal static float VelocityOn(this Sound sound, int step) => sound switch
    {
        Sound.BreakSnare or Sound.FatSnare when step % 8 != 4 => 0.42f,
        Sound.BreakHat when step % 2 != 0 => 0.5f,
        _ => 1,
    };

    /// <summary>What the chord row is called.</summary>
    public static string RowName(this Sound sound) => sound is Sound.Acid or Sound.SquareAcid ? "Acid" : sound == Sound.SurfGuitar ? "Guitar" : sound is Sound.Clavinet or Sound.Horns or Sound.Scratch ? "Lead" : sound.IsBass() ? "Bass" : "Chord";

    /// <summary>What goes after a note's name: nothing for a bass or a major chord, or else the kind of chord.</summary>
    public static string ChordName(this Sound sound) => sound switch
    {
        Sound.BigPiano => "",
        Sound.Rave or Sound.TalkBox => "m",
        Sound.DiscoLoop => "m7",
        _ => sound.IsBass() ? "" : "m9",
    };
}
