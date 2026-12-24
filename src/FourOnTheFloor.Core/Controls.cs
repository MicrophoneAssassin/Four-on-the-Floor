namespace FourOnTheFloor.Core;

public enum SetupStep { Kick, Loop, KickRow, ClapRow, OpenHatRow, ClosedHatRow, Filter, Build, Stutter, Done }

/// <summary>
/// Learns which pads and knob to use by asking for each in turn, then plays the groovebox from them.
/// Call it from one thread at a time.
/// </summary>
public sealed class Controls(Groovebox box)
{
    /// <summary>The pad or knob chosen in each step, or null if it was skipped.</summary>
    private readonly MidiMessage?[] _chosen = new MidiMessage?[(int)SetupStep.Done];

    // Which knobs or sticks chosen for an effect are pushed far enough to count as held.
    private readonly bool[] _pushed = new bool[(int)SetupStep.Done];

    /// <summary>What is being asked for now.</summary>
    public SetupStep Step { get; private set; }

    /// <summary>Leaves the current step without a control.</summary>
    public void Skip()
    {
        if (Step != SetupStep.Done) Step++;
    }

    public void StartAgain()
    {
        Array.Clear(_chosen);
        Array.Clear(_pushed);
        // Whatever was holding an effect may not be heard from again.
        box.HoldBuild(Hand.Midi, false);
        box.HoldStutter(Hand.Midi, false);
        Step = SetupStep.Kick;
    }

    public void Handle(MidiMessage message)
    {
        // Letting go of a pad counts for the effects, which are held. Nothing else cares.
        if (message.Kind == MidiKind.NoteOff)
        {
            var let = JobOf(message with { Kind = MidiKind.NoteOn });
            if (let is SetupStep.Build or SetupStep.Stutter) Hold(let.Value, false);
            return;
        }

        var job = JobOf(message);
        var isNew = job is null && Learn(message);
        if (isNew) job = JobOf(message);

        if (job is SetupStep.Build or SetupStep.Stutter)
        {
            var effect = job.Value;
            if (message.Kind == MidiKind.Control)
            {
                // A stick or knob sends many values on the way, so only crossing the line counts.
                var pushed = message.Value >= (_pushed[(int)effect] ? 32 : 64);
                if (pushed == _pushed[(int)effect]) return;
                _pushed[(int)effect] = pushed;
                if (!isNew) Hold(effect, pushed);
            }
            else if (!isNew)
            {
                Hold(effect, true);
            }
            return;
        }

        var amount = message.Value / 127f;
        switch (job)
        {
            case SetupStep.Kick: box.HitKick(amount); break;
            case SetupStep.Loop: box.ToggleLoop(); break;
            case SetupStep.Filter: box.FilterOpen = amount; break;
            // Choosing a pad doesn't use it, or setup would end with every row off.
            case SetupStep.KickRow when !isNew: box.Pattern.ToggleMute(Track.Kick); break;
            case SetupStep.ClapRow when !isNew: box.Pattern.ToggleMute(Track.Clap); break;
            case SetupStep.OpenHatRow when !isNew: box.Pattern.ToggleMute(Track.OpenHat); break;
            case SetupStep.ClosedHatRow when !isNew: box.Pattern.ToggleMute(Track.ClosedHat); break;
            case null when Step == SetupStep.Done && message.Kind == MidiKind.NoteOn:
                box.PlayChord(message.Number, amount);
                break;
        }
    }

    private void Hold(SetupStep effect, bool down)
    {
        if (effect == SetupStep.Build) box.HoldBuild(Hand.Midi, down);
        else box.HoldStutter(Hand.Midi, down);
    }

    /// <summary>Takes the control for the current step, if it's the kind being asked for.</summary>
    private bool Learn(MidiMessage message)
    {
        if (Step == SetupStep.Done) return false;
        var fits = Step switch
        {
            SetupStep.Filter => message.Kind == MidiKind.Control,
            // A pad, or a stick or knob pushed up.
            SetupStep.Build or SetupStep.Stutter => message.Kind == MidiKind.NoteOn || message is { Kind: MidiKind.Control, Value: >= 64 },
            _ => message.Kind == MidiKind.NoteOn,
        };
        if (!fits) return false;
        _chosen[(int)Step++] = message;
        return true;
    }

    /// <summary>What this pad or knob was chosen for, if anything.</summary>
    private SetupStep? JobOf(MidiMessage message)
    {
        for (var i = 0; i < _chosen.Length; i++)
            if (_chosen[i]?.IsSameControl(message) == true) return (SetupStep)i;
        return null;
    }
}
