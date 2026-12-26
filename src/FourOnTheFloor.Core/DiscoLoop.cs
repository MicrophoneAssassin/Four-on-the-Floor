namespace FourOnTheFloor.Core;

/// <summary>
/// A French house loop, as if cut from an old record: low, thick chords and a round bass, turned over slowly by a phaser
/// and put through one whistling filter. One chord at a time, like <see cref="LoopedChord"/>.
/// </summary>
internal sealed class DiscoLoop(int sampleRate)
{
    /// <summary>A minor 7th, kept low so it stays dark.</summary>
    private static readonly int[] Notes = [0, 3, 7, 10];

    private const int BassDown = 12;

    private readonly float[] _phases = [.. Enumerable.Range(0, Notes.Length * 2).Select(i => i * 0.37f % 1)];
    private readonly float[] _steps = new float[Notes.Length * 2];
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly float[] _turned = new float[4]; // What each stage of the phaser remembers.
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _pluck = new(sampleRate, 0.002f);
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.003f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.02f * sampleRate));
    private readonly float _bassDecay = MathF.Exp(-1 / (0.3f * sampleRate));
    private float _bass, _bassStep;
    private float _turn;
    private float _level;
    private float _velocity;
    private float _bassLevel;
    private int _left; // Samples until the chord is let go.

    /// <summary>The filter knob: 0 is a thud through a wall, 1 is the whole record, still without much fizz.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int root, float velocity, int samples)
    {
        for (var i = 0; i < _steps.Length; i++) _steps[i] = StepOf(root + Notes[i / 2]) * (i % 2 == 0 ? 0.995f : 1.005f);
        _bassStep = StepOf(root - BassDown);
        (_velocity, _bassLevel, _left) = (velocity, 1, samples);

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
                Array.Clear(_turned);
            }
        }
        if (_level == 0) return 0;

        var chord = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            chord += ChordStab.Saw(_phases[i], _steps[i]);
            if ((_phases[i] += _steps[i]) >= 1) _phases[i] -= 1;
        }
        chord /= _phases.Length;

        // The phaser: each stage delays some notes more than others, so mixing the result back in cuts moving notches.
        if ((_turn += 0.2f / sampleRate) >= 1) _turn -= 1;
        var amount = 0.86f + 0.09f * MathF.Sin(MathF.Tau * _turn);
        var turned = chord;
        for (var i = 0; i < _turned.Length; i++)
        {
            var stage = _turned[i] - amount * turned;
            _turned[i] = turned + amount * stage;
            turned = stage;
        }

        _bassLevel *= _bassDecay;
        var pluck = _pluck.Next(_bassLevel);
        var bass = (ChordStab.Saw(_bass, _bassStep) * 0.5f + MathF.Sin(MathF.Tau * _bass)) * pluck;
        if ((_bass += _bassStep) >= 1) _bass -= 1;

        var sum = 0.55f * (chord + turned) + 0.5f * bass;
        var cutoff = MathF.Min(9000, 130 * MathF.Pow(2, 5.7f * open + 0.5f * pluck));
        var low = _steeper.Next(_whistling.Next(sum, cutoff, 3.2f * squelch), cutoff, 0.7f);
        return MathF.Tanh(low * 1.7f) * _level * 0.7f;
    }
}
