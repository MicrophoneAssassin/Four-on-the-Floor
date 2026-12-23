namespace FourOnTheFloor.Core;

public enum SetupStep { Kick, Loop, Filter, Done }

/// <summary>
/// Learns which pads and knob to use by asking for each in turn, then plays the groovebox from them.
/// Call it from one thread at a time.
/// </summary>
public sealed class Controls(Groovebox box)
{
    private MidiMessage? _kick;
    private MidiMessage? _loop;
    private MidiMessage? _filter;

    /// <summary>What is being asked for now.</summary>
    public SetupStep Step { get; private set; }

    /// <summary>Leaves the current step without a control.</summary>
    public void Skip()
    {
        if (Step != SetupStep.Done) Step++;
    }

    public void StartAgain() => (_kick, _loop, _filter, Step) = (null, null, null, SetupStep.Kick);

    public void Handle(MidiMessage message)
    {
        Learn(message);

        var amount = message.Value / 127f;
        if (message.Kind == MidiKind.Control)
        {
            if (Is(_filter, message)) box.SetFilter(amount);
        }
        else if (message.Kind == MidiKind.NoteOn)
        {
            if (Is(_kick, message)) box.HitKick(amount);
            else if (Is(_loop, message)) box.ToggleLoop();
            else if (Step == SetupStep.Done) box.PlayChord(message.Number, amount);
        }
    }

    private void Learn(MidiMessage message)
    {
        switch (Step)
        {
            case SetupStep.Kick when message.Kind == MidiKind.NoteOn:
                _kick = message;
                break;
            // Hitting the kick pad again is just playing it.
            case SetupStep.Loop when message.Kind == MidiKind.NoteOn && !Is(_kick, message):
                _loop = message;
                break;
            case SetupStep.Filter when message.Kind == MidiKind.Control:
                _filter = message;
                break;
            default:
                return;
        }
        Step++;
    }

    private static bool Is(MidiMessage? control, MidiMessage message) => control?.IsSameControl(message) == true;
}
