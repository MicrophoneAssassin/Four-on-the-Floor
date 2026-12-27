using System.Text;
using FourOnTheFloor.Core;
using FourOnTheFloor.Desktop;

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
        Space   kick           Backspace  clear a row (Shift: all)
        A to K  chords         + and -    open / close the filter
        , and . change pattern C and V    copy / paste a pattern
        [ and ] tempo          { and }    swing
        F1, F2  echo           F3, F4     pump
        N and M reverb         Q          quit
        T       stutter        Y          build up, then drop
        U       tape stop      I          echo out
        O       jet sweep      P          crush
        F7      1 or 2 bars    F9         default pattern
        9 and 0 change a row's sound
        /       change genre   W          accent (!) or slide (~) a bass note
        """;

    private static readonly string[] RowNames = ["Kick", "Clap", "Hat", "Open hat", "Chord"];
    private static readonly string[] NoteNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    private readonly Session _session;
    private readonly Groovebox _box;
    private readonly Func<string> _heading;
    private readonly Lock _turn = new();
    private readonly Queue<string> _messages = new();
    private readonly CancellationTokenSource _closing = new();
    private readonly Thread _drawing;
    private int _row;
    private int _step;

    public Screen(Session session, Func<string> heading)
    {
        (_session, _box, _heading) = (session, session.Box, heading);
        Console.OutputEncoding = Encoding.UTF8;
        Console.CursorVisible = false;
        _drawing = new(KeepDrawing) { IsBackground = true };
        _drawing.Start();
    }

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
            var length = _box.Pattern.Length;
            _step = (_step + steps + length) % length;
        }
    }

    public void ToggleStep()
    {
        lock (_turn)
        {
            _box.ToggleStep((Track)_row, _step);
        }
    }

    /// <summary>Gives a bass note an accent, a slide or both, in turn.</summary>
    public void ChangeFeel()
    {
        lock (_turn)
        {
            if (_box.Pattern.SoundOf(Track.Chord).IsBass() && (Track)_row == Track.Chord) _box.Pattern.ChangeFeel(_step);
        }
    }

    public void ChangeSound(int by)
    {
        lock (_turn) _box.Pattern.ChangeSound((Track)_row, by);
    }

    public void ClearRow()
    {
        lock (_turn) _session.Clear((Track)_row);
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
            var isBass = _box.Pattern.SoundOf(Track.Chord).IsBass();
            // The pattern may have changed to one with only one bar.
            var bars = _box.Pattern.Bars;
            if (_step >= bars * Pattern.Steps) _step %= Pattern.Steps;
            var first = _step / Pattern.Steps * Pattern.Steps; // Shows the bar the cursor is in.
            var text = new StringBuilder(_heading()).AppendLine().AppendLine();

            text.Append(' ', 14);
            for (var step = 0; step < Pattern.Steps; step++)
                text.Append(step % 4 == 0 && step > 0 ? " " : "").Append(first + step == playing ? " ▼  " : step % 4 == 0 ? $" {step / 4 + 1}  " : "    ");
            text.AppendLine();

            for (var row = 0; row < Pattern.TrackCount; row++)
            {
                var track = (Track)row;
                text.Append($"{row + 1} {(track == Track.Chord ? _box.Pattern.SoundOf(Track.Chord).RowName() : RowNames[row]),-9}{(_box.Pattern.IsMuted(track) ? "M" : " ")}  ");
                for (var step = 0; step < Pattern.Steps; step++)
                {
                    var here = row == _row && first + step == _step;
                    var value = _box.Pattern[track, first + step];
                    var mark = value == 0 ? "·" : track == Track.Chord ? NoteNames[Pattern.NoteOf(value) % 12] : "■";
                    // One mark is all that fits beside the note, so an accent with a slide is a double one.
                    var feel = !isBass || track != Track.Chord ? ' ' : (value / Pattern.Accent) switch { 1 => '!', 2 => '~', 3 => '‼', _ => ' ' };
                    text.Append(step % 4 == 0 && step > 0 ? "|" : "").Append(here ? '[' : ' ').Append(mark).Append(here ? ']' : mark.Length == 1 ? ' ' : feel).Append(mark.Length == 1 ? $"{feel}" : "");
                }
                text.AppendLine();
            }

            text.AppendLine()
                .AppendLine($"{_session.Genre.Name()}, pattern {PatternBook.NumberOf(_session.Slot)} of {PatternBook.Slots}   {(bars > 1 ? $"Showing bar {first / Pattern.Steps + 1} of {bars}   " : "")}{(playing < 0 ? "Stopped" : "Playing")}   {_box.Bpm} BPM   Swing {_box.SwingPercent}%   Pump {_box.Pump}%   Echo {_box.Echo}%   Reverb {_box.Reverb}%   Filter {_box.FilterOpen * 100:0}% open   Low cut {_box.LowCut}%   {(isBass ? "Note" : "Chord")}: {NoteNames[_box.LastChord % 12]}{_box.Pattern.SoundOf(Track.Chord).ChordName()}   {RowNames[_row]} sound: {_box.Pattern.SoundOf((Track)_row).Name()}")
                .AppendLine(_box.Build switch
                {
                    BuildState.Building => $"BUILDING {_box.BuildLevel * 100:0}%: Y drops",
                    BuildState.Dropping => "Here comes the drop...",
                    _ => _box.Stuttering ? "STUTTER: T ends it"
                        : string.Join("   ", Effects.All.Where(_box.IsOn).Select(effect => $"{effect.Name().ToUpperInvariant()}: F{(int)effect + 1} ends it")),
                })
                .AppendLine()
                .AppendLine(Help)
                .AppendLine()
                .AppendLine($"{_session.Prompt}{(!_session.HasMidi ? "" : _session.Step == SetupStep.Done ? " Shift+R sets it up again." : " Tab skips.")}");
            foreach (var message in _messages) text.AppendLine(message);
            // Blank lines cover older, longer lists.
            for (var i = _messages.Count; i < MessagesShown; i++) text.AppendLine();
            return text.ToString();
        }
    }
}
