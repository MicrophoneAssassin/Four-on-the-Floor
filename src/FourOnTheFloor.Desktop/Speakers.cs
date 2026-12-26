using System.Runtime.InteropServices;
using FourOnTheFloor.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace FourOnTheFloor.Desktop;

/// <summary>Plays a groovebox through Windows' default output with as little delay as it allows.</summary>
public sealed class Speakers : IDisposable
{
    private readonly WasapiPlayer _player;
    private readonly Source _source;

    public Speakers()
    {
        using var devices = new MMDeviceEnumerator();
        var device = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        IsBluetooth = Bluetooth(device);
        _player = new WasapiPlayerBuilder()
            .WithDevice(device)
            .WithSharedMode()
            .WithEventSync()
            .WithLatency(20) // Only used if low latency is refused.
            .WithLowLatency()
            .WithMmcssThreadPriority("Pro Audio")
            .Build();

        // Low latency is only granted at the device's own rate.
        var mix = _player.DeviceMixFormat;
        WarmUp(mix.SampleRate, mix.Channels);
        Box = new(mix.SampleRate, StarterBeats.For(0));
        Tape = new(mix.SampleRate);
        _source = new(Box, Tape, WaveFormat.CreateIeeeFloatWaveFormat(mix.SampleRate, mix.Channels));
        _player.PlaybackStopped += (_, e) => Stopped?.Invoke(e.Exception);
        _player.Init(_source);
    }

    /// <summary>Raised if the sound stops, for example because the device was unplugged.</summary>
    public event Action<Exception?>? Stopped;

    public Groovebox Box { get; }

    /// <summary>The last few minutes of what was played.</summary>
    public JamTape Tape { get; }

    public bool IsBluetooth { get; }

    public string Name => _player.DeviceFriendlyName ?? "Unknown output";

    /// <summary>How many moments of sound the device has asked for.</summary>
    public long FramesPlayed => _source.Frames;

    public string Describe() =>
        $"""
        Sound output: {_player.DeviceFriendlyName}
          {_source.WaveFormat.SampleRate} Hz, {_source.WaveFormat.Channels} channels
          Low latency: {(_player.LowLatencyActive ? "yes" : $"no ({_player.LowLatencyUnavailableReason})")}
          Windows buffer: {_player.LatencyMilliseconds} ms
        """;

    public void Play() => _player.Play();

    public void Dispose()
    {
        Stopped = null;
        _player.Dispose();
    }

    /// <summary>.NET compiles code the first time it runs. This gets that done before the first real hit.</summary>
    private static void WarmUp(int sampleRate, int channels)
    {
        var box = new Groovebox(sampleRate, StarterBeats.For(0));
        box.HitKick(1);
        foreach (var track in Enum.GetValues<Track>())
        foreach (var sound in Sounds.For(track))
        {
            box.Pattern = StarterBeats.For(0);
            box.Pattern.Choose(track, sound);
            box.HitKick(1);
            box.PlayChord(60, 1);
            box.Read(new float[sampleRate / 100 * channels], channels);
        }
        box.Pattern = StarterBeats.For(0);
        box.ToggleLoop();
        box.PlayChord(60, 1);
        box.FilterOpen = 0.5f;
        box.Squelch = 80;
        box.HoldStutter(Hand.Keys, true);
        box.HoldStutter(Hand.Keys, false);
        foreach (var effect in Effects.All) box.HoldEffect(effect, Hand.Keys, true);
        box.HoldBuild(Hand.Keys, true);
        var buffer = new float[sampleRate / 100 * channels];
        for (var i = 0; i < 100; i++)
        {
            if (i == 60) box.HoldBuild(Hand.Keys, false); // Over a beat in, so it drops.
            box.Read(buffer, channels);
        }
        // The usual drop is over by now. This is over a beat too, then the silence and the big drop.
        var tape = new JamTape(sampleRate, 1);
        box.HoldBigBuild(Hand.Keys, true);
        for (var i = 0; i < 250; i++)
        {
            if (i == 60) box.HoldBigBuild(Hand.Keys, false);
            box.Read(buffer, channels);
            tape.Write(buffer, channels);
        }
    }

    private static bool Bluetooth(MMDevice device)
    {
        // PKEY_Device_EnumeratorName: which kind of connection Windows found the device on.
        var key = new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 24);
        return device.Properties.Contains(key)
            && device.Properties[key].Value is string bus
            && bus.StartsWith("BTH", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class Source(Groovebox box, JamTape tape, WaveFormat format) : IWaveProvider
    {
        private long _frames;

        public WaveFormat WaveFormat => format;

        public long Frames => Interlocked.Read(ref _frames);

        // Runs on the audio thread: must not allocate, lock or write to the console.
        public int Read(Span<byte> buffer)
        {
            var sound = MemoryMarshal.Cast<byte, float>(buffer);
            box.Read(sound, format.Channels);
            tape.Write(sound, format.Channels);
            Interlocked.Add(ref _frames, buffer.Length / format.BlockAlign);
            return buffer.Length;
        }
    }
}
