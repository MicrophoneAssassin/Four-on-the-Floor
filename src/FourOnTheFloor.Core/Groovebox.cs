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
    private readonly ChordStab[] _chords;
    private readonly LowPass _filter;
    private readonly double _samplesPerBeat;
    private int _nextChord;
    private bool _looping;
    private double _untilBeat;

    public Groovebox(int sampleRate)
    {
        _kick = new(sampleRate);
        _chords = [.. Enumerable.Range(0, 6).Select(_ => new ChordStab(sampleRate))];
        _filter = new(sampleRate);
        _samplesPerBeat = sampleRate * 60 / Bpm;
    }

    /// <param name="velocity">How hard, from 0 to 1.</param>
    public void HitKick(float velocity) => _requests.Enqueue(new(Kind.Kick, 0, velocity));

    /// <summary>Starts or stops a kick on every beat. It starts straight away.</summary>
    public void ToggleLoop() => _requests.Enqueue(new(Kind.Loop, 0, 0));

    /// <summary>Plays a minor 9th chord from one note.</summary>
    /// <param name="root">MIDI note number, where 60 is middle C.</param>
    public void PlayChord(int root, float velocity) => _requests.Enqueue(new(Kind.Chord, root, velocity));

    /// <param name="open">0 is nearly shut, 1 is fully open.</param>
    public void SetFilter(float open) => _requests.Enqueue(new(Kind.Filter, 0, open));

    /// <summary>Fills the buffer with the next samples, from -1 to 1. Only the first two channels get sound.</summary>
    public void Read(Span<float> buffer, int channels)
    {
        while (_requests.TryDequeue(out var request)) Handle(request);

        for (var i = 0; i + channels <= buffer.Length; i += channels)
        {
            if (_looping && --_untilBeat <= 0)
            {
                _kick.Hit(1);
                _untilBeat += _samplesPerBeat;
            }

            var sound = 0.8f * _kick.Next();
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
                _untilBeat = 0;
                break;
            case Kind.Chord:
                _chords[_nextChord].Hit(request.Note, request.Amount);
                _nextChord = (_nextChord + 1) % _chords.Length;
                break;
            case Kind.Filter:
                _filter.Open = Math.Clamp(request.Amount, 0, 1);
                break;
        }
    }
}
