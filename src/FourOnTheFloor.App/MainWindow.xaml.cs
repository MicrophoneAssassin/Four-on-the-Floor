using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using FourOnTheFloor.Core;
using FourOnTheFloor.Desktop;
using HeldEffect = FourOnTheFloor.Core.Effect; // WPF windows have an Effect of their own.

namespace FourOnTheFloor.App;

/// <summary>
/// The groovebox window. It keeps no settings of its own: before each frame it shows what the session holds,
/// so changes from the mouse, the computer keys and MIDI all appear the same way.
/// </summary>
public partial class MainWindow : Window
{
    private static readonly string[] NoteNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    // Beside R, T and Y, so everything held while playing is in one row.
    private static readonly (Key Key, HeldEffect Effect, string Tip)[] EffectKeys =
    [
        (Key.U, HeldEffect.TapeStop, "Hold to slow everything to a stop. Let go and the beat is back on the next beat."),
        (Key.I, HeldEffect.EchoOut, "Hold to cut the beat and let it echo away. Let go and it's back on the next beat."),
        (Key.O, HeldEffect.Jet, "Hold for a whoosh that sweeps down and up each bar and takes the bass out"),
        (Key.P, HeldEffect.Crush, "Hold to break the sound up, more and more over a bar"),
    ];

    private static readonly (Key Key, Twist Twist, string Tip)[] AftershockKeys =
    [
        (Key.D6, Twist.OctaveJumps, "The bass jumps up an octave between beats."),
        (Key.D7, Twist.Threes, "The bass jumps up with an accent on every third step."),
        (Key.D8, Twist.Rolling, "The bass fills its gaps with high notes."),
    ];

    // The white notes from A below middle C.
    private static readonly (Key Key, int Note)[] ChordKeys =
        [(Key.A, 57), (Key.S, 59), (Key.D, 60), (Key.F, 62), (Key.G, 64), (Key.H, 65), (Key.J, 67), (Key.K, 69)];

    private static readonly (Track Track, string Name, Brush Color)[] Rows =
    [
        (Track.Kick, "Kick", Solid("#FF7A45")),
        (Track.Clap, "Clap", Solid("#FF5C93")),
        (Track.ClosedHat, "Hat", Solid("#F5C542")),
        (Track.OpenHat, "Open hat", Solid("#4CD6A0")),
        (Track.Chord, "Chord", Solid("#9D8BFF")),
    ];

    // Pads 1 to 4 are in the order planned for the MPK Mini.
    private static readonly Track[] PadOrder = [Track.Kick, Track.Clap, Track.OpenHat, Track.ClosedHat, Track.Chord];

    private static readonly Brush Raised = Solid("#2B2E3A"), OnBeat = Solid("#383C4B"), Playing = Solid("#5A5F75");
    private static readonly Brush Light = Solid("#ECECF2"), Dark = Solid("#121318"), Quiet = Solid("#9A9DAD"), Accent = Solid("#FF7A45");

    private readonly Speakers _speakers;
    private readonly Session _session;
    private readonly Groovebox _box;
    private readonly Button[,] _cells = new Button[Pattern.TrackCount, Pattern.Steps];
    private readonly Button[] _names = new Button[Pattern.TrackCount];
    private readonly System.Windows.Documents.Run[] _nameTexts = new System.Windows.Documents.Run[Pattern.TrackCount];
    private readonly System.Windows.Documents.Run[] _soundTexts = new System.Windows.Documents.Run[Pattern.TrackCount];
    private readonly Button[] _bars = new Button[Pattern.MostBars];
    private Button _twoBars = null!;
    private readonly Button[] _pads = new Button[PadOrder.Length];
    private readonly Button[] _genres = new Button[Genres.Shown.Length];
    private readonly Button[] _slots = new Button[PatternBook.Slots];
    private readonly Button[] _keys = new Button[ChordKeys.Length];
    private readonly List<Knob> _knobs = [];
    private readonly Button[] _effects = new Button[EffectKeys.Length];
    private Button _stutter = null!;
    private Button _build = null!;
    private Button _bigBuild = null!;
    private readonly Button[] _aftershocks = new Button[AftershockKeys.Length];
    private readonly SquelchPad _squelch;
    private Button _back = null!;
    private Button _forward = null!;
    private const int LongestChain = 8;

