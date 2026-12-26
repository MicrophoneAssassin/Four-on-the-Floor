namespace FourOnTheFloor.Core;

/// <summary>
/// A French house chord: the same notes as <see cref="ChordStab"/>, held like a looped disco record, through a whistling
/// filter of their own. One chord at a time, so a new one cuts the last short, as a sampler would.
/// </summary>
internal sealed class LoopedChord(int sampleRate)
{
    private readonly float[] _phases = [.. Enumerable.Range(0, ChordStab.Notes.Length * 2).Select(i => i * 0.37f % 1)];
    private readonly float[] _steps = new float[ChordStab.Notes.Length * 2];
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.002f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.02f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.09f * sampleRate));
    private float _level;
    private float _velocity;
    private float _bite;
    private int _left; // Samples until the chord is let go.

    /// <summary>The filter knob: 0 is a murmur, 1 is wide open.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int root, float velocity, int samples)
    {
        for (var i = 0; i < _steps.Length; i++)
            _steps[i] = 440 * MathF.Pow(2, (root + ChordStab.Notes[i / 2] - 69) / 12f) * (i % 2 == 0 ? 0.996f : 1.004f) / sampleRate;
        (_velocity, _bite, _left) = (velocity, 1, samples);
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
            }
        }
        if (_level == 0) return 0;

        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            sum += ChordStab.Saw(_phases[i], _steps[i]);
            if ((_phases[i] += _steps[i]) >= 1) _phases[i] -= 1;
        }
        _bite *= _decay;
        // Starts higher than the bass filters do, because the chord's lowest note is higher too.
        var cutoff = MathF.Min(14000, 160 * MathF.Pow(2, 6.2f * open + 0.7f * _bite));
        var low = _steeper.Next(_whistling.Next(sum / _phases.Length, cutoff, 3.5f * squelch), cutoff, 0.7f);
        return MathF.Tanh(low * 1.8f) * _level * (0.75f + 0.25f * _bite);
    }
}
