namespace FourOnTheFloor.Core;

/// <summary>
/// A French house loop, as if cut from a disco record: high strings, a plucked bass and a scratch of guitar, all through
/// one whistling filter. One chord at a time, like <see cref="LoopedChord"/>.
/// </summary>
internal sealed class DiscoLoop(int sampleRate)
{
    /// <summary>A minor 7th an octave up, where a string section plays.</summary>
    private static readonly int[] Strings = [12, 15, 19, 22];

    private const int BassDown = 12;

    private readonly float[] _phases = [.. Enumerable.Range(0, Strings.Length * 2).Select(i => i * 0.37f % 1)];
    private readonly float[] _steps = new float[Strings.Length * 2];
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly StateVariableFilter _guitar = new(sampleRate);
    private readonly Noise _noise = new();
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _pluck = new(sampleRate, 0.002f);
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.003f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.02f * sampleRate));
    private readonly float _bassDecay = MathF.Exp(-1 / (0.16f * sampleRate));
    private readonly float _scratchDecay = MathF.Exp(-1 / (0.025f * sampleRate));
    private float _bass, _bassStep;
    private float _wobble;
    private float _level;
    private float _velocity;
    private float _bassLevel;
    private float _scratch;
    private int _left; // Samples until the chord is let go.

    /// <summary>The filter knob: 0 is a thud through a wall, 1 is the whole record.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int root, float velocity, int samples)
    {
        for (var i = 0; i < _steps.Length; i++) _steps[i] = StepOf(root + Strings[i / 2]) * (i % 2 == 0 ? 0.995f : 1.005f);
        _bassStep = StepOf(root - BassDown);
        (_velocity, _bassLevel, _scratch, _left) = (velocity, 1, 1, samples);

        float StepOf(int note) => 440 * MathF.Pow(2, (note - 69) / 12f) / sampleRate;
    }

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (_left > 0)
        {
            _left--;
            _level += (_velocity - _level) * _opening;
        }
        else if (_level > 0)
        {
            _level -= _level * _closing;
            if (_level < 1e-4f)
            {
                _level = 0;
                _whistling.Reset();
                _steeper.Reset();
                _guitar.Reset();
            }
        }
        if (_level == 0) return 0;

        // Players never hold a note quite still.
        if ((_wobble += 5.5f / sampleRate) >= 1) _wobble -= 1;
        var vibrato = 1 + 0.004f * MathF.Sin(MathF.Tau * _wobble);
        var strings = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            var step = _steps[i] * (i % 2 == 0 ? vibrato : 2 - vibrato);
            strings += ChordStab.Saw(_phases[i], step);
            if ((_phases[i] += step) >= 1) _phases[i] -= 1;
        }

        _bassLevel *= _bassDecay;
        _scratch *= _scratchDecay;
        var pluck = _pluck.Next(_bassLevel);
        var bass = (ChordStab.Saw(_bass, _bassStep) * 0.5f + MathF.Sin(MathF.Tau * _bass)) * pluck;
        if ((_bass += _bassStep) >= 1) _bass -= 1;
        _guitar.Next(_noise.Next(), 2600, 2);

        var sum = 0.9f * strings / _phases.Length + 0.42f * bass + 0.25f * _guitar.Band * _scratch;
        var cutoff = MathF.Min(15000, 130 * MathF.Pow(2, 6.8f * open + 0.5f * pluck));
        var low = _steeper.Next(_whistling.Next(sum, cutoff, 3.2f * squelch), cutoff, 0.7f);
        return MathF.Tanh(low * 1.7f) * _level * 0.7f;
    }
}
