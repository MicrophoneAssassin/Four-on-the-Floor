using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public class ControlsTests
{
    private const int Rate = 48000;

    private readonly Groovebox _box = new(Rate);
    private readonly Controls _controls;

    public ControlsTests() => _controls = new(_box);

    private void Note(int number, int channel = 1) => _controls.Handle(new(MidiKind.NoteOn, channel, number, 127));

    private void Knob(int number, int value) => _controls.Handle(new(MidiKind.Control, 1, number, value));

    private float Peak(double seconds)
    {
        var sound = new float[(int)(Rate * seconds)];
        _box.Read(sound, 1);
        return sound.Max(Math.Abs);
    }

    private void SetUp()
    {
        Note(36, 10);
        Note(37, 10);
        for (var pad = 38; pad <= 41; pad++) Note(pad, 10);
        Knob(5, 127);
        Note(42, 10); // Build-up.
        Note(43, 10); // Stutter.
        Note(37, 10); // The loop pad started the loop, so stop it.
        Peak(1);
    }

    [Fact]
    public void AsksForEachControlInTurn()
    {
        Assert.Equal(SetupStep.Kick, _controls.Step);
        Knob(5, 1);
        Assert.Equal(SetupStep.Kick, _controls.Step);
        Note(36);
        Assert.Equal(SetupStep.Loop, _controls.Step);
        Note(36);
        Assert.Equal(SetupStep.Loop, _controls.Step);
        Note(37);
        Assert.Equal(SetupStep.KickRow, _controls.Step);
        Note(36);
        Note(37);
        Assert.Equal(SetupStep.KickRow, _controls.Step); // Those pads are taken.
        Note(38);
        Assert.Equal(SetupStep.ClapRow, _controls.Step);
        Note(39);
        Assert.Equal(SetupStep.OpenHatRow, _controls.Step);
        Note(40);
        Assert.Equal(SetupStep.ClosedHatRow, _controls.Step);
        Note(41);
        Assert.Equal(SetupStep.Filter, _controls.Step);
        Note(60);
        Assert.Equal(SetupStep.Filter, _controls.Step);
        Knob(5, 1);
        Assert.Equal(SetupStep.Build, _controls.Step);
        Knob(5, 127); // The filter's knob is taken.
        Note(36);
        Knob(1, 20); // Not pushed up.
        Assert.Equal(SetupStep.Build, _controls.Step);
        Knob(1, 80);
        Assert.Equal(SetupStep.Stutter, _controls.Step);
        Note(42);
        Assert.Equal(SetupStep.Done, _controls.Step);
    }

    [Fact]
    public void KickPadPlaysOneKick()
    {
        SetUp();
        Note(36, 10);
        Assert.True(Peak(0.3) > 0.3);
        Peak(0.4);
        Assert.True(Peak(1) < 0.001);
    }

    [Fact]
    public void LoopPadStartsAndStopsTheLoop()
    {
        SetUp();
        Note(37, 10);
        Peak(1);
        Assert.True(Peak(1) > 0.3);
        Note(37, 10);
        Peak(1);
        Assert.True(Peak(1) < 0.001);
    }

    [Theory]
    [InlineData(38, Track.Kick)]
    [InlineData(39, Track.Clap)]
    [InlineData(40, Track.OpenHat)]
    [InlineData(41, Track.ClosedHat)]
    public void RowPadsTurnOnlyTheirRowOffAndOn(int pad, Track row)
    {
        SetUp();
        Assert.All(Enum.GetValues<Track>(), track => Assert.False(_box.Pattern.IsMuted(track))); // Setup leaves them on.
        var chord = _box.LastChord;
        Note(pad, 10);
        Assert.All(Enum.GetValues<Track>(), track => Assert.Equal(track == row, _box.Pattern.IsMuted(track)));
        Note(pad, 10);
        Assert.False(_box.Pattern.IsMuted(row));
        Assert.Equal(chord, _box.LastChord);
    }

    [Fact]
    public void ASkippedRowPadPlaysAChord()
    {
        for (var i = 0; i < 7 + 2; i++) _controls.Skip();
        Note(38, 10);
        Assert.Equal(38, _box.LastChord);
        Assert.False(_box.Pattern.IsMuted(Track.Kick));
    }

    private void Release(int number) => _controls.Handle(new(MidiKind.NoteOff, 10, number, 0));

    [Fact]
    public void EffectPadsHoldWhilePressed()
    {
        SetUp();
        Release(42);
        Release(43);
        Peak(0.1);
        Assert.Equal((BuildState.Off, false), (_box.Build, _box.Stuttering)); // Setup doesn't use them.

        Note(43, 10);
        Peak(1);
        Assert.True(_box.Stuttering);
        Release(43);
        Peak(1);
        Assert.False(_box.Stuttering);

        Note(42, 10);
        Peak(1);
        Assert.Equal(BuildState.Building, _box.Build);
        var chord = _box.LastChord;
        Release(42);
        Release(36); // Letting go of other pads does nothing.
        Peak(0.1);
        Assert.Equal(BuildState.Off, _box.Build); // Stopped, so it drops at once.
        Assert.Equal(chord, _box.LastChord);
    }

    [Fact]
    public void AStickChosenForTheBuildUpCountsOnceEachPush()
    {
        for (var i = 0; i < 7; i++) _controls.Skip();
        Knob(1, 70); // Chosen on the way up.
        Knob(1, 127);
        Knob(1, 0);
        Peak(0.1);
        Assert.Equal(BuildState.Off, _box.Build);

        foreach (var value in new[] { 30, 66, 100, 127, 90, 50 }) Knob(1, value);
        Peak(1);
        Assert.Equal(BuildState.Building, _box.Build);
        Knob(1, 0);
        Peak(0.1);
        Assert.Equal(BuildState.Off, _box.Build);
    }

    [Fact]
    public void SettingUpAgainLetsGoOfTheEffects()
    {
        SetUp();
        Note(43, 10);
        Peak(0.5);
        _controls.StartAgain();
        Peak(1);
        Assert.False(_box.Stuttering);
    }

    [Fact]
    public void OtherNotesPlayChordsEvenWithAPadsNumber()
    {
        SetUp();
        Note(36, 1); // The kick's number, but a key on another channel.
        Peak(0.7);
        Assert.True(Peak(0.1) > 0.0001); // Chords outlast the kick.
    }

    [Fact]
    public void ChordFromTheKeyboardIsTheLastChord()
    {
        SetUp();
        Note(61);
        Assert.Equal(61, _box.LastChord);
        Note(36, 10); // The kick pad isn't a chord.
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
    public void OnlyTheChosenKnobMovesTheFilter()
    {
        SetUp();
        float Chord()
        {
            Peak(1);
            Note(60);
            return Peak(0.5);
        }
        var open = Chord();
        Knob(6, 0);
        Assert.Equal(open, Chord(), 0.001);
        Knob(5, 0);
        Assert.True(Chord() < 0.2 * open);
    }

    [Fact]
    public void StepsCanBeSkippedAndStartedAgain()
    {
        for (var i = 0; i < 10; i++) _controls.Skip();
        Assert.Equal(SetupStep.Done, _controls.Step);
        _controls.StartAgain();
        Assert.Equal(SetupStep.Kick, _controls.Step);
    }
}
