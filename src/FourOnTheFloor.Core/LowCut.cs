namespace FourOnTheFloor.Core;

/// <summary>Takes the low end out of the whole sound, like the bass knob on a DJ mixer. At 0 it changes nothing at all.</summary>
internal sealed class LowCut(int sampleRate)
{
    private const float Lowest = 20;
    private const float Highest = 1200;

    private readonly StateVariableFilter _filter = new(sampleRate);
    private readonly Glide _moving = new(sampleRate, 0.015f);

    /// <param name="amount">From 0, which is off, to 1.</param>
    public float Next(float sample, float amount)
    {
        amount = _moving.Next(amount);
        // Runs even when it's off, so turning it up doesn't click.
        _filter.Next(sample, Lowest * MathF.Pow(Highest / Lowest, amount), 0.8f);
        // Fades in over the first few percent, where the filter only takes out what can't be heard.
        return sample + MathF.Min(1, amount * 20) * (_filter.High - sample);
    }
}
