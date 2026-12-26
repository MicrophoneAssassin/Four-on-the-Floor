namespace FourOnTheFloor.Core;

/// <summary>
/// The other lead of big beat: a surf guitar over a plain bass note. Unlike the other leads it isn't a steady wave through a filter. Each
/// string is a loop of sound, set going by a burst of hiss as a pick would, that loses its top as it rings. An accent bends up into
/// the note and adds the fifth, as a power chord. One note at a time, and it slides like <see cref="AcidLine"/>.
/// </summary>
internal sealed class SurfGuitar(int sampleRate)
{
    private readonly BassNote _note = new(sampleRate, slide: 0.03f, open: 0.001f, close: 0.018f, decay: 0.045f);
    private readonly PluckedString _root = new(sampleRate);
    private readonly PluckedString _fifth = new(sampleRate);
    private readonly StateVariableFilter _tone = new(sampleRate);
    private readonly StateVariableFilter _speaker = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private float _low;
    private float _shake;

    /// <summary>The filter knob: 0 leaves the bass and a muffled thump, 1 is all pick and amplifier.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples)
    {
        // A note slid into is hammered on, which is softer than being picked.
        var strength = _note.Hit(note, accented, samples) ? 1 : 0.6f;
        _root.Pluck(strength);
        if (_note.Accented) _fifth.Pluck(0.8f * strength);
    }

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (!_note.Next())
        {
            _root.Stop();
            _fifth.Stop();
            _tone.Reset();
            _speaker.Reset();
            return 0;
        }

        var accent = _accent.Next(_note.Accented ? 1 : 0);
        if ((_shake += 6.5f / sampleRate) >= 1) _shake -= 1;
        var shake = MathF.Sin(MathF.Tau * _shake);
        // An octave above the bass. An accent starts more than a semitone flat.
        var pitch = 2 * _note.Step * (1 - 0.09f * accent * _note.Envelope) * (1 + 0.004f * shake);
        var strings = _root.Next(pitch) + _fifth.Next(pitch * 1.4983f);
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_low += _note.Step) >= 1) _low -= 1;

        // Uneven, as a valve amplifier is.
        var driven = MathF.Tanh((2.4f + 1.2f * accent) * strings + 0.2f) - 0.197f;
        var cutoff = MathF.Min(10000, 150 * MathF.Pow(2, 6 * open + 0.5f * accent));
        var under = _tone.Next(driven, cutoff, 1.8f * squelch);
        var amplified = _speaker.Next(MathF.Tanh(1.2f * under + 0.5f * _tone.Band), 5000, 0.7f);
        return (0.45f * amplified * (1 - 0.12f * (1 + shake)) + 0.19f * low) * _note.Level * (1 + 0.15f * accent);
    }
}

/// <summary>One string: a loop as long as one wave, that gets a little duller each time round (Karplus-Strong).</summary>
internal sealed class PluckedString(int sampleRate)
{
    private const float Dulling = 0.3f;

    private readonly float[] _loop = new float[sampleRate / 20]; // Down to 20 Hz.
    private readonly Noise _noise = new();
    private int _at;
    private int _picking; // Samples of the pick left.
    private int _picked;
    private float _strength;
    private float _dull;
    private float _soft;
    private bool _still = true;

    public void Pluck(float strength) => (_strength, _picking, _still) = (strength, -1, false);

    public void Stop()
    {
        if (_still) return;
        Array.Clear(_loop);
        (_dull, _soft, _picking, _still) = (0, 0, 0, true);
    }

    /// <param name="step">How much of a wave goes by in each sample.</param>
    public float Next(float step)
    {
        if (_still) return 0;
        var length = Math.Clamp(1 / step, 4, _loop.Length - 2);
        // The pick lasts for one trip round the loop.
        if (_picking < 0) _picking = _picked = (int)length;

        // The dulling takes some time of its own, which would make it flat.
        var back = _at - (length - Dulling / (1 - Dulling));
        if (back < 0) back += _loop.Length;
        var before = (int)back;
        if (before >= _loop.Length) before = 0;
        var after = before + 1 == _loop.Length ? 0 : before + 1;
        var heard = _loop[before] + (_loop[after] - _loop[before]) * (back - (int)back);
        _dull = Tail.End(heard + (_dull - heard) * Dulling);

        var pick = 0f;
        var ring = 0.992f;
        if (_picking > 0)
        {
            _soft += (_noise.Next() - _soft) * 0.45f;
            pick = _soft * _strength * MathF.Sin(MathF.PI * _picking / _picked);
            // The pick stops most of what was still ringing.
            ring = 0.45f;
            _picking--;
        }
        _loop[_at] = ring * _dull + pick;
        if (++_at == _loop.Length) _at = 0;
        return heard + pick;
    }
}
