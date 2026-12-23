using System.Text.Json;

namespace FourOnTheFloor.Core;

/// <summary>
/// What one player's web page says to the groovebox, and what it's told back. Both are plain text. Each player has their own.
/// Changes to a pattern say which one, from 0, so they land on the one the player saw even if someone has just switched.
/// </summary>
public sealed class Remote(Groovebox box, PatternDeck deck)
{
    // Kept apart from the window's copy and other phones', so players don't replace each other's.
    private Pattern? _copied;

    /// <summary>Does what a message such as "kick", "chord 57" or "step 0 1 4" asks. Returns false if it makes no sense.</summary>
    public bool Handle(string message)
    {
        var words = message.Split(' ');
        var numbers = new int[words.Length - 1];
        for (var i = 0; i < numbers.Length; i++)
            if (!int.TryParse(words[i + 1], out numbers[i])) return false;

        switch (words[0], numbers)
        {
            case ("kick", []): box.HitKick(1); break;
            case ("play", []): box.ToggleLoop(); break;
            case ("chord", [> 0 and <= 127 and var root]): box.PlayChord(root, 0.8f); break;
            case ("go", [var slot]) when IsSlot(slot): deck.GoTo(slot); break;
            case ("copy", [var slot]) when IsSlot(slot): Volatile.Write(ref _copied, deck[slot].Copy()); break;
            case ("paste", [var slot]) when IsSlot(slot) && Volatile.Read(ref _copied) is { } copied: deck[slot].Become(copied); break;
            case ("clear", [var slot]) when IsSlot(slot): deck[slot].Clear(); break;
            case ("clear", [var slot, var track]) when IsSlot(slot) && IsTrack(track): deck[slot].Clear((Track)track); break;
            case ("mute", [var slot, var track]) when IsSlot(slot) && IsTrack(track): deck[slot].ToggleMute((Track)track); break;
            case ("step", [var slot, var track, >= 0 and < Pattern.Steps and var step]) when IsSlot(slot) && IsTrack(track):
                box.ToggleStep(deck[slot], (Track)track, step);
                break;
            case ("filter", [var slot, var percent]) when IsSlot(slot): deck[slot].FilterOpen = percent / 100f; break;
            case ("pump", [var slot, var percent]) when IsSlot(slot): deck[slot].Pump = percent; break;
            case ("echo", [var slot, var percent]) when IsSlot(slot): deck[slot].Echo = percent; break;
            case ("reverb", [var slot, var percent]) when IsSlot(slot): deck[slot].Reverb = percent; break;
            default: return false;
        }
        return true;
    }

    /// <summary>Everything the page shows, as JSON.</summary>
    public string Describe()
    {
        var slot = deck.Slot;
        var pattern = deck[slot];
        var tracks = Enum.GetValues<Track>();
        return JsonSerializer.Serialize(new
        {
            slot,
            copied = Volatile.Read(ref _copied) is not null,
            playing = box.PlayingStep,
            chord = box.LastChord,
            filter = (int)MathF.Round(box.FilterOpen * 100),
            pump = box.Pump,
            echo = box.Echo,
            reverb = box.Reverb,
            muted = tracks.Select(pattern.IsMuted),
            steps = tracks.Select(track => Enumerable.Range(0, Pattern.Steps).Select(step => pattern[track, step])),
        });
    }

    private static bool IsSlot(int slot) => slot is >= 0 and < PatternBook.Slots;

    private static bool IsTrack(int track) => track >= 0 && track < Pattern.TrackCount;
}
