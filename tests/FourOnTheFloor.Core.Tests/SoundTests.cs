using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class SoundTests : IDisposable
{
    private const int Rate = 48000;

    private readonly string _folder = Directory.CreateTempSubdirectory("fotf-").FullName;

    private string FilePath => Path.Combine(_folder, "patterns.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    public static TheoryData<Track, Sound> Every
    {
        get
        {
            var all = new TheoryData<Track, Sound>();
            foreach (var track in Enum.GetValues<Track>()) foreach (var sound in Sounds.For(track)) all.Add(track, sound);
            return all;
        }
    }

    private static float[] Play(Groovebox box, double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        box.Read(sound, 1);
        return sound;
    }

    private static double Loudness(float[] sound) => Math.Sqrt(sound.Average(s => (double)s * s));

    /// <summary>One row alone, on every other step.</summary>
    private static Pattern Only(Track track, Sound sound)
    {
        var pattern = new Pattern { Pump = 0 };
        pattern.Clear();
        for (var step = 0; step < Pattern.Steps; step += 4) pattern[track, step] = track == Track.Chord ? 57 : Pattern.On;
        pattern.Choose(track, sound);
        return pattern;
    }

    private static float[] Loop(Pattern pattern, double seconds)
    {
        var box = new Groovebox(Rate, pattern);
        box.ToggleLoop();
        return Play(box, seconds);
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void SitsAtAboutTheSameLevelAsTheRowsFirstAndEnds(Track track, Sound sound)
    {
        var first = Sounds.For(track)[0];
        var usual = Loop(Only(track, first), 2);
        var box = new Groovebox(Rate, Only(track, sound));
        box.ToggleLoop();
        var heard = Play(box, 2);
        // Peaks for drums, where short ones have little loudness, and loudness for the rest.
        var ratio = track == Track.Chord ? Loudness(heard) / Loudness(usual) : heard.Max(Math.Abs) / usual.Max(Math.Abs);
        Assert.InRange(ratio, 0.4, 2);
        if (sound != first) Assert.NotEqual(usual, heard);
        box.ToggleLoop();
        Play(box, 1.3);
        Assert.True(Play(box, 0.1).Max(Math.Abs) < 0.001);
    }

    [Theory]
    [MemberData(nameof(Every))]
    public void WorksInEveryGenreWithoutAllocating(Track track, Sound sound)
    {
        // At the same time, because each is several seconds of sound.
        Parallel.ForEach(Genres.All, genre =>
        {
            var pattern = StarterBeats.For((int)genre * PatternBook.Slots);
            pattern.Choose(track, sound);
            foreach (var open in new[] { 0, 0.3f, 1 })
            {
                pattern.FilterOpen = open;
                Assert.InRange(Loop(pattern, 2).Max(Math.Abs), 0.05, 0.98);
            }
            var box = new Groovebox(Rate, pattern);
            var buffer = new float[256];
            box.ToggleLoop();
            for (var i = 0; i < 800; i++) box.Read(buffer, 2); // The first hit of each sound sets it up. The app does that before it opens.
            Assert.Equal(0, Allocations.In(800, () => box.Read(buffer, 2)));
        });
    }

    [Theory]
    [InlineData(Sound.Piano)]
    [InlineData(Sound.Rave)]
    [InlineData(Sound.Organ)]
    [InlineData(Sound.FmBass)]
    [InlineData(Sound.SubBass)]
    [InlineData(Sound.SquareAcid)]
    [InlineData(Sound.BigPiano)]
    [InlineData(Sound.DiscoLoop)]
    [InlineData(Sound.TalkBox)]
    [InlineData(Sound.OrganBass)]
    [InlineData(Sound.DarkOrgan)]
    [InlineData(Sound.FuzzBass)]
    [InlineData(Sound.WarpBass)]
    [InlineData(Sound.ReeseBass)]
    [InlineData(Sound.TwangBass)]
    [InlineData(Sound.SurfGuitar)]
    [InlineData(Sound.Clavinet)]
    [InlineData(Sound.Horns)]
    [InlineData(Sound.Scratch)]
    [InlineData(Sound.FilterLoop)]
    public void TheFilterSweepsEveryLeadInAcidAndLeavesTheDrums(Sound lead)
    {
        var pattern = Only(Track.Chord, lead);
        pattern.Genre = Genre.Acid;
        Assert.True(Rough(1) > 1.5 * Rough(0));

        double Rough(float open)
        {
            pattern.FilterOpen = open;
            var sound = Loop(pattern, 1)[(Rate / 5)..];
            return Loudness([.. sound.Skip(1).Zip(sound, (now, before) => now - before)]) / Loudness(sound);
        }
    }

    [Fact]
    public void ChoicesAreSavedCopiedAndPutBack()
    {
        var book = PatternBook.Open(FilePath, out _);
        book[16].Choose(Track.Kick, Sound.Kick808);
        book[16].Choose(Track.Chord, Sound.Piano);
        book.Save();
        var again = PatternBook.Open(FilePath, out var problem);
        Assert.Null(problem);
        Assert.Equal((Sound.Kick808, Sound.Piano, Sound.Clap), (again[16].SoundOf(Track.Kick), again[16].SoundOf(Track.Chord), again[16].SoundOf(Track.Clap)));
        Assert.Equal(Sound.Piano, again[16].Copy().SoundOf(Track.Chord));
        again[16].Choose(Track.Chord, Sound.Own);
        Assert.Equal(Sound.Acid, again[16].SoundOf(Track.Chord));
        Assert.Throws<ArgumentException>(() => again[16].Choose(Track.Kick, Sound.Piano));
    }

    [Theory]
    [InlineData("Kick", "Piano")]
    [InlineData("Kick", "Kazoo")]
    [InlineData("Chord", "Own")]
    public void AFileWithAWrongSoundIsKeptAside(string track, string sound)
    {
        File.WriteAllText(FilePath, $$$"""[{"Steps":{},"Muted":[],"Sounds":{"{{{track}}}":"{{{sound}}}"}}]""");
        PatternBook.Open(FilePath, out var kept);
        Assert.NotNull(kept);
    }

    [Fact]
    public void OnlyUntouchedBeatsFromOlderFilesGetNewSounds()
    {
        var book = PatternBook.Open(FilePath, out _);
        book[Slot.Of(33)][Track.Kick, 1] = Pattern.On;
        book.Save();
        // As it was saved before there were sounds or second bars, in the order of the time.
        var old = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        foreach (var list in new[] { "Patterns", "Nineties", "Acid", "French", "Tech" })
            foreach (var pattern in old[list]!.AsArray())
            {
                foreach (var newer in new[] { "Sounds", "Bars", "Original" }) pattern!.AsObject().Remove(newer);
                foreach (var (_, steps) in pattern!["Steps"]!.AsObject())
                    while (steps!.AsArray().Count > Pattern.Steps) steps.AsArray().RemoveAt(Pattern.Steps);
            }
        foreach (var (genre, list) in new[] { "Patterns", "Nineties", "Acid", "French", "Tech" }.Index())
            old[list] = new System.Text.Json.Nodes.JsonArray([.. Enumerable.Range(0, PatternBook.Slots).Select(at => old[list]![Slot.Of(genre * PatternBook.Slots + at) % PatternBook.Slots]!.DeepClone())]);
        old["Edition"] = 3;
        File.WriteAllText(FilePath, old.ToJsonString());
        var again = PatternBook.Open(FilePath, out _);
        Assert.Equal(Sound.RollingBass, again[Slot.Of(33)].SoundOf(Track.Chord));
        Assert.Equal(Sound.SubBass, again[Slot.Of(37)].SoundOf(Track.Chord));
        // Once chosen, the genre's own sounds stay.
        again[Slot.Of(37)].Choose(Track.Chord, Sound.Own);
        again.Save();
        Assert.Equal(Sound.RollingBass, PatternBook.Open(FilePath, out _)[Slot.Of(37)].SoundOf(Track.Chord));
    }

    [Fact]
    public void BeatsFromBeforeFrenchAndNinetiesGotTheirOwnSoundsAreReplacedUnlessEdited()
    {
        // The first French beat as it was, as it was with an extra kick, and as it was with a sound chosen.
        static string Old(int kick, string sounds) => $$"""
            {"Steps":{"Kick":[1,{{kick}},0,0,1,0,0,0,1,0,0,0,1,0,0,0],"Clap":[0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,0],
            "ClosedHat":[1,0,1,0,1,0,1,0,1,0,1,0,1,0,1,0],"OpenHat":[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0],
            "Chord":[0,0,57,0,0,57,0,0,0,0,53,0,0,55,0,0]},"Muted":[],"Bpm":119,"Genre":"French","Sounds":{ {{sounds}} } }
            """;
        void Write(string pattern) => File.WriteAllText(FilePath, $$"""{"Patterns":[],"HasStarterBeats":true,"French":[{{pattern}}]}""");
        const int first = (int)Genre.French * PatternBook.Slots;

        Write(Old(0, ""));
        var book = PatternBook.Open(FilePath, out var problem);
        Assert.Null(problem);
        Assert.True(book[Slot.Of(first)].Original!.Matches(StarterBeats.For(first)));
        Assert.Equal((StarterBeats.For(first).Bpm, Sound.FilterLoop), (book[Slot.Of(first)].Bpm, book[Slot.Of(first)].SoundOf(Track.Chord)));

        Write(Old(1, ""));
        book = PatternBook.Open(FilePath, out _);
        Assert.Equal((119, Pattern.On), (book[Slot.Of(first)].Bpm, book[Slot.Of(first)][Track.Kick, 1]));
        Assert.Equal((Sound.LoopedChord, Sound.Kick909, Sound.BigClap),
            (book[Slot.Of(first)].SoundOf(Track.Chord), book[Slot.Of(first)].SoundOf(Track.Kick), book[Slot.Of(first)].SoundOf(Track.Clap)));
        // Only once: after that, going back to the genre's own sound sticks.
        book[Slot.Of(first)].Choose(Track.Chord, Sound.Own);
        book.Save();
        Assert.Equal(Sound.FilterLoop, PatternBook.Open(FilePath, out _)[Slot.Of(first)].SoundOf(Track.Chord));

        Write(Old(0, "\"Chord\":\"Piano\""));
        book = PatternBook.Open(FilePath, out _);
        Assert.Equal((119, Sound.Piano), (book[Slot.Of(first)].Bpm, book[Slot.Of(first)].SoundOf(Track.Chord)));
    }

    [Fact]
    public void DiscoFrenchBeatsAreReplacedUnlessEdited()
    {
        // The third disco French beat as it was, and as it was with an extra kick.
        static string Old(int kick) => $$"""
            {"Steps":{"Kick":[1,{{kick}},0,0,1,0,0,0,1,0,0,0,1,0,0,0],"Clap":[0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,0],
            "ClosedHat":[1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0],"OpenHat":[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0],
            "Chord":[0,0,57,0,0,57,60,0,0,0,55,0,0,0,52,0]},"Muted":[],"Bpm":119,"Genre":"French","Sounds":{"Chord":"TalkBox"} }
            """;
        var starter = PatternBook.Open(FilePath, out _);
        starter.Save();
        var file = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        const int third = (int)Genre.French * PatternBook.Slots + 2;

        var fresh = Read(0);
        Assert.True(fresh.Original!.Matches(StarterBeats.For(third)));
        Assert.Equal((StarterBeats.For(third).Bpm, Sound.FilterLoop), (fresh.Bpm, fresh.SoundOf(Track.Chord)));
        var edited = Read(1);
        Assert.Equal((119, Pattern.On, 60, Sound.TalkBox), (edited.Bpm, edited[Track.Kick, 1], edited[Track.Chord, 6], edited.SoundOf(Track.Chord)));

        Pattern Read(int kick)
        {
            file["Edition"] = 2;
            file["French"]![2] = System.Text.Json.Nodes.JsonNode.Parse(Old(kick));
            File.WriteAllText(FilePath, file.ToJsonString());
            var book = PatternBook.Open(FilePath, out var problem);
            Assert.Null(problem);
            return book[Slot.Of(third)];
        }
    }

    [Fact]
    public void BeatsFromWhenFrenchWasAboutChordsAreReplacedUnlessEdited()
    {
        // The last French pattern to be shown, as it was, but for its first kick. Its second bar was made up.
        static string Old(int kick, int bars) => $$"""
            {"Steps":{"Kick":[{{kick}},0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,1,0],
            "Clap":[0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,1,0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,1],
            "ClosedHat":[1,0,1,1,1,0,1,1,1,0,1,1,1,0,1,1,1,0,1,1,1,0,1,1,1,0,1,1,1,0,1,1],
            "OpenHat":[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0],
            "Chord":[57,57,0,0,57,0,0,57,57,57,0,0,52,0,52,0,57,57,0,0,57,0,0,57,57,57,0,0,52,0,52,0]},
            "Muted":[],"Bpm":111,"Genre":"French","Sounds":{"Clap":"Snare"},"Bars":{{bars}} }
            """;
        PatternBook.Open(FilePath, out _).Save();
        var file = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        const int last = (int)Genre.French * PatternBook.Slots + 7;
        var backup = FilePath + ".before-new-beats";

        var edited = Read(0, 2);
        Assert.False(File.Exists(backup));
        Assert.Equal((111, 0, 57, Sound.DiscoLoop, Sound.DeepKick),
            (edited.Bpm, edited[Track.Kick, 0], edited[Track.Chord, 1], edited.SoundOf(Track.Chord), edited.SoundOf(Track.Kick)));

        var fresh = Read(1, 2);
        Assert.Equal(File.ReadAllText(FilePath), File.ReadAllText(backup));
        var beat = StarterBeats.For(StarterBeats.Written(last));
        Assert.True(fresh.Original!.Matches(beat));
        Assert.Equal((beat.Bpm, 2, Sound.FilterLoop), (fresh.Bpm, fresh.Bars, fresh.SoundOf(Track.Chord)));
        var first = File.ReadAllText(backup);
        Assert.Equal(1, Read(1, 1).Bars); // Someone had put it back to one bar.
        // The copy from before is still there.
        Assert.Equal((first, File.ReadAllText(FilePath)), (File.ReadAllText(backup), File.ReadAllText(backup + "-2")));

        Pattern Read(int kick, int bars)
        {
            file["Edition"] = 5;
            file["French"]![7] = System.Text.Json.Nodes.JsonNode.Parse(Old(kick, bars));
            File.WriteAllText(FilePath, file.ToJsonString());
            var book = PatternBook.Open(FilePath, out var problem);
            Assert.Null(problem);
            return book[last];
        }
    }

    [Theory]
    [InlineData("Nineties", Genre.Nineties, "[185,0,0,57,0,0,185,0,0,57,0,60,0,0,55,57]", Sound.DarkOrgan, Sound.Kick909, Sound.ReeseBass)]
    [InlineData("French", Genre.French, "[185,0,57,0,57,0,0,57,185,0,57,0,60,0,313,69]", Sound.FuzzBass, Sound.HardKick, Sound.FilterLoop)]
    public void OrganAndFuzzBeatsAreReplacedUnlessEdited(string list, Genre genre, string notes, Sound lead, Sound kick, Sound now)
    {
        // The first pattern each showed: the beats written first and last.
        var (closed, open, clap) = genre == Genre.French
            ? ("[0,1,0,1,0,1,0,1,0,1,0,1,0,1,0,1]", "[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0]", "[0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,0]")
            : ("[1,0,1,1,1,0,1,1,1,0,1,1,1,0,1,1]", "[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0]", "[0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,0]");
        PatternBook.Open(FilePath, out _).Save();
        var file = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        var slot = (int)genre * PatternBook.Slots;

        var fresh = Read(0);
        Assert.True(fresh.Matches(PatternBook.Default(slot)));
        Assert.Equal((PatternBook.Default(slot).Bpm, now), (fresh.Bpm, fresh.SoundOf(Track.Chord)));
        // An edited one stays, and sounds as it did.
        var edited = Read(1);
        Assert.Equal((111, Pattern.On, lead, kick), (edited.Bpm, edited[Track.Kick, 1], edited.SoundOf(Track.Chord), edited.SoundOf(Track.Kick)));

        Pattern Read(int extra)
        {
            file["Edition"] = 6;
            file[list]![0] = System.Text.Json.Nodes.JsonNode.Parse($$"""
                {"Steps":{"Kick":[1,{{extra}},0,0,1,0,0,0,1,0,0,0,1,0,0,0],"Clap":{{clap}},"ClosedHat":{{closed}},"OpenHat":{{open}},"Chord":{{notes}}},
                "Muted":[],"Bpm":111,"Genre":"{{genre}}","Sounds":{} }
                """);
            File.WriteAllText(FilePath, file.ToJsonString());
            var book = PatternBook.Open(FilePath, out var problem);
            Assert.Null(problem);
            return book[slot];
        }
    }

    [Fact]
    public void WarpBeatsBecomeJungleUnlessEditedAndFrenchOnesStay()
    {
        PatternBook.Open(FilePath, out _).Save();
        var file = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        const int slot = (int)Genre.Nineties * PatternBook.Slots, french = (int)Genre.French * PatternBook.Slots;
        file["French"]![0]!["Bpm"] = 111;

        var fresh = Read(0);
        Assert.True(fresh[slot].Matches(PatternBook.Default(slot)));
        Assert.Equal((PatternBook.Default(slot).Bpm, Sound.ReeseBass), (fresh[slot].Bpm, fresh[slot].SoundOf(Track.Chord)));
        Assert.True(File.Exists(FilePath + ".before-new-beats"));
        // An edited one stays, and sounds as it did.
        var edited = Read(1);
        Assert.Equal((111, Pattern.On), (edited[slot].Bpm, edited[slot][Track.Kick, 1]));
        Assert.Equal([Sound.ThumpKick, Sound.Crack, Sound.Shaker, Sound.Open909, Sound.WarpBass], Enum.GetValues<Track>().Select(edited[slot].SoundOf));
        Assert.All([fresh, edited], book =>
        {
            Assert.Equal((111, Sound.FilterLoop), (book[french].Bpm, book[french].SoundOf(Track.Chord)));
            Assert.True(book[french].Matches(PatternBook.Default(french)));
        });

        PatternBook Read(int extra)
        {
            file["Edition"] = 7;
            // The first 90s beat, as it was but for its second kick.
            file["Nineties"]![0] = System.Text.Json.Nodes.JsonNode.Parse($$"""
                {"Steps":{"Kick":[1,{{extra}},0,0,1,0,0,0,1,0,0,0,1,0,0,0],"Clap":[0,0,0,0,1,0,0,0,0,0,0,0,1,0,0,0],
                "ClosedHat":[1,0,0,1,1,0,1,1,0,1,0,1,1,0,1,1],"OpenHat":[0,0,1,0,0,0,1,0,0,0,1,0,0,0,1,0],
                "Chord":[313,313,57,0,0,57,0,0,316,60,0,57,0,0,311,55]},"Muted":[],"Bpm":111,"Genre":"Nineties","Sounds":{} }
                """);
            File.WriteAllText(FilePath, file.ToJsonString());
            var book = PatternBook.Open(FilePath, out var problem);
            Assert.Null(problem);
            return book;
        }
    }

    [Fact]
    public void BreakSnaresAreSoftOffTheSecondAndFourthBeats()
    {
        Assert.InRange(Peak(Sound.FatSnare, 7) / Peak(Sound.FatSnare, 4), 0.2, 0.7);
        Assert.InRange(Peak(Sound.BreakSnare, 7) / Peak(Sound.BreakSnare, 4), 0.2, 0.7);
        Assert.InRange(Peak(Sound.Snare, 7) / Peak(Sound.Snare, 4), 0.9, 1.1);

        static double Peak(Sound sound, int step)
        {
            var pattern = new Pattern { Pump = 0 };
            pattern.Clear();
            pattern[Track.Clap, step] = Pattern.On;
            pattern.Choose(Track.Clap, sound);
            return Loop(pattern, 1.5).Max(Math.Abs);
        }
    }

    [Fact]
    public void TheSurfGuitarIsInTune()
    {
        // By itself, because the bass note under it blurs a reading this fine.
        foreach (var note in new[] { 36, 45, 57 })
        {
            var guitar = new PluckedString(Rate);
            guitar.Pluck(1);
            var step = 440 * MathF.Pow(2, (note - 69) / 12f) / Rate;
            var sound = Enumerable.Range(0, Rate).Select(_ => guitar.Next(step)).ToArray()[(Rate / 20)..];
            var best = Enumerable.Range(-50, 101).MaxBy(hundredth => Strength(sound, note + hundredth / 100.0));
            Assert.InRange(best, -8, 8);
        }

        static double Strength(float[] sound, double note)
        {
            var angle = Math.Tau * 440 * Math.Pow(2, (note - 69) / 12) / Rate;
            var (re, im) = (0.0, 0.0);
            for (var i = 0; i < sound.Length; i++)
            {
                var window = Math.Sin(Math.PI * i / sound.Length);
                (re, im) = (re + window * sound[i] * Math.Cos(angle * i), im + window * sound[i] * Math.Sin(angle * i));
            }
            return re * re + im * im;
        }
    }

    [Fact]
    public void BigBeatPatternsLoseTheirFirstAcidLinesAndKeepTheirSteps()
    {
        PatternBook.Open(FilePath, out _).Save();
        var file = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(FilePath))!;
        file["Edition"] = 8;
        file["BigBeat"]![1]!["Sounds"]!["Chord"] = "Acid";
        file["BigBeat"]![1]!["Bpm"] = 111;
        file["BigBeat"]![1]!["Steps"]!["Kick"]![1] = 1;
        file["BigBeat"]![2]!["Sounds"]!["Chord"] = "Acid"; // Someone's own choice.
        File.WriteAllText(FilePath, file.ToJsonString());
        var book = PatternBook.Open(FilePath, out var problem);
        Assert.Null(problem);
        const int first = (int)Genre.BigBeat * PatternBook.Slots;
        Assert.Equal((Sounds.Fitting(Genre.BigBeat, Track.Chord)[0], 111, Pattern.On), (book[first + 1].SoundOf(Track.Chord), book[first + 1].Bpm, book[first + 1][Track.Kick, 1]));
        Assert.Equal(Sound.Acid, book[first + 2].SoundOf(Track.Chord));
        Assert.Equal(Sound.Acid, book[16].SoundOf(Track.Chord));
    }

    [Fact]
    public void ADarkOrganAccentAddsAMinorChord()
    {
        // Not next to the major third, because that's a harmonic of the bass.
        Assert.InRange(Strength(0.95f, 3) / Strength(0.5f, 3), 4, 1000);
        Assert.InRange(Strength(0.95f, 3) / Strength(0.95f, 1), 3, 1000);

        static double Strength(float velocity, int up)
        {
            var pattern = new Pattern();
            pattern.Choose(Track.Chord, Sound.DarkOrgan);
            var box = new Groovebox(Rate, pattern);
            box.PlayChord(57, velocity);
            var (re, im) = (0.0, 0.0);
            var angle = Math.Tau * 440 * Math.Pow(2, (57 + up - 69) / 12.0) / Rate;
            foreach (var (i, sample) in Play(box, 0.2).Index()) (re, im) = (re + sample * Math.Cos(angle * i), im + sample * Math.Sin(angle * i));
            return Math.Sqrt(re * re + im * im);
        }
    }

    [Fact]
    public void GoesRoundEverySoundOnceStartingWithTheOnesThatFit()
    {
        foreach (var genre in Genres.All)
        foreach (var track in Enum.GetValues<Track>())
        {
            var fitting = Sounds.Fitting(genre, track);
            Assert.All(fitting, sound => Assert.True(sound.Fits(track)));
            var pattern = new Pattern { Genre = genre };
            var heard = new List<Sound>();
            for (var i = 0; i < Sounds.For(track).Count; i++)
            {
                heard.Add(pattern.SoundOf(track));
                pattern.ChangeSound(track, 1);
            }
            Assert.Equal(fitting, heard.Take(fitting.Count));
            Assert.Equal(Sounds.For(track).Order(), heard.Order());
            Assert.Equal(heard[0], pattern.SoundOf(track));
            pattern.ChangeSound(track, -1);
            Assert.Equal(heard[^1], pattern.SoundOf(track));
        }
    }

    [Fact]
    public void APhoneCanChooseButNotTheWrongRowsSound()
    {
        var box = new Groovebox(Rate);
        var deck = new PatternDeck(box, PatternBook.Open(FilePath, out _));
        var remote = new Remote(box, deck);
        Assert.True(remote.Handle($"sound 16 0 {(int)Sound.Kick808}"));
        Assert.Equal(Sound.Kick808, deck[16].SoundOf(Track.Kick));
        Assert.False(remote.Handle($"sound 16 0 {(int)Sound.Piano}"));
        Assert.False(remote.Handle("sound 16 0 0"));
        Assert.False(remote.Handle("sound 16 5 1"));
        Assert.Contains("\"chordName\":\"\"", remote.Describe());
    }
}
