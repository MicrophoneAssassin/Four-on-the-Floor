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
