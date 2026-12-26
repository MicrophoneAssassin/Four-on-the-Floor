using System.Collections.Concurrent;

namespace FourOnTheFloor.Core;

/// <summary>Who is holding a party effect, so one player letting go doesn't end another's.</summary>
public enum Hand { Window, Keys, Midi, Phone }

/// <summary>The settings a knob can change.</summary>
public enum Setting { Bpm, Swing, FilterOpen, Pump, Echo, Reverb }

/// <summary>
/// Makes all the sound. Anything can ask for a sound from any thread; one audio thread calls <see cref="Read"/>,
/// which never allocates or waits, since either could cause a click.
/// </summary>
public sealed class Groovebox
{
    public const int DefaultBpm = 124, SlowestBpm = 100, FastestBpm = 140;

    /// <summary>Swing is how much of each pair of steps the first one gets, in percent. 50 is straight.</summary>
    public const int Straight = 50, MostSwing = 70;

    public const int DefaultPump = 50;

    /// <summary>
    /// How long after a beat, in seconds, letting go of the build-up still counts as on it. Shorter than a sixteenth
    /// note at the fastest tempo.
    /// </summary>
    public const double LateDrop = 0.09;

    /// <summary>How long a bass note from the keys is held, in seconds. Nothing says when a key is let go.</summary>
    private const double KeyHeld = 0.2;

    private enum Kind { Kick, Loop, Chord, Build, Stutter, Effect }

    private readonly record struct Request(Kind Kind, int Note, float Amount, Effect Effect = default);

    private readonly ConcurrentQueue<Request> _requests = new();
    private readonly Kick _kick;
    private readonly Clap _clap;
    private readonly Hat _hat;
    private readonly Hat _ride; // Its own, because hats don't cut a ride short.
    private readonly Hat _conga; // Its own too, so it plays along with the open hat.
    private readonly ChordStab[] _chords;
    private readonly OrganStab[] _organs;
    private readonly PianoStab[] _pianos;
    private readonly PianoStab[] _bigPianos;
    private readonly RaveStab[] _raves;
    private readonly AcidLine _acid;
    private readonly LoopedChord _loop;
    private readonly RollingBass _bass;
    private readonly FmBass _fm;
    private readonly OrganBass _organBass;
    private readonly DiscoLoop _disco;
    private readonly TalkBox _talk;
    private readonly LowPass _chordFilter;
    private readonly Pump _pumping;
    private readonly Echo _echoing;
    private readonly Reverb _reverbing;
    private readonly LowPass _filter;
    private readonly BuildUp _build;
    private readonly Stutter _stutter;
    private readonly Holding[] _effects = [.. Effects.All.Select(_ => new Holding())];
    private readonly TapeStop _tapeStop;
    private readonly EchoOut _echoOut;
    private readonly Jet _jet;
    private readonly Crush _crush;
    private int _effectsOn; // One bit for each effect, for the screen.
    private int _stutterHands;
    private bool _stuttering;
    private readonly double _samplesPerMinute;
    private int _nextChord;
    private bool _looping;
    private int _nextStep;
    private double _untilStep;
    private int _playingStep = -1;
    private int _lateLeft; // Samples left in which a drop still counts as on the last beat.
    private Pattern _pattern;
    private Chain? _chain;
    private int _lastChord = 57;

