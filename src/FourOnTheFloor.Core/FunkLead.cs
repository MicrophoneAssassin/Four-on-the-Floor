namespace FourOnTheFloor.Core;

/// <summary>
/// Leads for big beat that sound lifted from old records, each over a plain bass note: a clavinet through a wah pedal, a horn section,
/// and a record being scratched. One note at a time, and they slide like <see cref="AcidLine"/>.
/// </summary>
internal sealed class FunkLead(int sampleRate)
{
    // Three horn players on the root, the fifth and the octave, and one more on the root who's slightly out of tune.
    private static readonly float[] Players = [1, 1.4983f, 2.004f, 0.994f];

    private readonly BassNote _note = new(sampleRate, slide: 0.03f, open: 0.0015f, close: 0.014f, decay: 0.1f);
    private readonly StateVariableFilter _tone = new(sampleRate);
    private readonly StateVariableFilter _second = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _shape = new(sampleRate, 0.002f); // Smooths the start of a note that comes while the last still sounds.
    private readonly Noise _noise = new();
    private readonly float[] _phases = [0, 0.37f, 0.71f, 0.13f];
    private Sound _sound = Sound.Clavinet;
    private float _low;
    private float _time;

    /// <summary>The filter knob: 0 leaves the bass and a murmur, 1 is all bite.</summary>
    public float Open { get; set; } = 1;

    public void Hit(Sound sound, int note, bool accented, int samples)
    {
        var fresh = _note.Hit(note, accented, samples);
        // A key or a record starts again on every note, but horns slide in one breath.
        if (fresh || sound != Sound.Horns) _time = 0;
        _sound = sound;
    }

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (!_note.Next())
        {
            _tone.Reset();
            _second.Reset();
            return 0;
        }

        var accent = _accent.Next(_note.Accented ? 1 : 0);
        var lead = _sound switch
        {
            Sound.Horns => Horns(open, accent, squelch),
            Sound.Scratch => Scratch(open, accent, squelch),
            _ => Clavinet(open, accent, squelch),
        };
        _time += 1f / sampleRate;
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_low += _note.Step) >= 1) _low -= 1;
        return (lead + 0.18f * low) * _note.Level * (1 + 0.15f * accent);
    }

    /// <summary>A thin, sharp pulse with a tap at the front. The knob moves a narrow band through it, as a wah pedal does, instead of taking the top off.</summary>
    private float Clavinet(float open, float accent, float squelch)
    {
        var step = 2 * _note.Step;
        var pulse = Wave(0, step) - ChordStab.Saw(Wrap(_phases[0] + 0.09f), step);
        Move(0, step);
        var tap = _noise.Next() * MathF.Exp(-_time / 0.003f);
        var level = _shape.Next(0.3f + 0.7f * MathF.Exp(-_time / 0.11f));
        // The pedal is stepped on harder for an accent.
        var cutoff = MathF.Min(4500, 260 * MathF.Pow(2, 4.2f * open + (0.4f + 0.9f * accent) * MathF.Exp(-_time / 0.07f)));
        _tone.Next((pulse + 0.5f * tap) * level, cutoff, 2.6f * squelch);
        // A little above the band is let through as it opens, or it would sound like a telephone.
        return 0.36f * MathF.Tanh(2.2f * _tone.Band + 0.2f * open * _tone.High);
    }

    /// <summary>Stabs that swell up into the note. They get brighter as they get louder, as horns do.</summary>
    private float Horns(float open, float accent, float squelch)
    {
        var step = 4 * _note.Step * (1 - 0.07f * MathF.Exp(-_time / 0.025f)); // They reach up for it.
        var sum = 0f;
        for (var i = 0; i < _phases.Length; i++)
        {
            sum += Wave(i, step * Players[i]);
            Move(i, step * Players[i]);
        }
        var swell = _shape.Next((1 - MathF.Exp(-_time / 0.018f)) * (0.6f + 0.4f * MathF.Exp(-_time / 0.16f)));
        var breath = 0.25f * _noise.Next() * MathF.Exp(-_time / 0.03f);
        var cutoff = MathF.Min(9000, 170 * MathF.Pow(2, 4.4f * open + (1.1f + 0.5f * accent) * swell));
        var under = _tone.Next(0.4f * sum + breath, cutoff, 0.9f * squelch);
        // Every horn has a ring of its own around here, whatever the note.
        _second.Next(under, 1150, 1.6f);
        return 0.34f * MathF.Tanh(1.3f * under + 0.9f * _second.Band) * swell;
    }

    /// <summary>A hand pushes the record forward, pulls it back and lets it go: a zip up and down before the note, or two for an accent.</summary>
    private float Scratch(float open, float accent, float squelch)
    {
        var pushes = _note.Accented ? 2 : 1;
        const float push = 0.05f;
        var pushing = _time < pushes * push;
        // How fast the record goes round: as the hand moves, then up to speed.
        var speed = pushing ? 0.15f + 2.6f * MathF.Abs(MathF.Sin(MathF.PI * 2 * _time / push)) : 1 - 0.6f * MathF.Exp(-(_time - pushes * push) / 0.012f);
        var smooth = _shape.Next(speed);
        var step = 4 * _note.Step * smooth;
        // What's on the record is a hollow, nasal voice.
        var (sin, cos) = MathF.SinCos(MathF.Tau * _phases[0]);
        var voice = MathF.Sin(MathF.Tau * _phases[1] + (1.2f + 1.4f * open) * sin) + 0.3f * cos;
        Move(0, step);
        Move(1, step * 0.5f);
        var cutoff = MathF.Min(9000, 220 * MathF.Pow(2, 4.3f * open) * (0.4f + 0.6f * smooth));
        // Needle noise, which goes up and down with the record.
        var hiss = _noise.Next() * (pushing ? 0.55f : 0.05f) * MathF.Min(1, smooth);
        var under = _tone.Next(0.7f * voice + hiss, cutoff, 1.6f * squelch);
        return 0.3f * MathF.Tanh(1.3f * under + 0.8f * _tone.Band) * MathF.Min(1, 0.2f + smooth);
    }

    private float Wave(int at, float step) => ChordStab.Saw(_phases[at], step);

    private void Move(int at, float step) => _phases[at] = Wrap(_phases[at] + step);

    private static float Wrap(float phase) => phase >= 1 ? phase - 1 : phase;
}
