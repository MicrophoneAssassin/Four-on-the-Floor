namespace FourOnTheFloor.Core;

/// <summary>A 909-style kick: a sine that drops quickly in pitch, with a short click at the front.</summary>
internal sealed class Kick(int sampleRate)
{
    private const float Length = 0.6f;

    private float _time = Length;
    private float _phase;
    private float _velocity;

    public void Hit(float velocity) => (_time, _phase, _velocity) = (0, 0, velocity);

    public float Next()
    {
        if (_time >= Length) return 0;
        var pitch = 48 + 190 * MathF.Exp(-_time / 0.028f);
        _phase += pitch / sampleRate;
        _phase -= MathF.Floor(_phase);

        var body = MathF.Sin(MathF.Tau * _phase) * MathF.Exp(-_time / 0.17f);
        var click = MathF.Sin(MathF.Tau * 1800 * _time) * MathF.Exp(-_time / 0.003f) * 0.35f;
        // Fades the last stretch to nothing so the end doesn't click.
        var end = MathF.Min(1, (Length - _time) / 0.05f);
        _time += 1f / sampleRate;
        return (body + click) * end * _velocity;
    }
}

/// <summary>Hiss. The same every run, so tests can rely on it.</summary>
internal sealed class Noise
{
    private uint _state = 0x9E3779B9;

    /// <summary>From -1 to 1.</summary>
    public float Next()
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return _state / (float)uint.MaxValue * 2 - 1;
    }
}

/// <summary>A clap: three quick bursts of hiss and a longer tail, like several hands not quite together.</summary>
internal sealed class Clap(int sampleRate)
{
    private const float Length = 0.4f;
    private const float Gap = 0.011f;

    private readonly Noise _noise = new();
    private readonly StateVariableFilter _filter = new(sampleRate);
    private float _time = Length;
    private float _velocity;

    public void Hit(float velocity) => (_time, _velocity) = (0, velocity);

    public float Next()
    {
        if (_time >= Length) return 0;
        var burst = MathF.Min(3, MathF.Floor(_time / Gap));
        var level = MathF.Exp(-(_time - burst * Gap) / (burst < 3 ? 0.005f : 0.07f));
        var end = MathF.Min(1, (Length - _time) / 0.05f);
        _filter.Next(_noise.Next(), 1300, 1.6f);
        _time += 1f / sampleRate;
        return _filter.Band * level * end * _velocity * 2;
    }
}

/// <summary>Closed and open hats. They share one voice, so a closed hat cuts an open one short, like a real pair.</summary>
internal sealed class Hat(int sampleRate)
{
    private const float Length = 0.5f;

    private readonly Noise _noise = new();
    private readonly StateVariableFilter _filter = new(sampleRate);
    private float _time = Length;
    private float _decay;
    private float _velocity;

    public void Hit(bool open, float velocity) => (_time, _decay, _velocity) = (0, open ? 0.13f : 0.025f, velocity);

    public float Next()
    {
        if (_time >= Length) return 0;
        var level = MathF.Exp(-_time / _decay) * MathF.Min(1, (Length - _time) / 0.05f);
        _filter.Next(_noise.Next(), 7500, 1);
        _time += 1f / sampleRate;
        return _filter.High * level * _velocity;
    }
}

/// <summary>Sidechain pump: turns the chords down when a kick hits, then lets them swell back before the next beat.</summary>
internal sealed class Pump(int sampleRate)
{
    private const float Attack = 0.005f;
    private const float Release = 0.3f;

    private float _duck;
    private float _target;
    private float _amount;

    /// <summary>A soft kick ducks less than a hard one.</summary>
    public void Hit(float velocity) => _target = velocity;

    /// <summary>What to multiply the chords by. Every change is a slope, never a jump, so it doesn't click.</summary>
    /// <param name="amount">0 does nothing, 1 goes down to silence.</param>
    public float Next(float amount)
    {
        if (_duck < _target)
        {
            _duck = MathF.Min(_target, _duck + 1 / (Attack * sampleRate));
        }
        else
        {
            _target = 0;
            _duck = MathF.Max(0, _duck - 1 / (Release * sampleRate));
        }

        var most = 1 / (0.02f * sampleRate);
        _amount = Math.Clamp(amount, _amount - most, _amount + most);
        return 1 - _amount * _duck * _duck * (3 - 2 * _duck);
    }
}

