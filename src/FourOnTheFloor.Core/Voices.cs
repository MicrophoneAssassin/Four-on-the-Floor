namespace FourOnTheFloor.Core;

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

/// <summary>A 90s piano chord: each string is a sine bent by another, so it starts hard and mellows as it rings.</summary>
/// <param name="notes">The chord, in semitones above the root.</param>
/// <param name="shine">How bright it is. 1 is a mellow piano.</param>
internal sealed class PianoStab(int sampleRate, int[] notes, float shine)
{
    private const float Length = 1.1f;
    private const float Attack = 0.0015f;

    /// <summary>A major chord with the root doubled an octave down and up, as house pianists play it.</summary>
    internal static readonly int[] Major = [-12, 0, 4, 7, 12];

    private readonly float[] _phases = new float[notes.Length];
    private readonly float[] _steps = new float[notes.Length];
    private float _time = Length;
    private float _velocity;

    public void Hit(int root, float velocity)
    {
        for (var i = 0; i < _phases.Length; i++)
        {
            _steps[i] = 440 * MathF.Pow(2, (root + notes[i] - 69) / 12f) / sampleRate;
            _phases[i] = i * 0.37f % 1;
        }
        (_time, _velocity) = (0, velocity);
    }

    public float Next()
    {
        if (_time >= Length) return 0;
        var bright = shine * (0.5f + 2.2f * _velocity * MathF.Exp(-_time / 0.12f));
        var hammer = 0.5f * shine * MathF.Exp(-_time / 0.02f);
        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            var angle = MathF.Tau * _phases[i];
            // The second one is slightly off, like a piano's double strings.
            sum += MathF.Sin(angle + bright * MathF.Sin(angle)) + 0.4f * MathF.Sin(2 * angle + 3 * _time) + hammer * MathF.Sin(7 * angle);
            _phases[i] += _steps[i];
            if (_phases[i] >= 1) _phases[i] -= 1;
        }
        var level = MathF.Min(1, _time / Attack) * MathF.Exp(-_time / 0.32f) * MathF.Min(1, (Length - _time) / 0.1f);
        _time += 1f / sampleRate;
        return sum / _phases.Length * level * _velocity;
    }
}

/// <summary>A rave stab: a minor chord of wide, sour saws that swoops into tune.</summary>
internal sealed class RaveStab(int sampleRate)
{
    private const float Length = 0.55f;

    /// <summary>A minor chord with the note an octave down underneath.</summary>
    private static readonly int[] Notes = [-12, 0, 3, 7, 12];

    private readonly float[] _phases = new float[Notes.Length * 2];
    private readonly float[] _steps = new float[Notes.Length * 2];
    private readonly StateVariableFilter _filter = new(sampleRate);
    private float _time = Length;
    private float _velocity;

    public void Hit(int root, float velocity)
    {
        for (var i = 0; i < _phases.Length; i++)
        {
            _steps[i] = 440 * MathF.Pow(2, (root + Notes[i / 2] - 69) / 12f) * (i % 2 == 0 ? 0.991f : 1.009f) / sampleRate;
            _phases[i] = i * 0.37f % 1;
        }
        _filter.Reset();
        (_time, _velocity) = (0, velocity);
    }

    public float Next()
    {
        if (_time >= Length) return 0;
        var bend = 1 - 0.12f * MathF.Exp(-_time / 0.018f);
        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            var step = _steps[i] * bend;
            sum += ChordStab.Saw(_phases[i], step);
            if ((_phases[i] += step) >= 1) _phases[i] -= 1;
        }
        var level = MathF.Min(1, _time / 0.002f) * MathF.Exp(-_time / 0.28f) * MathF.Min(1, (Length - _time) / 0.15f);
        _time += 1f / sampleRate;
        return MathF.Tanh(_filter.Next(sum / _phases.Length, 6500, 0.8f) * 2.2f) * level * _velocity * 1.1f;
    }
}
