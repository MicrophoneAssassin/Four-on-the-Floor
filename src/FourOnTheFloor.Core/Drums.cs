namespace FourOnTheFloor.Core;

/// <summary>A kick: a sine that drops quickly in pitch, with a short click at the front.</summary>
internal sealed class Kick(int sampleRate)
{
    /// <param name="Drop">How far above <paramref name="Pitch"/> it starts, in hertz.</param>
    /// <param name="Drive">How hard it's pushed into distortion. 0 is clean.</param>
    private readonly record struct Shape(float Pitch, float Drop, float DropTime, float Decay, float Click, float Drive, float Length = 0.6f);

    private Shape _shape;
    private float _time = 1;
    private float _phase;
    private float _velocity;
    private float _last;
    private float _leftover;

    public void Hit(Sound sound, float velocity)
    {
        _shape = sound switch
        {
            Sound.Kick808 => new(43, 75, 0.035f, 0.26f, 0.12f, 0, 0.9f),
            Sound.HardKick => new(50, 240, 0.03f, 0.17f, 0.45f, 3.5f),
            Sound.DeepKick => new(45, 110, 0.02f, 0.13f, 0.1f, 0),
            Sound.ThumpKick => new(52, 150, 0.04f, 0.15f, 0.2f, 1.6f),
            Sound.BreakKick => new(62, 130, 0.022f, 0.085f, 0.3f, 1.8f, 0.35f),
            Sound.FatKick => new(51, 165, 0.03f, 0.13f, 0.4f, 2.8f, 0.5f),
            Sound.TightKick => new(54, 170, 0.018f, 0.1f, 0.3f, 2.2f, 0.4f),
            _ => new(48, 190, 0.028f, 0.17f, 0.35f, 0),
        };
        // What was still ringing fades out quickly, instead of stopping with a click.
        _leftover = _last;
        (_time, _phase, _velocity) = (0, 0, velocity);
    }

