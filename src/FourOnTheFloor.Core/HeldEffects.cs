namespace FourOnTheFloor.Core;

/// <summary>Effects over the whole sound that last while they're held.</summary>
public enum Effect
{
    /// <summary>The sound slows to a stop, like a record with the power cut.</summary>
    TapeStop,
    /// <summary>The beat cuts out and its last moments echo away.</summary>
    EchoOut,
    /// <summary>A hollow whoosh sweeps down and back up each bar, without the bass.</summary>
    Jet,
    /// <summary>The sound breaks up like an old games console, worse the longer it's held.</summary>
    Crush,
}

public static class Effects
{
    public static readonly Effect[] All = Enum.GetValues<Effect>();

    public static string Name(this Effect effect) => effect switch
    {
        Effect.TapeStop => "Tape stop",
        Effect.EchoOut => "Echo out",
        Effect.Jet => "Jet sweep",
        _ => "Crush",
    };

    /// <summary>Whether the beat is gone during it, so letting go brings it back on a beat, like the drop.</summary>
    internal static bool TakesTheBeatAway(this Effect effect) => effect is Effect.TapeStop or Effect.EchoOut;
}

/// <summary>Whether one effect is on: from the first hand that presses it until the last lets go, or the beat after that.</summary>
internal sealed class Holding
{
    private int _hands;
    private bool _heldOverABeat;

    public bool IsOn { get; private set; }

    public void Press(Hand hand)
    {
        _hands |= 1 << (int)hand;
        if (IsOn) return;
        (IsOn, _heldOverABeat) = (true, false);
    }

    /// <param name="waits">Whether it stays on until the next beat.</param>
    /// <param name="justMissed">Whether a beat has only just gone. That one counts, unless the press came after it too.</param>
    public void Release(Hand hand, bool waits, bool justMissed)
    {
        _hands &= ~(1 << (int)hand);
        if (_hands == 0 && (!waits || (justMissed && _heldOverABeat))) IsOn = false;
    }

    public void Beat()
    {
        _heldOverABeat = true;
        if (_hands == 0) IsOn = false;
    }

    /// <summary>Ends it even if it's still held. It takes a new press to start again.</summary>
    public void End() => IsOn = false;
}

/// <summary>Fades in a straight line between 0 and 1, landing exactly on each.</summary>
internal sealed class Fade(int sampleRate, float seconds, float start = 0)
{
    private readonly float _step = 1 / (seconds * sampleRate);
    private float _value = start;

    public float Next(bool on) => _value = on ? MathF.Min(1, _value + _step) : MathF.Max(0, _value - _step);
}

/// <summary>Records from the moment it starts and plays that back slower and slower, stopping after a beat.</summary>
internal sealed class TapeStop(int sampleRate, int slowestBpm)
{
    // Slowing evenly to a stop only gets through half of what is recorded.
    private readonly float[] _tape = new float[sampleRate * 60 / slowestBpm / 2 + 2];
    private readonly Fade _back = new(sampleRate, 0.002f, 1);
    private bool _wasOn;
    private int _recorded;
    private int _age;
    private float _length = 1;
    private float _at;

    /// <param name="beat">How long a beat is, in samples.</param>
    public float Next(float sample, bool on, float beat)
    {
        if (on && !_wasOn) (_recorded, _age, _at, _length) = (0, 0, 0, beat);
        _wasOn = on;
        // It starts exactly where the sound is, so only the way back needs a fade.
        var dry = _back.Next(!on);
        if (dry == 1) return sample;

        if (_recorded < _tape.Length) _tape[_recorded++] = sample;
        var speed = MathF.Max(0, 1 - _age / _length);
        if (speed == 0) return on ? 0 : sample * dry;
        _age++;
        var first = Math.Min((int)_at, _recorded - 1);
        var second = Math.Min(first + 1, _recorded - 1);
        var heard = _tape[first] + (_tape[second] - _tape[first]) * (_at - first);
        _at += speed;
        heard *= MathF.Min(1, speed * 5); // Or it would stop on a click.
        return on ? heard : heard * (1 - dry) + sample * dry;
    }
}

/// <summary>Always remembers the last three steps. When it's on, the sound cuts out and those repeat, quieter and thinner each time.</summary>
internal sealed class EchoOut(int sampleRate, int slowestBpm)
{
    private const float Beats = 0.75f, Feedback = 0.72f;
    private const float Cutoff = 4000, LowCut = 150;