    /// <summary>The patterns picked so far for a new chain, or null when not picking.</summary>
    private List<int>? _picking;
    /// <summary>The address in the QR code now, or null when nobody is invited.</summary>
    private string? _shownAddress;
    private int _row;
    private int _step; // Counts through both bars. The grid shows the bar it's in.

    public MainWindow(Speakers speakers, Session session)
    {
        (_speakers, _session, _box) = (speakers, session, session.Box);
        InitializeComponent();
        SquelchPlace.Child = _squelch = new(_box) { ToolTip = "Drag right to open the filter, up for more squelch. The wheel changes squelch. Keys: + and - for the filter, ; and ' for squelch" };
        AutomationProperties.SetName(_squelch, "Squelch pad");
        AddGenres();
        AddSlots();
        AddBars();
        AddSteps();
        AddPads();
        AddKnobs();
        AddParty();
        AddKeys();
        session.Said += message => Dispatcher.BeginInvoke(() => Message.Text = message);
        CompositionTarget.Rendering += Refresh;
        Loaded += (_, _) => Focus();
        // Windows won't say a key was let go once another window is in front.
        Deactivated += (_, _) =>
        {
            _box.HoldStutter(Hand.Keys, false);
            _box.HoldBuild(Hand.Keys, false);
            _box.HoldBigBuild(Hand.Keys, false);
            foreach (var (_, effect, _) in EffectKeys) _box.HoldEffect(effect, Hand.Keys, false);
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var on = 1;
        // Only changes the look of the title bar, so it doesn't matter if Windows refuses.
        _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, UseDarkTitleBar, ref on, sizeof(int));
    }

