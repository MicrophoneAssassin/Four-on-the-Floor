namespace FourOnTheFloor.Core;

/// <summary>
/// The speed garage side of 90s house: two hollow tones slightly out of tune, whose shape keeps moving, so they churn against
/// each other over a plain low tone that skips the filter. An accent swoops down into its note from an octave above.
/// One note at a time, and it slides like <see cref="AcidLine"/>, but slower.
/// </summary>
internal sealed class WarpBass(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _snap = new(sampleRate, 0.004f);
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.06f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.003f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.02f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.15f * sampleRate));
    private readonly float _swooping = MathF.Exp(-1 / (0.045f * sampleRate));
    private float _first, _second, _low;
    private float _turn; // Where the slow change of shape has got to.
    private float _step, _wantedStep;
    private float _swoop; // How far above the note it still is, in octaves.
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;

    /// <summary>The filter knob: 0 leaves only the low tone, 1 is the whole churn.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples)
    {
        _wantedStep = 440 * MathF.Pow(2, (note - Down - 69) / 12f) / sampleRate;
        if (_left <= 0)
        {
            _step = _wantedStep;
            (_envelope, _accented, _swoop) = (1, accented, accented ? 1 : 0);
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
                _steeper.Reset();
            }
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        var step = _swoop > 0 ? _step * MathF.Pow(2, _swoop) : _step;
        if ((_swoop *= _swooping) < 1e-3f) _swoop = 0;
        var (up, down) = (step * 1.006f, step * 0.994f);
        var turn = MathF.Sin(MathF.Tau * _turn);
        if ((_turn += 0.4f / sampleRate) >= 1) _turn -= 1;
        // They move in opposite directions, so there's always one that's thin and one that's full.
        var churn = Pulse(_first, up, 0.32f + 0.18f * turn) + Pulse(_second, down, 0.32f - 0.18f * turn);
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_first += up) >= 1) _first -= 1;
        if ((_second += down) >= 1) _second -= 1;
        if ((_low += step) >= 1) _low -= 1;

        _envelope *= _decay;
        var accent = _accent.Next(_accented ? 1 : 0);
        var cutoff = MathF.Min(11000, 75 * MathF.Pow(2, 5.6f * open + (0.7f + 1.5f * accent) * _snap.Next(_envelope)));
        var filtered = _steeper.Next(_whistling.Next(churn, cutoff, (3 + 3.5f * accent) * squelch), cutoff, 0.7f);
        return (0.27f * MathF.Tanh(1.1f * filtered) + 0.2f * low) * _level * (1 + 0.2f * accent);
    }

    /// <summary>A square wave that's only up for part of each turn: two saws that far apart.</summary>
    private static float Pulse(float phase, float step, float width) =>
        ChordStab.Saw(phase, step) - ChordStab.Saw(phase + width < 1 ? phase + width : phase + width - 1, step);
}
