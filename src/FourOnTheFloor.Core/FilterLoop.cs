namespace FourOnTheFloor.Core;

/// <summary>
/// The filtered loop of French house, played as heavy power chords: each note comes with its octaves and the fifth, in
/// detuned pairs of saws, so it's never major or minor. A slow phaser turns it over, and a steep, whistling filter covers all
/// but a plain low tone. It lets go slowly, so notes run together and breathe with the pump.
/// One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class FilterLoop(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    /// <summary>The bass note, its octave, the fifth above and the next octave: how many times the pitch, and how loud.</summary>
    private static readonly (float Times, float Level)[] Notes = [(1, 1), (2, 0.8f), (2.9966f, 0.6f), (4, 0.45f)];

    // Two saws for each note, a little below and above it.
    private readonly float[] _phases = [.. Enumerable.Range(0, Notes.Length * 2).Select(i => i * 0.37f % 1)];
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly float[] _turned = new float[4]; // What each stage of the phaser remembers.
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.004f);
    private readonly Glide _pluck = new(sampleRate, 0.004f);
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.03f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.003f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.04f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.14f * sampleRate));
    private float _low;
    private float _step, _wantedStep;
    private float _turn;
    private float _envelope;
    private float _level;
    private int _left; // Samples until the note is let go.
    private bool _accented;

    /// <summary>The filter knob: 0 is a rumble next door, 1 is the whole wall of sound.</summary>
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
                Array.Clear(_turned);
            }
        }
        if (_level == 0) return 0;

        _step += (_wantedStep - _step) * _sliding;
        var stack = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            var (times, level) = Notes[i / 2];
            var step = _step * times * (i % 2 == 0 ? 0.9955f : 1.0045f);
            stack += ChordStab.Saw(_phases[i], step) * level;
            if ((_phases[i] += step) >= 1) _phases[i] -= 1;
        }
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_low += _step) >= 1) _low -= 1;

        // The phaser: each stage delays some notes more than others, so mixing the result back in cuts moving notches.
        if ((_turn += 0.13f / sampleRate) >= 1) _turn -= 1;
        var amount = 0.84f + 0.1f * MathF.Sin(MathF.Tau * _turn);
        var turned = stack;
        for (var i = 0; i < _turned.Length; i++)
        {
            var stage = _turned[i] - amount * turned;
            _turned[i] = Tail.End(turned + amount * stage);
            turned = stage;
        }

        _envelope *= _decay;
        var accent = _accent.Next(_accented ? 1 : 0);
        var cutoff = MathF.Min(11000, 75 * MathF.Pow(2, 6.4f * open + (0.5f + 1.1f * accent) * _pluck.Next(_envelope)));
        var filtered = _steeper.Next(_whistling.Next(0.22f * (stack + 0.8f * turned), cutoff, (3.4f + 1.2f * accent) * squelch), cutoff, 0.8f);
        // Pushed until it holds together as one sound.
        var glued = MathF.Tanh(1.5f * filtered);
        return (0.3f * glued + 0.2f * low) * _level * (1 + 0.2f * accent);
    }
}
