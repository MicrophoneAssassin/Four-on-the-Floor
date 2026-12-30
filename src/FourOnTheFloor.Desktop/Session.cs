using System.Net.Sockets;
using System.Reflection;
using FourOnTheFloor.Core;
using NAudio.Midi;
using MidiMessage = FourOnTheFloor.Core.MidiMessage;

namespace FourOnTheFloor.Desktop;

/// <summary>
/// One sitting with the groovebox: the saved patterns, the MIDI keyboards and the sound output together.
/// The window and the console app both play through it.
/// </summary>
public sealed class Session
{
#pragma warning disable IL3000 // Being empty in a single file is the point: only releases are published as one.
    private static readonly bool IsReleased = typeof(Session).Assembly.Location == "";
#pragma warning restore IL3000

    private static readonly string Folder =
        SaveFolder.In(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), move: IsReleased);

    public static readonly string DefaultFile = Path.Combine(Folder, "patterns.json");

    /// <summary>
    /// The patterns to use when nobody has named a file. A released app has the player's own, <see cref="DefaultFile"/>. One run
    /// from the code has a file next to it that each new build starts afresh: see <see cref="TestBuild"/>.
    /// Throws an IOException or UnauthorizedAccessException if it can't.
    /// </summary>
    public static string UsualFile()
    {
        Assembly?[] parts = [Assembly.GetEntryAssembly(), typeof(Session).Assembly, typeof(PatternBook).Assembly];
        return IsReleased ? DefaultFile : TestBuild.PatternsFor(Path.Combine(AppContext.BaseDirectory, "test-patterns"),
            string.Join(' ', parts.Select(part => part?.ManifestModule.ModuleVersionId)));
    }

    /// <summary>Where <see cref="SaveJam"/> puts its files.</summary>
    public static readonly string JamFolder = Path.Combine(Folder, "Jams");

    private readonly Speakers _speakers;
    private readonly PatternBook _book;
    private readonly PatternDeck _deck;
    private readonly string? _broken;
    private readonly SetupFile _setup;
    private readonly Controls _controls;
    private readonly Lock _turn = new(); // MIDI and the computer keyboard take turns with the controls.
    private readonly List<WinRTMidiIn> _opened = [];
    private Timer? _saving;
    private RemoteServer? _remote;
    private Pattern? _copied;
    private string? _saveProblem;
    private readonly Lock _jamming = new();
    private Task _savingJam = Task.CompletedTask;

    /// <summary>Opens the patterns. Throws an IOException or UnauthorizedAccessException if it can't.</summary>
    /// <param name="patternFile">Left out, it's the <see cref="UsualFile"/>.</param>
    public Session(Speakers speakers, string? patternFile = null)
    {
        _speakers = speakers;
        patternFile ??= UsualFile();
        _book = PatternBook.Open(patternFile, out _broken);
        _deck = new(Box, _book);
        _setup = new(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(patternFile))!, "midi-setup.json"));
        _controls = new(Box, _setup.Read());
    }

    /// <summary>Something to show the player. Can come from any thread.</summary>
    public event Action<string>? Said;

    public Groovebox Box => _speakers.Box;

    /// <summary>Which of the saved patterns is playing, counting from 0 through every genre.</summary>
    public int Slot => _deck.Slot;

    /// <summary>Whose eight patterns are showing.</summary>
    public Genre Genre => PatternBook.GenreOf(Slot);

    public bool HasMidi => _opened.Count > 0;

    /// <summary>The web page another player can open, or null when nobody is invited.</summary>
    public string? InviteAddress => _remote?.Url;

    /// <summary>How many other players have the page open.</summary>
    public int Guests => _remote?.Players ?? 0;

    public SetupStep Step
    {
        get { lock (_turn) return _controls.Step; }
    }

    private SetupStep? Clash
    {
        get { lock (_turn) return _controls.Clash; }
    }

    /// <summary>What to do next with the MIDI keyboard.</summary>
    public string Prompt => !HasMidi ? "No MIDI keyboard is open. To use one, plug it in and start again." : Step switch
    {
        SetupStep.Done => "MIDI ready. Pads: 1-4 drum rows, 5 Build up, 6 Big drop, 7 Octave jumps, 8 Rolling. Stick: filter and squelch. Other notes play chords.",
        var step when step.IsPad() => $"Setup, part 1 of 3: hit the pads in order, 1 to 8. Now PAD {step.Number()}: {Job(step)}.",
        var step when step.IsKnob() => $"Setup, part 2 of 3: turn the knobs in order, 1 to 8. Now KNOB {step.Number()}: {Job(step)}.",
        var step when Clash is { } knob => $"That's the same message as KNOB {knob.Number()}. If you pushed the stick {step.ToString()[5..].ToUpperInvariant()}, the app can't tell them apart: skip this, and see \"If the stick and a knob clash\" in docs/mpk-mini.md, linked from the README.",
        var step => $"Setup, part 3 of 3: push the stick all the way {step.ToString()[5..].ToUpperInvariant()}: {Job(step)}. If nothing happens, skip it.",
    };

    private static string Job(SetupStep step) => step switch
    {
        SetupStep.KickRow => "kick row on and off",
        SetupStep.ClapRow => "clap row on and off",
        SetupStep.OpenHatRow => "open hat row on and off",
        SetupStep.ClosedHatRow => "hat row on and off",
        SetupStep.Build => "Build up",
        SetupStep.BigDrop => "Big drop",
        SetupStep.OctaveJumps => "Octave jumps",
        SetupStep.Rolling => "Rolling",
        SetupStep.LowCut => "low cut",
        SetupStep.Bpm => "BPM",
        SetupStep.StickUp => "more squelch",
        SetupStep.StickDown => "less squelch",
        SetupStep.StickLeft => "close the filter",
        SetupStep.StickRight => "open the filter",
        _ => step.ToString().ToLowerInvariant(),
    };

    /// <summary>Turns on the sound, the saving and every MIDI keyboard. Listen to <see cref="Said"/> first.</summary>
    public async Task Start()
    {
        _speakers.Stopped += e => Say($"The sound stopped: {e?.Message ?? "no reason given"}. It comes back when Windows has an output that works.");
        _speakers.Moved += () => Say($"Now playing through {_speakers.Label}."
            + (_speakers.IsConverted ? " Windows is converting the sound, which adds a delay. To avoid that, close the app and start it again." : ""));
        if (_broken is not null) Say($"Your patterns couldn't be read, so these are new. The old file is {_broken}");
        _speakers.Play();
        // Saves soon after each change, so a crash doesn't lose much.
        _saving = new(_ => Save(), null, 1000, 1000);

        foreach (var input in await WinRTMidiIn.GetDevicesAsync())
        {
            try
            {
                var midi = await WinRTMidiIn.CreateAsync(input.Id);
                _opened.Add(midi);
                midi.MessageReceived += (_, e) => Received(input.Name, e.RawMessage);
                midi.Start();
            }
            catch (Exception e)
            {
                Say($"Couldn't open {input.Name}: {e.Message} Is another music app using it?");
            }
        }
    }

    /// <summary>Closes the keyboards and saves. Returns what went wrong if the latest changes weren't saved.</summary>
    public string? Close()
    {
        _saving?.Dispose();
        StopInviting();
        foreach (var midi in _opened) midi.Dispose();
        Save();
        lock (_jamming) _savingJam.Wait(); // Or closing would cut the file short.
        return _saveProblem;
    }

    /// <summary>Saves the last few minutes of sound as a WAV file in <see cref="JamFolder"/>. Does nothing if it's already saving.</summary>
    public void SaveJam()
    {
        lock (_jamming)
        {
            if (_savingJam.IsCompleted) _savingJam = Task.Run(WriteJam);
        }
    }

    private void WriteJam()
    {
        var name = $"Jam {DateTime.Now:yyyy-MM-dd HH.mm.ss}";
        var fresh = Path.Combine(JamFolder, $"{name}.{Guid.NewGuid():N}.new");
        try
        {
            Directory.CreateDirectory(JamFolder);
            bool any;
            TimeSpan length;
            using (var file = new FileStream(fresh, FileMode.CreateNew)) any = _speakers.Tape.Save(file, out length);
            if (!any)
            {
                Say("Nothing to save yet: play something first.");
                return;
            }
            // Only gets its real name once it's whole. Moving never replaces another jam.
            var path = Path.Combine(JamFolder, $"{name}.wav");
            for (var i = 2; File.Exists(path); i++) path = Path.Combine(JamFolder, $"{name} ({i}).wav");
            File.Move(fresh, path);
            Say($"Saved the last {(int)length.TotalMinutes}:{length.Seconds:00} as {Path.GetFileName(path)}, in {JamFolder}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Say($"Couldn't save the jam: {e.Message}");
        }
        finally
        {
            try
            {
                File.Delete(fresh); // Does nothing if it was moved.
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Only a leftover, and the player has already heard what went wrong.
            }
        }
    }

    /// <summary>Lets others on the home network play from a web page, until <see cref="StopInviting"/>.</summary>
    public void Invite()
    {
        if (_remote is not null) return;
        if (RemoteServer.FindAddress() is not { } address)
        {
            Say("Can't invite anyone: this computer isn't on a network.");
            return;
        }
        try
        {
            _remote = new(() => new(Box, _deck), address);
            Say("If Windows asks about the network, allow private networks.");
        }
        catch (SocketException e)
        {
            Say($"Couldn't invite anyone: {e.Message}");
        }
    }

    public void StopInviting()
    {
        _remote?.Dispose();
        _remote = null;
    }

    public void SkipSetupStep()
    {
        lock (_turn) _controls.Skip();
    }

    /// <summary>Asks for every control again. The saved setup stays until the new one is finished.</summary>
    public void SetUpAgain()
    {
        lock (_turn) _controls.StartAgain();
    }

    /// <summary>Switches pattern, even while playing.</summary>
    public void GoTo(int slot) => _deck.GoTo(slot);

    /// <summary>Goes to the next pattern of the same genre, or the one before.</summary>
    public void Move(int by) => _deck.Move(by);

    /// <summary>Goes to the pattern with the same number in another genre. The other genre's patterns stay as they are.</summary>
    public void GoTo(Genre genre) => _deck.GoTo(genre);

    /// <summary>Goes round the genres.</summary>
    public void NextGenre() => GoTo(Genres.Shown[(Array.IndexOf(Genres.Shown, Genre) + 1) % Genres.Shown.Length]);

    /// <summary>The patterns being played in turn, from 0, or none.</summary>
    public IReadOnlyList<int> Chain => _deck.Chain;

    public void PlayChain(IReadOnlyList<int> slots) => _deck.PlayChain(slots);

    public void EndChain() => _deck.EndChain();

    /// <summary>Gives the playing pattern new drum and chord steps, or only a new second bar if it has two. <see cref="Back"/> returns to the old ones.</summary>
    public void Surprise()
    {
        var slot = Slot;
        SurpriseHistory.For(_deck).Surprise(_deck[slot], Box.LastChord);
        Say($"{(_deck[slot].Bars > 1 ? "New second bar for" : "Surprised")} pattern {PatternBook.NumberOf(slot)}. Back returns to what it was.");
    }

    /// <summary>Gives the playing pattern new drum and chord steps in every bar. <see cref="Back"/> returns to the old ones.</summary>
    public void SurpriseWhole()
    {
        var slot = Slot;
        SurpriseHistory.For(_deck).Surprise(_deck[slot], Box.LastChord, wholeNew: true);
        Say($"Whole new groove for pattern {PatternBook.NumberOf(slot)}. Back returns to what it was.");
    }

    /// <summary>Goes between one bar and two. The first bar never changes.</summary>
    public void ToggleBars()
    {
        var slot = Slot;
        _deck[slot].ChangeBars(_deck[slot].Bars == 1 ? 2 : 1);
        Say(_deck[slot].Bars == 1 ? "Playing only the first bar. The second is kept."
            : "Two bars: the first is as it was. For a different second bar, use Surprise me (E in the window).");
    }

    /// <summary>Makes the pattern that's playing the ready-made one again.</summary>
    public void SetToDefault()
    {
        var slot = Slot;
        Say(_deck.SetToDefault(slot) ? $"Pattern {PatternBook.NumberOf(slot)} is back to its default. To undo it, open Defaults again." : NotWhileChained("Defaults for one pattern"));
    }

    /// <summary>Makes every pattern the ready-made one again and forgets everything else players have done, once the file is backed up.</summary>
    public void SetAllToDefault()
    {
        try
        {
            var copy = _book.BackUp();
            _deck.SetAllToDefault();
            _copied = null;
            SetUpAgain();
            lock (_setup) _setup.Delete();
            Say($"Everything is back to its default. To get your patterns back, open Defaults again. Your old patterns are also kept in {Path.GetFileName(copy)}.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Say($"Nothing was changed, because your patterns couldn't be backed up first: {e.Message}");
        }
    }

    public bool CanUndoDefaults => _deck.CanUndoDefaults;

    public void UndoDefaults()
    {
        if (_deck.UndoDefaults()) Say("Your patterns are as they were before Defaults.");
    }

    // Each finds the pattern from the slot, because a chain could move on between asking for one and then the other.
    public void Back()
    {
        var slot = Slot;
        SurpriseHistory.For(_deck).Back(_deck[slot]);
    }

    public void Forward()
    {
        var slot = Slot;
        SurpriseHistory.For(_deck).Forward(_deck[slot]);
    }

    /// <summary>Whether <see cref="Back"/> and <see cref="Forward"/> would do anything.</summary>
    public (bool Back, bool Forward) Ways
    {
        get
        {
            var slot = Slot;
            return SurpriseHistory.For(_deck).Ways(_deck[slot]);
        }
    }

    public void Copy()
    {
        _copied = Box.Pattern.Copy();
        Say($"Copied pattern {PatternBook.NumberOf(Slot)}. Paste puts it over the pattern you're on.");
    }

    public void Paste()
    {
        if (_copied is null)
        {
            Say("Nothing to paste yet: copy a pattern first.");
            return;
        }
        var slot = Slot;
        Say(_deck.Paste(slot, _copied) ? $"Pasted over pattern {PatternBook.NumberOf(slot)}." : NotWhileChained("Paste"));
    }

    /// <summary>Empties every row of the pattern that's playing.</summary>
    public void Clear()
    {
        var slot = Slot;
        Say(_deck.Clear(slot) ? $"Cleared pattern {PatternBook.NumberOf(slot)}." : NotWhileChained("Clear"));
    }

    /// <summary>Empties one row of the pattern that's playing.</summary>
    public void Clear(Track track)
    {
        if (!_deck.Clear(Slot, track)) Say(NotWhileChained("Clear"));
    }

    private static string NotWhileChained(string what) =>
        $"{what} is off during a chain, because the pattern keeps changing. Stop the chain first (B).";

    private void Say(string message) => Said?.Invoke(message);

    private void Received(string from, int raw)
    {
        var message = MidiMessage.Read(raw);
        lock (_turn) _controls.Handle(message);
        Say($"{from}: {message.Kind,-7} channel {message.Channel,2}  number {message.Number,3}  value {message.Value,3}  (raw {raw & 0xFF:X2} {raw >> 8 & 0xFF:X2} {raw >> 16 & 0xFF:X2})");
    }

    private void Save()
    {
        string? problem = null;
        try
        {
            _book.Save();
            lock (_setup) // So one being forgotten isn't written again.
            {
                IReadOnlyDictionary<SetupStep, ChosenControl>? chosen;
                lock (_turn) chosen = _controls.Step == SetupStep.Done ? _controls.Chosen : null;
                if (chosen is not null) _setup.Save(chosen);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            problem = e.Message;
        }
        // Said once, not every second.
        if (problem is not null && problem != _saveProblem) Say($"Couldn't save your patterns or MIDI setup: {problem}");
        _saveProblem = problem;
    }
}
