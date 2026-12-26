using System.Buffers.Binary;
using System.Text;

namespace FourOnTheFloor.Core.Tests;

public class JamTapeTests
{
    private const int Rate = 100; // Slow, so minutes are quick to test. The fades round to nothing.

    private static byte[] Save(JamTape tape)
    {
        using var file = new MemoryStream();
        Assert.True(tape.Save(file, out _));
        return file.ToArray();
    }

    private static short[] Samples(byte[] wav) =>
        [.. Enumerable.Range(0, (wav.Length - 44) / 2).Select(i => BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(44 + i * 2)))];

    private static float[] Counting(int from, int count) => [.. Enumerable.Range(from, count).Select(i => i / 32767f)];

    private static float[] Loud(int count) => [.. Enumerable.Repeat(0.5f, count)];

    [Fact]
    public void Nothing_to_save_writes_nothing()
    {
        var tape = new JamTape(Rate, 1);
        using var file = new MemoryStream();
        Assert.False(tape.Save(file, out _));
        tape.Write(new float[500], 1);
        Assert.False(tape.Save(file, out var length));
        Assert.Equal((0, TimeSpan.Zero), (file.Length, length));
    }

    [Fact]
    public void Keeps_the_last_minutes_in_order_after_coming_round()
    {
        var tape = new JamTape(Rate, 1);
        // Pieces that don't divide the tape evenly, for more than twice round it.
        for (var at = 0; at < 17000; at += 170) tape.Write(Counting(at + 10, 170), 1);
        Assert.Equal(Enumerable.Range(17010 - 6000, 6000).Select(i => (short)i), Samples(Save(tape)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(6)]
    public void Takes_one_channel_however_many_there_are(int channels)
    {
        var tape = new JamTape(Rate, 1);
        var sound = Counting(100, 50);
        var buffer = new float[50 * channels];
        for (var i = 0; i < 50; i++) buffer.AsSpan(i * channels, Math.Min(2, channels)).Fill(sound[i]);
        tape.Write(buffer, channels);
        Assert.Equal(Enumerable.Range(100, 50).Select(i => (short)i), Samples(Save(tape)));
    }

    [Fact]
    public void Trims_silence_from_both_ends_but_not_the_middle()
    {
        var tape = new JamTape(Rate, 1);
        foreach (var piece in new[] { new float[150], Loud(20), new float[60], Loud(30), new float[150] }) tape.Write(piece, 1);
        Assert.Equal(110, Samples(Save(tape)).Length);
    }

    [Fact]
    public void A_long_silence_takes_two_seconds_and_keeps_the_jam_before_it()
    {
        var tape = new JamTape(Rate, 1);
        tape.Write(Loud(1000), 1);
        for (var i = 0; i < 100; i++) tape.Write(new float[1000], 1);
        Assert.Equal(1000, Samples(Save(tape)).Length);
        tape.Write(Loud(1), 1);
        Assert.Equal(1000 + 2 * Rate + 1, Samples(Save(tape)).Length);
    }

    [Fact]
    public void Writes_a_proper_wav_header_and_length()
    {
        var tape = new JamTape(Rate, 1);
        tape.Write(Loud(250), 1);
        using var file = new MemoryStream();
        Assert.True(tape.Save(file, out var length));
        var wav = file.ToArray();

        Assert.Equal(TimeSpan.FromSeconds(2.5), length);
        Assert.Equal(44 + 500, wav.Length);
        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVEfmt ", Encoding.ASCII.GetString(wav, 8, 8));
        Assert.Equal("data", Encoding.ASCII.GetString(wav, 36, 4));
        Assert.Equal((536, 16, Rate, Rate * 2, 500), (Int(4), Int(16), Int(24), Int(28), Int(40)));
        Assert.Equal((1, 1, 2, 16), (Short(20), Short(22), Short(32), Short(34)));

        int Int(int at) => BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(at));
        int Short(int at) => BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(at));
    }

    [Fact]
    public void Fades_in_and_out_when_cut_in_the_middle_of_a_sound()
    {
        var tape = new JamTape(8000, 1);
        tape.Write(Loud(8000), 1);
        var samples = Samples(Save(tape));
        Assert.Equal((0, 0), (samples[0], samples[^1]));
        Assert.InRange(samples[20], 1, 16000);
        Assert.Equal(16384, samples[4000]);
    }

    [Fact]
    public void Too_loud_a_sound_stays_at_the_top()
    {
        var tape = new JamTape(Rate, 1);
        tape.Write([3, -3], 1);
        Assert.Equal([32767, -32767], Samples(Save(tape)));
    }

    [Fact]
    public void Writing_never_allocates()
    {
        var tape = new JamTape(Rate, 1);
        var buffer = Loud(200);
        tape.Write(buffer, 2);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) tape.Write(buffer, 2);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public async Task Saving_while_it_records_never_mixes_old_and_new()
    {
        // Each sample is one more than the last, going round, so anything out of place shows as a jump.
        const int Round = 30000;
        var tape = new JamTape(1000, 1);
        using var done = new CancellationTokenSource();
        var buffer = new float[100];
        var next = 0;
        void Record()
        {
            for (var i = 0; i < buffer.Length; i++, next = (next + 1) % Round) buffer[i] = (next + 100) / 32767f;
            tape.Write(buffer, 1);
        }
        for (var i = 0; i < 1000; i++) Record();
        var recording = Task.Run(() =>
        {
            while (!done.IsCancellationRequested) Record();
        });
        var whole = 0;
        try
        {
            for (var save = 0; save < 100; save++)
            {
                using var file = new MemoryStream();
                if (!tape.Save(file, out _)) continue; // It came all the way round, so there was nothing whole to keep.
                var samples = Samples(file.ToArray())[5..^5]; // Without the fades.
                if (samples.Length > 1000) whole++;
                for (var i = 1; i < samples.Length; i++)
                    if (samples[i] - 100 != (samples[i - 1] - 100 + 1) % Round) Assert.Fail($"Jumped from {samples[i - 1]} to {samples[i]}");
            }
        }
        finally
        {
            done.Cancel();
            await recording;
        }
        Assert.True(whole > 0, "Every save was overtaken, so this checked nothing.");
    }
}
