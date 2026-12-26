namespace FourOnTheFloor.Core;

/// <summary>
/// The raw side of French house: a saw and a square through a whistling filter, then pushed hard into fuzz, with a plain
/// low tone underneath. Each note opens the filter and shuts it again, which makes it say "wow".
/// One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class FuzzBass(int sampleRate)
{
    private readonly BassNote _note = new(sampleRate, slide: 0.035f, open: 0.002f, close: 0.012f, decay: 0.1f);
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _speaker = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _wow = new(sampleRate, 0.022f); // Slow enough to hear it open.
    private float _phase;

    /// <summary>The filter knob: 0 is a rumble, 1 is all fuzz.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples) => _note.Hit(note, accented, samples);

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (!_note.Next())
        {
            _whistling.Reset();
            _speaker.Reset();
            return 0;
        }

        var saw = ChordStab.Saw(_phase, _note.Step);
        // Two saws half a turn apart make a square.
        var square = saw - ChordStab.Saw(_phase < 0.5f ? _phase + 0.5f : _phase - 0.5f, _note.Step);
        var low = MathF.Sin(MathF.Tau * _phase);
        if ((_phase += _note.Step) >= 1) _phase -= 1;

        var accent = _accent.Next(_note.Accented ? 1 : 0);
        var cutoff = MathF.Min(10000, 80 * MathF.Pow(2, 5.6f * open + (1.5f + 0.8f * accent) * _wow.Next(_note.Envelope)));
        var filtered = _whistling.Next(0.5f * saw + 0.4f * square, cutoff, (4 + 1.5f * accent) * squelch);
        // The fuzz comes up with the knob, or it would be bright even with the filter shut.
        // Uneven, so it growls as a real amplifier does instead of only getting squarer.
        var fuzz = MathF.Tanh(filtered * (0.8f + 2.4f * open + 0.8f * accent) + 0.25f) - 0.245f;
        // A speaker loses the top, and with it the fizz.
        fuzz = _speaker.Next(fuzz, 7000, 0.7f);
        return (0.27f * fuzz + 0.16f * low) * _note.Level * (1 + 0.25f * accent);
    }
}
