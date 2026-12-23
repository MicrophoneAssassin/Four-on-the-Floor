namespace FourOnTheFloor.Core;

public enum MidiKind { NoteOn, NoteOff, Control, Other }

/// <summary>One message from the keyboard.</summary>
/// <param name="Channel">1 to 16.</param>
/// <param name="Number">Which key, pad or knob.</param>
/// <param name="Value">How hard or how far, 0 to 127.</param>
public readonly record struct MidiMessage(MidiKind Kind, int Channel, int Number, int Value)
{
    /// <param name="raw">Status in the lowest byte, then the two data bytes.</param>
    public static MidiMessage Read(int raw)
    {
        var (number, value) = ((raw >> 8) & 0x7F, (raw >> 16) & 0x7F);
        var kind = (raw & 0xF0) switch
        {
            0x90 => value > 0 ? MidiKind.NoteOn : MidiKind.NoteOff, // Many keyboards let go with a "note on" at 0.
            0x80 => MidiKind.NoteOff,
            0xB0 => MidiKind.Control,
            _ => MidiKind.Other,
        };
        return new(kind, (raw & 0x0F) + 1, number, value);
    }

    /// <summary>True if it's the same key, pad or knob.</summary>
    public bool IsSameControl(MidiMessage other) => (Kind, Channel, Number) == (other.Kind, other.Channel, other.Number);
}