    /// <param name="pattern">What the loop plays. Left out, it's a kick on every beat.</param>
    public Groovebox(int sampleRate, Pattern? pattern = null)
    {
        _pattern = pattern ?? new();
        _kick = new(sampleRate);
        _clap = new(sampleRate);
        _hat = new(sampleRate);
        _ride = new(sampleRate);
        _conga = new(sampleRate);
        _chords = [.. Enumerable.Range(0, 6).Select(_ => new ChordStab(sampleRate))];
        _organs = [.. _chords.Select(_ => new OrganStab(sampleRate))];
        _acid = new(sampleRate);
        _loop = new(sampleRate);
        _bass = new(sampleRate);
        _fm = new(sampleRate);
        _organBass = new(sampleRate);
        _disco = new(sampleRate);
        _talk = new(sampleRate);
        _chordFilter = new(sampleRate, 2.5f);
        _pianos = [.. _chords.Select(_ => new PianoStab(sampleRate, ChordStab.Notes, 1))];
        _bigPianos = [.. _chords.Select(_ => new PianoStab(sampleRate, PianoStab.Major, 1.5f))];
        _raves = [.. _chords.Select(_ => new RaveStab(sampleRate))];
        _pumping = new(sampleRate);
        _echoing = new(sampleRate, SlowestBpm);
        _reverbing = new(sampleRate);
        _filter = new(sampleRate);
        _build = new(sampleRate);
        _stutter = new(sampleRate, SlowestBpm);
        _tapeStop = new(sampleRate, SlowestBpm);
        _echoOut = new(sampleRate, SlowestBpm);
        _jet = new(sampleRate);
        _crush = new(sampleRate);
        _samplesPerMinute = sampleRate * 60.0;
    }

    /// <summary>What the loop plays. Change it or swap it any time: a new one carries on from the same step.</summary>
    public Pattern Pattern
    {
        get => Volatile.Read(ref _pattern);
        set => Volatile.Write(ref _pattern, value);
    }

    /// <summary>
    /// Patterns to play one bar each. Only the audio thread moves <see cref="At"/>. Settings changed while it plays are
    /// kept here instead of in whichever pattern is playing, so they go when the chain does.
    /// </summary>
    private sealed class Chain(Pattern[] patterns)
    {
        public readonly Pattern[] Patterns = patterns;
        public readonly Pattern Settings = new();
        public readonly bool[] Changed = new bool[Enum.GetValues<Setting>().Length];
        public int At = -1;
    }

    /// <summary>Whether the loop is moving through a chain of patterns.</summary>
    public bool IsChained => Volatile.Read(ref _chain) is not null;

    /// <summary>
    /// Plays these patterns one bar each, over and over. While playing, the first one starts on the next bar.
    /// </summary>
    public void PlayChain(Pattern[] patterns)
    {
        if (patterns.Length == 0) return;
        if (PlayingStep < 0) Pattern = patterns[0];
        Volatile.Write(ref _chain, new(patterns));
    }

    /// <summary>
    /// Stays on whatever <see cref="Pattern"/> is playing, with its own settings: any changed during the chain are dropped.
    /// </summary>
    public void EndChain() => Volatile.Write(ref _chain, null);

    /// <summary>
    /// Changes a setting for every pattern in the chain until it ends, leaving the patterns themselves alone.
    /// Returns false, and changes nothing, if there's no chain.
    /// </summary>
    public bool ChangeForChain(Setting setting, Action<Pattern> change)
    {
        if (Volatile.Read(ref _chain) is not { } chain) return false;
        change(chain.Settings);
        Volatile.Write(ref chain.Changed[(int)setting], true);
        return true;
    }

    private void Change(Setting setting, Action<Pattern> change)
    {
        if (!ChangeForChain(setting, change)) change(Pattern);
    }

    /// <summary>What holds the setting being heard: the chain if it was changed there, or else the pattern.</summary>
    private Pattern Holding(Setting setting) =>
        Volatile.Read(ref _chain) is { } chain && Volatile.Read(ref chain.Changed[(int)setting]) ? chain.Settings : Pattern;

    // Each setting below is the pattern's own, unless it has been changed during a chain.

    /// <summary>The <see cref="Pattern"/>'s beats per minute. A change is heard from the next step.</summary>
    public int Bpm
    {
        get => Holding(Setting.Bpm).Bpm;
        set => Change(Setting.Bpm, pattern => pattern.Bpm = value);
    }

    /// <summary>The <see cref="Pattern"/>'s swing.</summary>
    public int Swing
    {
        get => Holding(Setting.Swing).Swing;
        set => Change(Setting.Swing, pattern => pattern.Swing = value);
    }

