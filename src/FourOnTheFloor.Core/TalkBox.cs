namespace FourOnTheFloor.Core;

/// <summary>
/// A robot choir: a minor chord of saws shaped by three filters that ring where a mouth would. The filter knob moves the
/// mouth from "oo" through "ah" to "ee", and each chord opens it a little. One chord at a time, like <see cref="LoopedChord"/>.
/// </summary>
internal sealed class TalkBox(int sampleRate)
{
    private static readonly int[] Notes = [-12, 0, 3, 7];

    // Where the three filters ring for oo, oh, ah, eh and ee, in hertz.
    private static readonly float[] First = [300, 450, 750, 550, 300];
    private static readonly float[] Second = [700, 850, 1200, 1850, 2300];
    private static readonly float[] Third = [2200, 2500, 2600, 2700, 3200];

    private const float Ring = 6;

    private readonly float[] _phases = [.. Enumerable.Range(0, Notes.Length * 2).Select(i => i * 0.37f % 1)];
    private readonly float[] _steps = new float[Notes.Length * 2];
    private readonly StateVariableFilter _first = new(sampleRate);
    private readonly StateVariableFilter _second = new(sampleRate);
    private readonly StateVariableFilter _third = new(sampleRate);
    private readonly Glide _mouth = new(sampleRate, 0.03f);
    private readonly float _opening = 1 - MathF.Exp(-1 / (0.006f * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (0.02f * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (0.1f * sampleRate));
    private float _level;
    private float _velocity;
    private float _bite;
    private int _left; // Samples until the chord is let go.

    /// <summary>The filter knob: 0 is "oo", 1 is "ee".</summary>
    public float Open { get; set; } = 1;

    public void Hit(int root, float velocity, int samples)
    {
        for (var i = 0; i < _steps.Length; i++)
            _steps[i] = 440 * MathF.Pow(2, (root + Notes[i / 2] - 69) / 12f) * (i % 2 == 0 ? 0.997f : 1.003f) / sampleRate;
        (_velocity, _bite, _left) = (velocity, 1, samples);
    }

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        _bite *= _decay;
        // Each chord starts further shut and opens, which is what makes it say "wow".
        var mouth = _mouth.Next(Math.Clamp(Open - 0.25f * _bite, 0, 1));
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
                _first.Reset();
                _second.Reset();
                _third.Reset();
            }
        }
        if (_level == 0) return 0;

        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            sum += ChordStab.Saw(_phases[i], _steps[i]);
            if ((_phases[i] += _steps[i]) >= 1) _phases[i] -= 1;
        }
        sum /= _phases.Length;

        var at = mouth * (First.Length - 1);
        var vowel = Math.Min((int)at, First.Length - 2);
        var share = at - vowel;
        _first.Next(sum, Between(First), Ring * squelch);
        _second.Next(sum, Between(Second), Ring * squelch);
        _third.Next(sum, Between(Third), Ring * squelch);
        // Higher ones are quieter in a saw, so they're turned up as the mouth opens.
        var voice = _first.Band + (0.5f + 1.6f * mouth) * _second.Band + (0.1f + 1.5f * mouth) * _third.Band;
        return MathF.Tanh(voice * 0.9f + 0.25f * sum) * _level * 0.45f;

        float Between(float[] vowels) => vowels[vowel] + (vowels[vowel + 1] - vowels[vowel]) * share;
    }
}
