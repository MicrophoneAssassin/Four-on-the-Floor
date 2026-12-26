namespace FourOnTheFloor.Core;

/// <summary>
/// The bass of speed garage: two hollow tones slightly out of tune, whose shape keeps moving, so they churn against
/// each other over a plain low tone that skips the filter. An accent swoops down into its note from an octave above.
/// One note at a time, and it slides like <see cref="AcidLine"/>, but slower.
/// </summary>
internal sealed class WarpBass(int sampleRate)
{
    private readonly BassNote _note = new(sampleRate, slide: 0.06f, open: 0.003f, close: 0.02f, decay: 0.15f);
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.003f);
    private readonly Glide _snap = new(sampleRate, 0.004f);
    private readonly float _swooping = MathF.Exp(-1 / (0.045f * sampleRate));
    private float _first, _second, _low;
    private float _turn; // Where the slow change of shape has got to.
    private float _swoop; // How far above the note it still is, in octaves.

    /// <summary>The filter knob: 0 leaves only the low tone, 1 is the whole churn.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples)
    {
        if (_note.Hit(note, accented, samples)) _swoop = accented ? 1 : 0;
    }

    /// <param name="squelch">How many times its usual whistle the filter has.</param>
    public float Next(float squelch = 1)
    {
        var open = _knob.Next(Open);
        if (!_note.Next())
        {
            _whistling.Reset();
            _steeper.Reset();
            return 0;
        }

        var step = _swoop > 0 ? _note.Step * MathF.Pow(2, _swoop) : _note.Step;
        if ((_swoop *= _swooping) < 1e-3f) _swoop = 0;
        var (up, down) = (step * 1.006f, step * 0.994f);
        var turn = MathF.Sin(MathF.Tau * _turn);
        if ((_turn += 0.4f / sampleRate) >= 1) _turn -= 1;
        // They move in opposite directions, so there's always one that's thin and one that's full.
        var churn = Pulse(_first, up, 0.32f + 0.18f * turn) + Pulse(_second, down, 0.32f - 0.18f * turn);
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_first += up) >= 1) _first -= 1;
        if ((_second += down) >= 1) _second -= 1;
        if ((_low += step) >= 1) _low -= 1;

        var accent = _accent.Next(_note.Accented ? 1 : 0);
        var cutoff = MathF.Min(11000, 75 * MathF.Pow(2, 5.6f * open + (0.7f + 1.5f * accent) * _snap.Next(_note.Envelope)));
        var filtered = _steeper.Next(_whistling.Next(churn, cutoff, (3 + 3.5f * accent) * squelch), cutoff, 0.7f);
        return (0.27f * MathF.Tanh(1.1f * filtered) + 0.2f * low) * _note.Level * (1 + 0.2f * accent);
    }

    /// <summary>A square wave that's only up for part of each turn: two saws that far apart.</summary>
    private static float Pulse(float phase, float step, float width) =>
        ChordStab.Saw(phase, step) - ChordStab.Saw(phase + width < 1 ? phase + width : phase + width - 1, step);
}
