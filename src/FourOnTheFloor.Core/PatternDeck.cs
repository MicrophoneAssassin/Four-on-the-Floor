namespace FourOnTheFloor.Core;

/// <summary>Chooses which pattern in the book is playing. Everyone playing shares it, so any thread can switch.</summary>
public sealed class PatternDeck
{
    private readonly Groovebox _box;
    private readonly PatternBook _book;
    private int[] _chain = [];
    private int _resets;
    private (int Slot, Pattern Was, Pattern? Original)[] _beforeDefaults = [];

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

    /// <summary>How many times everything has been set to default. Whatever a player copied before the latest is forgotten.</summary>
    internal int Resets => Volatile.Read(ref _resets);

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

    /// <summary>Makes a pattern the ready-made one again, with its steps, sounds, knobs and mutes, unless a chain is playing.</summary>
    public bool SetToDefault(int slot)
    {
        if (_box.IsChained) return false;
        SetToDefault([slot]);
        return true;
    }

    /// <summary>Makes every pattern of every genre that's shown the ready-made one again and forgets whatever players have done:
    /// it ends any chain or build-up, goes to the first pattern, and drops the last chord, copied patterns and the steps to go back to.</summary>
    public void SetAllToDefault()
    {
        _box.EndChain();
        _box.Reset();
        SetToDefault([.. Genres.Shown.SelectMany(genre => Enumerable.Range((int)genre * PatternBook.Slots, PatternBook.Slots))]);
        SurpriseHistory.For(this).Forget();
        Interlocked.Increment(ref _resets);
        GoTo((int)Genres.Shown[0] * PatternBook.Slots);
    }

    private void SetToDefault(int[] slots)
    {
        _beforeDefaults = [.. slots.Select(slot => (slot, _book[slot].Copy(), _book[slot].Original))];
        foreach (var slot in slots)
        {
            var fresh = PatternBook.Default(slot);
            SurpriseHistory.For(this).Replace(_book[slot], fresh);
            _book[slot].Original = fresh.Original;
        }
    }

    /// <summary>Whether <see cref="UndoDefaults"/> would do anything.</summary>
    public bool CanUndoDefaults => _beforeDefaults.Length > 0;

    /// <summary>Returns whatever was last set to default to how it was just before. Only once, and only until the app closes.</summary>
    public bool UndoDefaults()
    {
        if (!CanUndoDefaults) return false;
        foreach (var (slot, was, original) in _beforeDefaults)
        {
            _book[slot].Become(was);
            _book[slot].Original = original;
        }
        _beforeDefaults = [];
        return true;
    }

    /// <summary>Puts a copied pattern over another, unless a chain is playing.</summary>
    public bool Paste(int slot, Pattern copied)
    {
        if (_box.IsChained) return false;
        _book[slot].Become(copied);
        return true;
    }
}