    /// <summary>The swing as it's shown to players: 0 is straight, 100 is the most.</summary>
    public int SwingPercent => (Swing - Straight) * 100 / (MostSwing - Straight);

    /// <summary>The <see cref="Pattern"/>'s pump: how far each kick turns the chords down.</summary>
    public int Pump
    {
        get => Holding(Setting.Pump).Pump;
        set => Change(Setting.Pump, pattern => pattern.Pump = value);
    }

    /// <summary>The <see cref="Pattern"/>'s echo.</summary>
    public int Echo
    {
        get => Holding(Setting.Echo).Echo;
        set => Change(Setting.Echo, pattern => pattern.Echo = value);
    }

    /// <summary>The <see cref="Pattern"/>'s reverb.</summary>
    public int Reverb
    {
        get => Holding(Setting.Reverb).Reverb;
        set => Change(Setting.Reverb, pattern => pattern.Reverb = value);
    }

    /// <summary>The step playing now, or -1 when the loop is stopped.</summary>
    public int PlayingStep => Volatile.Read(ref _playingStep);

    /// <summary>Where the <see cref="Pattern"/>'s filter is set: 0 is nearly shut, 1 is fully open. It's over
    /// everything, or just the chord row where <see cref="Genres.FiltersOnlyChords"/> or its sound <see cref="Sounds.HasOwnFilter"/>.</summary>
    public float FilterOpen
    {
        get => Holding(Setting.FilterOpen).FilterOpen;
        set => Change(Setting.FilterOpen, pattern => pattern.FilterOpen = value);
    }

    /// <summary>
    /// Press or let go of the build-up: the sound thins out, and noise and reverb rise. Hold it for a beat or more and
    /// letting go drops on the next beat, or straight away if a beat has only just gone. A quick tap leaves it building until it's pressed again. When the loop is
    /// stopped, the drop is straight away. It never changes the <see cref="Pattern"/>.
    /// </summary>
    public void HoldBuild(Hand hand, bool down) => _requests.Enqueue(new(Kind.Build, (int)hand, down ? 1 : 0));

    /// <summary>
    /// Press or let go of the stutter: repeats a sixteenth note of the whole sound while held, starting on the next
    /// eighth note of the loop. A tap repeats it once. The loop carries on underneath, so it comes back in time.
    /// </summary>
    public void HoldStutter(Hand hand, bool down) => _requests.Enqueue(new(Kind.Stutter, (int)hand, down ? 1 : 0));

    /// <summary>
    /// Press or let go of an effect. Any that take the beat away bring it back on the next beat after letting go, or
    /// straight away if a beat has only just gone. The others end at once. The loop carries on underneath, so it comes
    /// back in time, and the <see cref="Pattern"/> never changes.
    /// </summary>
    public void HoldEffect(Effect effect, Hand hand, bool down) => _requests.Enqueue(new(Kind.Effect, (int)hand, down ? 1 : 0, effect));

    /// <summary>Whether an effect can be heard, which can be until the beat after it's let go.</summary>
    public bool IsOn(Effect effect) => (Volatile.Read(ref _effectsOn) & 1 << (int)effect) != 0;

    public BuildState Build => _build.State;

    /// <summary>How far the build-up has risen, from 0 to 1.</summary>
    public float BuildLevel => _build.Level;

    /// <summary>Whether a stutter is playing or about to.</summary>
    public bool Stuttering => Volatile.Read(ref _stuttering);

    /// <param name="velocity">How hard, from 0 to 1.</param>
    public void HitKick(float velocity) => _requests.Enqueue(new(Kind.Kick, 0, velocity));

    /// <summary>Starts the pattern from its first step, straight away, or stops it.</summary>
    public void ToggleLoop() => _requests.Enqueue(new(Kind.Loop, 0, 0));

    /// <summary>Plays the sound's kind of chord from one note, or just the note if the sound <see cref="Sounds.IsBass"/>, with an accent if it's hard.</summary>
    /// <param name="root">MIDI note number, where 60 is middle C.</param>
    public void PlayChord(int root, float velocity)
    {
        // A pattern can't hold note 0, because that means the step is off.
        if (root > 0) Volatile.Write(ref _lastChord, root);
        _requests.Enqueue(new(Kind.Chord, root, velocity));
    }

