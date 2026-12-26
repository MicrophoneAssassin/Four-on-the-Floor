using FourOnTheFloor.Core;
using FourOnTheFloor.Desktop;
using FourOnTheFloor.QuickTest;
using NAudio.Midi;

var check = args.Contains("--check");
var patternFile = Session.DefaultFile;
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

    Session session;
    try
    {
        session = new(speakers, patternFile);
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine($"Couldn't open your patterns in {patternFile}: {e.Message}");
        return 1;
    }

    var box = session.Box;
    var warning = speakers.IsBluetooth ? "  (Bluetooth: sound comes late)" : "";
    using var screen = new Screen(session, $"FOUR ON THE FLOOR   {speakers.Name}{warning}");
    session.Said += screen.Say;
    await session.Start();

    PlayFromComputerKeys();
    var problem = session.Close();
    screen.Dispose();
    if (problem is not null) Console.WriteLine($"Your latest changes weren't saved: {problem}");
    return problem is null ? 0 : 1;

    void PlayFromComputerKeys()
    {
        // The white notes from A below middle C.
        const string chordKeys = "ASDFGHJK";
        int[] chordNotes = [57, 59, 60, 62, 64, 65, 67, 69];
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
                // A terminal can't tell when a key is let go, so these switch on and off.
                case ConsoleKey.T:
                    box.HoldStutter(Hand.Keys, !box.Stuttering);
                    break;
                case ConsoleKey.Y:
                    box.HoldBuild(Hand.Keys, true);
                    box.HoldBuild(Hand.Keys, false);
                    break;
                case >= ConsoleKey.F1 and <= ConsoleKey.F4:
                    var effect = Effects.All[key - ConsoleKey.F1];
                    box.HoldEffect(effect, Hand.Keys, !box.IsOn(effect));
                    break;
                case ConsoleKey.F7:
                    session.ToggleBars();
                    break;
                case ConsoleKey.F8:
                    session.BringBackOriginal();
                    break;
                case ConsoleKey.O:
                    box.Pump -= 5;
                    break;
                case ConsoleKey.P:
                    box.Pump += 5;
                    break;
                case ConsoleKey.U:
                    box.Echo -= 5;
                    break;
                case ConsoleKey.I:
                    box.Echo += 5;
                    break;
                case ConsoleKey.N:
                    box.Reverb -= 5;
                    break;
                case ConsoleKey.M:
                    box.Reverb += 5;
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
                case ConsoleKey.W:
                    screen.ChangeFeel();
                    break;
                case ConsoleKey.Backspace when pressed.Modifiers == ConsoleModifiers.Shift:
                    session.Clear();
                    break;
                case ConsoleKey.Backspace:
                    screen.ClearRow();
                    break;
                case ConsoleKey.C:
                    session.Copy();
                    break;
                case ConsoleKey.V:
                    session.Paste();
                    break;
                case ConsoleKey.Tab when session.HasMidi:
                    session.SkipSetupStep();
                    break;
                // Needs Shift after setup, so a slip while playing chords doesn't undo someone else's pads.
                case ConsoleKey.R when session.HasMidi && (session.Step != SetupStep.Done || pressed.Modifiers == ConsoleModifiers.Shift):
                    session.SetUpAgain();
                    break;
                default:
                    // Read as characters, because where + and - are depends on the keyboard.
                    if (pressed.KeyChar is '+' or '=' or '-')
                    {
                        box.FilterOpen += pressed.KeyChar == '-' ? -0.05f : 0.05f;
                    }
                    else if (pressed.KeyChar is >= '1' and <= '5')
                    {
                        box.Pattern.ToggleMute((Track)(pressed.KeyChar - '1'));
                    }
                    else if (pressed.KeyChar is '9' or '0')
                    {
                        screen.ChangeSound(pressed.KeyChar == '9' ? -1 : 1);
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
                        session.Move(pressed.KeyChar is ',' or '<' ? -1 : 1);
                    }
                    else if (pressed.KeyChar is '/' or '?')
                    {
                        session.NextGenre();
                    }
                    var chord = chordKeys.IndexOf((char)key);
                    if (chord >= 0) box.PlayChord(chordNotes[chord], 0.8f);
                    break;
            }
        }
    }
}
