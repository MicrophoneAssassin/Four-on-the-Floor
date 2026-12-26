namespace FourOnTheFloor.Core;

/// <summary>
/// The basement side of 90s house: a hollow organ bass that knocks, with a plain low tone underneath. An accent also plays
/// a short minor chord above it, so one line is both the bass and the stabs. The filter whistles over all but the low tone.
/// One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class DarkOrgan(int sampleRate)
{
    private const int Down = 24; // As the acid line does.

    /// <summary>A minor chord with the seventh on top, above the note as it's written, two octaves over the bass.</summary>
    private static readonly int[] Notes = [0, 3, 7, 10];

    private readonly float[] _phases = [.. Enumerable.Range(0, Notes.Length).Select(i => i * 0.37f % 1)];
    private readonly float[] _steps = new float[Notes.Length];
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _knock = new(sampleRate, 0.002f);
    private readonly Glide _stabbing = new(sampleRate, 0.002f);
    private readonly float _sliding = 1 - MathF.Exp(-1 / (0.025f * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.002f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.012f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.06f * sampleRate));
    private readonly float _stabDecay = MathF.Exp(-1 / (0.12f * sampleRate));
    private float _phase;
    private float _step, _wantedStep;
    private float _envelope;
    private float _stab;
    private float _level;
    private int _left; // Samples until the note is let go. The chord dies away by itself.

    /// <summary>The filter knob: 0 is a hum through the floor, 1 is the whole organ.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples)
    {
        _wantedStep = StepOf(note - Down);
        if (_left <= 0) (_step, _envelope) = (_wantedStep, 1);
        _left = samples;
        if (!accented) return;
        for (var i = 0; i < _steps.Length; i++) _steps[i] = StepOf(note + Notes[i]);
        _stab = 1;

        float StepOf(int pitch) => 440 * MathF.Pow(2, (pitch - 69) / 12f) / sampleRate;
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
        else if (_level > 0 && (_level -= _level * _closing) < 1e-4f) _level = 0;
        var stab = _stabbing.Next(_stab);
        if ((_stab *= _stabDecay) < 1e-4f) _stab = 0;
        if (_level == 0 && _stab == 0 && stab < 1e-4f)
        {
            _whistling.Reset();
            _steeper.Reset();
            return 0;
        }

        _step += (_wantedStep - _step) * _sliding;
        var low = MathF.Sin(MathF.Tau * _phase);
        // An octave up as well, like a second drawbar.
        var bass = Hollow(_phase, _step) + 0.5f * Hollow(_phase * 2 % 1, _step * 2);
        if ((_phase += _step) >= 1) _phase -= 1;

        var chord = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            chord += Hollow(_phases[i], _steps[i]);
            if ((_phases[i] += _steps[i]) >= 1) _phases[i] -= 1;
        }

        _envelope *= _decay;
        var knock = _knock.Next(_envelope);
        var cutoff = MathF.Min(10000, 90 * MathF.Pow(2, 5.2f * open + 1.2f * knock + 0.9f * stab));
        var sum = 0.8f * bass * _level + 0.6f * chord * stab;
        var organ = MathF.Tanh(1.3f * _steeper.Next(_whistling.Next(sum, cutoff, 3.6f * squelch), cutoff, 0.7f));
        return 0.42f * organ + 0.36f * low * _level;
    }

    /// <summary>A square wave: two saws half a turn apart.</summary>
    private static float Hollow(float phase, float step) =>
        0.5f * (ChordStab.Saw(phase, step) - ChordStab.Saw(phase < 0.5f ? phase + 0.5f : phase - 0.5f, step));
}
