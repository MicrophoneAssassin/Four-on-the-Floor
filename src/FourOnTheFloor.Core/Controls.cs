namespace FourOnTheFloor.Core;

public enum SetupStep { Kick, Loop, KickRow, ClapRow, OpenHatRow, ClosedHatRow, Filter, Done }

/// <summary>
/// Learns which pads and knob to use by asking for each in turn, then plays the groovebox from them.
/// Call it from one thread at a time.
/// </summary>
public sealed class Controls(Groovebox box)
{
    /// <summary>The pad or knob chosen in each step, or null if it was skipped.</summary>
    private readonly MidiMessage?[] _chosen = new MidiMessage?[(int)SetupStep.Done];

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
        Step = SetupStep.Kick;
    }

    public void Handle(MidiMessage message)
    {
        var job = JobOf(message);
        var isNew = job is null && Learn(message);
        if (isNew) job = JobOf(message);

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

    /// <summary>Takes the control for the current step, if it's the kind being asked for.</summary>
    private bool Learn(MidiMessage message)
    {
        if (Step == SetupStep.Done) return false;
        if (message.Kind != (Step == SetupStep.Filter ? MidiKind.Control : MidiKind.NoteOn)) return false;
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
