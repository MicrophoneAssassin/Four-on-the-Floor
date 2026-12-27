using System.Collections.Concurrent;

namespace FourOnTheFloor.Core;

/// <summary>
/// Who is holding a party effect, so one player letting go doesn't end another's. Every number from <see cref="Phone"/>
/// up to <see cref="Groovebox.MostHands"/> is a phone, so each can have its own.
/// </summary>
public enum Hand { Window, Keys, Midi, Phone }

/// <summary>The settings a knob can change.</summary>
public enum Setting { Bpm, Swing, FilterOpen, Pump, Echo, Reverb, Squelch }

/// <summary>
/// Makes all the sound. Anything can ask for a sound from any thread; one audio thread calls <see cref="Read"/>,
/// which never allocates or waits, since either could cause a click.
/// </summary>
public sealed class Groovebox
{
    public const int DefaultBpm = 124, SlowestBpm = 100, FastestBpm = 175;

    /// <summary>Swing is how much of each pair of steps the first one gets, in percent. 50 is straight.</summary>
    public const int Straight = 50, MostSwing = 70;

    public const int DefaultPump = 50;

    /// <summary>The <see cref="LastChord"/> before any is played: the A below middle C.</summary>
    public const int FirstChord = 57;

    public const int DefaultSquelch = 50;

    /// <summary>How many <see cref="Hand"/>s can be told apart.</summary>
    public const int MostHands = 32;

    /// <summary>
    /// How long after a beat, in seconds, letting go of the build-up still counts as on it. It's cut to most of a
    /// sixteenth note at the fastest tempos.
    /// </summary>
    public const double LateDrop = 0.09;

    /// <summary>How long a bass note from the keys is held, in seconds. Nothing says when a key is let go.</summary>
    private const double KeyHeld = 0.2;

    /// <summary>How long the lead stays different after the biggest drop, in steps.</summary>
    private const int LongestTwist = 2 * Pattern.Steps;

    private enum Kind { Kick, Loop, Chord, Build, BigBuild, Aftershock, Stutter, Effect, Reset }

