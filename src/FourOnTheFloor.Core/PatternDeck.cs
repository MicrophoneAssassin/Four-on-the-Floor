namespace FourOnTheFloor.Core;

/// <summary>Chooses which pattern in the book is playing. Everyone playing shares it, so any thread can switch.</summary>
public sealed class PatternDeck
{
    private readonly Groovebox _box;
    private readonly PatternBook _book;
    private int[] _chain = [];

    public PatternDeck(Groovebox box, PatternBook book)
    {
        (_box, _book) = (box, book);
        GoTo((int)Genres.Shown[0] * PatternBook.Slots);
    }

    /// <summary>Which pattern is playing, counting from 0 through every genre.</summary>
    public int Slot
    {
        get
        {
            // Looked up each time, because a chain moves on by itself on the audio thread.
            var playing = _box.Pattern;
            for (var slot = 0; slot < PatternBook.Count; slot++)
                if (_book[slot] == playing) return slot;
            return 0;
        }
    }

    public Pattern this[int slot] => _book[slot];

    /// <summary>The patterns being played in turn, from 0, or none.</summary>
    public IReadOnlyList<int> Chain => _box.IsChained ? Volatile.Read(ref _chain) : [];

    /// <summary>Switches pattern, even while playing, and ends any chain.</summary>
    public void GoTo(int slot)
    {
        _box.EndChain();
        _box.Pattern = _book[slot];
    }

    /// <summary>Goes to the next pattern of the same genre, or the one before. Goes round at either end.</summary>
    public void Move(int by)
    {
        var slot = Slot;
        var first = slot - slot % PatternBook.Slots;
        GoTo(first + (slot - first + by + PatternBook.Slots) % PatternBook.Slots);
    }

    /// <summary>Goes to the pattern with the same number in another genre.</summary>
    public void GoTo(Genre genre) => GoTo((int)genre * PatternBook.Slots + Slot % PatternBook.Slots);

    /// <summary>Plays these patterns once each, over and over. A number can be there more than once.</summary>
    public void PlayChain(IReadOnlyList<int> slots)
    {
        int[] order = [.. slots];
        Volatile.Write(ref _chain, order);
        _box.PlayChain([.. order.Select(slot => _book[slot])]);
    }

    public void EndChain() => _box.EndChain();

    // A chain changes which pattern is showing every bar or two, so clearing or pasting then could easily hit the wrong one,
    // and neither can be undone. They do nothing and return false until it ends.

    /// <summary>Empties a pattern, unless a chain is playing.</summary>
    public bool Clear(int slot)
    {
        if (_box.IsChained) return false;
        _book[slot].Clear();
        // One pasted from another genre leaves its sounds behind.
        if (_book[slot].Genre != PatternBook.GenreOf(slot))
        {
            _book[slot].Genre = PatternBook.GenreOf(slot);
            foreach (var track in Enum.GetValues<Track>()) _book[slot].Choose(track, Sound.Own);
        }
        return true;
    }

    /// <summary>Empties one row of a pattern, unless a chain is playing.</summary>
    public bool Clear(int slot, Track track)
    {
        if (_box.IsChained) return false;
        _book[slot].Clear(track);
        return true;
    }

    /// <summary>Returns a pattern to its <see cref="Pattern.Original"/>, unless it has none or a chain is playing.</summary>
    public bool BringBackOriginal(int slot) => !_box.IsChained && SurpriseHistory.For(this).BringBackOriginal(_book[slot]);

    /// <summary>Puts a copied pattern over another, unless a chain is playing.</summary>
    public bool Paste(int slot, Pattern copied)
    {
        if (_box.IsChained) return false;
        _book[slot].Become(copied);
        return true;
    }
}
