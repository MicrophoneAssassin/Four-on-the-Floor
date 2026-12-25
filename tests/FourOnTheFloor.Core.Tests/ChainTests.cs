using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

public sealed class ChainTests
{
    private const int Rate = 48000;

    private readonly Pattern _first = new(), _second = new(), _third = new();
    private readonly Groovebox _box = new(Rate);

    /// <summary>Plays for one bar at the default tempo.</summary>
    private void PlayBar()
    {
        var samples = (int)Math.Round(Rate * 60.0 / Groovebox.DefaultBpm * 4);
        var buffer = new float[128];
        for (var done = 0; done < samples; done += 128) _box.Read(buffer.AsSpan(0, Math.Min(128, samples - done)), 1);
    }

    [Fact]
    public void PlaysEachForABarAndGoesRound()
    {
        _box.PlayChain([_first, _second, _third]);
        _box.ToggleLoop();
        foreach (var expected in new[] { _first, _second, _third, _first })
        {
            PlayBar();
            Assert.Same(expected, _box.Pattern);
        }
    }

    [Fact]
    public void StartsOnTheNextBarWhilePlaying()
    {
        var before = _box.Pattern;
        _box.ToggleLoop();
        var buffer = new float[128];
        _box.Read(buffer, 1);
        _box.PlayChain([_first, _second]);
        Assert.Same(before, _box.Pattern);
        PlayBar();
        Assert.Same(_first, _box.Pattern);
    }

    [Fact]
    public void StartsFromTheFirstAgainAfterStopping()
    {
        _box.PlayChain([_first, _second]);
        _box.ToggleLoop();
        PlayBar();
        PlayBar();
        _box.ToggleLoop();
        _box.ToggleLoop();
        PlayBar();
        Assert.Same(_first, _box.Pattern);
    }

    [Fact]
    public void KnobsTurnedDuringItLeaveThePatternsAlone()
    {
        _first.FilterOpen = 0.8f;
        _second.FilterOpen = 0.6f;
        _second.Echo = 25;
        _box.PlayChain([_first, _second]);
        _box.ToggleLoop();
        for (var bar = 0; bar < 4; bar++)
        {
            PlayBar();
            _box.FilterOpen = 0.5f - bar * 0.1f;
            Assert.Equal(0.5f - bar * 0.1f, _box.FilterOpen);
        }
        (_box.Bpm, _box.Swing, _box.Pump, _box.Reverb) = (135, 60, 5, 500);
        Assert.Equal((135, 60, 5, 100), (_box.Bpm, _box.Swing, _box.Pump, _box.Reverb));
        Assert.Equal((0.8f, 0.6f), (_first.FilterOpen, _second.FilterOpen));
        foreach (var pattern in new[] { _first, _second })
            Assert.Equal((Groovebox.DefaultBpm, Groovebox.Straight, Groovebox.DefaultPump, 0), (pattern.Bpm, pattern.Swing, pattern.Pump, pattern.Reverb));
        // One nobody touched still follows the patterns.
        Assert.Equal(_box.Pattern.Echo, _box.Echo);

        _box.EndChain();
        Assert.Equal(_box.Pattern.FilterOpen, _box.FilterOpen);
        Assert.Equal(Groovebox.DefaultBpm, _box.Bpm);
        _box.FilterOpen = 0.3f;
        Assert.Equal(0.3f, _box.Pattern.FilterOpen);
    }

    [Fact]
    public void AKnobTurnedDuringItHoldsForEveryPatternAndNotTheNextChain()
    {
        _box.PlayChain([_first, _second]);
        _box.ToggleLoop();
        PlayBar();
        _box.FilterOpen = 0.2f;
        PlayBar();
        Assert.Same(_second, _box.Pattern);
        Assert.Equal(0.2f, _box.FilterOpen);
        _box.PlayChain([_first, _second]);
        Assert.Equal(1, _box.FilterOpen);
    }

    [Fact]
    public void ChoosingAPatternByHandEndsIt()
    {
        var folder = Directory.CreateTempSubdirectory("fotf-").FullName;
        try
        {
            var book = PatternBook.Open(Path.Combine(folder, "patterns.json"), out _);
            var deck = new PatternDeck(_box, book);
            deck.PlayChain([2, 2, 4]);
            Assert.Equal([2, 2, 4], deck.Chain);
            Assert.Equal(2, deck.Slot);
            deck.GoTo(6);
            Assert.Empty(deck.Chain);
            _box.ToggleLoop();
            PlayBar();
            PlayBar();
            Assert.Equal(6, deck.Slot);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