    private const int UseDarkTitleBar = 20;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        CompositionTarget.Rendering -= Refresh;
        var problem = _session.Close();
        Task.Run(_speakers.Dispose).Wait();
        if (problem is not null) MessageBox.Show(this, $"Your latest changes weren't saved: {problem}", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void AddGenres()
    {
        for (var i = 0; i < _genres.Length; i++)
        {
            var genre = Genres.Shown[i];
            _genres[i] = Add(GenreButtons, genre.Name(), genre.Name(), () => _session.GoTo(genre));
            _genres[i].ToolTip = "Each genre has its own 8 patterns and sound, and switching keeps them all (/ goes round)";
            _genres[i].FontWeight = FontWeights.SemiBold;
        }
    }

    private void AddSlots()
    {
        for (var i = 0; i < _slots.Length; i++)
        {
            var slot = i;
            _slots[i] = Add(Slots, $"{i + 1}", $"Pattern {i + 1}", () => ChooseNumber(slot));
            _slots[i].ToolTip = ", and . go to the previous and next pattern";
            _slots[i].Width = 44;
            _slots[i].Height = 42;
        }
    }

    private void AddBars()
    {
        _twoBars = Add(Bars, "2 bars", "Two bars", _session.ToggleBars);
        _twoBars.ToolTip = "Add a second bar made from the first, or go back to one. The first bar stays as it is. (F7)";
        _twoBars.Margin = new(3, 3, 20, 3);
        for (var i = 0; i < _bars.Length; i++)
        {
            var bar = i;
            _bars[i] = Add(Bars, "", $"Show bar {bar + 1}", () => _step = bar * Pattern.Steps + _step % Pattern.Steps);
            _bars[i].ToolTip = "Show this bar in the grid. The arrow keys also go from one to the other. ▶ marks the one playing.";
            _bars[i].Width = 90;
        }
    }

    private void AddSteps()
    {
        Steps.ColumnDefinitions.Add(new() { Width = new(90) });
        for (var step = 0; step < Pattern.Steps; step++) Steps.ColumnDefinitions.Add(new() { Width = new(step % 4 == 0 ? 59 : 53) });
        Steps.ColumnDefinitions.Add(new() { Width = new(70) });

        for (var i = 0; i < Rows.Length; i++)
        {
            var row = i;
            var (track, name, color) = Rows[i];
            Steps.RowDefinitions.Add(new() { Height = new(50) });

            _names[i] = Add(Steps, "", $"{name} sound", () => ChooseSound(row));
            _names[i].ToolTip = "Choose this row's sound. On the row you're on, 9 and 0 go through them.";
            _names[i].Padding = new(6, 1, 2, 1);
            _names[i].Margin = new(0, 2, 2, 2);
            _names[i].HorizontalContentAlignment = HorizontalAlignment.Left;
            var words = (TextBlock)_names[i].Content;
            words.TextAlignment = TextAlignment.Left;
            words.Inlines.Clear();
            words.Inlines.Add(_nameTexts[i] = new(name) { Foreground = color, FontSize = 14, FontWeight = FontWeights.SemiBold });
            words.Inlines.Add(new System.Windows.Documents.LineBreak());
            words.Inlines.Add(_soundTexts[i] = new() { Foreground = Quiet, FontSize = 11 });
            Grid.SetRow(_names[i], i);

            for (var j = 0; j < Pattern.Steps; j++)
            {
                var step = j;
                var cell = Add(Steps, "", $"{name} step {step + 1}", () =>
                {
                    (_row, _step) = (row, ShownBar * Pattern.Steps + step);
                    ToggleStep();
                });
                cell.Padding = new(0);
                cell.FontWeight = FontWeights.Bold;
                // A gap before each beat.
                cell.Margin = new(step % 4 == 0 ? 8 : 2, 2, 2, 2);
                _cells[i, j] = cell;
                if (track == Track.Chord)
                {
                    cell.MouseRightButtonUp += (_, _) =>
                    {
                        (_row, _step) = (row, ShownBar * Pattern.Steps + step);
                        ChangeFeel();
                    };
                }
                Grid.SetRow(cell, i);
                Grid.SetColumn(cell, j + 1);
            }

            var clear = Add(Steps, "Clear", $"Clear {name}", () => _session.Clear(track));
            clear.ToolTip = "Clear this row. There's no undo.";
            clear.Padding = new(4, 2, 4, 2);
            clear.Margin = new(10, 8, 0, 8);
            clear.Foreground = Quiet;
            Grid.SetRow(clear, i);
            Grid.SetColumn(clear, Pattern.Steps + 1);
        }
    }

    private void AddPads()
    {
        for (var i = 0; i < PadOrder.Length; i++)
        {
            var track = PadOrder[i];
            var name = Rows[(int)track].Name;
            _pads[i] = Add(Pads, name, $"{name} on or off", () => _box.Pattern.ToggleMute(track));
            _pads[i].ToolTip = $"Turn the {name.ToLowerInvariant()} row on or off ({(int)track + 1})";
        }
        var hit = Add(Pads, "Hit kick", "Hit kick", () => _box.HitKick(1));
        hit.ToolTip = "Space";
        foreach (Button pad in Pads.Children) (pad.FontSize, pad.FontWeight) = (16, FontWeights.SemiBold);
    }

    private void AddKnobs()
    {
        // In the order of the MPK Mini's, four to a row.
        AddKnob("Filter", 0, 100, pattern => pattern.FilterOpen * 100, 5, () => _box.FilterOpen * 100, value => _box.FilterOpen = (float)(value / 100), Percent, "+ and -. It leaves the drums alone");
        AddKnob("Low cut", 0, 100, _ => 0, 5, () => _box.LowCut, value => _box.LowCut = Whole(value), Percent, "none. It thins out everything, stays when you change pattern and isn't saved");
        AddKnob("Squelch", 0, 100, pattern => pattern.Squelch, 5, () => _box.Squelch, value => _box.Squelch = Whole(value), Percent, "; and '");
        AddKnob("Swing", Groovebox.Straight, Groovebox.MostSwing, pattern => pattern.Swing, 1, () => _box.Swing, value => _box.Swing = Whole(value), _ => Percent(_box.SwingPercent), "{ and }");
        AddKnob("Pump", 0, 100, pattern => pattern.Pump, 5, () => _box.Pump, value => _box.Pump = Whole(value), Percent, "F3 and F4");
        AddKnob("Reverb", 0, 100, pattern => pattern.Reverb, 5, () => _box.Reverb, value => _box.Reverb = Whole(value), Percent, "N and M");
        AddKnob("Echo", 0, 100, pattern => pattern.Echo, 5, () => _box.Echo, value => _box.Echo = Whole(value), Percent, "F1 and F2");
        AddKnob("BPM", Groovebox.SlowestBpm, Groovebox.FastestBpm, pattern => pattern.Bpm, 1, () => _box.Bpm, value => _box.Bpm = Whole(value), value => $"{value:0}", "[ and ]");

        static string Percent(double value) => $"{value:0}%";
        static int Whole(double value) => (int)Math.Round(value);
    }

    /// <param name="start">Reads the setting from the default pattern, for a double-click.</param>
    private void AddKnob(string name, double least, double most, Func<Pattern, double> start, double notch,
        Func<double> read, Action<double> write, Func<double, string> show, string keys)
    {
        var knob = new Knob(name, least, most, () => start(PatternBook.Default(_session.Slot)), notch, read, write, show)
        {
            ToolTip = $"Drag up or down, or use the wheel. Double-click for this pattern's default. Keys: {keys}",
        };
        _knobs.Add(knob);
        Knobs.Children.Add(knob);
    }

    private void AddParty()
    {
        _stutter = Held(Party, "Stutter", down => _box.HoldStutter(Hand.Window, down));
        _stutter.ToolTip = "Hold to repeat a slice of the sound (T)";
        _build = Held(Party, "Build up", down => _box.HoldBuild(Hand.Window, down));
        _build.ToolTip = "Hold, then let go to drop on the beat. Or click once to start and again to drop. (Y)";
        _bigBuild = Held(Party, "Big drop", down => _box.HoldBigBuild(Hand.Window, down));
        _bigBuild.ToolTip = "The longer you hold it, up to 4 bars, the bigger the drop. Let go to drop on the beat. Or click once to start and again to drop. (R)";
        var surprise = Add(Party, "🎲 Surprise me", "Surprise me", _session.Surprise);
        surprise.ToolTip = "New drum and chord steps for this pattern. With 2 bars, only the second changes. Back returns to the old ones. (E)";
        _back = Add(Party, "◀ Back", "Back", _session.Back);
        _back.ToolTip = "The steps as they were before (Z)";
        _forward = Add(Party, "Forward ▶", "Forward", _session.Forward);
        _forward.ToolTip = "The steps Back left (X)";
        foreach (var button in new[] { surprise, _back, _forward }) (button.FontSize, button.FontWeight) = (18, FontWeights.SemiBold);

        // Beside the effects because the row above is full.
        foreach (var (key, twist, tip) in AftershockKeys)
        {
            var button = Add(HeldEffects, $"{twist.Name()} ({key.ToString()[1..]})", twist.Name(), () => _box.Aftershock(twist));
            button.ToolTip = $"{tip} It lands on the next beat with a kick and an open filter, and stays on until you press it again. ({key.ToString()[1..]})";
            (button.FontSize, button.FontWeight) = (14, FontWeights.SemiBold); // Small enough for "Octave jumps (6)".
            _aftershocks[(int)twist] = button;
        }

        for (var i = 0; i < EffectKeys.Length; i++)
        {
            var (key, effect, tip) = EffectKeys[i];
            _effects[i] = Held(HeldEffects, effect.Name(), down => _box.HoldEffect(effect, Hand.Window, down));
            _effects[i].ToolTip = $"{tip} ({key})";
            ((TextBlock)_effects[i].Content).Text = $"{effect.Name()}  ({key})";
        }

        Button Held(Panel panel, string spoken, Action<bool> hold)
        {
            // The press is the click, and the mouse being let go, or taken away, is the end of it.
            var button = Add(panel, "", spoken, () => hold(true));
            button.LostMouseCapture += (_, _) => hold(false);
            (button.FontSize, button.FontWeight) = (18, FontWeights.SemiBold);
            return button;
        }
    }

    private void AddKeys()
    {
        for (var i = 0; i < ChordKeys.Length; i++)
        {
            var (key, note) = ChordKeys[i];
            _keys[i] = Add(Keys, "", $"{NoteNames[note % 12]} {key}", () => PlayChord(note));
            _keys[i].ToolTip = "Plays it, and chooses it for the bottom row of the grid";
            _keys[i].FontSize = 16;
        }
    }

    private static Button Add(Panel panel, string words, string spoken, Action press)
    {
        var button = new Button { Content = new TextBlock { Text = words, TextAlignment = TextAlignment.Center } };
        AutomationProperties.SetName(button, spoken);
        button.Click += (_, _) => press();
        panel.Children.Add(button);
        return button;
    }

    private void Refresh(object? sender, EventArgs e)
    {
        // Setting a property to what it already is costs almost nothing, so there's no need to track changes.
        var (pattern, playing) = (_box.Pattern, _box.PlayingStep);
        Output.Text = _speakers.Label;
        PlayButton.Content = playing < 0 ? "▶  Play" : "■  Stop";
        PlayButton.Background = playing < 0 ? Raised : Accent;
        PlayButton.Foreground = playing < 0 ? Light : Dark;
        (_back.IsEnabled, _forward.IsEnabled) = _session.Ways;
        (_back.Opacity, _forward.Opacity) = (_back.IsEnabled ? 1 : 0.35, _forward.IsEnabled ? 1 : 0.35);

        var slot = _session.Slot;
        var lead = pattern.SoundOf(Track.Chord);
        var isBass = lead.IsBass();
        for (var i = 0; i < _genres.Length; i++) Shine(_genres[i], Genres.Shown[i] == PatternBook.GenreOf(slot), Accent);
        for (var i = 0; i < _slots.Length; i++) Shine(_slots[i], i == slot % PatternBook.Slots, Accent);
        var chain = _session.Chain;
        ChainButton.Content = _picking is not null ? $"Done {Numbers(_picking)}" : chain.Count > 0 ? $"Stop chain {Numbers(chain)}" : "Chain";
        Shine(ChainButton, _picking is not null || chain.Count > 0, Accent);

        // With the first letter of the genre if the chain has more than one.
        static string Numbers(IReadOnlyList<int> slots)
        {
            var mixed = slots.Select(PatternBook.GenreOf).Distinct().Count() > 1;
            return string.Join(" ", slots.Select(slot => (mixed ? PatternBook.GenreOf(slot).Name()[..1] : "") + PatternBook.NumberOf(slot)));
        }

        // The pattern may have changed to one with only one bar.
        var bars = pattern.Bars;
        if (_step >= bars * Pattern.Steps) _step %= Pattern.Steps;
        Shine(_twoBars, bars > 1, Accent);
        for (var i = 0; i < _bars.Length; i++)
        {
            Shine(_bars[i], i == ShownBar, Quiet);
            ((TextBlock)_bars[i].Content).Text = $"{(playing >= 0 && playing / Pattern.Steps == i ? "▶ " : "")}Bar {i + 1}";
            _bars[i].Visibility = bars > 1 ? Visibility.Visible : Visibility.Hidden;
        }

        for (var row = 0; row < Rows.Length; row++)
        {
            var (track, _, color) = Rows[row];
            var faded = pattern.IsMuted(track) ? 0.35 : 1;
            _names[row].Opacity = faded;
            _soundTexts[row].Text = pattern.SoundOf(track).Name();
            for (var column = 0; column < Pattern.Steps; column++)
            {
                var step = ShownBar * Pattern.Steps + column;
                var (cell, value) = (_cells[row, column], pattern[track, step]);
                cell.Background = value != 0 ? step == playing ? Light : color : step == playing ? Playing : step % 4 == 0 ? OnBeat : Raised;
                cell.Foreground = Dark;
                cell.Opacity = faded;
                cell.BorderBrush = row == _row && step == _step ? Light : Brushes.Transparent;
                ((TextBlock)cell.Content).Text = value == 0 || track != Track.Chord ? "" : NoteNames[Pattern.NoteOf(value) % 12]
                    + (isBass && (value & Pattern.Accent) != 0 ? "!" : "") + (isBass && (value & Pattern.Slide) != 0 ? "~" : "");
                if (track == Track.Chord)
                    cell.ToolTip = isBass ? "Right-click a note for an accent (!), a slide into the next step (~) or both (W)" : null;
            }
        }

        for (var i = 0; i < _pads.Length; i++)
        {
            var track = PadOrder[i];
            var on = !pattern.IsMuted(track);
            Shine(_pads[i], on, on && playing >= 0 && pattern[track, playing] != 0 ? Light : Rows[(int)track].Color);
        }

        for (var i = 0; i < _aftershocks.Length; i++) Shine(_aftershocks[i], _box.IsOn((Twist)i), Accent);
        Shine(_stutter, _box.Stuttering, Accent);
        ((TextBlock)_stutter.Content).Text = "Stutter  (T)";
        for (var i = 0; i < _effects.Length; i++) Shine(_effects[i], _box.IsOn(EffectKeys[i].Effect), Accent);
        var build = _box.Build;
        ((TextBlock)_build.Content).Text = build switch
        {
            BuildState.Building when !_box.IsBigBuild => $"DROP IT!  {_box.BuildLevel * 100:0}%",
            BuildState.Dropping when !_box.IsBigBuild => "Here it comes...",
            _ => "Build up  (Y)",
        };
        ((TextBlock)_bigBuild.Content).Text = build switch
        {
            BuildState.Building when _box.IsBigBuild => $"DROP IT!  {_box.BuildLevel * 100:0}%",
            BuildState.Dropping when _box.IsBigBuild => "Here it comes...",
            _ => "Big drop  (R)",
        };
        var buildColor = build == BuildState.Dropping ? Light : Accent;
        Shine(_build, build != BuildState.Off && !_box.IsBigBuild, buildColor);
        Shine(_bigBuild, build != BuildState.Off && _box.IsBigBuild, buildColor);
        _squelch.Refresh();

        // Also shows a chord from the MIDI keyboard that has no button here.
        var chord = _box.LastChord;
        _nameTexts[(int)Track.Chord].Text = $"{lead.RowName()} {NoteNames[chord % 12]}";
        ((TextBlock)_pads[Array.IndexOf(PadOrder, Track.Chord)].Content).Text = lead.RowName();
        for (var i = 0; i < _keys.Length; i++)
        {
            ((TextBlock)_keys[i].Content).Text = $"{NoteNames[ChordKeys[i].Note % 12]}{lead.ChordName()}\n{ChordKeys[i].Key}";
            _keys[i].BorderBrush = ChordKeys[i].Note == chord ? Rows[(int)Track.Chord].Color : Brushes.Transparent;
        }
        foreach (var knob in _knobs) knob.Refresh();

        Prompt.Text = _session.Prompt;
        var address = _session.InviteAddress;
        InviteButton.Content = address is null ? "Invite a player" : "Stop inviting";
        if (address != _shownAddress)
        {
            _shownAddress = address;
            InviteCode.Source = address is null ? null : QrCode.Draw(address);
            InviteCode.Visibility = Invitation.Visibility = address is null ? Visibility.Collapsed : Visibility.Visible;
            InviteLink.Text = $"On a laptop, open {address}";
        }
        InviteText.Text = $"Scan to play, on the same Wi-Fi  ({_session.Guests} connected)";
        AgainButton.Visibility = _session.HasMidi ? Visibility.Visible : Visibility.Collapsed;
        SkipButton.Visibility = _session.HasMidi && _session.Step != SetupStep.Done ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void Shine(Button button, bool on, Brush color) =>
        (button.Background, button.Foreground) = on ? (color, Dark) : (Raised, Light);

    /// <param name="number">Which of the genre's patterns, from 0.</param>
    private void ChooseNumber(int number)
    {
        var slot = (int)_session.Genre * PatternBook.Slots + number;
        if (_picking is null) _session.GoTo(slot);
        else if (_picking.Count < LongestChain) _picking.Add(slot);
    }

    /// <summary>Starts picking a chain, plays the one picked, or stops the one playing.</summary>
    private void ToggleChain()
    {
        if (_picking is not null)
        {
            Message.Text = "";
            if (_picking.Count > 0)
            {
                _session.PlayChain(_picking);
                Message.Text = "During the chain, knob changes affect every pattern in it and aren't saved. Stopping the chain ends them. Clear and Paste are off.";
            }
            _picking = null;
        }
        else if (_session.Chain.Count > 0) _session.EndChain();
        else
        {
            _picking = [];
            Message.Text = $"Click up to {LongestChain} pattern numbers in the order to play them, then Done. A number can repeat.";
        }
    }

    private void ChainClicked(object sender, RoutedEventArgs e) => ToggleChain();

    /// <summary>Which bar the grid shows, from 0.</summary>
    private int ShownBar => _step / Pattern.Steps;

    private void ToggleStep() => _box.ToggleStep(Rows[_row].Track, _step);

    /// <summary>Opens a list of what a row can sound like, with the ones that suit the genre first.</summary>
    private void ChooseSound(int row)
    {
        _row = row;
        var (pattern, track) = (_box.Pattern, Rows[row].Track);
        var fitting = Sounds.Fitting(pattern.Genre, track);
        var menu = new ContextMenu { PlacementTarget = _names[row], Placement = System.Windows.Controls.Primitives.PlacementMode.Right, FontSize = 15 };
        foreach (var sound in fitting) AddSound(sound);
        var others = Sounds.For(track).Except(fitting).ToList();
        if (others.Count > 0) menu.Items.Add(new Separator());
        foreach (var sound in others) AddSound(sound);
        menu.IsOpen = true;

        void AddSound(Sound sound)
        {
            var item = new MenuItem { Header = sound.Name(), IsChecked = pattern.SoundOf(track) == sound };
            item.Click += (_, _) => pattern.Choose(track, sound);
            menu.Items.Add(item);
        }
    }

    /// <summary>Gives a bass note an accent, a slide or both, in turn.</summary>
    private void ChangeFeel()
    {
        if (_box.Pattern.SoundOf(Track.Chord).IsBass() && Rows[_row].Track == Track.Chord) _box.Pattern.ChangeFeel(_step);
    }

    private void PlayChord(int note) => _box.PlayChord(note, 0.8f);

    private void Move(int rows, int steps)
    {
        _row = (_row + rows + Rows.Length) % Rows.Length;
        var length = _box.Pattern.Length;
        _step = (_step + steps + length) % length;
    }

    private void PlayClicked(object sender, RoutedEventArgs e) => _box.ToggleLoop();

    private void CopyClicked(object sender, RoutedEventArgs e) => _session.Copy();

    private void PasteClicked(object sender, RoutedEventArgs e) => _session.Paste();

    private void ClearClicked(object sender, RoutedEventArgs e) => _session.Clear();

    private void WholeNewClicked(object sender, RoutedEventArgs e) => _session.SurpriseWhole();

    private void DefaultsClicked(object sender, RoutedEventArgs e) => ChooseDefaults();

    private void ChooseDefaults() => DefaultsMenu().IsOpen = true;

    private ContextMenu DefaultsMenu()
    {
        var menu = new ContextMenu { PlacementTarget = DefaultsButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, FontSize = 15 };
        Add($"This pattern ({_session.Genre.Name()} {PatternBook.NumberOf(_session.Slot)})", _session.SetToDefault);
        Add("Everything: like a new start, with MIDI setup too", () =>
        {
            _picking = null;
            (_row, _step) = (0, 0);
            _session.SetAllToDefault();
        });
        if (_session.CanUndoDefaults)
        {
            menu.Items.Add(new Separator());
            Add("Undo the last Defaults", _session.UndoDefaults);
        }
        return menu;

        void Add(string words, Action act)
        {
            var item = new MenuItem { Header = words };
            item.Click += (_, _) => act();
            menu.Items.Add(item);
        }
    }

    private void InviteClicked(object sender, RoutedEventArgs e)
    {
        if (_session.InviteAddress is null) _session.Invite();
        else _session.StopInviting();
    }

    private void SaveJamClicked(object sender, RoutedEventArgs e) => _session.SaveJam();

    private void SkipClicked(object sender, RoutedEventArgs e) => _session.SkipSetupStep();

    private void AgainClicked(object sender, RoutedEventArgs e) => _session.SetUpAgain();

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        // Leaves Windows shortcuts such as Ctrl+C alone.
        if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != 0) return;
        e.Handled = Hold(e.Key) || Press(e.Key, e.IsRepeat);
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        base.OnPreviewKeyUp(e);
        // Even with Ctrl or Alt down by now, or the effect would stay on.
        if (e.Key == Key.T) _box.HoldStutter(Hand.Keys, false);
        if (e.Key == Key.Y) _box.HoldBuild(Hand.Keys, false);
        if (e.Key == Key.R) _box.HoldBigBuild(Hand.Keys, false);
        foreach (var (key, effect, _) in EffectKeys)
            if (e.Key == key) _box.HoldEffect(effect, Hand.Keys, false);
    }

