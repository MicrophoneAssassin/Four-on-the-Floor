namespace FourOnTheFloor.Core;

/// <summary>What each pad, knob and push of the stick does, in the order setup asks for them: the order they're in on the MPK Mini.</summary>
public enum SetupStep
{
    KickRow, ClapRow, OpenHatRow, ClosedHatRow, Build, BigDrop, OctaveJumps, Rolling,
    Filter, LowCut, Squelch, Swing, Pump, Reverb, Echo, Bpm,
    StickUp, StickDown, StickLeft, StickRight,
    Done,
}

public static class SetupSteps
{
    public static bool IsPad(this SetupStep step) => step <= SetupStep.Rolling;

    public static bool IsKnob(this SetupStep step) => step is >= SetupStep.Filter and <= SetupStep.Bpm;

    /// <summary>Its place among the pads or the knobs, from 1.</summary>
    public static int Number(this SetupStep step) => step - (step.IsPad() ? SetupStep.KickRow : step.IsKnob() ? SetupStep.Filter : SetupStep.StickUp) + 1;
}

/// <summary>The pad, knob or push of the stick chosen for a step.</summary>
/// <param name="Low">For a stick that sends pitch bend: whether it's pushed towards 0. Both ways send the same message.</param>
public readonly record struct ChosenControl(MidiKind Kind, int Channel, int Number, bool Low = false)
{
    public bool Matches(MidiMessage message) => (Kind, Channel, Number) == (message.Kind, message.Channel, message.Number);
}

/// <summary>
/// Learns the pads, knobs and stick by asking for each in turn, then plays the groovebox from them.
/// Call it from one thread at a time.
/// </summary>
public sealed class Controls
{
    private readonly Groovebox _box;

    /// <summary>What was chosen in each step, or null if it was skipped.</summary>
    private readonly ChosenControl?[] _chosen = new ChosenControl?[(int)SetupStep.Done];

    // How far the stick is pushed each way, from 0 to 1.
    private readonly float[] _pushed = new float[(int)SetupStep.Done];

    // Where each knob was last heard to be, or -1.
    private readonly int[] _turned = new int[(int)SetupStep.Done];

    // What each knob last set, as asked for and as it came out: most settings are whole numbers, which would lose small turns.
    private readonly (double Asked, double Got)[] _set = new (double, double)[(int)SetupStep.Done];

    /// <param name="chosen">From an earlier <see cref="Chosen"/>, so there's no need to ask. Left out, it asks.</param>
    public Controls(Groovebox box, IReadOnlyDictionary<SetupStep, ChosenControl>? chosen = null)
    {
        _box = box;
        Array.Fill(_turned, -1);
        if (chosen is null) return;
        foreach (var (step, control) in chosen) _chosen[(int)step] = control;
        Step = SetupStep.Done;
    }

    /// <summary>What is being asked for now.</summary>
    public SetupStep Step { get; private set; }

    /// <summary>
    /// The knob that sent the latest message while setup was asking for the stick, or null. If it was really the stick, the two
    /// send the same message, as they do on an MPK Mini as it comes, and nothing here can tell them apart.
    /// </summary>
    public SetupStep? Clash { get; private set; }

    /// <summary>What was chosen in each step that wasn't skipped.</summary>
    public IReadOnlyDictionary<SetupStep, ChosenControl> Chosen =>
        _chosen.Index().Where(each => each.Item is not null).ToDictionary(each => (SetupStep)each.Index, each => each.Item!.Value);

    /// <summary>Leaves the current step without a control.</summary>
    public void Skip()
    {
        if (Step != SetupStep.Done) Step++;
        Clash = null;
    }

    public void StartAgain()
    {
        Array.Clear(_chosen);
        Array.Clear(_pushed);
        Array.Fill(_turned, -1);
        // Whatever was holding an effect may not be heard from again.
        foreach (var step in Enum.GetValues<SetupStep>()) Hold(step, false);
        _box.Lean(0, 0);
        Step = SetupStep.KickRow;
        Clash = null;
    }

    public void Handle(MidiMessage message)
    {
        // Nothing plays until setup is done, so choosing a control never also uses it.
        if (Step != SetupStep.Done)
        {
            Learn(message);
            return;
        }

        switch (message.Kind)
        {
            case MidiKind.NoteOn:
                Press(JobOf(message), message);
                break;
            case MidiKind.NoteOff:
                // Only what is held cares about being let go.
                if (JobOf(message with { Kind = MidiKind.NoteOn }) is { } let) Hold(let, false);
                break;
            case MidiKind.Control or MidiKind.Bend:
                if (JobOf(message) is { } job && job.IsKnob()) Turn(job, message.Value);
                else Push(message);
                break;
        }
    }

    private void Press(SetupStep? job, MidiMessage message)
    {
        switch (job)
        {
            case null: _box.PlayChord(message.Number, message.Value / 127f); break;
            case SetupStep.OctaveJumps: _box.Aftershock(Twist.OctaveJumps); break;
            case SetupStep.Rolling: _box.Aftershock(Twist.Rolling); break;
            case SetupStep.KickRow: _box.Pattern.ToggleMute(Track.Kick); break;
            case SetupStep.ClapRow: _box.Pattern.ToggleMute(Track.Clap); break;
            case SetupStep.OpenHatRow: _box.Pattern.ToggleMute(Track.OpenHat); break;
            case SetupStep.ClosedHatRow: _box.Pattern.ToggleMute(Track.ClosedHat); break;
            default: Hold(job.Value, true); break;
        }
    }