    private readonly float[] _tape = new float[(int)(sampleRate * 60f / slowestBpm * Beats) + 2];
    private readonly float _dulling = 1 - MathF.Exp(-MathF.Tau * Cutoff / sampleRate);
    private readonly float _thinning = 1 - MathF.Exp(-MathF.Tau * LowCut / sampleRate);
    private readonly Fade _fade = new(sampleRate, 0.004f);
    private bool _wasOn;
    private int _at;
    private int _delay = 1;
    private float _dull;
    private float _low;

    /// <param name="beat">How long a beat is, in samples.</param>
    public float Next(float sample, bool on, float beat)
    {
        if (on && !_wasOn) (_delay, _dull, _low) = (Math.Clamp((int)(beat * Beats), 1, _tape.Length - 1), 0, 0);
        _wasOn = on;
        var wet = _fade.Next(on);
        var (heard, kept) = (sample, sample);
        if (wet > 0)
        {
            var from = _at - _delay;
            var old = _tape[from < 0 ? from + _tape.Length : from];
            _dull = Tail.End(_dull + (old - _dull) * _dulling);
            _low = Tail.End(_low + (_dull - _low) * _thinning);
            var echo = _dull - _low;
            heard = sample * (1 - wet) + echo * wet;
            kept = Tail.End(sample * (1 - wet) + echo * Feedback * wet);
        }
        _tape[_at] = kept;
        if (++_at == _tape.Length) _at = 0;
        return heard;
    }
}

/// <summary>
/// A flanger: takes a very slightly late copy away from the sound, which hollows it out, and moves how late it is.
/// Taking it away instead of adding it thins the bass, so letting go is a small drop of its own.
/// </summary>
internal sealed class Jet(int sampleRate)
{
    private const float Shortest = 0.0003f, Longest = 0.007f;
    private const float BeatsPerSweep = 4;
    private const float Feedback = 0.6f;

    private readonly float[] _tape = new float[(int)(sampleRate * Longest) + 3];
    private readonly Fade _fade = new(sampleRate, 0.01f);
    private bool _wasOn;
    private int _at;
    private float _turn;

    /// <param name="beat">How long a beat is, in samples.</param>
    public float Next(float sample, bool on, float beat)
    {
        if (on && !_wasOn) _turn = 0;
        _wasOn = on;
        var wet = _fade.Next(on);
        var (heard, kept) = (sample, sample);
        if (wet > 0)
        {
            _turn += 1 / (beat * BeatsPerSweep);
            if (_turn >= 1) _turn -= 1;
            var down = 0.5f - 0.5f * MathF.Cos(MathF.Tau * _turn);
            // Even steps in pitch, which is how a sweep is heard.
            var delay = sampleRate * Shortest * MathF.Pow(Longest / Shortest, down);
            var whole = (int)delay;
            var (first, second) = (Back(whole), Back(whole + 1));
            var late = first + (second - first) * (delay - whole);
            kept = Tail.End(sample - Feedback * late);
            heard = sample - 0.9f * wet * late;
        }
        _tape[_at] = kept;
        if (++_at == _tape.Length) _at = 0;
        return heard;
    }

    private float Back(int samples)
    {
        var from = _at - samples;
        return _tape[from < 0 ? from + _tape.Length : from];
    }
}

/// <summary>Keeps only some of the samples, fewer and fewer over a bar, and rounds them to a few levels.</summary>
internal sealed class Crush(int sampleRate)
{
    private const float StartRate = 12000, EndRate = 2500;
    private const float Beats = 4;
    private const float Levels = 12;

    private readonly Fade _fade = new(sampleRate, 0.003f);
    private bool _wasOn;
    private float _progress;
    private float _untilNext;
    private float _kept;

    /// <param name="beat">How long a beat is, in samples.</param>
    public float Next(float sample, bool on, float beat)
    {
        if (on && !_wasOn) (_progress, _untilNext) = (0, 0);
        _wasOn = on;
        var wet = _fade.Next(on);
        if (wet == 0) return sample;

        _progress = MathF.Min(1, _progress + 1 / (beat * Beats));
        _untilNext -= StartRate * MathF.Pow(EndRate / StartRate, _progress) / sampleRate;
        if (_untilNext <= 0)
        {
            _untilNext += 1;
            _kept = MathF.Round(sample * Levels) / Levels;
        }
        return sample + (_kept - sample) * wet;
    }
}