    /// <summary>Keys that keep going while held.</summary>
    private bool Hold(Key key)
    {
        switch (key)
        {
            case Key.Up: Move(-1, 0); return true;
            case Key.Down: Move(1, 0); return true;
            case Key.Left: Move(0, -1); return true;
            case Key.Right: Move(0, 1); return true;
            case Key.F3: _box.Pump -= 5; return true;
            case Key.F4: _box.Pump += 5; return true;
            case Key.F1: _box.Echo -= 5; return true;
            case Key.F2: _box.Echo += 5; return true;
            case Key.N: _box.Reverb -= 5; return true;
            case Key.M: _box.Reverb += 5; return true;
            default: return false;
        }
    }

    /// <summary>Keys that act once however long they're held.</summary>
    private bool Press(Key key, bool again)
    {
        Action? act = key switch
        {
            Key.Space => () => _box.HitKick(1),
            Key.L => _box.ToggleLoop,
            Key.B => ToggleChain,
            Key.E when Keyboard.Modifiers == ModifierKeys.Shift => _session.SurpriseWhole,
            Key.E => _session.Surprise,
            Key.Z => _session.Back,
            Key.X => _session.Forward,
            Key.T => () => _box.HoldStutter(Hand.Keys, true),
            Key.Y => () => _box.HoldBuild(Hand.Keys, true),
            Key.F6 => _session.SaveJam,
            Key.F7 => _session.ToggleBars,
            Key.F9 => ChooseDefaults,
            Key.Enter => ToggleStep,
            Key.W => ChangeFeel,
            Key.Back when Keyboard.Modifiers == ModifierKeys.Shift => _session.Clear,
            Key.Back => () => _session.Clear(Rows[_row].Track),
            Key.C => _session.Copy,
            Key.V => _session.Paste,
            Key.Tab => _session.SkipSetupStep,
            Key.R when Keyboard.Modifiers == ModifierKeys.Shift => _session.SetUpAgain,
            Key.R => () => _box.HoldBigBuild(Hand.Keys, true),
            _ => null,
        };
        foreach (var chord in ChordKeys)
            if (chord.Key == key) act = () => PlayChord(chord.Note);
        // While picking a chain, numbers choose patterns instead.
        foreach (var (number, twist, _) in AftershockKeys)
            if (number == key && _picking is null) act = () => _box.Aftershock(twist);
        foreach (var (held, effect, _) in EffectKeys)
            if (held == key) act = () => _box.HoldEffect(effect, Hand.Keys, true);
        if (act is null) return false;
        if (!again) act();
        return true;
    }

    /// <summary>Read as characters, because where these are depends on the keyboard.</summary>
    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        base.OnPreviewTextInput(e);
        foreach (var typed in e.Text)
        {
            switch (typed)
            {
                case '+' or '=': _box.FilterOpen += 0.05f; break;
                case '-': _box.FilterOpen -= 0.05f; break;
                case '\'' or '"': _box.Squelch += 5; break;
                case ';' or ':': _box.Squelch -= 5; break;
                case ']': _box.Bpm++; break;
                case '[': _box.Bpm--; break;
                case '}': _box.Swing++; break;
                case '{': _box.Swing--; break;
                case ',' or '<': _session.Move(-1); break;
                case '.' or '>': _session.Move(1); break;
                case '9': _box.Pattern.ChangeSound(Rows[_row].Track, -1); break;
                case '0': _box.Pattern.ChangeSound(Rows[_row].Track, 1); break;
                case '/' or '?': _session.NextGenre(); break;
                // While picking a chain, numbers choose patterns instead of muting rows.
                case >= '1' and <= '8' when _picking is not null: ChooseNumber(typed - '1'); break;
                case >= '1' and <= '5': _box.Pattern.ToggleMute((Track)(typed - '1')); break;
            }
        }
    }

    private static Brush Solid(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
