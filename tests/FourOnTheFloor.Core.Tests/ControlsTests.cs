using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class ControlsTests
{
    private const int Rate = 48000;

    // Any numbers will do, because setup learns them.
    private const int FirstPad = 36, PadChannel = 10, FirstKnob = 20, StickUp = 1;

    private readonly Groovebox _box = new(Rate);
    private Controls _controls;

    public ControlsTests() => _controls = new(_box);

    private void Note(int number, int channel = 1) => _controls.Handle(new(MidiKind.NoteOn, channel, number, 127));

    private void Pad(int number) => Note(FirstPad + number - 1, PadChannel);

    private void LetGo(int pad) => _controls.Handle(new(MidiKind.NoteOff, PadChannel, FirstPad + pad - 1, 0));

    private void Control(int number, int value) => _controls.Handle(new(MidiKind.Control, 1, number, value));

    private void Knob(int number, int value) => Control(FirstKnob + number - 1, value);

    private void Bend(int value) => _controls.Handle(MidiMessage.Read(0xE0 | value << 16));

    private float Peak(double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        _box.Read(sound, 1);
        return sound.Max(Math.Abs);
    }

    private void SetUp(int knobsAt = 64)
    {
        for (var pad = 1; pad <= 8; pad++)
        {
            Pad(pad);
            LetGo(pad);
        }
        for (var knob = 1; knob <= 8; knob++) Knob(knob, knobsAt);
        Control(StickUp, 127);
        Control(StickUp, 0);
        _controls.Skip(); // This stick has nothing of its own for down.
        Bend(0);
        Bend(64);
        Bend(127);
        Bend(64);
        Assert.Equal(SetupStep.Done, _controls.Step);
        Peak(1);
    }

    [Fact]
    public void AsksForPadsThenKnobsThenTheStick()
    {
        Assert.Equal(SetupStep.KickRow, _controls.Step);
        Knob(1, 1);
        Assert.Equal(SetupStep.KickRow, _controls.Step); // Not a pad.
        Pad(1);
        Pad(1);
        Assert.Equal(SetupStep.ClapRow, _controls.Step); // Hit twice, but only taken once.
        for (var pad = 2; pad <= 8; pad++) Pad(pad);
        Assert.Equal(SetupStep.Filter, _controls.Step);
        Note(60);
        Assert.Equal(SetupStep.Filter, _controls.Step); // Not a knob.
        for (var value = 10; value < 20; value++) Knob(1, value);
        Assert.Equal(SetupStep.LowCut, _controls.Step);
        for (var knob = 2; knob <= 8; knob++) Knob(knob, 50);
        Assert.Equal(SetupStep.StickUp, _controls.Step);
        Knob(3, 127); // Taken.
        Control(StickUp, 60); // Only partway.
        Assert.Equal(SetupStep.StickUp, _controls.Step);
        Control(StickUp, 100);
        Control(StickUp, 127);
        Assert.Equal(SetupStep.StickDown, _controls.Step);
        Control(2, 127);
        Bend(40);
        Assert.Equal(SetupStep.StickLeft, _controls.Step);
        Bend(0);
        Bend(64);
        Assert.Equal(SetupStep.StickRight, _controls.Step);
        Bend(127);
        Assert.Equal(SetupStep.Done, _controls.Step);
    }

    [Fact]
    public void SetupChangesNothing()
    {
        var before = _box.Pattern.Copy();
        SetUp();
        Assert.All(Enum.GetValues<Track>(), track => Assert.False(_box.Pattern.IsMuted(track)));
        Assert.Equal((before.Bpm, before.Swing, before.FilterOpen, before.Squelch, before.Pump, before.Echo, before.Reverb, 0),
            (_box.Bpm, _box.Swing, _box.FilterOpen, _box.Squelch, _box.Pump, _box.Echo, _box.Reverb, _box.LowCut));
        Assert.Equal((-1, BuildState.Off, false), (_box.PlayingStep, _box.Build, _box.Stuttering));
        Assert.All(Effects.All, effect => Assert.False(_box.IsOn(effect)));
    }

    [Theory]
    [InlineData(1, Track.Kick)]
    [InlineData(2, Track.Clap)]
    [InlineData(3, Track.OpenHat)]
    [InlineData(4, Track.ClosedHat)]
    public void RowPadsTurnOnlyTheirRowOffAndOn(int pad, Track row)
    {
        SetUp();
        var chord = _box.LastChord;
        Pad(pad);
        Assert.All(Enum.GetValues<Track>(), track => Assert.Equal(track == row, _box.Pattern.IsMuted(track)));
        Pad(pad);
        Assert.False(_box.Pattern.IsMuted(row));
        Assert.Equal(chord, _box.LastChord);
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    public void DropPadsBuildWhileHeldAndDropWhenLetGo(int pad, bool isBig)
    {
        SetUp();
        _box.ToggleLoop();
        var drops = _box.Drops;
        Pad(pad);
        Peak(2);
        Assert.Equal((BuildState.Building, isBig), (_box.Build, _box.IsBigBuild));
        LetGo(1); // Letting go of other pads does nothing.
        Peak(0.1);
        Assert.Equal(BuildState.Building, _box.Build);
        LetGo(pad);
        Peak(1);
        Assert.Equal((BuildState.Off, drops + 1), (_box.Build, _box.Drops));
    }

    [Theory]
    [InlineData(7, Twist.OctaveJumps)]
    [InlineData(8, Twist.Rolling)]
    public void AftershockPadsTurnOnlyTheirOwnOnAndOff(int pad, Twist twist)
    {
        SetUp();
        _box.ToggleLoop();
        Pad(pad);
        LetGo(pad);
        Peak(1);
        Assert.All(Enum.GetValues<Twist>(), each => Assert.Equal(each == twist, _box.IsOn(each)));
        Pad(pad);
        Peak(1);
        Assert.False(_box.IsOn(twist));
    }

    [Fact]
    public void TheStickPlaysTheFilterAndSquelchAndSpringsBack()
    {
        SetUp();
        (_box.FilterOpen, _box.Squelch) = (0.4f, 30);
        (float, float) Heard() => (_box.LeaningFilter, _box.LeaningSquelch);
        Bend(127);
        Assert.Equal((1, 30), Heard());
        Control(StickUp, 127);
        Assert.Equal((1, 100), Heard()); // Both at once, in a corner.
        Bend(0); // Straight across, without stopping in the middle.
        Assert.Equal((0, 100), Heard());
        Bend(32);
        Assert.InRange(_box.LeaningFilter, 0.15f, 0.25f); // Halfway.
        Assert.Equal((0.4f, 30), (_box.FilterOpen, _box.Squelch)); // The pattern is as it was.
        Bend(65); // Not quite the middle.
        Control(StickUp, 2);
        Assert.Equal((0.4f, 30), Heard());
    }

    [Fact]
    public void PushingTheStickDownTakesSquelchAway()
    {
        while (_controls.Step != SetupStep.StickDown) _controls.Skip();
        Control(2, 127);
        while (_controls.Step != SetupStep.Done) _controls.Skip();
        Assert.Equal(50, _box.LeaningSquelch); // Choosing it doesn't use it.
        Control(2, 126);
        Assert.InRange(_box.LeaningSquelch, 0, 1);
        Control(2, 0);
        Assert.Equal(50, _box.LeaningSquelch);
    }

    [Fact]
    public void SetupSaysWhenTheStickSendsTheSameAsAKnob()
    {
        while (_controls.Step != SetupStep.Filter) _controls.Skip();
        for (var knob = 1; knob <= 8; knob++) Knob(knob, 64);
        Assert.Null(_controls.Clash);
        Knob(1, 127); // Really the stick.
        Assert.Equal((SetupStep.StickUp, SetupStep.Filter), (_controls.Step, _controls.Clash!.Value));
        _controls.Skip();
        Assert.Null(_controls.Clash);
        Knob(1, 127);
        Control(99, 127); // One of its own.
        Assert.Equal(SetupStep.StickLeft, _controls.Step);
        Assert.Null(_controls.Clash);
    }

    [Fact]
    public void TheStickCanBeHeard()
    {
        SetUp();
        _box.Pattern = new() { FilterOpen = 0.8f };
        float Chord()
        {
            Peak(1);
            Note(60);
            return Peak(0.5);
        }
        var open = Chord();
        Bend(0);
        Assert.True(Chord() < 0.2 * open);
        Bend(64);
        Assert.Equal(open, Chord(), 0.01);
    }

    [Fact]
    public void EachKnobMovesOnlyItsOwnSetting()
    {
        SetUp();
        int[] Settings() => [(int)(_box.FilterOpen * 100), _box.LowCut, _box.Squelch, _box.Swing, _box.Pump, _box.Reverb, _box.Echo, _box.Bpm];
        for (var knob = 1; knob <= 8; knob++)
        {
            foreach (var (to, expected) in new[] { (0, new[] { 0, 0, 0, 50, 0, 0, 0, 100 }), (127, [100, 100, 100, 70, 100, 100, 100, 175]) })
            {
                var before = Settings();
                before[knob - 1] = expected[knob - 1];
                Knob(knob, to);
                Assert.Equal(before, Settings());
            }
        }
    }

    [Fact]
    public void AKnobNeverMakesItsSettingJump()
    {
        SetUp(knobsAt: 20); // The tempo is 124, which is nearer 41.
        var last = _box.Bpm;
        for (var value = 21; value <= 127; value++)
        {
            Knob(8, value);
            Assert.InRange(_box.Bpm, last, last + 1);
            last = _box.Bpm;
        }
        Assert.Equal(Groovebox.FastestBpm, last);
        for (var value = 126; value >= 0; value--)
        {
            Knob(8, value);
            Assert.InRange(_box.Bpm, last - 1, last);
            last = _box.Bpm;
        }
        Assert.Equal(Groovebox.SlowestBpm, last);
    }

    [Fact]
    public void AKnobCarriesOnFromWhereAnotherPatternHasItsSetting()
    {
        SetUp();
        Knob(5, 127);
        _box.Pattern = new() { Pump = 30 };
        Knob(5, 126);
        Assert.InRange(_box.Pump, 29, 30);
        Knob(5, 63);
        Assert.InRange(_box.Pump, 14, 16);
    }

    [Fact]
    public void AfterReachingAnEndAKnobMatchesItsSetting()
    {
        SetUp();
        Knob(6, 0);
        // One at a time, where rounding each to a whole percent would drift.
        for (var value = 1; value <= 100; value++) Knob(6, value);
        Assert.Equal((int)Math.Round(100 / 1.27), _box.Reverb);
    }

    [Fact]
    public void ASavedSetupIsReadyAtOnceButWaitsToHearWhereEachKnobIs()
    {
        SetUp();
        _controls = new(_box, _controls.Chosen);
        Assert.Equal(SetupStep.Done, _controls.Step);
        Knob(8, 100);
        Assert.Equal(Groovebox.DefaultBpm, _box.Bpm);
        Knob(8, 110);
        Assert.InRange(_box.Bpm, Groovebox.DefaultBpm + 1, Groovebox.FastestBpm - 1);
        Pad(1);
        Assert.True(_box.Pattern.IsMuted(Track.Kick));
        Bend(0);
        Assert.Equal(0, _box.LeaningFilter);
    }

    [Fact]
    public void OtherNotesPlayChordsEvenWithAPadsNumber()
    {
        SetUp();
        Note(FirstPad); // The first pad's number, but a key on another channel.
        Assert.Equal(FirstPad, _box.LastChord);
        Assert.False(_box.Pattern.IsMuted(Track.Kick));
        Assert.True(Peak(0.3) > 0.01);
    }

    [Fact]
    public void ChordFromTheKeyboardIsTheLastChord()
    {
        SetUp();
        Note(61);
        Assert.Equal(61, _box.LastChord);
        Pad(1); // A pad isn't a chord.
        Note(0); // A pattern can't hold this one.
        Assert.Equal(61, _box.LastChord);
    }

    [Fact]
    public void PatternChordsDoNotChangeTheLastChord()
    {
        _box.Pattern = StarterBeats.For(0);
        _box.PlayChord(61, 1);
        _box.ToggleLoop();
        Peak(2);
        Assert.Equal(61, _box.LastChord);
    }

    [Fact]
    public void StepsCanBeSkippedAndStartedAgain()
    {
        for (var i = 0; i < 30; i++) _controls.Skip();
        Assert.Equal(SetupStep.Done, _controls.Step);
        Pad(1);
        Assert.Equal(FirstPad, _box.LastChord); // A skipped pad plays a chord.
        Assert.False(_box.Pattern.IsMuted(Track.Kick));
        _controls.StartAgain();
        Assert.Equal(SetupStep.KickRow, _controls.Step);
    }

    [Fact]
    public void SettingUpAgainLetsGoOfTheEffects()
    {
        SetUp();
        _box.ToggleLoop();
        Pad(5);
        Bend(0);
        Assert.Equal(0, _box.LeaningFilter);
        Peak(2);
        Assert.Equal(BuildState.Building, _box.Build);
        _controls.StartAgain();
        Peak(1);
        Assert.Equal(BuildState.Off, _box.Build);
        Assert.Equal(_box.FilterOpen, _box.LeaningFilter);
    }

    [Fact]
    public void PitchBendIsReadAsOneControlRestingInTheMiddle()
    {
        Assert.Equal(new(MidiKind.Bend, 3, 0, 64), MidiMessage.Read(0x4000E2));
        Assert.Equal(new(MidiKind.Bend, 1, 0, 127), MidiMessage.Read(0x7F7FE0));
    }
}
