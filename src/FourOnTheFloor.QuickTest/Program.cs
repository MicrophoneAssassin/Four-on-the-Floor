using FourOnTheFloor.Core;
using FourOnTheFloor.QuickTest;
using NAudio.Midi;
using MidiMessage = FourOnTheFloor.Core.MidiMessage;

var check = args.Contains("--check");
var patternFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Four on the Floor", "patterns.json");
if (args is ["--patterns", var chosen]) patternFile = chosen;
else if (args is not ([] or ["--check"]))
{
    Console.WriteLine("Usage: FourOnTheFloor.QuickTest [--check | --patterns <file>]");
    return 1;
}

Console.WriteLine("Four on the Floor: quick test\n");

Speakers speakers;
try
{
    speakers = new();
}
catch (Exception e)
{
    Console.WriteLine($"Couldn't open the sound output: {e.Message}");
    return 1;
}

using var _ = speakers;
Console.WriteLine(speakers.Describe());
if (speakers.IsBluetooth)
    Console.WriteLine("  WARNING: this is Bluetooth, which adds a long delay of its own. Use wired headphones or speakers to judge the feel.");

var inputs = await WinRTMidiIn.GetDevicesAsync();
Console.WriteLine($"\nMIDI inputs: {(inputs.Count == 0 ? "none" : "")}");
foreach (var input in inputs) Console.WriteLine($"  {input.Name}");
Console.WriteLine();

return check ? Check() : await Play();

int Check()
{
    Exception? problem = null;
    speakers.Stopped += e => problem = e;
    speakers.Play(); // Nothing has been hit, so this is silence.
    Thread.Sleep(1000);
    var frames = speakers.FramesPlayed;
    var ok = frames > 0 && problem is null;
    Console.WriteLine(ok
        ? $"Check passed: played one second of silence ({frames} samples)."
        : $"Check failed: {problem?.Message ?? "the sound output never asked for sound"}");
    return ok ? 0 : 1;
}