    /// <summary>
    /// The root of the last chord anyone played, by MIDI or computer keys. The pattern's own chords don't count.
    /// </summary>
    public int LastChord => Volatile.Read(ref _lastChord);

    /// <summary>Adds a step to the pattern, or takes it out. A chord step gets the <see cref="LastChord"/>.</summary>
    public void ToggleStep(Track track, int step) => ToggleStep(Pattern, track, step);

    /// <summary>The same, for a pattern that might not be the one playing.</summary>
    public void ToggleStep(Pattern pattern, Track track, int step) =>
        pattern[track, step] = pattern[track, step] != 0 ? 0 : track == Track.Chord ? LastChord : Pattern.On;

    /// <summary>Fills the buffer with the next samples, from -1 to 1. Only the first two channels get sound.</summary>
    public void Read(Span<float> buffer, int channels)
    {
        while (_requests.TryDequeue(out var request)) Handle(request);
        var lead = Pattern.SoundOf(Track.Chord);
        var isOwn = lead.HasOwnFilter();
        var onlyChords = isOwn || Pattern.Genre.FiltersOnlyChords();
        _filter.Open = onlyChords ? 1 : FilterOpen;
        _chordFilter.Open = onlyChords && !isOwn ? FilterOpen : 1;
        // The others are left alone, so a last note rings out as it was.
        if (lead is Sound.Acid or Sound.SquareAcid) _acid.Open = FilterOpen;
        if (lead == Sound.LoopedChord) _loop.Open = FilterOpen;
        if (lead == Sound.RollingBass) _bass.Open = FilterOpen;
        if (lead is Sound.FmBass or Sound.SubBass) _fm.Open = FilterOpen;
        if (lead == Sound.OrganBass) _organBass.Open = FilterOpen;
        if (lead == Sound.DiscoLoop) _disco.Open = FilterOpen;
        if (lead == Sound.TalkBox) _talk.Open = FilterOpen;

        for (var i = 0; i + channels <= buffer.Length; i += channels)
        {
            if (_looping && --_untilStep <= 0)
            {
                if (_nextStep == 0) NextInChain();
                // There are two pairs of steps in a beat, and swing divides each pair unevenly.
                var share = _nextStep % 2 == 0 ? Swing : 100 - Swing;
                var length = _samplesPerMinute / Bpm / 2 * share / 100;
                PlayStep(_nextStep, length);
                _untilStep += length;
                _nextStep = (_nextStep + 1) % Pattern.Steps;
            }

            if (_lateLeft > 0) _lateLeft--;

            var clap = 0.45f * _clap.Next();
            var chords = 0f;
            foreach (var chord in _chords) chords += 0.5f * chord.Next();
            foreach (var organ in _organs) chords += 0.5f * organ.Next();
            foreach (var piano in _pianos) chords += 0.5f * piano.Next();
            foreach (var piano in _bigPianos) chords += 0.5f * piano.Next();
            foreach (var rave in _raves) chords += 0.5f * rave.Next();
            chords = _chordFilter.Next(chords) + _acid.Next() + _loop.Next() + _bass.Next() + _fm.Next()
                + _organBass.Next() + _disco.Next() + _talk.Next();
            var echo = _echoing.Next(chords, Echo / 100f, Bpm);
            var riser = _build.Riser(Bpm);
            var reverb = _reverbing.Next(chords + echo + 0.5f * clap + riser, MathF.Max(Reverb / 100f, 0.9f * _build.Level));
            var pumped = _pumping.Next(Pump / 100f);
            // The kick ducks the echo and reverb too, so they fill the gaps between beats without burying it.
            var sound = 0.8f * _kick.Next() + clap + 0.25f * (_hat.Next() + _ride.Next() + _conga.Next())
                + (chords + echo + reverb) * pumped;
            // The riser and crash skip the pattern's filter, so they're heard even when it's nearly shut.
            sound = _build.Sweep(_filter.Next(sound)) + riser * pumped + _build.Crash();
            var beat = (float)(_samplesPerMinute / Bpm);
            sound = _crush.Next(sound, _effects[(int)Effect.Crush].IsOn, beat);
            sound = _jet.Next(sound, _effects[(int)Effect.Jet].IsOn, beat);
            sound = _echoOut.Next(sound, _effects[(int)Effect.EchoOut].IsOn, beat);
            // Rounds off peaks instead of clipping them.
            sound = _stutter.Next(MathF.Tanh(sound), _stutterHands != 0);
            sound = _tapeStop.Next(sound, _effects[(int)Effect.TapeStop].IsOn, beat);

            var frame = buffer.Slice(i, channels);
            frame.Clear();
            frame[0] = sound;
            if (channels > 1) frame[1] = sound;
        }
        Volatile.Write(ref _stuttering, _stutter.Busy);
        var on = 0;
        for (var i = 0; i < _effects.Length; i++) if (_effects[i].IsOn) on |= 1 << i;
        Volatile.Write(ref _effectsOn, on);
    }

