using System.Text.Json;

namespace FourOnTheFloor.Core;

/// <summary>
/// What one player's web page says to the groovebox, and what it's told back. Both are plain text. Each player has their own.
/// Changes to a pattern say which one, from 0, so they land on the one the player saw even if someone has just switched.
/// They count through every genre, so switching genre is only going to another pattern.
/// While a chain plays, a setting is sent for pattern -1 instead: it's for the whole chain, and is ignored once that ends.
/// </summary>
public sealed class Remote(Groovebox box, PatternDeck deck)
{
    private const int WholeChain = -1;

    // Kept apart from the window's copy and other phones', so players don't replace each other's.
    private Pattern? _copied;

    // Shared with the other players, unlike the copy.
    private readonly SurpriseHistory _surprises = SurpriseHistory.For(deck);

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
            case ("paste", [var slot]) when IsSlot(slot) && Volatile.Read(ref _copied) is { } copied: return deck.Paste(slot, copied);
            case ("clear", [var slot]) when IsSlot(slot): return deck.Clear(slot);
            case ("clear", [var slot, var track]) when IsSlot(slot) && IsTrack(track): return deck.Clear(slot, (Track)track);
            case ("mute", [var slot, var track]) when IsSlot(slot) && IsTrack(track): deck[slot].ToggleMute((Track)track); break;
            case ("step", [var slot, var track, >= 0 and < Pattern.Steps and var step]) when IsSlot(slot) && IsTrack(track):
                box.ToggleStep(deck[slot], (Track)track, step);
                break;
            case ("sound", [var slot, var track, var sound]) when IsSlot(slot) && IsTrack(track) && ((Sound)sound).Fits((Track)track):
                deck[slot].Choose((Track)track, (Sound)sound);
                break;
            case ("surprise", [var slot]) when IsSlot(slot): _surprises.Surprise(deck[slot], box.LastChord); break;
            case ("back", [var slot]) when IsSlot(slot): return _surprises.Back(deck[slot]);
            case ("forward", [var slot]) when IsSlot(slot): return _surprises.Forward(deck[slot]);
            case ("tempo", [var slot, var bpm]) when IsSlotOrChain(slot): return Change(slot, Setting.Bpm, pattern => pattern.Bpm = bpm);
            case ("swing", [var slot, var percent]) when IsSlotOrChain(slot):
                // The page counts swing as the window shows it: from 0, straight, to 100, the most.
                var swing = Groovebox.Straight + (Math.Clamp(percent, 0, 100) * (Groovebox.MostSwing - Groovebox.Straight) + 50) / 100;
                return Change(slot, Setting.Swing, pattern => pattern.Swing = swing);
            case ("filter", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.FilterOpen, pattern => pattern.FilterOpen = percent / 100f);
            case ("pump", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Pump, pattern => pattern.Pump = percent);
            case ("echo", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Echo, pattern => pattern.Echo = percent);
            case ("reverb", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Reverb, pattern => pattern.Reverb = percent);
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
        var lead = pattern.SoundOf(Track.Chord);
        var ways = _surprises.Ways(pattern);
        return JsonSerializer.Serialize(new
        {
            slot,
            bass = lead.IsBass(),
            chordRow = lead.RowName(),
            chordName = lead.ChordName(),
            sounds = tracks.Select(pattern.SoundOf),
            chained = box.IsChained,
            copied = Volatile.Read(ref _copied) is not null,
            playing = box.PlayingStep,
            chord = box.LastChord,
            back = ways.Back,
            forward = ways.Forward,
            tempo = box.Bpm,
            swing = box.SwingPercent,
            filter = (int)MathF.Round(box.FilterOpen * 100),
            pump = box.Pump,
            echo = box.Echo,
            reverb = box.Reverb,
            muted = tracks.Select(pattern.IsMuted),
            steps = tracks.Select(track => Enumerable.Range(0, Pattern.Steps).Select(step => pattern[track, step])),
        });
    }

    private bool Change(int slot, Setting setting, Action<Pattern> change)
    {
        if (slot == WholeChain) return box.ChangeForChain(setting, change);
        change(deck[slot]);
        return true;
    }

    private static bool IsSlotOrChain(int slot) => slot == WholeChain || IsSlot(slot);

    private static bool IsSlot(int slot) => slot >= 0 && slot < PatternBook.Count;

    private static bool IsTrack(int track) => track >= 0 && track < Pattern.TrackCount;
}
