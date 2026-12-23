using System.Collections.Concurrent;

namespace FourOnTheFloor.Core;

/// <summary>
/// Makes all the sound. Anything can ask for a sound from any thread; one audio thread calls <see cref="Read"/>,
/// which never allocates or waits, since either could cause a click.
/// </summary>
public sealed class Groovebox
{
    public const int DefaultBpm = 124, SlowestBpm = 100, FastestBpm = 140;

    /// <summary>Swing is how much of each pair of steps the first one gets, in percent. 50 is straight.</summary>
    public const int Straight = 50, MostSwing = 70;

    public const int DefaultPump = 50;

    private enum Kind { Kick, Loop, Chord, Filter }

    private readonly record struct Request(Kind Kind, int Note, float Amount);

    private readonly ConcurrentQueue<Request> _requests = new();
    private readonly Kick _kick;
    private readonly Clap _clap;
    private readonly Hat _hat;
    private readonly ChordStab[] _chords;
    private readonly Pump _pumping;
    private readonly Echo _echoing;
    private readonly Reverb _reverbing;
    private readonly LowPass _filter;
    private readonly double _samplesPerMinute;
    private int _nextChord;
    private bool _looping;
    private int _nextStep;
    private double _untilStep;
    private int _playingStep = -1;
    private Pattern _pattern;
    private int _bpm = DefaultBpm;
    private int _swing = Straight;
    private int _pump = DefaultPump;
    private int _echo;
    private int _reverb;
    private int _lastChord = 57;

    /// <param name="pattern">What the loop plays. Left out, it's a kick on every beat.</param>
    public Groovebox(int sampleRate, Pattern? pattern = null)
    {
        _pattern = pattern ?? new();
        _kick = new(sampleRate);
        _clap = new(sampleRate);
        _hat = new(sampleRate);
        _chords = [.. Enumerable.Range(0, 6).Select(_ => new ChordStab(sampleRate))];
        _pumping = new(sampleRate);
        _echoing = new(sampleRate, SlowestBpm);
        _reverbing = new(sampleRate);
        _filter = new(sampleRate);
        _samplesPerMinute = sampleRate * 60.0;
    }

    /// <summary>What the loop plays. Change it or swap it any time: a new one carries on from the same step.</summary>
    public Pattern Pattern
    {
        get => Volatile.Read(ref _pattern);
        set => Volatile.Write(ref _pattern, value);
    }

    /// <summary>Beats per minute. A change is heard from the next step.</summary>
    public int Bpm
    {
        get => Volatile.Read(ref _bpm);
        set => Volatile.Write(ref _bpm, Math.Clamp(value, SlowestBpm, FastestBpm));
    }

    /// <summary>From <see cref="Straight"/> to <see cref="MostSwing"/>: more makes every second step later.</summary>
    public int Swing
    {
        get => Volatile.Read(ref _swing);
        set => Volatile.Write(ref _swing, Math.Clamp(value, Straight, MostSwing));
    }

    /// <summary>How far each kick turns the chords down, in percent. 0 is off, 100 is down to silence.</summary>
    public int Pump
    {
        get => Volatile.Read(ref _pump);
        set => Volatile.Write(ref _pump, Math.Clamp(value, 0, 100));
    }

    /// <summary>How much of the chords goes into the echo, in percent. 0 is off.</summary>
    public int Echo
    {
        get => Volatile.Read(ref _echo);
        set => Volatile.Write(ref _echo, Math.Clamp(value, 0, 100));
    }

    /// <summary>How much of the chords and clap goes into the reverb, in percent. 0 is off.</summary>
    public int Reverb
    {
        get => Volatile.Read(ref _reverb);
        set => Volatile.Write(ref _reverb, Math.Clamp(value, 0, 100));
    }

    /// <summary>The step playing now, or -1 when the loop is stopped.</summary>
    public int PlayingStep => Volatile.Read(ref _playingStep);

    /// <summary>Where the filter is set: 0 is nearly shut, 1 is fully open.</summary>
    public float FilterOpen { get; private set; } = 1;

    /// <param name="velocity">How hard, from 0 to 1.</param>
    public void HitKick(float velocity) => _requests.Enqueue(new(Kind.Kick, 0, velocity));

    /// <summary>Starts the pattern from its first step, straight away, or stops it.</summary>
    public void ToggleLoop() => _requests.Enqueue(new(Kind.Loop, 0, 0));

