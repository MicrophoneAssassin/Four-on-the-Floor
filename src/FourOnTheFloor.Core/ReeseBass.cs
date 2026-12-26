namespace FourOnTheFloor.Core;

/// <summary>
/// The bass of jungle, called a Reese: three saws far enough out of tune to roll slowly against each other through a dark filter,
/// over a plain low tone that skips it. An accent throws the filter open and lets it fall shut. One note at a time, and it
/// slides like <see cref="AcidLine"/>, but slower.
/// </summary>
internal sealed class ReeseBass(int sampleRate)
{
    private readonly BassNote _note = new(sampleRate, slide: 0.04f, open: 0.004f, close: 0.025f, decay: 0.2f);
    private readonly StateVariableFilter _whistling = new(sampleRate);
    private readonly StateVariableFilter _steeper = new(sampleRate);
    private readonly Glide _knob = new(sampleRate, 0.015f);
    private readonly Glide _accent = new(sampleRate, 0.004f);
    private readonly Glide _snap = new(sampleRate, 0.006f);
    private float _first, _second = 0.37f, _third = 0.71f, _low; // Spread out, so the saws don't all jump at once.

    /// <summary>The filter knob: 0 leaves only the low tone, 1 is the whole snarl.</summary>
    public float Open { get; set; } = 1;

    public void Hit(int note, bool accented, int samples) => _note.Hit(note, accented, samples);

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

        var (up, down) = (_note.Step * 1.013f, _note.Step * 0.988f);
        var saws = ChordStab.Saw(_first, up) + ChordStab.Saw(_second, down) + 0.7f * ChordStab.Saw(_third, _note.Step);
        var low = MathF.Sin(MathF.Tau * _low);
        if ((_first += up) >= 1) _first -= 1;
        if ((_second += down) >= 1) _second -= 1;
        if ((_third += _note.Step) >= 1) _third -= 1;
        if ((_low += _note.Step) >= 1) _low -= 1;

        var accent = _accent.Next(_note.Accented ? 1 : 0);
        var cutoff = MathF.Min(11000, 80 * MathF.Pow(2, 5.6f * open + (0.4f + 1.4f * accent) * _snap.Next(_note.Envelope)));
        var filtered = _steeper.Next(_whistling.Next(saws, cutoff, (1.8f + 1.5f * accent) * squelch), cutoff, 0.7f);
        return (0.2f * MathF.Tanh(1.2f * filtered) + 0.165f * low) * _note.Level * (1 + 0.2f * accent);
    }
}
