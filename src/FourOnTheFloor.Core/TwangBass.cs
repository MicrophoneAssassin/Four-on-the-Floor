namespace FourOnTheFloor.Core;

/// <summary>
/// The riff of big beat: a picked bass string with a driven guitar an octave above it, through a wah pedal that opens and shuts on
/// each note. An accent digs in: more guitar and a wider wah. One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class TwangBass(int sampleRate)
{
    private readonly BassNote _note = new(sampleRate, slide: 0.028f, open: 0.0015f, close: 0.015f, decay: 0.13f);
    private readonly StateVariableFilter _wah = new(sampleRate);
    private readonly StateVariableFilter _speaker = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _foot = new(sampleRate, 0.012f); // The wah pedal, quick but not instant.
    private float _string, _first = 0.37f, _second = 0.71f; // The guitar is two strings, slightly apart.

    /// <summary>The filter knob: 0 is a thud through a wall, 1 is the amplifier in the room.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples) => _note.Hit(note, accented, samples);

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (!_note.Next())
        {
            _wah.Reset();
            _speaker.Reset();
            return 0;
        }

        // Picked near its end: taking away the same wave a little later thins out some notes, which is the twang.
        var picked = _string + 0.18f;
        if (picked >= 1) picked -= 1;
        var bass = ChordStab.Saw(_string, _note.Step) - 0.8f * ChordStab.Saw(picked, _note.Step);
        var low = -MathF.Sin(MathF.Tau * _string); // Upside down, as a saw's own low tone is, so they add up.
        var (lower, higher) = (_note.Step * 1.994f, _note.Step * 2.007f);
        var guitar = ChordStab.Saw(_first, lower) + ChordStab.Saw(_second, higher);
        if ((_string += _note.Step) >= 1) _string -= 1;
        if ((_first += lower) >= 1) _first -= 1;
        if ((_second += higher) >= 1) _second -= 1;

        var accent = _accent.Next(_note.Accented ? 1 : 0);
        var pushed = MathF.Tanh(0.9f * bass + (0.35f + 0.4f * accent) * guitar);
        var cutoff = MathF.Min(11000, 85 * MathF.Pow(2, 5.7f * open + (1.1f + 0.9f * accent) * _foot.Next(_note.Envelope)));
        var under = _wah.Next(pushed, cutoff, (2.6f + 1.2f * accent) * squelch);
        // The band around the cutoff is what makes a wah talk.
        var amplified = MathF.Tanh((1.1f + 1.2f * open) * (0.8f * under + 0.45f * _wah.Band));
        return (0.3f * _speaker.Next(amplified, 8000, 0.7f) + 0.17f * low) * _note.Level * (1 + 0.2f * accent);
    }
}
