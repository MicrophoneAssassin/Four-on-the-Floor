namespace FourOnTheFloor.Core;

/// <summary>Moves a level smoothly to where it's set, so turning a knob doesn't click.</summary>
internal sealed class Glide(int sampleRate, float seconds)
{
    private readonly float _share = 1 - MathF.Exp(-1 / (seconds * sampleRate));
    private float _value;

    public float Next(float target)
    {
        _value += (target - _value) * _share;
        // Lands exactly, instead of creeping towards it forever.
        if (MathF.Abs(target - _value) < 1e-5f) _value = target;
        return _value;
    }
}

/// <summary>
/// Dub echo: repeats what it's given every three steps, each time quieter, duller and thinner. A new chord fades out the
/// repeats of older ones, so they fill the gaps instead of piling up under it.
/// Turning it down only stops new sound going in, so the last repeats ring out.
/// </summary>
internal sealed class Echo
{
    private const float Feedback = 0.45f;
    private const float Beats = 0.75f;
    private const float Cutoff = 2500, LowCut = 300;
    private const float FadeSeconds = 0.03f;

    private readonly float[] _tape;
    private readonly float _samplesPerMinute;
    private readonly float _dulling;
    private readonly float _thinning;
    private readonly float _fadeStep;
    private readonly Glide _send;
    private readonly Pump _clearing;
    private int _at;
    private float _delay;
    private float _oldDelay;
    private float _fade = 1;
    private float _dull;
    private float _low;

    public Echo(int sampleRate, int slowestBpm)
    {
        _samplesPerMinute = sampleRate * 60f;
        _tape = new float[(int)(_samplesPerMinute * Beats / slowestBpm) + 2];
        _dulling = 1 - MathF.Exp(-MathF.Tau * Cutoff / sampleRate);
        _thinning = 1 - MathF.Exp(-MathF.Tau * LowCut / sampleRate);
        _fadeStep = 1 / (FadeSeconds * sampleRate);
        _send = new(sampleRate, 0.015f);
        _clearing = new(sampleRate);
    }

    /// <summary>
    /// Call when a new chord starts. A repeat landing on the same chord would sound hollow, and on a different one, sour.
    /// The way is clear again before the new chord's own first repeat, even at the fastest tempo.
    /// </summary>
    public void MakeWay() => _clearing.Hit(1);

    /// <summary>Returns only the repeats.</summary>
    /// <param name="amount">0 is off, 1 is the most.</param>
    public float Next(float sample, float amount, int bpm)
    {
        // A new tempo fades over to repeats at the new distance. Sliding there would bend their pitch.
        var wanted = _samplesPerMinute * Beats / bpm;
        if (_delay == 0) _delay = wanted;
        if (_fade >= 1 && wanted != _delay) (_oldDelay, _delay, _fade) = (_delay, wanted, 0);
        var heard = Heard(_delay);
        if (_fade < 1)
        {
            heard = Heard(_oldDelay) * (1 - _fade) + heard * _fade;
            _fade += _fadeStep;
        }

        _dull = Tail.End(_dull + (heard - _dull) * _dulling);
        _low = Tail.End(_low + (_dull - _low) * _thinning);
        var repeat = (_dull - _low) * _clearing.Next(1);
        _tape[_at] = Tail.End(sample * _send.Next(amount) + repeat * Feedback);
        if (++_at == _tape.Length) _at = 0;
        return repeat;
    }

    private float Heard(float delay)
    {
        var back = _at - delay;
        if (back < 0) back += _tape.Length;
        var first = (int)back;
        var between = back - first;
        if (first >= _tape.Length) first = 0; // Rounding can land exactly on the end.
        var second = first + 1 == _tape.Length ? 0 : first + 1;
        return _tape[first] + (_tape[second] - _tape[first]) * between;
    }
}

/// <summary>
/// Reverb in the classic Freeverb design: eight dulled echoes of different lengths side by side make the tail,
/// then four more smear it so the separate echoes can't be heard.
/// </summary>
internal sealed class Reverb
{
    private const float Room = 0.84f;
    private const float Dulling = 0.3f;

    // The design's own lengths, in samples at 44.1 kHz.
    private static readonly int[] CombLengths = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
    private static readonly int[] SmearLengths = [556, 441, 341, 225];

    private readonly float[][] _combs;
    private readonly float[][] _smears;
    private readonly int[] _combAt = new int[CombLengths.Length];
    private readonly int[] _smearAt = new int[SmearLengths.Length];
    private readonly float[] _dull = new float[CombLengths.Length];
    private readonly Glide _send;

    public Reverb(int sampleRate)
    {
        _combs = [.. CombLengths.Select(Line)];
        _smears = [.. SmearLengths.Select(Line)];
        _send = new(sampleRate, 0.015f);

        float[] Line(int length) => new float[(int)(length * (sampleRate / 44100.0))];
    }

    /// <summary>Returns only the reverb.</summary>
    /// <param name="amount">0 is off, 1 is the most.</param>
    public float Next(float sample, float amount)
    {
        var input = sample * _send.Next(amount);
        var sum = 0f;
        for (var i = 0; i < _combs.Length; i++)
        {
            var line = _combs[i];
            ref var at = ref _combAt[i];
            var heard = line[at];
            sum += heard;
            _dull[i] = Tail.End(heard + (_dull[i] - heard) * Dulling);
            line[at] = input + _dull[i] * Room;
            if (++at == line.Length) at = 0;
        }

        sum /= _combs.Length;
        for (var i = 0; i < _smears.Length; i++)
        {
            var line = _smears[i];
            ref var at = ref _smearAt[i];
            var heard = line[at];
            line[at] = Tail.End(sum + heard * 0.5f);
            sum = heard - sum;
            if (++at == line.Length) at = 0;
        }
        return sum;
    }
}

internal static class Tail
{
    /// <summary>Ends a fading sound once it's far too quiet to hear. Processors slow down badly on numbers next to zero.</summary>
    public static float End(float value) => MathF.Abs(value) < 1e-9f ? 0 : value;
}
