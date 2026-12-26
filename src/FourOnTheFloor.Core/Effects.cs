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

public enum BuildState { Off, Building, Dropping }

/// <summary>
/// The build-up and its drop: over two bars a high-pass filter sweeps up, taking the bass away, while hiss rises.
/// The drop takes all of it off at once with a crash. The groovebox decides when, so it lands on the beat.
/// A big one is the same idea over four bars, with a snare roll, a beat of silence before the drop, and a drop that's
/// bigger the longer it built.
/// </summary>
internal sealed class BuildUp(int sampleRate)
{
    private const float Beats = 8, BigBeats = 16;
    private const float CrashLength = 1.5f;

    private readonly Noise _noise = new();
    private readonly Noise _splash = new();
    private readonly StateVariableFilter _highPass = new(sampleRate);
    private readonly StateVariableFilter _rising = new(sampleRate);
    private readonly StateVariableFilter _cymbal = new(sampleRate);
    // Fast enough that the drop is sudden, slow enough that it doesn't click.
    private readonly Glide _sweeping = new(sampleRate, 0.003f);
    private readonly Glide _rise = new(sampleRate, 0.003f);
    private volatile BuildState _state;
    private float _level;
    private float _beatsBuilt;
    private Hand _holder;
    private bool _held;
    private float _crashTime = CrashLength;
    private float _crashLoudness = 0.25f;
    private volatile bool _big;
    private volatile bool _pausing;

    public BuildState State => _state;

    /// <summary>Whether the build going on now is a big one.</summary>
    public bool IsBig => _big;

    /// <summary>Whether it's in the beat of silence before a big drop.</summary>
    public bool Pausing => _pausing;

    /// <summary>How many snare hits the roll has in each beat now: 0 when there's no roll.</summary>
    public int RollsPerBeat => !_big || _state == BuildState.Off || _pausing ? 0 : _beatsBuilt < 4 ? 1 : _beatsBuilt < 8 ? 2 : _beatsBuilt < 12 ? 4 : 8;

    public float Level => Volatile.Read(ref _level);

    /// <param name="big">Which kind to start. Either kind of press ends the one going on.</param>
    public void Press(Hand hand, bool big = false)
    {
        if (_state == BuildState.Off)
        {
            _big = big;
            (_holder, _held, _beatsBuilt) = (hand, true, 0);
            _state = BuildState.Building;
        }
        else if (_state == BuildState.Building)
        {
            _state = BuildState.Dropping;
        }
    }

    public void Release(Hand hand)
    {
        if (!_held || hand != _holder) return;
        _held = false;
        // Held for a beat or more, letting go drops it. Any shorter was a tap, which leaves it building.
        if (_state == BuildState.Building && _beatsBuilt >= 1) _state = BuildState.Dropping;
    }

    public void Pause() => _pausing = true;

    /// <summary>Returns how big the drop is: 0 for the usual one, or up to 1 for a big one, by how long it built.</summary>
    public float Drop()
    {
        var size = _big ? Math.Clamp(_beatsBuilt / BigBeats, 0.25f, 1) : 0;
        Cancel();
        (_crashTime, _crashLoudness) = (0, 0.25f * (1 + 0.6f * size));
        return size;
    }

    /// <summary>Ends it without a drop.</summary>
    public void Cancel()
    {
        _held = _big = _pausing = false;
        _state = BuildState.Off;
        Volatile.Write(ref _level, 0);
    }

    /// <summary>Moves the build on by one sample and returns the rising hiss.</summary>
    public float Riser(int bpm)
    {
        if (_state != BuildState.Off)
        {
            _beatsBuilt += bpm / 60f / sampleRate;
            Volatile.Write(ref _level, MathF.Min(1, _beatsBuilt / (_big ? BigBeats : Beats)));
        }
        var loud = _rise.Next(0.25f * _level * _level);
        if (loud == 0) return 0;
        _rising.Next(_noise.Next(), 300 * MathF.Pow(25, _level), 2);
        return _rising.Band * loud;
    }

