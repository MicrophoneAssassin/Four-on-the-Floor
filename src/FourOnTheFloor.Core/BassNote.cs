namespace FourOnTheFloor.Core;

/// <summary>
/// The note a bass is playing: its pitch, how loud it is, and how far the snap at its front has died away. It plays one note
/// at a time. A note that starts before the last has ended slides up or down to it instead of starting afresh.
/// </summary>
/// <param name="slide">How long a slide takes, in seconds, as the rest are.</param>
/// <param name="open">How long a note takes to come in.</param>
/// <param name="close">How long it takes to go once it's let go.</param>
/// <param name="decay">How long the snap lasts.</param>
internal sealed class BassNote(int sampleRate, float slide, float open, float close, float decay)
{
    private const int Down = 24; // As the acid line does.

    private readonly float _sliding = 1 - MathF.Exp(-1 / (slide * sampleRate));
    private readonly float _opening = 1 - MathF.Exp(-1 / (open * sampleRate));
    private readonly float _closing = 1 - MathF.Exp(-1 / (close * sampleRate));
    private readonly float _decay = MathF.Exp(-1 / (decay * sampleRate));
    private float _wantedStep;
    private int _left; // Samples until the note is let go.

    /// <summary>How much of a wave goes by in each sample.</summary>
    public float Step { get; private set; }

    /// <summary>From 1 at the front of a note towards 0.</summary>
    public float Envelope { get; private set; }

    public float Level { get; private set; }

    public bool Accented { get; private set; }

    /// <param name="samples">How long the note is held.</param>
    /// <returns>Whether it starts afresh, instead of sliding from the last.</returns>
    public bool Hit(int note, bool accented, int samples)
    {
        _wantedStep = 440 * MathF.Pow(2, (note - Down - 69) / 12f) / sampleRate;
        var fresh = _left <= 0;
        if (fresh) (Step, Envelope, Accented) = (_wantedStep, 1, accented);
        _left = samples;
        return fresh;
    }

    /// <summary>Moves on by a sample. Returns false if there's nothing to hear.</summary>
    public bool Next()
    {
        if (_left > 0)
        {
            _left--;
            Level += (1 - Level) * _opening;
        }
        else if (Level > 0)
        {
            Level -= Level * _closing;
            if (Level < 1e-4f) Level = 0;
        }
        if (Level == 0) return false;
        Step += (_wantedStep - Step) * _sliding;
        Envelope *= _decay;
        return true;
    }
}
