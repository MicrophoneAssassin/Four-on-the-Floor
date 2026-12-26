namespace FourOnTheFloor.Core;

/// <summary>
/// A tech house bass: two saws slightly out of tune, which growl through the filter, over a plain low tone that skips it,
/// so the weight stays however far the knob is shut. It plays one note at a time, and slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class RollingBass(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _snap = new(sampleRate, 0.003f);
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.03f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.003f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.012f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.12f * sampleRate));
    private float _first, _second, _low;
    private float _step, _wantedStep;
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;

    /// <summary>The filter knob: 0 leaves only the low tone, 1 is all growl.</summary>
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
                _steeper.Reset();
            }
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        var (up, down) = (_step * 1.007f, _step * 0.993f);
        var saws = ChordStab.Saw(_first, up) + ChordStab.Saw(_second, down);
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_first += up) >= 1) _first -= 1;
        if ((_second += down) >= 1) _second -= 1;
        if ((_low += _step) >= 1) _low -= 1;

        _envelope *= _decay;
        var accent = _accent.Next(_accented ? 1 : 0);
        var cutoff = MathF.Min(12000, 70 * MathF.Pow(2, 5.5f * open + (1.2f + accent) * _snap.Next(_envelope)));
        var growl = MathF.Tanh(_steeper.Next(_whistling.Next(saws, cutoff, (3 + accent) * squelch), cutoff, 0.7f));
        return (0.24f * growl + 0.2f * low) * _level * (1 + 0.3f * accent);
    }
}