    private void Handle(Request request)
    {
        switch (request.Kind)
        {
            case Kind.Kick:
                KickAndPump(request.Amount);
                break;
            case Kind.Loop:
                _looping = !_looping;
                (_nextStep, _untilStep, _lateLeft) = (0, 0, 0);
                // A chain starts again from its first pattern.
                if (_looping && Volatile.Read(ref _chain) is { } chain) chain.At = -1;
                if (!_looping) Volatile.Write(ref _playingStep, -1);
                BringTheBeatBack();
                if (!_looping) _build.Cancel();
                break;
            case Kind.Chord:
                Play(Pattern.SoundOf(Track.Chord), request.Note, request.Amount, request.Amount > 0.9f, _samplesPerMinute / 60 * KeyHeld);
                break;
            case Kind.Build:
                if (request.Amount > 0) _build.Press((Hand)request.Note);
                else _build.Release((Hand)request.Note);
                // With no beat to wait for, or one only just missed, it drops now.
                if ((!_looping || _lateLeft > 0) && _build.State == BuildState.Dropping) Drop();
                break;
            case Kind.Stutter:
                HoldStutter(1 << request.Note, request.Amount > 0);
                break;
            case Kind.Effect:
                var effect = _effects[(int)request.Effect];
                if (request.Amount > 0) effect.Press((Hand)request.Note);
                else effect.Release((Hand)request.Note, _looping && request.Effect.TakesTheBeatAway(), _lateLeft > 0);
                break;
        }
    }

    private void HoldStutter(int hand, bool down)
    {
        if (!down)
        {
            _stutterHands &= ~hand;
            return;
        }
        _stutterHands |= hand;
        _stutter.Arm();
        if (!_looping) StartStutter();
    }

    private void StartStutter() => _stutter.Start((int)(_samplesPerMinute / Bpm / 4));

    private void Drop()
    {
        _build.Drop();
        BringTheBeatBack(); // Or the drop would be hidden.
        KickAndPump(1);
    }

    /// <summary>Ends everything that hides the beat, even if it's still held.</summary>
    private void BringTheBeatBack()
    {
        _stutter.Stop();
        for (var i = 0; i < _effects.Length; i++)
            if (((Effect)i).TakesTheBeatAway()) _effects[i].End();
    }

    private void NextInChain()
    {
        // Read before the chain, so a pattern chosen by hand in between is left alone.
        var before = Pattern;
        if (Volatile.Read(ref _chain) is not { } chain) return;
        chain.At = (chain.At + 1) % chain.Patterns.Length;
        Interlocked.CompareExchange(ref _pattern, chain.Patterns[chain.At], before);
    }

