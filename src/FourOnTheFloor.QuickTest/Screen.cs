using System.Text;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.QuickTest;

/// <summary>
/// The pattern grid and messages. It draws on its own thread, because printing is slow and must never hold up a note.
/// </summary>
internal sealed class Screen : IDisposable
{
    private const int MessagesShown = 6;
    private const string Help = """
        Arrows  move           Enter      add or remove a step
        L       play / stop    1 to 5     mute a row
        Space   kick           Backspace  clear a row
        A to K  chords         + and -    open / close the filter
        , and . change pattern C and V    copy / paste a pattern
        [ and ] tempo          { and }    swing
        O and P pump           Q          quit
        """;

    private static readonly string[] RowNames = ["Kick", "Clap", "Hat", "Open hat", "Chord"];
    private static readonly string[] NoteNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    private readonly Groovebox _box;
    private readonly string _heading;
    private readonly Lock _turn = new();
    private readonly Queue<string> _messages = new();
    private readonly CancellationTokenSource _closing = new();
    private readonly Thread _drawing;
    private string _status = "";
    private int _row;
    private int _step;
    private int _chord = 57;
    private int _slot;

    public Screen(Groovebox box, string heading)
    {
        (_box, _heading) = (box, heading);
        Console.OutputEncoding = Encoding.UTF8;
        Console.CursorVisible = false;
        _drawing = new(KeepDrawing) { IsBackground = true };
        _drawing.Start();
    }

    /// <summary>The line above the messages: what to do next.</summary>
    public string Status { set { lock (_turn) _status = value; } }

    /// <summary>The chord that Enter puts in the chord row.</summary>
    public int Chord { set { lock (_turn) _chord = value; } }

    /// <summary>Which of the saved patterns is showing, from 0.</summary>
    public int Slot { set { lock (_turn) _slot = value; } }

    public void Say(string message)
    {
        lock (_turn)
        {
            _messages.Enqueue(message);
            if (_messages.Count > MessagesShown) _messages.Dequeue();
        }
    }

    public void Move(int rows, int steps)
    {
        lock (_turn)
        {
            _row = (_row + rows + Pattern.TrackCount) % Pattern.TrackCount;
            _step = (_step + steps + Pattern.Steps) % Pattern.Steps;
        }
    }

    public void ToggleStep()
    {
        lock (_turn)
        {
            var track = (Track)_row;
            var on = track == Track.Chord ? _chord : Pattern.On;
            _box.Pattern[track, _step] = _box.Pattern[track, _step] == 0 ? on : 0;
        }
    }

    public void ClearRow()
    {
        lock (_turn) _box.Pattern.Clear((Track)_row);
    }

    public void Dispose()
    {
        if (_closing.IsCancellationRequested) return;
        _closing.Cancel();
        _drawing.Join();
        Console.CursorVisible = true;
        Console.WriteLine();
    }

    private void KeepDrawing()
    {
        var shown = "";
        var size = (0, 0);
        do
        {
            try
            {
                var now = (Console.WindowWidth, Console.WindowHeight);
                if (now != size)
                {
                    Console.Clear();
                    (size, shown) = (now, "");
                }
                var next = Fit(Picture(), now.WindowWidth - 1, now.WindowHeight - 1);
                if (next == shown) continue;
                Console.SetCursorPosition(0, 0);
                Console.Write(next);
                shown = next;
            }
            catch (Exception e) when (e is IOException or ArgumentOutOfRangeException)
            {
                size = (0, 0); // The window changed size halfway through, so start again.
            }
        } while (!_closing.Token.WaitHandle.WaitOne(20));
    }

    /// <summary>Pads each line to cover what was there before, and drops what wouldn't fit.</summary>
    private static string Fit(string picture, int width, int height) =>
        string.Join(Environment.NewLine, picture.ReplaceLineEndings("\n").Split('\n').Take(height)
            .Select(line => line.Length > width ? line[..width] : line.PadRight(width)));

    private string Picture()
    {
        lock (_turn)
        {
            var playing = _box.PlayingStep;
            var text = new StringBuilder(_heading).AppendLine().AppendLine();

            text.Append(' ', 14);
            for (var step = 0; step < Pattern.Steps; step++)
                text.Append(step % 4 == 0 && step > 0 ? " " : "").Append(step == playing ? " ▼  " : step % 4 == 0 ? $" {step / 4 + 1}  " : "    ");
            text.AppendLine();

            for (var row = 0; row < Pattern.TrackCount; row++)
            {
                var track = (Track)row;
                text.Append($"{row + 1} {RowNames[row],-9}{(_box.Pattern.IsMuted(track) ? "M" : " ")}  ");
                for (var step = 0; step < Pattern.Steps; step++)
                {
                    var here = row == _row && step == _step;
                    var value = _box.Pattern[track, step];
                    var mark = value == 0 ? "·" : track == Track.Chord ? NoteNames[value % 12] : "■";
                    text.Append(step % 4 == 0 && step > 0 ? "|" : "").Append(here ? '[' : ' ').Append(mark).Append(here ? "]" : " ").Append(' ', 2 - mark.Length);
                }
                text.AppendLine();
            }

            text.AppendLine()
                .AppendLine($"Pattern {_slot + 1} of {PatternBook.Slots}   {(playing < 0 ? "Stopped" : "Playing")}   {_box.Bpm} BPM   Swing {_box.Swing}%   Pump {_box.Pump}%   Filter {_box.FilterOpen * 100:0}% open   Chord: {NoteNames[_chord % 12]}m9")
                .AppendLine()
                .AppendLine(Help)
                .AppendLine()
                .AppendLine(_status);
            foreach (var message in _messages) text.AppendLine(message);
            // Blank lines cover older, longer lists.
            for (var i = _messages.Count; i < MessagesShown; i++) text.AppendLine();
            return text.ToString();
        }
    }
}
