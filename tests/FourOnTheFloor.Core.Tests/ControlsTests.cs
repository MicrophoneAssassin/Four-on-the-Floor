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
        Knob(5, 127);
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
        Assert.Equal(SetupStep.Filter, _controls.Step);
        Note(60);
        Assert.Equal(SetupStep.Filter, _controls.Step);
        Knob(5, 1);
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
        _box.Pattern = Pattern.House();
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
        for (var i = 0; i < 4; i++) _controls.Skip();
        Assert.Equal(SetupStep.Done, _controls.Step);
        _controls.StartAgain();
        Assert.Equal(SetupStep.Kick, _controls.Step);
    }
}