    /// <summary>Plays a minor 9th chord from one note.</summary>
    /// <param name="root">MIDI note number, where 60 is middle C.</param>
    public void PlayChord(int root, float velocity)
    {
        // A pattern can't hold note 0, because that means the step is off.
        if (root > 0) Volatile.Write(ref _lastChord, root);
        _requests.Enqueue(new(Kind.Chord, root, velocity));
    }

    /// <summary>
    /// The root of the last chord anyone played, by MIDI or computer keys. The pattern's own chords don't count.
    /// </summary>
    public int LastChord => Volatile.Read(ref _lastChord);

    /// <summary>Adds a step to the pattern, or takes it out. A chord step gets the <see cref="LastChord"/>.</summary>
    public void ToggleStep(Track track, int step) => ToggleStep(Pattern, track, step);

    /// <summary>The same, for a pattern that might not be the one playing.</summary>
    public void ToggleStep(Pattern pattern, Track track, int step) =>
        pattern[track, step] = pattern[track, step] != 0 ? 0 : track == Track.Chord ? LastChord : Pattern.On;

    /// <param name="open">0 is nearly shut, 1 is fully open.</param>
    public void SetFilter(float open)
    {
        FilterOpen = Math.Clamp(open, 0, 1);
        _requests.Enqueue(new(Kind.Filter, 0, FilterOpen));
    }

    /// <summary>Fills the buffer with the next samples, from -1 to 1. Only the first two channels get sound.</summary>
    public void Read(Span<float> buffer, int channels)
    {
        while (_requests.TryDequeue(out var request)) Handle(request);

        for (var i = 0; i + channels <= buffer.Length; i += channels)
        {
            if (_looping && --_untilStep <= 0)
            {
                PlayStep(_nextStep);
                // There are two pairs of steps in a beat, and swing divides each pair unevenly.
                var share = _nextStep % 2 == 0 ? Swing : 100 - Swing;
                _untilStep += _samplesPerMinute / Bpm / 2 * share / 100;
                _nextStep = (_nextStep + 1) % Pattern.Steps;
            }

            var clap = 0.45f * _clap.Next();
            var chords = 0f;
            foreach (var chord in _chords) chords += 0.5f * chord.Next();
            var echo = _echoing.Next(chords, Echo / 100f, Bpm);
            var reverb = _reverbing.Next(chords + echo + 0.5f * clap, Reverb / 100f);
            // The kick ducks the echo and reverb too, so they fill the gaps between beats without burying it.
            var sound = 0.8f * _kick.Next() + clap + 0.25f * _hat.Next()
                + (chords + echo + reverb) * _pumping.Next(Pump / 100f);
            // Rounds off peaks instead of clipping them.
            sound = MathF.Tanh(_filter.Next(sound));

            var frame = buffer.Slice(i, channels);
            frame.Clear();
            frame[0] = sound;
            if (channels > 1) frame[1] = sound;
        }
    }

    private void Handle(Request request)
    {
        switch (request.Kind)
        {
            case Kind.Kick:
                KickAndPump(request.Amount);
                break;
            case Kind.Loop:
                _looping = !_looping;
                (_nextStep, _untilStep) = (0, 0);
                if (!_looping) Volatile.Write(ref _playingStep, -1);
                break;
            case Kind.Chord:
                HitChord(request.Note, request.Amount);
                break;
            case Kind.Filter:
                _filter.Open = request.Amount;
                break;
        }
    }

    private void PlayStep(int step)
    {
        var pattern = Pattern; // It could be swapped halfway through.
        Volatile.Write(ref _playingStep, step);
        if (Has(Track.Kick)) KickAndPump(1);
        if (Has(Track.Clap)) _clap.Hit(1);
        if (Has(Track.OpenHat)) _hat.Hit(open: true, 1);
        else if (Has(Track.ClosedHat)) _hat.Hit(open: false, 1);
        if (Has(Track.Chord)) HitChord(pattern[Track.Chord, step], 0.7f);

        bool Has(Track track) => pattern[track, step] != 0 && !pattern.IsMuted(track);
    }

    private void KickAndPump(float velocity)
    {
        _kick.Hit(velocity);
        _pumping.Hit(velocity);
    }

    private void HitChord(int root, float velocity)
    {
        _chords[_nextChord].Hit(root, velocity);
        _nextChord = (_nextChord + 1) % _chords.Length;
    }
}