    /// <summary>Presses or lets go of what a step holds. Does nothing for the others.</summary>
    private void Hold(SetupStep job, bool down)
    {
        switch (job)
        {
            case SetupStep.Build: _box.HoldBuild(Hand.Midi, down); break;
            case SetupStep.BigDrop: _box.HoldBigBuild(Hand.Midi, down); break;
        }
    }

    /// <summary>Moves the sound around the squelch pad with the stick, which springs back to where the settings are.</summary>
    private void Push(MidiMessage message)
    {
        var moved = false;
        // Pitch bend is for two ways of pushing the stick, and going straight from one to the other changes both.
        for (var way = SetupStep.StickUp; way <= SetupStep.StickRight; way++)
        {
            if (_chosen[(int)way] is not { } control || !control.Matches(message)) continue;
            _pushed[(int)way] = HowFar(message, control.Low);
            moved = true;
        }
        if (moved) _box.Lean(Way(SetupStep.StickRight) - Way(SetupStep.StickLeft), Way(SetupStep.StickUp) - Way(SetupStep.StickDown));

        float Way(SetupStep way) => _pushed[(int)way];
    }

    /// <summary>How far the stick is pushed, from 0 to 1.</summary>
    private static float HowFar(MidiMessage message, bool low)
    {
        const float Loose = 0.04f; // A stick doesn't always come back to exactly the middle.
        var far = message.Kind == MidiKind.Control ? message.Value / 127f : low ? (64 - message.Value) / 64f : (message.Value - 64) / 63f;
        return Math.Clamp((far - Loose) / (1 - Loose), 0, 1);
    }

    /// <summary>
    /// Moves a setting with a knob. The knob is rarely where the setting is, because each pattern has its own, and jumping
    /// there would be heard. So the setting moves by the same share of what's left in that direction. They reach either end
    /// together, and after that they match.
    /// </summary>
    private void Turn(SetupStep knob, int to)
    {
        var from = _turned[(int)knob];
        _turned[(int)knob] = to;
        var (asked, got) = _set[(int)knob];
        var now = Read(knob);
        if (now == got) now = asked; // Nothing else has changed it since.
        if (to is 0 or 127) now = to / 127;
        else if (from < 0 || from == to) return; // The first turn only shows where the knob is.
        else if (to > from) now += (1 - now) * (to - from) / (127 - from);
        else now *= (double)to / from;
        Write(knob, now);
        _set[(int)knob] = (now, Read(knob));
    }

    /// <summary>The setting a knob changes, from 0 to 1.</summary>
    private double Read(SetupStep knob) => knob switch
    {
        SetupStep.Filter => _box.FilterOpen,
        SetupStep.LowCut => _box.LowCut / 100.0,
        SetupStep.Squelch => _box.Squelch / 100.0,
        SetupStep.Swing => (_box.Swing - Groovebox.Straight) / (double)(Groovebox.MostSwing - Groovebox.Straight),
        SetupStep.Pump => _box.Pump / 100.0,
        SetupStep.Reverb => _box.Reverb / 100.0,
        SetupStep.Echo => _box.Echo / 100.0,
        _ => (_box.Bpm - Groovebox.SlowestBpm) / (double)(Groovebox.FastestBpm - Groovebox.SlowestBpm),
    };

    private void Write(SetupStep knob, double share)
    {
        switch (knob)
        {
            case SetupStep.Filter: _box.FilterOpen = (float)share; break;
            case SetupStep.LowCut: _box.LowCut = Between(0, 100); break;
            case SetupStep.Squelch: _box.Squelch = Between(0, 100); break;
            case SetupStep.Swing: _box.Swing = Between(Groovebox.Straight, Groovebox.MostSwing); break;
            case SetupStep.Pump: _box.Pump = Between(0, 100); break;
            case SetupStep.Reverb: _box.Reverb = Between(0, 100); break;
            case SetupStep.Echo: _box.Echo = Between(0, 100); break;
            case SetupStep.Bpm: _box.Bpm = Between(Groovebox.SlowestBpm, Groovebox.FastestBpm); break;
        }

        int Between(int least, int most) => (int)Math.Round(least + share * (most - least));
    }

    /// <summary>Takes the control for the current step, if it's the kind being asked for and isn't taken.</summary>
    private void Learn(MidiMessage message)
    {
        var low = message.Kind == MidiKind.Bend && message.Value < 64;
        var control = new ChosenControl(message.Kind, message.Channel, message.Number, low);
        // Knobs already chosen are still followed, so it's known where they are when setup ends.
        if (JobOf(message) is { } job && job.IsKnob())
        {
            _turned[(int)job] = message.Value;
            if (Step >= SetupStep.StickUp) Clash = job;
        }
        if (_chosen.Contains(control)) return;
        var fits = Step.IsPad() ? message.Kind == MidiKind.NoteOn
            : Step.IsKnob() ? message.Kind == MidiKind.Control
            // Well over, so a nudge sideways on the way up isn't taken for it.
            : message.Kind is MidiKind.Control or MidiKind.Bend && HowFar(message, low) >= 0.75;
        if (!fits) return;
        if (Step.IsKnob()) _turned[(int)Step] = message.Value;
        // So you can tell the pad was heard without looking.
        if (Step.IsPad()) _box.HitKick(message.Value / 127f);
        _chosen[(int)Step++] = control;
        Clash = null;
    }

    /// <summary>What this pad or knob was chosen for, if anything.</summary>
    private SetupStep? JobOf(MidiMessage message)
    {
        for (var i = 0; i < _chosen.Length; i++)
            if (_chosen[i]?.Matches(message) == true) return (SetupStep)i;
        return null;
    }
}
