using System.Buffers.Binary;

namespace FourOnTheFloor.Core;

/// <summary>
/// Always keeps the last few minutes of sound, so a good moment can be saved after it happened. One audio thread writes,
/// without allocating or waiting, and any other thread can save meanwhile. Stops during long silences, so an idle app
/// doesn't wipe the last jam.
/// </summary>
public sealed class JamTape
{
    public const int DefaultMinutes = 5;

    private const int HeaderSize = 44;
    private const int Silent = 3; // Too quiet to hear, out of 32767.

    private readonly int _sampleRate;
    private readonly int _length; // The most that is saved.
    private readonly int _longestSilence;
    private readonly int _margin; // More than is ever written at once.
    private readonly short[] _ring;
    private long _written; // Samples so far, including any written over since.
    private int _quiet;

    public JamTape(int sampleRate, int minutes = DefaultMinutes)
    {
        _sampleRate = sampleRate;
        _length = sampleRate * 60 * minutes;
        _longestSilence = sampleRate * 2;
        _margin = sampleRate;
        // Room for the audio thread to carry on into while a save copies the rest.
        _ring = new short[_length + 10 * sampleRate];
    }

    /// <summary>Records the first channel. The groovebox plays the same in both.</summary>
    public void Write(ReadOnlySpan<float> interleaved, int channels)
    {
        var written = _written;
        for (var i = 0; i + channels <= interleaved.Length; i += channels)
        {
            var sample = (short)MathF.Round(Math.Clamp(interleaved[i], -1, 1) * short.MaxValue);
            if (Math.Abs((int)sample) > Silent) _quiet = 0;
            else if (_quiet >= _longestSilence) continue;
            else _quiet++;
            _ring[written++ % _ring.Length] = sample;
        }
        Volatile.Write(ref _written, written);
    }

    /// <summary>Writes a WAV file of what's on the tape, without the silence at either end. Never call it from the audio thread.</summary>
    /// <param name="length">How long it plays.</param>
    /// <returns>False, with nothing written, if there's no sound on the tape.</returns>
    public bool Save(Stream to, out TimeSpan length)
    {
        var samples = Copy();
        var sound = samples.AsSpan();
        while (!sound.IsEmpty && Math.Abs((int)sound[0]) <= Silent) sound = sound[1..];
        while (!sound.IsEmpty && Math.Abs((int)sound[^1]) <= Silent) sound = sound[..^1];
        length = TimeSpan.FromSeconds((double)sound.Length / _sampleRate);
        if (sound.IsEmpty) return false;

        // It can start or end in the middle of a sound, which would click.
        var fade = Math.Min(_sampleRate / 200, sound.Length / 2);
        for (var i = 0; i < fade; i++)
        {
            sound[i] = (short)(sound[i] * i / fade);
            sound[^(i + 1)] = (short)(sound[^(i + 1)] * i / fade);
        }

        to.Write(Header(sound.Length * sizeof(short)));
        var bytes = new byte[32 * 1024];
        while (!sound.IsEmpty)
        {
            var part = sound[..Math.Min(sound.Length, bytes.Length / sizeof(short))];
            for (var i = 0; i < part.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(i * sizeof(short)), part[i]);
            to.Write(bytes, 0, part.Length * sizeof(short));
            sound = sound[part.Length..];
        }
        return true;
    }

    /// <summary>The sound on the tape, oldest first.</summary>
    private short[] Copy()
    {
        var end = Volatile.Read(ref _written);
        var start = Math.Max(0, end - _length);
        var samples = new short[end - start];
        var at = (int)(start % _ring.Length);
        var first = Math.Min(samples.Length, _ring.Length - at);
        Array.Copy(_ring, at, samples, 0, first);
        Array.Copy(_ring, 0, samples, first, samples.Length - first);

        // Copying takes a moment, but if it was ever so slow that the tape came round, leaves out what was written over.
        Interlocked.MemoryBarrier();
        var oldest = Volatile.Read(ref _written) + _margin - _ring.Length;
        return oldest <= start ? samples : samples[(int)Math.Min(oldest - start, samples.Length)..];
    }

    private byte[] Header(int size)
    {
        var header = new byte[HeaderSize];
        "RIFF"u8.CopyTo(header);
        Int(4, HeaderSize - 8 + size);
        "WAVEfmt "u8.CopyTo(header.AsSpan(8));
        Int(16, 16); // How long this part is.
        Short(20, 1); // Plain samples.
        Short(22, 1); // One channel.
        Int(24, _sampleRate);
        Int(28, _sampleRate * sizeof(short));
        Short(32, sizeof(short));
        Short(34, 16);
        "data"u8.CopyTo(header.AsSpan(36));
        Int(40, size);
        return header;

        void Int(int at, int value) => BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(at), value);
        void Short(int at, short value) => BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(at), value);
    }
}
