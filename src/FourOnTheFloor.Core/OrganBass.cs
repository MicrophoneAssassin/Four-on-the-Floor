namespace FourOnTheFloor.Core;

/// <summary>
/// The hollow, knocking organ bass of 90s house and garage: a few sines like an organ's drawbars, with a hard front,
/// through a filter of its own. One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class OrganBass(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    // How many times the note's own pitch each drawbar is, how loud, and how much more at the front.
    private static readonly (int Times, float Level, float Knock)[] Drawbars =
        [(1, 0.55f, 0), (2, 0.6f, 0.2f), (4, 0.3f, 0.5f), (6, 0.25f, 0.8f), (8, 0.08f, 0.5f), (12, 0.04f, 0.45f)];

    private readonly StateVariableFilter _filter = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _knock = new(sampleRate, 0.001f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.025f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.002f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.012f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.045f * sampleRate));
    private float _phase;
    private float _step, _wantedStep;
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;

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
                _filter.Reset();
            }
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        if ((_phase += _step) >= 1) _phase -= 1;
        _envelope *= _decay;
        var knock = _knock.Next(_envelope);
        var accent = _accent.Next(_accented ? 1 : 0);
        var sum = 0f;
        foreach (var (times, level, more) in Drawbars) sum += (level + more * knock) * MathF.Sin(MathF.Tau * times * _phase);
        var cutoff = MathF.Min(9000, 100 * MathF.Pow(2, 6 * open + (0.6f + accent) * knock));
        return MathF.Tanh(_filter.Next(sum, cutoff, 2 * squelch) * 0.9f) * _level * (0.42f + 0.12f * accent);
    }
}