/// <summary>A short house chord: two slightly detuned saws per note, through a filter that snaps shut.</summary>
internal sealed class ChordStab(int sampleRate)
{
    private const float Length = 0.9f;
    private const float Attack = 0.002f;

    /// <summary>A minor 9th, in semitones above the root.</summary>
    internal static readonly int[] Notes = [0, 3, 7, 10, 14];

    private readonly float[] _phases = new float[Notes.Length * 2];
    private readonly float[] _steps = new float[Notes.Length * 2];
    private readonly StateVariableFilter _filter = new(sampleRate);
    private float _time = Length;
    private float _velocity;

    public void Hit(int root, float velocity)
    {
        for (var i = 0; i < _phases.Length; i++)
        {
            var pitch = 440 * MathF.Pow(2, (root + Notes[i / 2] - 69) / 12f);
            _steps[i] = pitch * (i % 2 == 0 ? 0.997f : 1.003f) / sampleRate;
            // Spread out, so ten saws don't all jump at once.
            _phases[i] = i * 0.37f % 1;
        }
        _filter.Reset();
        (_time, _velocity) = (0, velocity);
    }

    public float Next()
    {
        if (_time >= Length) return 0;
        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            sum += Saw(_phases[i], _steps[i]);
            _phases[i] += _steps[i];
            if (_phases[i] >= 1) _phases[i] -= 1;
        }

        var cutoff = 350 + 5000 * _velocity * MathF.Exp(-_time / 0.11f);
        var level = MathF.Min(1, _time / Attack) * MathF.Exp(-_time / 0.22f) * MathF.Min(1, (Length - _time) / 0.05f);
        _time += 1f / sampleRate;
        return _filter.Next(sum / _phases.Length, cutoff, 0.9f) * level * _velocity * 2;
    }

    /// <summary>A saw wave with its jump smoothed (PolyBLEP), so high notes don't ring with false tones.</summary>
    internal static float Saw(float phase, float step)
    {
        var value = 2 * phase - 1;
        if (phase < step)
        {
            var t = phase / step;
            value -= t + t - t * t - 1;
        }
        else if (phase > 1 - step)
        {
            var t = (phase - 1) / step;
            value -= t * t + t + t + 1;
        }
        return value;
    }
}

/// <summary>The same chord on a 90s house organ: a hollow tone with a knock at the front, held short.</summary>
internal sealed class OrganStab(int sampleRate)
{
    private const float Length = 0.5f;
    private const float Attack = 0.002f;

    private readonly float[] _phases = new float[ChordStab.Notes.Length];
    private readonly float[] _steps = new float[ChordStab.Notes.Length];
    private float _time = Length;
    private float _velocity;

    public void Hit(int root, float velocity)
    {
        for (var i = 0; i < _phases.Length; i++)
        {
            _steps[i] = 440 * MathF.Pow(2, (root + ChordStab.Notes[i] - 69) / 12f) / sampleRate;
            _phases[i] = i * 0.37f % 1;
        }
        (_time, _velocity) = (0, velocity);
    }

    public float Next()
    {
        if (_time >= Length) return 0;
        var knock = MathF.Exp(-_time / 0.035f);
        var (second, third) = (0.35f + 0.5f * knock, 0.22f + 0.8f * knock);
        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * _phases[i]);
            // The octave above and the fifth above that, worked out from the note itself.
            sum += sin + second * 2 * sin * cos + third * sin * (3 - 4 * sin * sin);
            _phases[i] += _steps[i];
            if (_phases[i] >= 1) _phases[i] -= 1;
        }

        var level = MathF.Min(1, _time / Attack) * MathF.Exp(-_time / 0.3f) * MathF.Min(1, (Length - _time) / 0.2f);
        _time += 1f / sampleRate;
        return sum / _phases.Length * level * _velocity;
    }
}
