namespace FourOnTheFloor.Core;

/// <summary>
/// A bass made by one sine bending another, as 80s and 90s digital synths did. The filter knob turns up the bending, from
/// a plain hum to a bright, hollow knock. As a sub bass it's bent only a little, so it stays deep.
/// One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class FmBass(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _depth = new(sampleRate, 0.002f);
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.025f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.003f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.012f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.11f * sampleRate));
    private float _phase;
    private float _step, _wantedStep;
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;
    private bool _sub;

    public float Open { get; set; } = 1;

    public void Hit(Sound sound, int note, bool accented, int samples)
    {
        _wantedStep = 440 * MathF.Pow(2, (note - Down - 69) / 12f) / sampleRate;
        if (_left <= 0)
        {
            _step = _wantedStep;
            (_envelope, _accented) = (1, accented);
        }
        (_left, _sub) = (samples, sound == Sound.SubBass);
    }

    /// <param name="squelch">It has no filter to whistle, so this bends it further instead.</param>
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
            if (_level < 1e-4f) _level = 0;
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        if ((_phase += _step) >= 1) _phase -= 1;
        _envelope *= _decay;
        var bend = _sub
            ? 2.2f * open * (0.5f + 0.5f * _envelope)
            : 0.3f + 9 * open * open * (0.25f + 0.75f * _envelope);
        var depth = _depth.Next(bend * MathF.Sqrt(squelch) * (_accented ? 1.4f : 1));
        var angle = MathF.Tau * _phase;
        // The bending wave is an octave up for the FM bass, which gives it the hollow sound.
        var sound = MathF.Sin(angle + depth * MathF.Sin(_sub ? angle : 2 * angle));
        // The plain note underneath keeps the weight however far it's bent.
        return (0.7f * sound + 0.5f * MathF.Sin(angle)) * _level * (_accented ? 0.42f : 0.34f);
    }
}
