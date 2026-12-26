namespace FourOnTheFloor.Core;

/// <summary>The filter the knob moves, over everything or just the chords. Glides to where the knob is, so its 128 steps can't be heard.</summary>
internal sealed class LowPass(int sampleRate, float resonance = 1.1f)
{
    private const float Lowest = 80;
    private const float Highest = 18000;

    private readonly StateVariableFilter _filter = new(sampleRate);
    private readonly float _glide = 1 - MathF.Exp(-1f / (0.015f * sampleRate));
    private float _open = 1;

    /// <summary>0 is nearly shut, 1 is fully open.</summary>
    public float Open { get; set; } = 1;

    /// <param name="squelch">How many times its usual resonance to have.</param>
    public float Next(float sample, float squelch = 1)
    {
        _open += (Open - _open) * _glide;
        // Even steps in pitch, which is how a sweep is heard.
        return _filter.Next(sample, Lowest * MathF.Pow(Highest / Lowest, _open), resonance * squelch);
    }
}

/// <summary>A 12 dB per octave filter that stays stable while its cutoff moves.</summary>
internal sealed class StateVariableFilter(int sampleRate)
{
    private float _a;
    private float _b;

    /// <summary>What the last sample left around the cutoff.</summary>
    public float Band { get; private set; }

    /// <summary>What the last sample left above the cutoff.</summary>
    public float High { get; private set; }

    public void Reset() => (_a, _b) = (0, 0);

    /// <summary>Returns what is below the cutoff.</summary>
    /// <param name="q">Resonance: 0.7 is flat, higher whistles at the cutoff.</param>
    public float Next(float sample, float cutoff, float q)
    {
        var g = MathF.Tan(MathF.PI * MathF.Min(cutoff, sampleRate * 0.45f) / sampleRate);
        var k = 1 / q;
        var band = (_a + g * (sample - _b)) / (1 + g * (g + k));
        var low = _b + g * band;
        _a = Tail.End(2 * band - _a);
        _b = Tail.End(2 * low - _b);
        Band = band;
        High = sample - k * band - low;
        return low;
    }
}
