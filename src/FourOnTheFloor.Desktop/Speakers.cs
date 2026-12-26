using System.Runtime.InteropServices;
using FourOnTheFloor.Core;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace FourOnTheFloor.Desktop;

/// <summary>
/// Plays a groovebox through Windows' default output with as little delay as it allows.
/// If the default changes, or its device goes away, the sound moves to the new one.
/// </summary>
public sealed class Speakers : IDisposable
{
    private readonly MMDeviceEnumerator _devices = new();
    private readonly MMDeviceNotificationClient _notices;
    private readonly AutoResetEvent _look = new(false); // Set when the output may need to change.
    private readonly Thread _following;
    private volatile bool _closing;
    private volatile Output _output;
    private readonly int _sampleRate; // The groovebox keeps the rate it was made with.
    private long _frames;

    public Speakers()
    {
        var device = Default();
        var player = Build(device);
        // Low latency is only granted at the device's own rate.
        var mix = player.DeviceMixFormat;
        _sampleRate = mix.SampleRate;
        WarmUp(mix.SampleRate, mix.Channels);
        Box = new(mix.SampleRate, StarterBeats.For(0));
        Tape = new(mix.SampleRate);
        _output = new(this, device, player);

        _notices = _devices.CreateNotificationClient(useSynchronizationContext: false);
        // Windows is waiting for this to return, so the thread below does the work.
        _notices.DefaultDeviceChanged += (_, e) =>
        {
            if (e.Flow == DataFlow.Render && e.Role == Role.Multimedia) _look.Set();
        };
        _following = new(Follow) { IsBackground = true, Name = "Follow the default output" };
    }

    /// <summary>Raised if the sound stops and there's nothing to move it to yet. It keeps trying.</summary>
    public event Action<Exception?>? Stopped;

    /// <summary>Raised when the sound has moved to another output, or come back.</summary>
    public event Action? Moved;

    public Groovebox Box { get; }

    /// <summary>The last few minutes of what was played.</summary>
    public JamTape Tape { get; }

    public bool IsBluetooth => _output.IsBluetooth;

    /// <summary>The output's name, with a warning if it's Bluetooth.</summary>
    public string Label => _output.Label;

    /// <summary>Whether Windows has to convert the sound to the output's own rate, which adds delay.</summary>
    public bool IsConverted => _output.IsConverted;

    /// <summary>How many moments of sound the device has asked for.</summary>
    public long FramesPlayed => Interlocked.Read(ref _frames);

    public string Describe() => _output.Describe();

    /// <summary>Starts the sound. Call it once.</summary>
    public void Play()
    {
        _output.Player.Play();
        _look.Set(); // The default may have changed since this was made.
        _following.Start();
    }

    public void Dispose()
    {
        _closing = true;
        Stopped = null;
        Moved = null;
        _notices.Dispose();
        _look.Set();
        if (_following.IsAlive) _following.Join();
        _output.Player.Dispose();
        _devices.Dispose();
    }

    private void Follow()
    {
        var (retry, told) = (false, false);
        while (true)
        {
            // Nothing announces that a device is ready to try again, so that needs a timer.
            _look.WaitOne(retry ? 1000 : Timeout.Infinite);
            if (_closing) return;
            try
            {
                if (MoveToDefault()) Moved?.Invoke();
                (retry, told) = (false, false);
            }
            catch (Exception e)
            {
                retry = true;
                // If only the new output failed, the old one is still playing.
                if (_output.HasStopped && !told)
                {
                    told = true;
                    Stopped?.Invoke(_output.Problem ?? e);
                }
            }
        }
    }

    /// <returns>False if the sound was already playing there.</returns>
    private bool MoveToDefault()
    {
        var device = Default();
        var old = _output;
        if (device.ID == old.Id && !old.HasStopped) return false;

        var next = new Output(this, device, Build(device));
        // The groovebox can only be played by one audio thread at a time. This waits for the old one to end.
        old.Player.Dispose();
        old.HasStopped = true;
        _output = next;
        try
        {
            next.Player.Play();
        }
        catch
        {
            next.HasStopped = true;
            throw;
        }
        return true;
    }

    private MMDevice Default() => _devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

    private static WasapiPlayer Build(MMDevice device) => new WasapiPlayerBuilder()
        .WithDevice(device)
        .WithSharedMode()
        .WithEventSync()
        .WithLatency(20) // Only used if low latency is refused.
        .WithLowLatency()
        .WithMmcssThreadPriority("Pro Audio")
        .Build();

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
        // The usual drop is over by now. This is over a beat too, then the big drop.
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

    /// <summary>One device, ready to play. Its details are read once, because asking a device that has gone fails.</summary>
    private sealed class Output
    {
        private readonly WaveFormat _format;
        private volatile bool _stopped;

        public Output(Speakers speakers, MMDevice device, WasapiPlayer player)
        {
            Player = player;
            try
            {
                Id = device.ID;
                IsBluetooth = Bluetooth(device);
                var name = player.DeviceFriendlyName ?? "Unknown output";
                Label = IsBluetooth ? $"{name}  (Bluetooth: sound comes late)" : name;
                var mix = player.DeviceMixFormat;
                // Windows converts the sound if this device has a rate of its own.
                IsConverted = mix.SampleRate != speakers._sampleRate;
                _format = WaveFormat.CreateIeeeFloatWaveFormat(speakers._sampleRate, mix.Channels);
                player.PlaybackStopped += (_, e) =>
                {
                    Problem = e.Exception;
                    _stopped = true;
                    speakers._look.Set();
                };
                player.Init(new Source(speakers, _format));
            }
            catch
            {
                player.Dispose();
                throw;
            }
        }

        public WasapiPlayer Player { get; }

        public string Id { get; }

        public string Label { get; }

        public bool IsBluetooth { get; }

        public bool IsConverted { get; }

        /// <summary>Why it stopped, if there was a reason.</summary>
        public Exception? Problem { get; private set; }

        public bool HasStopped
        {
            get => _stopped;
            set => _stopped = value;
        }

        public string Describe() =>
            $"""
            Sound output: {Player.DeviceFriendlyName}
              {_format.SampleRate} Hz, {_format.Channels} channels
              Low latency: {(Player.LowLatencyActive ? "yes" : $"no ({Player.LowLatencyUnavailableReason})")}
              Windows buffer: {Player.LatencyMilliseconds} ms
            """;
    }

    private sealed class Source(Speakers speakers, WaveFormat format) : IWaveProvider
    {
        private readonly Groovebox _box = speakers.Box;
        private readonly JamTape _tape = speakers.Tape;

        public WaveFormat WaveFormat => format;

        // Runs on the audio thread: must not allocate, lock or write to the console.
        public int Read(Span<byte> buffer)
        {
            var sound = MemoryMarshal.Cast<byte, float>(buffer);
            _box.Read(sound, format.Channels);
            _tape.Write(sound, format.Channels);
            Interlocked.Add(ref speakers._frames, buffer.Length / format.BlockAlign);
            return buffer.Length;
        }
    }
}