    private readonly record struct Request(Kind Kind, int Note, float Amount, Effect Effect = default, Twist Twist = default);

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
    private readonly DarkOrgan _darkOrgan;
    private readonly FuzzBass _fuzz;
    private readonly WarpBass _warp;
    private readonly FilterLoop _filterLoop;
    private readonly ReeseBass _reese;
    private readonly TwangBass _twang;
    private readonly SurfGuitar _guitar;
    private readonly FunkLead _funk;
    private readonly DiscoLoop _disco;
    private readonly TalkBox _talk;
    private readonly LowPass _chordFilter;
    private readonly Pump _pumping;
    private readonly Echo _echoing;
    private readonly Reverb _reverbing;
    private readonly LowPass _filter;
    private readonly LowCut _cutting;
    private int _lowCut;
    private float _leanFilter;
    private float _leanSquelch;
    private readonly BuildUp _build;
    private readonly Clap _roll;
    private readonly Boom _boom;
    private readonly Glide _squelching;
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
    private int _lastChord = FirstChord;
    private double _untilRoll; // Samples until the snare that falls between two steps, if there is one.
    private Twist _twist; // The last one a big drop made.
    private int _twistLeft; // Steps left of it.
    private int _twistsOn; // One bit for each aftershock that's been turned on.
    private int _twistNote; // The last bass note, for filling gaps.
    private int _shocksWaiting; // The same for those on their way, on the next beat.
    private int _shocking; // The same for all there are to show.
    private float _burst; // How far a big drop has thrown the filter open. It settles back to the knob.
    private float _burstStep;
    private int _drops;
    private int _kicks;
    private float _dropSize;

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
        _darkOrgan = new(sampleRate);
        _fuzz = new(sampleRate);
        _warp = new(sampleRate);
        _filterLoop = new(sampleRate);
        _reese = new(sampleRate);
        _twang = new(sampleRate);
        _guitar = new(sampleRate);
        _funk = new(sampleRate);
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
        _cutting = new(sampleRate);
        _build = new(sampleRate);
        _roll = new(sampleRate);
        _boom = new(sampleRate);
        _squelching = new(sampleRate, 0.015f);
        _stutter = new(sampleRate, SlowestBpm);
        _tapeStop = new(sampleRate, SlowestBpm);
        _echoOut = new(sampleRate, SlowestBpm);
        _jet = new(sampleRate);
        _crush = new(sampleRate);
        _samplesPerMinute = sampleRate * 60.0;
    }

    /// <summary>What the loop plays. Change it or swap it any time: a new one carries on from the same step, or the same place in its only bar.</summary>
    public Pattern Pattern
    {
        get => Volatile.Read(ref _pattern);
        set => Volatile.Write(ref _pattern, value);
    }

    /// <summary>
    /// Patterns to play once each. Only the audio thread moves <see cref="At"/>. Settings changed while it plays are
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
    /// Plays these patterns once each, over and over. While playing, the first one starts on the next bar.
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

    /// <summary>The <see cref="Pattern"/>'s squelch: how much the filter over the chord row whistles.</summary>
    public int Squelch
    {
        get => Holding(Setting.Squelch).Squelch;
        set => Change(Setting.Squelch, pattern => pattern.Squelch = value);
    }

    /// <summary>
    /// Pushes the filter and squelch away from their settings, for a stick that springs back. It never changes the
    /// <see cref="Pattern"/>, so at 0 both are heard as they're set.
    /// </summary>
    /// <param name="filter">From -1, shut, to 1, fully open.</param>
    /// <param name="squelch">From -1, the least, to 1, the most.</param>
    public void Lean(float filter, float squelch)
    {
        Volatile.Write(ref _leanFilter, Math.Clamp(filter, -1, 1));
        Volatile.Write(ref _leanSquelch, Math.Clamp(squelch, -1, 1));
    }

    /// <summary>Where the filter is with any <see cref="Lean"/>, from 0 to 1.</summary>
    public float LeaningFilter => Leaning(FilterOpen, 1, Volatile.Read(ref _leanFilter));

    /// <summary>The squelch with any <see cref="Lean"/>, from 0 to 100.</summary>
    public float LeaningSquelch => Leaning(Squelch, 100, Volatile.Read(ref _leanSquelch));

    /// <summary>All the way over reaches the end from any setting.</summary>
    private static float Leaning(float set, float most, float lean) => lean > 0 ? set + (most - set) * lean : set + set * lean;

    /// <summary>
    /// How much of the low end is taken out of everything, in percent. Unlike the settings above it's for playing live: it
    /// isn't the <see cref="Pattern"/>'s, so it stays when the pattern changes and is never saved.
    /// </summary>
    public int LowCut
    {
        get => Volatile.Read(ref _lowCut);
        set => Volatile.Write(ref _lowCut, Math.Clamp(value, 0, 100));
    }

    /// <summary>
    /// Press or let go of the build-up: the sound thins out, and noise and reverb rise. Hold it for a beat or more and
    /// letting go drops on the next beat, or straight away if a beat has only just gone. A quick tap leaves it building until it's pressed again. When the loop is
    /// stopped, the drop is straight away. It never changes the <see cref="Pattern"/>.
    /// </summary>
    public void HoldBuild(Hand hand, bool down) => _requests.Enqueue(new(Kind.Build, (int)hand, down ? 1 : 0));

    /// <summary>
    /// The same for a big one. It builds over four bars with a snare roll that speeds up. Letting go drops
    /// on the beat as usual, with a boom, the filter thrown open, and the bass line changed for up to
    /// two bars, all bigger the longer it was held. Only one build-up goes on at a time, so pressing either drops it.
    /// </summary>
    public void HoldBigBuild(Hand hand, bool down) => _requests.Enqueue(new(Kind.BigBuild, (int)hand, down ? 1 : 0));

    /// <summary>
    /// What follows the biggest <see cref="HoldBigBuild">big drop</see>, with no build-up, boom or crash: a kick, then
    /// a changed bass line while the filter settles back from wide open. It lands on the next beat, or straight away if
    /// a beat has only just gone or the loop is stopped. The change stays on, even while the loop is stopped, until the
    /// same one is pressed again. Any of them can be on together. Landing ends any build-up going on. It never changes the
    /// <see cref="Pattern"/>.
    /// </summary>
    /// <param name="twist">What it does to a bass line. Other sounds only get the kick and the filter.</param>
    public void Aftershock(Twist twist) => _requests.Enqueue(new(Kind.Aftershock, 0, 0, Twist: twist));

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

    /// <summary>
    /// Ends any build-up, without a drop, and every effect, even ones still held, puts the <see cref="LowCut"/> and <see cref="Lean"/> back to 0 and forgets the <see cref="LastChord"/>. The loop
    /// carries on, and the <see cref="Pattern"/> stays as it is.
    /// </summary>
    public void Reset()
    {
        Volatile.Write(ref _lastChord, FirstChord);
        LowCut = 0;
        Lean(0, 0);
        _requests.Enqueue(new(Kind.Reset, 0, 0));
    }

    /// <summary>Whether an effect can be heard, which can be until the beat after it's let go.</summary>
    public bool IsOn(Effect effect) => (Volatile.Read(ref _effectsOn) & 1 << (int)effect) != 0;

    public BuildState Build => _build.State;

    /// <summary>Whether the build-up going on is a big one.</summary>
    public bool IsBigBuild => _build.IsBig;

    /// <summary>How many drops there have been, so a screen can tell when there's a new one.</summary>
    public int Drops => Volatile.Read(ref _drops);

    /// <summary>How big the latest drop was: 0 for the usual one, up to 1 for a big one.</summary>
    public float DropSize => Volatile.Read(ref _dropSize);

    /// <summary>How many snares the roll has played, for tests.</summary>
    internal int Rolls { get; private set; }

    /// <summary>How far the build-up has risen, from 0 to 1.</summary>
    public float BuildLevel => _build.Level;

    /// <summary>Whether a stutter is playing or about to.</summary>
    public bool Stuttering => Volatile.Read(ref _stuttering);

    /// <summary>Whether an aftershock is about to land, or the bass line is still changed by one or by a big drop.</summary>
    public bool IsShocking => Volatile.Read(ref _shocking) != 0;

    /// <summary>Whether this change is on or about to be.</summary>
    public bool IsOn(Twist twist) => (Volatile.Read(ref _shocking) & Bit(twist)) != 0;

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
        // Moved here instead of on the knob, so a big drop leaves the pattern as it was.
        var open = LeaningFilter;
        open += (1 - open) * _burst;
        _burst = MathF.Max(0, _burst - _burstStep * (buffer.Length / channels));
        _filter.Open = onlyChords ? 1 : open;
        _chordFilter.Open = onlyChords && !isOwn ? open : 1;
        // The others are left alone, so a last note rings out as it was.
        if (lead is Sound.Acid or Sound.SquareAcid) _acid.Open = open;
        if (lead == Sound.LoopedChord) _loop.Open = open;
        if (lead == Sound.RollingBass) _bass.Open = open;
        if (lead is Sound.FmBass or Sound.SubBass) _fm.Open = open;
        if (lead == Sound.OrganBass) _organBass.Open = open;
        if (lead == Sound.DarkOrgan) _darkOrgan.Open = open;
        if (lead == Sound.FuzzBass) _fuzz.Open = open;
        if (lead == Sound.WarpBass) _warp.Open = open;
        if (lead == Sound.FilterLoop) _filterLoop.Open = open;
        if (lead == Sound.ReeseBass) _reese.Open = open;
        if (lead == Sound.TwangBass) _twang.Open = open;
        if (lead == Sound.SurfGuitar) _guitar.Open = open;
        if (lead is Sound.Clavinet or Sound.Horns or Sound.Scratch) _funk.Open = open;
        if (lead == Sound.DiscoLoop) _disco.Open = open;
        if (lead == Sound.TalkBox) _talk.Open = open;

        for (var i = 0; i + channels <= buffer.Length; i += channels)
        {
            if (_looping && --_untilStep <= 0)
            {
                // It may have just lost its second bar, or been swapped for one without.
                if (_nextStep >= Pattern.Length) _nextStep %= Pattern.Steps;
                if (_nextStep % Pattern.Steps == 0) NextInChain();
                // There are two pairs of steps in a beat, and swing divides each pair unevenly.
                var share = _nextStep % 2 == 0 ? Swing : 100 - Swing;
                var length = _samplesPerMinute / Bpm / 2 * share / 100;
                PlayStep(_nextStep, length);
                _untilStep += length;
                if (++_nextStep >= Pattern.Length) _nextStep = 0;
            }

            if (_lateLeft > 0) _lateLeft--;

            if (_untilRoll > 0 && --_untilRoll <= 0 && _build.RollsPerBeat == 8) Roll();

            var clap = 0.45f * _clap.Next() + 0.4f * _roll.Next();
            // Even steps sound even this way. In the middle it's 1, which leaves each sound as it was made.
            var squelch = MathF.Pow(3, _squelching.Next(LeaningSquelch / 50f - 1));
            var chords = 0f;
            foreach (var chord in _chords) chords += 0.5f * chord.Next();
            foreach (var organ in _organs) chords += 0.5f * organ.Next();
            foreach (var piano in _pianos) chords += 0.5f * piano.Next();
            foreach (var piano in _bigPianos) chords += 0.5f * piano.Next();
            foreach (var rave in _raves) chords += 0.5f * rave.Next();
            chords = _chordFilter.Next(chords, squelch) + _acid.Next(squelch) + _loop.Next(squelch) + _bass.Next(squelch) + _fm.Next(squelch)
                + _organBass.Next(squelch) + _disco.Next(squelch) + _talk.Next(squelch) + _darkOrgan.Next(squelch) + _fuzz.Next(squelch)
                + _warp.Next(squelch) + _filterLoop.Next(squelch) + _reese.Next(squelch) + _twang.Next(squelch) + _guitar.Next(squelch) + _funk.Next(squelch);
            var echo = _echoing.Next(chords, Echo / 100f, Bpm);
            var riser = _build.Riser(Bpm);
            var reverb = _reverbing.Next(chords + echo + 0.5f * clap + riser, MathF.Max(Reverb / 100f, 0.9f * _build.Level));
            var pumped = _pumping.Next(Pump / 100f);
            // The kick ducks the echo and reverb too, so they fill the gaps between beats without burying it.
            var sound = 0.8f * _kick.Next() + clap + 0.25f * (_hat.Next() + _ride.Next() + _conga.Next())
                + (chords + echo + reverb) * pumped;
            // The riser and crash skip the pattern's filter, so they're heard even when it's nearly shut.
            sound = _build.Sweep(_filter.Next(sound)) + riser * pumped + _build.Crash() + _boom.Next();
            sound = _cutting.Next(sound, LowCut / 100f);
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
        Volatile.Write(ref _shocking, _shocksWaiting | TwistsPlaying);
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
                // Any still on their way are on when the loop starts again.
                _twistsOn |= _shocksWaiting;
                (_untilRoll, _twistLeft, _twistNote, _burst, _shocksWaiting) = (0, 0, 0, 0, 0);
                break;
            case Kind.Chord:
                Play(Pattern.SoundOf(Track.Chord), request.Note, request.Amount, request.Amount > 0.9f, _samplesPerMinute / 60 * KeyHeld);
                break;
            case Kind.Build or Kind.BigBuild:
                if (request.Amount > 0) _build.Press((Hand)request.Note, request.Kind == Kind.BigBuild);
                else _build.Release((Hand)request.Note);
                // With no beat to wait for, or one only just missed, it drops now.
                if ((!_looping || _lateLeft > 0) && _build.State == BuildState.Dropping) Drop();
                break;
            case Kind.Aftershock:
                var bit = Bit(request.Twist);
                if (((_shocksWaiting | TwistsPlaying) & bit) != 0)
                {
                    _shocksWaiting &= ~bit;
                    _twistsOn &= ~bit;
                    if (_twist == request.Twist) _twistLeft = 0;
                    break;
                }
                _shocksWaiting |= bit;
                if (!_looping || _lateLeft > 0) Drop();
                break;
            case Kind.Reset:
                BringTheBeatBack();
                foreach (var held in _effects) held.End();
                _build.Cancel();
                _twistsOn = 0;
                (_untilRoll, _twistLeft, _twistNote, _burst, _shocksWaiting) = (0, 0, 0, 0, 0);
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

    private static int Bit(Twist twist) => 1 << (int)twist;

    /// <summary>One bit for each change to the bass line now, whether it was turned on or a big drop made it.</summary>
    private int TwistsPlaying => _twistsOn | (_looping && _twistLeft > 0 ? Bit(_twist) : 0);

    private void Drop()
    {
        var isAftershock = _shocksWaiting != 0;
        _twistsOn |= _shocksWaiting;
        _shocksWaiting = 0;
        var size = _build.Drop(isAftershock);
        if (size > 0)
        {
            if (!isAftershock) _boom.Hit(size);
            var steps = (int)(LongestTwist * size);
            // With any turned on, a big drop leaves the bass line to them.
            if (!isAftershock && _twistsOn == 0)
            {
                // Never the same change twice running.
                _twist = (Twist)(((int)_twist + 1 + _kicks % 2) % 3);
                _twistLeft = steps;
            }
            _burst = size;
            _burstStep = (float)(size / (steps * _samplesPerMinute / Bpm / 4));
        }
        Volatile.Write(ref _dropSize, size);
        Volatile.Write(ref _drops, _drops + 1);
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

    /// <summary>Moves a chain on at the start of a bar, once its pattern has played to the end.</summary>
    private void NextInChain()
    {
        // Read before the chain, so a pattern chosen by hand in between is left alone.
        var before = Pattern;
        if (Volatile.Read(ref _chain) is not { } chain) return;
        // A new chain doesn't wait for the second bar of what was playing before.
        if (_nextStep != 0 && chain.At >= 0) return;
        _nextStep = 0;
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
            _lateLeft = (int)Math.Min(_samplesPerMinute / 60 * LateDrop, _samplesPerMinute / Bpm / 4 * 0.9);
            if (_shocksWaiting != 0 || _build.State == BuildState.Dropping) Drop();
            foreach (var effect in _effects) effect.Beat();
        }
        var rolls = _build.RollsPerBeat;
        if (rolls > 0 && step % Math.Max(1, 4 / rolls) == 0) Roll();
        if (rolls == 8) _untilRoll = length / 2;
        // Eighth notes, where a house beat has a kick or a hat worth repeating.
        if (step % 2 == 0 && _stutter.Armed) StartStutter();
        if (Has(Track.Kick)) KickAndPump(1);
        if (Has(Track.Clap)) _clap.Hit(pattern.SoundOf(Track.Clap), pattern.SoundOf(Track.Clap).VelocityOn(step));
        if (Has(Track.OpenHat)) (pattern.SoundOf(Track.OpenHat) == Sound.Ride ? _ride : _hat).Hit(pattern.SoundOf(Track.OpenHat), 1);
        if (Has(Track.ClosedHat))
        {
            var closed = pattern.SoundOf(Track.ClosedHat);
            if (closed == Sound.Conga) _conga.Hit(closed, 1);
            else if (!Has(Track.OpenHat)) _hat.Hit(closed, closed.VelocityOn(step));
        }
        var value = pattern.IsMuted(Track.Chord) ? 0 : pattern[Track.Chord, step];
        if (TwistsPlaying != 0 && pattern.SoundOf(Track.Chord).IsBass() && !pattern.IsMuted(Track.Chord)) value = Twisted(value, step);
        if (_twistLeft > 0) _twistLeft--;
        if (value != 0)
        {
            var note = Pattern.NoteOf(value);
            // A slide lasts a little into the next step, so the note there finds it still held.
            var lead = pattern.SoundOf(Track.Chord);
            var held = lead.IsLoop() ? length * UntilNextChord(pattern, step)
                : (value & Pattern.Slide) != 0 ? length + _samplesPerMinute / 60 * 0.005 : length * 0.55;
            Play(lead, note, 0.7f, (value & Pattern.Accent) != 0, held);
        }

        bool Has(Track track) => pattern[track, step] != 0 && !pattern.IsMuted(track);
    }

    /// <summary>What a big drop makes of a step of the bass line. The pattern itself stays as it was.</summary>
    private int Twisted(int value, int step)
    {
        if (value != 0) _twistNote = Pattern.NoteOf(value);
        var twists = TwistsPlaying;
        // Gaps are filled first, so the others have those notes to change too.
        if (value == 0 && _twistNote != 0 && Has(Twist.Rolling)) value = Up(_twistNote);
        var third = Has(Twist.Threes) && step % Pattern.Steps % 3 == 0;
        // Where both would lift a note it only goes up once, so it doesn't get shrill.
        if (third || Has(Twist.OctaveJumps) && step % 4 == 2) value = Up(value);
        return third && value != 0 ? value | Pattern.Accent : value;

        bool Has(Twist twist) => (twists & Bit(twist)) != 0;
        static int Up(int value) => value != 0 && Pattern.NoteOf(value) <= 127 - 12 ? value + 12 : value;
    }

    /// <summary>One snare of the roll, louder as the build goes on.</summary>
    private void Roll()
    {
        Rolls++;
        _roll.Hit(Sound.Snare, 0.35f + 0.65f * _build.Level);
    }

    private void KickAndPump(float velocity)
    {
        _kicks++;
        _kick.Hit(Pattern.SoundOf(Track.Kick), velocity);
        _pumping.Hit(velocity);
    }

    /// <summary>How many steps a looped chord lasts: up to the next one, with a breath before it, but no more than a beat.</summary>
    private static double UntilNextChord(Pattern pattern, int step)
    {
        var steps = 1;
        while (steps < 4 && pattern[Track.Chord, (step + steps) % pattern.Length] == 0) steps++;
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
            case Sound.DarkOrgan: _darkOrgan.Hit(note, accented, (int)samples); break;
            case Sound.FuzzBass: _fuzz.Hit(note, accented, (int)samples); break;
            case Sound.WarpBass: _warp.Hit(note, accented, (int)samples); break;
            case Sound.FilterLoop: _filterLoop.Hit(note, accented, (int)samples); break;
            case Sound.ReeseBass: _reese.Hit(note, accented, (int)samples); break;
            case Sound.TwangBass: _twang.Hit(note, accented, (int)samples); break;
            case Sound.SurfGuitar: _guitar.Hit(note, accented, (int)samples); break;
            case Sound.Clavinet or Sound.Horns or Sound.Scratch: _funk.Hit(lead, note, accented, (int)samples); break;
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
