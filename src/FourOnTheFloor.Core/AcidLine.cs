namespace FourOnTheFloor.Core;

/// <summary>
/// A bass line in the style of the TB-303: one saw, or a hollower square, through a steep, whistling filter that snaps shut on each note.
/// It plays one note at a time. A note that starts before the last has ended slides up or down to it instead of starting afresh.
/// </summary>
internal sealed class AcidLine(int sampleRate)
{
    /// <summary>It sounds two octaves below the note it's given, so the same keys that play chords play bass.</summary>
    private const int Down = 24;

    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _snap = new(sampleRate, 0.002f);
    private readonly float _sliding = Share(sampleRate, 0.022f);
    private readonly float _opening = Share(sampleRate, 0.002f);
    private readonly float _closing = Share(sampleRate, 0.008f);
    private readonly float _plainDecay = MathF.Exp(-1 / (0.16f * sampleRate));
    private readonly float _accentDecay = MathF.Exp(-1 / (0.09f * sampleRate));
    private float _phase;
    private float _step;
    private float _wantedStep;
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;
    private bool _square;

    /// <summary>The filter knob: 0 is dull, 1 is screaming.</summary>
    public float Open { get; set; } = 1;

    /// <param name="samples">How long the note is held.</param>
    public void Hit(Sound sound, int note, bool accented, int samples)
    {
        _wantedStep = 440 * MathF.Pow(2, (note - Down - 69) / 12f) / sampleRate;
        if (_left <= 0)
        {
            _step = _wantedStep;
            (_envelope, _accented) = (1, accented);
        }
        (_left, _square) = (samples, sound == Sound.SquareAcid);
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
                _steeper.Reset();
            }
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        var saw = ChordStab.Saw(_phase, _step);
        // Two saws half a turn apart make a square.
        if (_square) saw = 0.7f * (saw - ChordStab.Saw(_phase < 0.5f ? _phase + 0.5f : _phase - 0.5f, _step));
        _phase += _step;
        if (_phase >= 1) _phase -= 1;

        _envelope *= _accented ? _accentDecay : _plainDecay;
        var accent = _accent.Next(_accented ? 1 : 0);
        // In octaves, which is how a sweep is heard.
        var cutoff = MathF.Min(12000, 120 * MathF.Pow(2, 4.2f * open + (2.2f + accent) * _snap.Next(_envelope)));
        var low = _steeper.Next(_whistling.Next(saw, cutoff, (5 + 3 * accent) * squelch), cutoff, 0.7f);
        return MathF.Tanh(low * (1.2f + 0.5f * accent)) * _level * (0.4f + 0.14f * accent);
    }

    private static float Share(int sampleRate, float seconds) => 1 - MathF.Exp(-1 / (seconds * sampleRate));
}
