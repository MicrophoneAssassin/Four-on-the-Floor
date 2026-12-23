using System.Collections.Concurrent;

namespace FourOnTheFloor.Core;

/// <summary>
/// Makes all the sound. Anything can ask for a sound from any thread; one audio thread calls <see cref="Read"/>,
/// which never allocates or waits, since either could cause a click.
/// </summary>
public sealed class Groovebox
{
    public const double Bpm = 124;

    private enum Kind { Kick, Loop, Chord, Filter }

    private readonly record struct Request(Kind Kind, int Note, float Amount);

    private readonly ConcurrentQueue<Request> _requests = new();
    private readonly Kick _kick;
    private readonly Clap _clap;
    private readonly Hat _hat;
    private readonly ChordStab[] _chords;
    private readonly LowPass _filter;
    private readonly double _samplesPerStep;
    private int _nextChord;
    private bool _looping;
    private int _nextStep;
    private double _untilStep;
    private int _playingStep = -1;
    private Pattern _pattern;

    /// <param name="pattern">What the loop plays. Left out, it's a kick on every beat.</param>
    public Groovebox(int sampleRate, Pattern? pattern = null)
    {
        _pattern = pattern ?? new();
        _kick = new(sampleRate);
        _clap = new(sampleRate);
        _hat = new(sampleRate);
        _chords = [.. Enumerable.Range(0, 6).Select(_ => new ChordStab(sampleRate))];
        _filter = new(sampleRate);
        _samplesPerStep = sampleRate * 60 / Bpm / 4;
    }

    /// <summary>What the loop plays. Change it or swap it any time: a new one carries on from the same step.</summary>
    public Pattern Pattern
    {
        get => Volatile.Read(ref _pattern);
        set => Volatile.Write(ref _pattern, value);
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
    public void PlayChord(int root, float velocity) => _requests.Enqueue(new(Kind.Chord, root, velocity));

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
                _nextStep = (_nextStep + 1) % Pattern.Steps;
                _untilStep += _samplesPerStep;
            }

            var sound = 0.8f * _kick.Next() + 0.45f * _clap.Next() + 0.25f * _hat.Next();
            foreach (var chord in _chords) sound += 0.5f * chord.Next();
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
                _kick.Hit(request.Amount);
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
        if (Has(Track.Kick)) _kick.Hit(1);
        if (Has(Track.Clap)) _clap.Hit(1);
        if (Has(Track.OpenHat)) _hat.Hit(open: true, 1);
        else if (Has(Track.ClosedHat)) _hat.Hit(open: false, 1);
        if (Has(Track.Chord)) HitChord(pattern[Track.Chord, step], 0.7f);

        bool Has(Track track) => pattern[track, step] != 0 && !pattern.IsMuted(track);
    }

    private void HitChord(int root, float velocity)
    {
        _chords[_nextChord].Hit(root, velocity);
        _nextChord = (_nextChord + 1) % _chords.Length;
    }
}