    /// <param name="length">How long until the next step, in samples.</param>
    private void PlayStep(int step, double length)
    {
        var pattern = Pattern; // It could be swapped halfway through.
        Volatile.Write(ref _playingStep, step);
        if (step % 4 == 0)
        {
            _lateLeft = (int)(_samplesPerMinute / 60 * LateDrop);
            if (_build.State == BuildState.Dropping) Drop();
            foreach (var effect in _effects) effect.Beat();
        }
        // Eighth notes, where a house beat has a kick or a hat worth repeating.
        if (step % 2 == 0 && _stutter.Armed) StartStutter();
        if (Has(Track.Kick)) KickAndPump(1);
        if (Has(Track.Clap)) _clap.Hit(pattern.SoundOf(Track.Clap), 1);
        if (Has(Track.OpenHat)) (pattern.SoundOf(Track.OpenHat) == Sound.Ride ? _ride : _hat).Hit(pattern.SoundOf(Track.OpenHat), 1);
        if (Has(Track.ClosedHat))
        {
            var closed = pattern.SoundOf(Track.ClosedHat);
            if (closed == Sound.Conga) _conga.Hit(closed, 1);
            else if (!Has(Track.OpenHat)) _hat.Hit(closed, 1);
        }
        if (Has(Track.Chord))
        {
            var value = pattern[Track.Chord, step];
            var note = Pattern.NoteOf(value);
            // A slide lasts a little into the next step, so the note there finds it still held.
            var lead = pattern.SoundOf(Track.Chord);
            var held = lead.IsLoop() ? length * UntilNextChord(pattern, step)
                : (value & Pattern.Slide) != 0 ? length + _samplesPerMinute / 60 * 0.005 : length * 0.55;
            Play(lead, note, 0.7f, (value & Pattern.Accent) != 0, held);
        }

        bool Has(Track track) => pattern[track, step] != 0 && !pattern.IsMuted(track);
    }

    private void KickAndPump(float velocity)
    {
        _kick.Hit(Pattern.SoundOf(Track.Kick), velocity);
        _pumping.Hit(velocity);
    }

    /// <summary>How many steps a looped chord lasts: up to the next one, with a breath before it, but no more than a beat.</summary>
    private static double UntilNextChord(Pattern pattern, int step)
    {
        var steps = 1;
        while (steps < 4 && pattern[Track.Chord, (step + steps) % Pattern.Steps] == 0) steps++;
        return steps - 0.25;
    }

    /// <param name="samples">How long to hold it, for the sounds that hold notes.</param>
    private void Play(Sound lead, int note, float velocity, bool accented, double samples)
    {
        switch (lead)
        {
            case Sound.Acid or Sound.SquareAcid: _acid.Hit(lead, note, accented, (int)samples); break;
            case Sound.FmBass or Sound.SubBass: _fm.Hit(lead, note, accented, (int)samples); break;
            case Sound.RollingBass: _bass.Hit(note, accented, (int)samples); break;
            case Sound.OrganBass: _organBass.Hit(note, accented, (int)samples); break;
            case Sound.LoopedChord or Sound.DiscoLoop or Sound.TalkBox:
                if (lead == Sound.LoopedChord) _loop.Hit(note, velocity, (int)samples);
                else if (lead == Sound.DiscoLoop) _disco.Hit(note, velocity, (int)samples);
                else _talk.Hit(note, velocity, (int)samples);
                _echoing.MakeWay();
                break;
            default: HitChord(lead, note, velocity); break;
        }
    }

    private void HitChord(Sound lead, int root, float velocity)
    {
        switch (lead)
        {
            case Sound.Organ: _organs[_nextChord].Hit(root, velocity); break;
            case Sound.Piano: _pianos[_nextChord].Hit(root, velocity); break;
            case Sound.BigPiano: _bigPianos[_nextChord].Hit(root, velocity); break;
            case Sound.Rave: _raves[_nextChord].Hit(root, velocity); break;
            default: _chords[_nextChord].Hit(root, velocity); break;
        }
        _echoing.MakeWay();
        _nextChord = (_nextChord + 1) % _chords.Length;
    }
}
