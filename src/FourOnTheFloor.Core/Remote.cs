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

    // What a page can hold down. The effects come after these, in their own order.
    private const int Stutter = 0, Build = 1, BigBuild = 2, FirstEffect = 3;

    private static int _handsGiven = -1;

    // Each page has a hand of its own, so one letting go doesn't end what another holds.
    private readonly Hand _hand = NextHand();
    private readonly Lock _holding = new();
    private int _held; // One bit for each thing held down.
    private int _visit;

    // Kept apart from the window's copy and other phones', so players don't replace each other's.
    private Copy? _copied;

    private sealed record Copy(Pattern Pattern, int Resets);

    /// <summary>What this player copied, unless everything has been set to default since.</summary>
    private Pattern? Copied => Volatile.Read(ref _copied) is { } copy && copy.Resets == deck.Resets ? copy.Pattern : null;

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
            case ("copy", [var slot]) when IsSlot(slot): Volatile.Write(ref _copied, new(deck[slot].Copy(), deck.Resets)); break;
            case ("paste", [var slot]) when IsSlot(slot) && Copied is { } copied: return deck.Paste(slot, copied);
            case ("clear", [var slot]) when IsSlot(slot): return deck.Clear(slot);
            case ("clear", [var slot, var track]) when IsSlot(slot) && IsTrack(track): return deck.Clear(slot, (Track)track);
            case ("mute", [var slot, var track]) when IsSlot(slot) && IsTrack(track): deck[slot].ToggleMute((Track)track); break;
            case ("step", [var slot, var track, >= 0 and var step]) when IsSlot(slot) && IsTrack(track) && step < deck[slot].Length:
                box.ToggleStep(deck[slot], (Track)track, step);
                break;
            case ("bars", [var slot, >= 1 and <= Pattern.MostBars and var bars]) when IsSlot(slot): deck[slot].ChangeBars(bars); break;
            case ("sound", [var slot, var track, var sound]) when IsSlot(slot) && IsTrack(track) && ((Sound)sound).Fits((Track)track):
                deck[slot].Choose((Track)track, (Sound)sound);
                break;
            case ("stutter", [(0 or 1) and var down]): Hold(Stutter, down == 1); break;
            case ("build", [(0 or 1) and var down]): Hold(Build, down == 1); break;
            case ("big", [(0 or 1) and var down]): Hold(BigBuild, down == 1); break;
            case ("aftershock", [>= 0 and var twist]) when twist < Twists.All.Count: box.Aftershock((Twist)twist); break;
            case ("effect", [>= 0 and var effect, (0 or 1) and var down]) when effect < Effects.All.Length: Hold(FirstEffect + effect, down == 1); break;
            case ("surprise", [var slot]) when IsSlot(slot): _surprises.Surprise(deck[slot], box.LastChord); break;
            case ("new", [var slot]) when IsSlot(slot): _surprises.Surprise(deck[slot], box.LastChord, wholeNew: true); break;
            case ("default", [var slot]) when IsSlot(slot): return deck.SetToDefault(slot);
            case ("back", [var slot]) when IsSlot(slot): return _surprises.Back(deck[slot]);
            case ("forward", [var slot]) when IsSlot(slot): return _surprises.Forward(deck[slot]);
            case ("tempo", [var slot, var bpm]) when IsSlotOrChain(slot): return Change(slot, Setting.Bpm, pattern => pattern.Bpm = bpm);
            case ("swing", [var slot, var percent]) when IsSlotOrChain(slot):
                // The page counts swing as the window shows it: from 0, straight, to 100, the most.
                var swing = Groovebox.Straight + (Math.Clamp(percent, 0, 100) * (Groovebox.MostSwing - Groovebox.Straight) + 50) / 100;
                return Change(slot, Setting.Swing, pattern => pattern.Swing = swing);
            case ("filter", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.FilterOpen, pattern => pattern.FilterOpen = percent / 100f);
            case ("squelch", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Squelch, pattern => pattern.Squelch = percent);
            case ("pump", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Pump, pattern => pattern.Pump = percent);
            case ("echo", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Echo, pattern => pattern.Echo = percent);
            case ("reverb", [var slot, var percent]) when IsSlotOrChain(slot): return Change(slot, Setting.Reverb, pattern => pattern.Reverb = percent);
            default: return false;
        }
        return true;
    }

    /// <summary>
    /// Call when the page connects. Lets go of anything still held from before, since the page starts with nothing held.
    /// Returns a number for this visit.
    /// </summary>
    public int Arrive()
    {
        lock (_holding)
        {
            LetGo();
            return ++_visit;
        }
    }

    /// <summary>Does what a message asks, unless the page has connected again since that visit.</summary>
    public bool Handle(string message, int visit)
    {
        lock (_holding) return visit == _visit && Handle(message);
    }

    /// <summary>Call when the page is gone, or what it held would never end. Does nothing if it has already connected again.</summary>
    public void Leave(int visit)
    {
        lock (_holding)
            if (visit == _visit) LetGo();
    }

    /// <summary>Lets go of everything this page holds down.</summary>
    public void LetGo()
    {
        for (var what = 0; what < FirstEffect + Effects.All.Length; what++) Hold(what, false);
    }

    private void Hold(int what, bool down)
    {
        lock (_holding)
        {
            // Said twice, it counts once: a second press of a build-up would drop it.
            if ((_held & 1 << what) != 0 == down) return;
            _held ^= 1 << what;
            switch (what)
            {
                case Stutter: box.HoldStutter(_hand, down); break;
                case Build: box.HoldBuild(_hand, down); break;
                case BigBuild: box.HoldBigBuild(_hand, down); break;
                default: box.HoldEffect((Effect)(what - FirstEffect), _hand, down); break;
            }
        }
    }

    /// <summary>Goes round once there have been more pages than hands.</summary>
    private static Hand NextHand() =>
        Hand.Phone + (int)((uint)Interlocked.Increment(ref _handsGiven) % (Groovebox.MostHands - (int)Hand.Phone));

    /// <summary>Everything the page shows, as JSON.</summary>
    public string Describe()
    {
        var slot = deck.Slot;
        var pattern = deck[slot];
        var length = pattern.Length; // Read once, so every row has as many steps.
        var tracks = Enum.GetValues<Track>();
        var lead = pattern.SoundOf(Track.Chord);
        var ways = _surprises.Ways(pattern);
        return JsonSerializer.Serialize(new
        {
            slot,
            bars = length / Pattern.Steps,
            bass = lead.IsBass(),
            chordRow = lead.RowName(),
            chordName = lead.ChordName(),
            sounds = tracks.Select(pattern.SoundOf),
            chained = box.IsChained,
            copied = Copied is not null,
            playing = box.PlayingStep,
            chord = box.LastChord,
            back = ways.Back,
            forward = ways.Forward,
            tempo = box.Bpm,
            swing = box.SwingPercent,
            filter = (int)MathF.Round(box.FilterOpen * 100),
            squelch = box.Squelch,
            stuttering = box.Stuttering,
            build = (int)box.Build,
            big = box.IsBigBuild,
            shocking = Twists.All.Select(twist => box.IsOn(twist)),
            // In steps, so a build-up doesn't send every phone a message for each tiny rise.
            level = (int)MathF.Round(box.BuildLevel * 20) * 5,
            effects = Effects.All.Select(box.IsOn),
            pump = box.Pump,
            echo = box.Echo,
            reverb = box.Reverb,
            muted = tracks.Select(pattern.IsMuted),
            steps = tracks.Select(track => Enumerable.Range(0, length).Select(step => pattern[track, step])),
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