async Task<int> Play()
{
    if (Console.IsInputRedirected)
    {
        Console.WriteLine("Playing needs a normal terminal window. Use --check to test without one.");
        return 1;
    }

    PatternBook book;
    string? broken;
    try
    {
        book = PatternBook.Open(patternFile, out broken);
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine($"Couldn't open your patterns in {patternFile}: {e.Message}");
        return 1;
    }

    var box = speakers.Box;
    (box.Pattern, box.Bpm, box.Swing, box.Pump) = (book[0], book.Bpm, book.Swing, book.Pump);
    var controls = new Controls(box);
    var turn = new Lock(); // The MIDI and computer keyboard threads take turns with the controls.
    var opened = new List<WinRTMidiIn>();
    var warning = speakers.IsBluetooth ? "  (Bluetooth: sound comes late)" : "";
    using var screen = new Screen(box, $"FOUR ON THE FLOOR   {speakers.Name}{warning}");

    speakers.Stopped += e => screen.Say($"The sound stopped: {e?.Message ?? "no reason given"}. Press Q, then start again.");
    if (broken is not null) screen.Say($"Your patterns couldn't be read, so these are new. The old file is {broken}");
    speakers.Play();

    // Saves soon after each change, so closing the window doesn't lose much.
    string? saveProblem = null;
    using var saving = new Timer(_ => Save(), null, 1000, 1000);

    foreach (var input in inputs)
    {
        try
        {
            var midi = await WinRTMidiIn.CreateAsync(input.Id);
            opened.Add(midi);
            midi.MessageReceived += (_, e) => Received(input.Name, e.RawMessage);
            midi.Start();
        }
        catch (Exception e)
        {
            screen.Say($"Couldn't open {input.Name}: {e.Message} Is another music app using it?");
        }
    }

    screen.Status = opened.Count > 0 ? Ask(SetupStep.Kick) : "No MIDI keyboard is open. To use one, plug it in and start again.";
    PlayFromComputerKeys();
    foreach (var midi in opened) midi.Dispose();
    Save();
    screen.Dispose();
    if (saveProblem is not null) Console.WriteLine($"Your latest changes weren't saved: {saveProblem}");
    return saveProblem is null ? 0 : 1;

    void Save()
    {
        string? problem = null;
        try
        {
            (book.Bpm, book.Swing, book.Pump) = (box.Bpm, box.Swing, box.Pump);
            book.Save();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            problem = e.Message;
        }
        // Said once, not every second.
        if (problem is not null && problem != saveProblem) screen.Say($"Couldn't save your patterns: {problem}");
        saveProblem = problem;
    }

    void Received(string from, int raw)
    {
        var message = MidiMessage.Read(raw);
        lock (turn)
        {
            var before = controls.Step;
            controls.Handle(message);
            screen.Say($"{from}: {message.Kind,-7} channel {message.Channel,2}  number {message.Number,3}  value {message.Value,3}  (raw {raw & 0xFF:X2} {raw >> 8 & 0xFF:X2} {raw >> 16 & 0xFF:X2})");
            if (controls.Step != before) screen.Status = Ask(controls.Step);
        }
    }

    void PlayFromComputerKeys()
    {
        // The white notes from A below middle C.
        const string chordKeys = "ASDFGHJK";
        int[] chordNotes = [57, 59, 60, 62, 64, 65, 67, 69];
        var slot = 0;
        Pattern? copied = null;
        while (true)
        {
            var pressed = Console.ReadKey(intercept: true);
            var key = pressed.Key;
            switch (key)
            {
                case ConsoleKey.Q or ConsoleKey.Escape:
                    return;
                case ConsoleKey.Spacebar:
                    box.HitKick(1);
                    break;
                case ConsoleKey.L:
                    box.ToggleLoop();
                    break;
                case ConsoleKey.O:
                    box.Pump -= 5;
                    break;
                case ConsoleKey.P:
                    box.Pump += 5;
                    break;
                case ConsoleKey.UpArrow:
                    screen.Move(-1, 0);
                    break;
                case ConsoleKey.DownArrow:
                    screen.Move(1, 0);
                    break;
                case ConsoleKey.LeftArrow:
                    screen.Move(0, -1);
                    break;
                case ConsoleKey.RightArrow:
                    screen.Move(0, 1);
                    break;
                case ConsoleKey.Enter:
                    screen.ToggleStep();
                    break;
                case ConsoleKey.Backspace:
                    screen.ClearRow();
                    break;
                case ConsoleKey.C:
                    copied = box.Pattern.Copy();
                    screen.Say($"Copied pattern {slot + 1}. V pastes it over the pattern you're on.");
                    break;
                case ConsoleKey.V when copied is not null:
                    box.Pattern.Become(copied);
                    screen.Say($"Pasted over pattern {slot + 1}.");
                    break;
                case ConsoleKey.Tab or ConsoleKey.R when opened.Count > 0:
                    lock (turn)
                    {
                        if (key == ConsoleKey.R) controls.StartAgain();
                        else controls.Skip();
                        screen.Status = Ask(controls.Step);
                    }
                    break;
                default:
                    // Read as characters, because where + and - are depends on the keyboard.
                    if (pressed.KeyChar is '+' or '=' or '-')
                    {
                        box.SetFilter(box.FilterOpen + (pressed.KeyChar == '-' ? -0.05f : 0.05f));
                    }
                    else if (pressed.KeyChar is >= '1' and <= '5')
                    {
                        box.Pattern.ToggleMute((Track)(pressed.KeyChar - '1'));
                    }
                    else if (pressed.KeyChar is '[' or ']')
                    {
                        box.Bpm += pressed.KeyChar == ']' ? 1 : -1;
                    }
                    else if (pressed.KeyChar is '{' or '}')
                    {
                        box.Swing += pressed.KeyChar == '}' ? 1 : -1;
                    }
                    else if (pressed.KeyChar is ',' or '<' or '.' or '>')
                    {
                        slot = (slot + (pressed.KeyChar is ',' or '<' ? -1 : 1) + PatternBook.Slots) % PatternBook.Slots;
                        box.Pattern = book[slot];
                        screen.Slot = slot;
                    }
                    var chord = chordKeys.IndexOf((char)key);
                    if (chord >= 0)
                    {
                        box.PlayChord(chordNotes[chord], 0.8f);
                        screen.Chord = chordNotes[chord];
                    }
                    break;
            }
        }
    }
}

static string Ask(SetupStep step) => step switch
{
    SetupStep.Kick => ">> Setup 1 of 3: hit the pad you want for the KICK. Tab skips.",
    SetupStep.Loop => ">> Setup 2 of 3: hit a different pad to PLAY and STOP the pattern. Tab skips.",
    SetupStep.Filter => ">> Setup 3 of 3: turn the knob you want for the FILTER. Tab skips.",
    _ => "MIDI ready: every other key and pad plays a chord. R sets it up again.",
};