    /// <summary>The high-pass. Leaves the sound exactly as it was when there's no build.</summary>
    public float Sweep(float sample)
    {
        var wet = _sweeping.Next(MathF.Min(1, _level * 4));
        if (wet == 0)
        {
            _highPass.Reset();
            return sample;
        }
        _highPass.Next(sample, 30 * MathF.Pow(40, _level), 1.1f);
        return sample + (_highPass.High - sample) * wet;
    }

    /// <summary>The cymbal that marks the drop.</summary>
    public float Crash()
    {
        if (_crashTime >= CrashLength) return 0;
        var level = MathF.Exp(-_crashTime / 0.4f) * MathF.Min(1, _crashTime / 0.002f) * MathF.Min(1, (CrashLength - _crashTime) / 0.1f);
        _cymbal.Next(_splash.Next(), 4000, 0.7f);
        _crashTime += 1f / sampleRate;
        return _cymbal.High * level * _crashLoudness;
    }
}

/// <summary>The deep boom under a big drop: a low tone that falls below the kick and dies away.</summary>
internal sealed class Boom(int sampleRate)
{
    private const float Length = 1.6f;

    private float _time = Length;
    private float _phase;
    private float _size;

    /// <param name="size">From 0 to 1.</param>
    public void Hit(float size) => (_time, _phase, _size) = (0, 0, size);

    public float Next()
    {
        if (_time >= Length) return 0;
        var level = MathF.Exp(-_time / 0.45f) * MathF.Min(1, _time / 0.004f) * MathF.Min(1, (Length - _time) / 0.1f);
        _phase += (38 + 80 * MathF.Exp(-_time / 0.15f)) / sampleRate;
        if (_phase >= 1) _phase -= 1;
        _time += 1f / sampleRate;
        return 0.7f * _size * level * MathF.Sin(MathF.Tau * _phase);
    }
}

/// <summary>Records a short slice of the sound as it plays, then repeats it for as long as it's held.</summary>
internal sealed class Stutter(int sampleRate, int slowestBpm)
{
    private readonly float[] _slice = new float[sampleRate * 60 / slowestBpm / 4 + 1];
    // Each end of the slice fades this long, so the joins don't click.
    private readonly float _fade = 0.0015f * sampleRate;
    private int _length;
    private int _at;
    private bool _running;
    private bool _repeating;
    private float _back = 1;

    /// <summary>Waiting to start. Stays so after a quick tap, which still gets its one repeat.</summary>
    public bool Armed { get; private set; }

    public bool Busy => Armed || _running;

    public void Arm() => Armed = !_running;

    /// <summary>Starts, if <see cref="Armed"/>.</summary>
    /// <param name="length">How many samples to repeat.</param>
    public void Start(int length)
    {
        if (!Armed) return;
        Armed = false;
        (_length, _at, _running, _repeating) = (Math.Min(length, _slice.Length), 0, true, false);
    }

    public void Stop()
    {
        if (_running) _back = 0;
        (_running, Armed) = (false, false);
    }

    /// <param name="held">Once let go, it ends with the repeat it's on.</param>
    public float Next(float sample, bool held)
    {
        if (!_running)
        {
            if (_back >= 1) return sample;
            _back = MathF.Min(1, _back + 1 / _fade);
            return sample * _back;
        }

        var ending = MathF.Min(1, (_length - _at) / _fade);
        float heard;
        if (_repeating) heard = _slice[_at] * MathF.Min(ending, _at / _fade);
        else heard = (_slice[_at] = sample) * ending;
        if (++_at == _length)
        {
            _at = 0;
            if (_repeating && !held) (_running, _back) = (false, 0);
            _repeating = true;
        }
        return heard;
    }
}

internal static class Tail
{
    /// <summary>Ends a fading sound once it's far too quiet to hear. Processors slow down badly on numbers next to zero.</summary>
    public static float End(float value) => MathF.Abs(value) < 1e-9f ? 0 : value;
}
