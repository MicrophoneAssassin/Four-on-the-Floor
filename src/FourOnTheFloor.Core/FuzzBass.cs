namespace FourOnTheFloor.Core;

/// <summary>
/// The raw side of French house: a saw and a square through a whistling filter, then pushed hard into fuzz, with a plain
/// low tone underneath. Each note opens the filter and shuts it again, which makes it say "wow".
/// One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class FuzzBass(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _speaker = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _wow = new(sampleRate, 0.022f); // Slow enough to hear it open.
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.035f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.002f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.012f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.1f * sampleRate));
    private float _phase;
    private float _step, _wantedStep;
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;

    /// <summary>The filter knob: 0 is a rumble, 1 is all fuzz.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples)
    {
        _wantedStep = 440 * MathF.Pow(2, (note - Down - 69) / 12f) / sampleRate;
        if (_left <= 0)
        {
            _step = _wantedStep;
            (_envelope, _accented) = (1, accented);
        }
        _left = samples;
    }

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (_left > 0)
        {
            _left--;
            _level += (1 - _level) * _opening;
        }
        else if (_level > 0)
        {
            _level -= _level * _closing;
            if (_level < 1e-4f)
            {
                _level = 0;
                _whistling.Reset();
                _speaker.Reset();
            }
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        var saw = ChordStab.Saw(_phase, _step);
        // Two saws half a turn apart make a square.
        var square = saw - ChordStab.Saw(_phase < 0.5f ? _phase + 0.5f : _phase - 0.5f, _step);
        var low = MathF.Sin(MathF.Tau * _phase);
        if ((_phase += _step) >= 1) _phase -= 1;

        _envelope *= _decay;
        var accent = _accent.Next(_accented ? 1 : 0);
        var cutoff = MathF.Min(10000, 80 * MathF.Pow(2, 5.6f * open + (1.5f + 0.8f * accent) * _wow.Next(_envelope)));
        var filtered = _whistling.Next(0.5f * saw + 0.4f * square, cutoff, (4 + 1.5f * accent) * squelch);
        // The fuzz comes up with the knob, or it would be bright even with the filter shut.
        // Uneven, so it growls as a real amplifier does instead of only getting squarer.
        var fuzz = MathF.Tanh(filtered * (0.8f + 2.4f * open + 0.8f * accent) + 0.25f) - 0.245f;
        // A speaker loses the top, and with it the fizz.
        fuzz = _speaker.Next(fuzz, 7000, 0.7f);
        return (0.27f * fuzz + 0.16f * low) * _level * (1 + 0.25f * accent);
    }
}