    public float Next()
    {
        if (_time >= _shape.Length) return _last = 0;
        var pitch = _shape.Pitch + _shape.Drop * MathF.Exp(-_time / _shape.DropTime);
        _phase += pitch / sampleRate;
        _phase -= MathF.Floor(_phase);

        var sound = MathF.Sin(MathF.Tau * _phase) * MathF.Exp(-_time / _shape.Decay)
            + MathF.Sin(MathF.Tau * 1800 * _time) * MathF.Exp(-_time / 0.003f) * _shape.Click;
        if (_shape.Drive > 0) sound = MathF.Tanh(sound * _shape.Drive) * 0.72f;
        // Fades the last stretch to nothing so the end doesn't click.
        var end = MathF.Min(1, (_shape.Length - _time) / 0.05f);
        var old = _leftover * MathF.Exp(-_time / 0.002f);
        _time += 1f / sampleRate;
        return _last = sound * end * _velocity + old;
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

/// <summary>The clap row: claps are quick bursts of hiss and a tail, like several hands not quite together.</summary>
internal sealed class Clap(int sampleRate)
{
    private const float Gap = 0.011f;

    private readonly Noise _noise = new();
    private readonly StateVariableFilter _filter = new(sampleRate);
    private Sound _sound;
    private float _length;
    private float _time = 1;
    private float _velocity;

    public void Hit(Sound sound, float velocity) =>
        (_sound, _length, _time, _velocity) = (sound, sound switch { Sound.BigClap => 0.7f, Sound.DustyClap => 0.35f, Sound.FatSnare => 0.32f, _ => 0.4f }, 0, velocity);

    public float Next()
    {
        if (_time >= _length) return 0;
        var noise = _noise.Next();
        float sound;
        switch (_sound)
        {
            case Sound.Snare:
                _filter.Next(noise, 1800, 0.8f);
                sound = _filter.High * 0.42f * MathF.Exp(-_time / 0.075f)
                    + (0.6f * Tone(185) + 0.35f * Tone(330)) * MathF.Exp(-_time / 0.05f);
                break;
            case Sound.Rim:
                _filter.Next(noise, 3000, 1);
                sound = (0.7f * Tone(1720) + 0.6f * Tone(510)) * MathF.Exp(-_time / 0.012f) + _filter.Band * MathF.Exp(-_time / 0.004f);
                break;
            case Sound.Crack:
                // A short snare with a second hand landing just after it.
                _filter.Next(noise, 2300, 1.2f);
                sound = (0.8f * _filter.Band + 0.35f * _filter.High) * (MathF.Exp(-_time / 0.03f) + (_time < 0.013f ? 0 : 0.7f * MathF.Exp(-(_time - 0.013f) / 0.045f)))
                    + 0.55f * Tone(240) * MathF.Exp(-_time / 0.025f);
                break;
            case Sound.BreakSnare:
                // Tuned high and pushed, like one from an old funk record played too fast.
                _filter.Next(noise, 3400, 0.9f);
                sound = MathF.Tanh(2.2f * ((0.55f * _filter.Band + 0.3f * _filter.High) * MathF.Exp(-_time / 0.06f)
                    + (0.6f * Tone(262) + 0.3f * Tone(431)) * MathF.Exp(-_time / 0.035f))) * 1.2f;
                break;
            case Sound.FatSnare:
                // Low, with a burst of room behind it that's cut off instead of dying away, as if squashed on an old sampler.
                _filter.Next(noise, 2100, 0.8f);
                var room = _time < 0.13f ? 0.4f : 0.4f * MathF.Exp(-(_time - 0.13f) / 0.018f);
                sound = MathF.Tanh(1.9f * ((0.5f * _filter.Band + 0.35f * _filter.High) * (MathF.Exp(-_time / 0.045f) + room)
                    + (0.75f * Tone(192) + 0.3f * Tone(318)) * MathF.Exp(-_time / 0.05f))) * 1.15f;
                break;
            case Sound.DustyClap:
                // Held low and pushed, like a clap on a worn record.
                var hands = MathF.Min(2, MathF.Floor(_time / Gap));
                _filter.Next(noise, 1050, 1.3f);
                sound = MathF.Tanh(_filter.Band * 3.5f) * 0.62f * MathF.Exp(-(_time - hands * Gap) / (hands < 2 ? 0.006f : 0.055f));
                break;
            default:
                var tail = _sound == Sound.BigClap ? 0.16f : 0.07f;
                var bursts = _sound == Sound.BigClap ? 5 : 3;
                var burst = MathF.Min(bursts, MathF.Floor(_time / Gap));
                _filter.Next(noise, _sound == Sound.BigClap ? 1100 : 1300, 1.6f);
                sound = _filter.Band * 2 * MathF.Exp(-(_time - burst * Gap) / (burst < bursts ? 0.005f : tail));
                break;
        }
        var end = MathF.Min(1, (_length - _time) / 0.05f);
        _time += 1f / sampleRate;
        return sound * end * _velocity;
    }

    private float Tone(float hertz) => MathF.Sin(MathF.Tau * hertz * _time);
}

/// <summary>One hat or cymbal. The groovebox shares one between the hats, so a closed hat cuts an open one short, like a real pair.</summary>
internal sealed class Hat(int sampleRate)
{
    // Out-of-tune square waves, as the TR-808 makes its metal from.
    private static readonly float[] Metal = [205.3f, 304.4f, 369.6f, 522.7f, 540, 800];

    private readonly Noise _noise = new();
    private readonly StateVariableFilter _filter = new(sampleRate);
    private readonly float[] _phases = new float[Metal.Length];
    private Sound _sound;
    private bool _high;
    private float _phase;
    private float _held; // The noise DustyHat or BreakHat is holding.
    private float _length;
    private float _time = 2;
    private float _decay;
    private float _velocity;

    public void Hit(Sound sound, float velocity)
    {
        (_sound, _time, _velocity) = (sound, 0, velocity);
        (_decay, _length) = sound switch
        {
            Sound.MetalHat => (0.03f, 0.3f),
            Sound.Shaker => (0.035f, 0.3f),
            Sound.Tick => (0.007f, 0.1f),
            Sound.Tambourine => (0.05f, 0.35f),
            Sound.Conga => (0.075f, 0.45f),
            Sound.DustyHat => (0.028f, 0.25f),
            Sound.BreakHat => (0.04f, 0.3f),
            Sound.OpenMetal => (0.15f, 0.6f),
            Sound.Ride => (0.32f, 1.2f),
            Sound.Splash => (0.28f, 1.2f),
            Sound.Open909 => (0.13f, 0.5f),
            _ => (0.025f, 0.5f),
        };
        // Two drums, played in turn.
        if (sound == Sound.Conga) (_high, _phase) = (!_high, 0);
    }

    public float Next()
    {
        if (_time >= _length) return 0;
        var level = MathF.Exp(-_time / _decay) * MathF.Min(1, (_length - _time) / 0.05f);
        var noise = _noise.Next();
        float sound;
        switch (_sound)
        {
            case Sound.MetalHat or Sound.OpenMetal:
                _filter.Next(Clang(1), 6500, 1);
                sound = _filter.High * 1.5f;
                break;
            case Sound.Ride:
                _filter.Next(Clang(1.7f) + 0.25f * noise, 5000, 1);
                // The bell, which is what makes it a ride and not a crash.
                sound = _filter.High * 0.8f + 0.12f * MathF.Sin(MathF.Tau * 3150 * _time) + 0.08f * MathF.Sin(MathF.Tau * 4730 * _time);
                break;
            case Sound.Shaker:
                _filter.Next(noise, 6000, 1.2f);
                sound = _filter.Band * 1.6f * MathF.Min(1, _time / 0.014f);
                break;
            case Sound.Tambourine:
                // Jingles: metal much higher than a hat's, shaken twice.
                _filter.Next(Clang(2.6f) + 0.5f * noise, 8000, 1.5f);
                sound = _filter.High * (_time < 0.022f ? 0.7f : 1.1f);
                break;
            case Sound.Conga:
                _phase += (_high ? 345 : 215) * (1 + 0.35f * MathF.Exp(-_time / 0.012f)) / sampleRate;
                _filter.Next(noise, 1900, 1.5f);
                sound = 1.5f * MathF.Sin(MathF.Tau * _phase) * MathF.Min(1, _time / 0.001f) + 1.2f * _filter.Band * MathF.Exp(-_time / 0.006f);
                break;
            case Sound.Splash:
                _filter.Next(noise, 4200, 0.8f);
                sound = _filter.High * 0.75f;
                break;
            case Sound.BreakHat:
                // Loose cymbals, held for a moment like DustyHat but brighter, with a little metal in them.
                if ((_phase += 22000f / sampleRate) >= 1) (_phase, _held) = (_phase - 1, noise);
                _filter.Next(_held + 0.4f * Clang(1.4f), 7000, 0.9f);
                sound = _filter.Band * 1.2f;
                break;
            case Sound.DustyHat:
                // Each bit of noise is held for a moment, which gives it the grain of an old sampler.
                if ((_phase += 14000f / sampleRate) >= 1) (_phase, _held) = (_phase - 1, noise);
                _filter.Next(_held, 6200, 1.1f);
                sound = _filter.Band * 1.5f;
                break;
            default:
                _filter.Next(noise, 7500, 1);
                sound = _filter.High;
                break;
        }
        _time += 1f / sampleRate;
        return sound * level * _velocity;
    }

    private float Clang(float higher)
    {
        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            sum += _phases[i] < 0.5f ? 1 : -1;
            _phases[i] += Metal[i] * higher / sampleRate;
            if (_phases[i] >= 1) _phases[i] -= 1;
        }
        return sum / 3;
    }
}
