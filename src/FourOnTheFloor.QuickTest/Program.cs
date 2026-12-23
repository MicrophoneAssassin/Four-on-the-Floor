using System.Collections.Concurrent;
using FourOnTheFloor.Core;
using FourOnTheFloor.QuickTest;
using NAudio.Midi;
using MidiMessage = FourOnTheFloor.Core.MidiMessage;

var check = args.Contains("--check");
if (args.Any(a => a != "--check"))
{
    Console.WriteLine("Usage: FourOnTheFloor.QuickTest [--check]");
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

    // Printing is slow, so it gets its own thread and never holds up a note.
    using var lines = new BlockingCollection<string>();
    var printer = Task.Run(() =>
    {
        foreach (var line in lines.GetConsumingEnumerable()) Console.WriteLine(line);
    });

    var box = speakers.Box;
    var controls = new Controls(box);
    var turn = new Lock(); // The MIDI and computer keyboard threads take turns with the controls.
    var opened = new List<WinRTMidiIn>();

    speakers.Stopped += e => lines.Add($"The sound stopped: {e?.Message ?? "no reason given"}. Press Q, then start again.");
    speakers.Play();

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
            lines.Add($"Couldn't open {input.Name}: {e.Message} Is another music app using it?");
        }
    }

    lines.Add("""
        Computer keys:
          Space      kick
          L          kick loop on/off
          A to K     chords
          Up / Down  open / close the filter
          Q or Esc   quit

        """);
    if (opened.Count > 0)
    {
        lines.Add("Setting up the keyboard. Enter skips a step, R starts again.");
        lines.Add(Ask(SetupStep.Kick));
    }
    else
    {
        lines.Add("No MIDI keyboard is open. Plug it in and start again, or play with the computer keys.");
    }

    PlayFromComputerKeys();

    foreach (var midi in opened) midi.Dispose();
    // Late messages may still arrive, so the printer stops only once nothing can add to it.
    speakers.Dispose();
    lock (turn) lines.CompleteAdding();
    await printer;
    return 0;

    void Received(string from, int raw)
    {
        var message = MidiMessage.Read(raw);
        lock (turn)
        {
            if (lines.IsAddingCompleted) return;
            var before = controls.Step;
            controls.Handle(message);
            lines.Add($"{from}: {message.Kind,-7} channel {message.Channel,2}  number {message.Number,3}  value {message.Value,3}  (raw {raw & 0xFF:X2} {raw >> 8 & 0xFF:X2} {raw >> 16 & 0xFF:X2})");
            if (controls.Step != before) lines.Add(Ask(controls.Step));
        }
    }

    void PlayFromComputerKeys()
    {
        // The white notes from A below middle C.
        const string chordKeys = "ASDFGHJK";
        int[] chordNotes = [57, 59, 60, 62, 64, 65, 67, 69];
        var open = 1f;
        while (true)
        {
            var key = Console.ReadKey(intercept: true).Key;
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
                case ConsoleKey.UpArrow or ConsoleKey.DownArrow:
                    open = Math.Clamp(open + (key == ConsoleKey.UpArrow ? 0.05f : -0.05f), 0, 1);
                    box.SetFilter(open);
                    lines.Add($"Filter {open:P0} open");
                    break;
                case ConsoleKey.Enter or ConsoleKey.R when opened.Count > 0:
                    lock (turn)
                    {
                        if (key == ConsoleKey.R) controls.StartAgain();
                        else if (controls.Step == SetupStep.Done) break;
                        else controls.Skip();
                        lines.Add(Ask(controls.Step));
                    }
                    break;
                default:
                    var chord = chordKeys.IndexOf((char)key);
                    if (chord >= 0) box.PlayChord(chordNotes[chord], 0.8f);
                    break;
            }
        }
    }
}

static string Ask(SetupStep step) => step switch
{
    SetupStep.Kick => "\n>> 1 of 3: hit the pad you want for the KICK.",
    SetupStep.Loop => "\n>> 2 of 3: hit a different pad to turn the KICK LOOP on and off.",
    SetupStep.Filter => "\n>> 3 of 3: turn the knob you want for the FILTER.",
    _ => "\n>> Ready. Every other key and pad plays a chord. Press R to choose again.",
};
