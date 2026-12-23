namespace FourOnTheFloor.Core;

/// <summary>Chooses which pattern in the book is playing. Everyone playing shares it, so any thread can switch.</summary>
public sealed class PatternDeck
{
    private readonly Groovebox _box;
    private readonly PatternBook _book;
    private readonly Lock _turn = new();
    private int _slot;

    public PatternDeck(Groovebox box, PatternBook book)
    {
        (_box, _book) = (box, book);
        GoTo(0);
    }

    /// <summary>Which pattern is playing, from 0.</summary>
    public int Slot => Volatile.Read(ref _slot);

    public Pattern this[int slot] => _book[slot];

    /// <summary>Switches pattern, even while playing. Goes round at either end.</summary>
    public void GoTo(int slot)
    {
        // Two people switching at once mustn't leave one pattern's number showing while another plays.
        lock (_turn)
        {
            Volatile.Write(ref _slot, (slot + PatternBook.Slots) % PatternBook.Slots);
            _box.Pattern = _book[_slot];
        }
    }
}
