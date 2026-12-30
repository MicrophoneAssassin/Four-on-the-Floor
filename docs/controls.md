# Controls

[Back to the README](../README.md)

In the window, unless it says [terminal](#without-the-window). See also [genres and sounds](genres.md), [MPK Mini](mpk-mini.md) and [playing together](playing-together.md).

## Mouse

Click Play, and change the patterns while they play:

- **Grid:** click a step to add or remove it. Chord steps get the last chord you played.
- **2 bars:** on for every pattern to start with. The second bar is made from the first: the same groove with a different ending, a drum fill or both. The first bar stays exactly as it was. "Bar 1" and "Bar 2" choose which one the grid shows, and ▶ marks the one playing. Click "2 bars" to play only the first; the second is kept for next time. Clearing the whole pattern also goes back to one bar: build your beat, then click "2 bars" to have it expanded.
- **Defaults:** puts this pattern, or everything, back to how it came, with its steps, sounds, knobs and mutes. "Everything" is all 40 patterns; it also stops a chain, ends a build-up or effect, goes to the first pattern, puts Low cut back to 0, and forgets the last chord, copied patterns, Back and Forward steps and your MIDI setup. Saved jams stay. It first keeps a copy of your patterns file next to it, with `before-defaults` in its name. Open Defaults again to get the patterns back, until the app closes. That also undoes anything you've changed in those patterns since.
- **Pads:** turn each row on or off. "Hit kick" plays one kick.
- **Knobs:** drag up or down, or use the mouse wheel. Double-click one for this pattern's default. They're in the same order as the MPK Mini's.
- **Low cut:** the one knob that isn't part of the pattern. It takes the low end out of everything, drums too, so you can thin the beat out and then bring the bass back. It stays when you change pattern, isn't saved, and has no key or phone control.
- **Squelch pad:** the big square plays the filter. Drag right to open it and up to make it scream; the mouse wheel changes the squelch too. On the dashed line each sound is as it was made. FM bass and Sub bass get grittier instead of whistling.
- **Stutter:** hold it to repeat a sixteenth note of everything, starting on the next eighth note. A tap repeats it once. Let go and the beat is still in time.
- **Build up:** hold it and the bass falls away while noise and reverb rise over two bars. Let go to drop on the next beat, with a kick and a crash. If you're up to 90 ms late for a beat, it drops straight away. Or click once to start it and again to drop.
- **Big drop:** a separate, bigger build-up. Hold it for up to four bars while a snare roll speeds up. Let go to drop on the next beat, with a deep boom, the filter thrown open and, on a bass, a changed line for up to two bars. The longer you hold it, the bigger it is. Or click once to start it and again to drop.
- **Octave jumps, Threes and Rolling:** three aftershocks: what follows the biggest Big drop, without the build-up, boom or crash. Press one and it lands on the next beat: a kick, the filter thrown open for up to two bars and, on a bass, a changed line that stays on until you press it again. Any of them can be on together: Rolling fills the gaps, then the others lift those notes too. They stay on when you change pattern or stop. Octave jumps lifts the note between beats, Threes accents every third step, and Rolling fills the gaps with high notes. Without a bass sound, all three do the same. The button is lit while its change is on, including the one a Big drop makes for up to two bars, and pressing a lit button always turns it off.
- **Tape stop:** hold it and everything slows to a stop over one beat, like a record with the power cut. Let go and the beat comes back on the next beat.
- **Echo out:** hold it and the beat cuts out while its last moments echo away. Let go and it comes back on the next beat.
- **Jet sweep:** hold it for a whoosh that sweeps down and back up each bar and thins out the bass. Let go and the bass is back at once.
- **Crush:** hold it and the sound breaks up like an old games console, getting worse over a bar. Let go and it's clean at once.
- **Save that!:** keeps up to the last 5 minutes as a WAV file in `Documents\FourOnTheFloor\Jams`, even though you weren't recording. Pauses are shortened to 2 seconds.
- **Surprise me:** new drum and chord steps for the pattern, in its genre, keeping its tempo, knobs and mutes. With 2 bars, it leaves the first alone and writes a new second one, which is sometimes a plain repeat. **Whole new groove** changes both bars: a new first one, expanded into the second. **Back** and **Forward** step through its earlier versions until the app closes.
- **Bottom row:** plays chords, or single notes for a bass. Big piano plays major chords, Disco loop minor 7ths, Talk box and Rave stab minor chords, and the rest minor 9ths.

## Keys

Everything has a key too:

| Key | Does |
|---|---|
| L | Play or stop the pattern |
| Arrows | Move around the grid |
| Enter | Add or remove a step |
| W | On a bass note: accent, slide, both or neither |
| 9 and 0 | Previous or next sound for the row you're on |
| / | Change genre |
| 1 to 5 | Mute or unmute a row |
| Backspace | Clear the row you're on, in both bars |
| Shift+Backspace | Clear the whole pattern, and go back to one bar |
| A to K | Play a minor 9th chord. Enter on the chord row adds the last one played |
| Space | Kick |
| T | Stutter, while held |
| Y | Build up. Hold and let go to drop, or tap to start and tap again to drop |
| U, I, O and P | Tape stop, Echo out, Jet sweep and Crush, while held |
| R | In the window: Big drop. Works like Y |
| 6, 7 and 8 | In the window: Turn Octave jumps, Threes or Rolling on or off |
| E | In the window: Surprise me |
| Shift+E | In the window: Whole new groove |
| Z and X | In the window: Back and Forward through a pattern's earlier steps |
| F7 | One bar or two. The arrows move from one bar into the other |
| F9 | Defaults. In the terminal version, only for this pattern |
| F6 | In the window: Save that! |
| ; and ' | In the window: less or more squelch |
| + and - | Open or close the filter |
| , and . | Go to the previous or next of the genre's 8 patterns, even while playing |
| C and V | Copy the pattern, or paste it over the one you're on |
| B | In the window: start picking a chain, press pattern numbers, then B again to play it. B once more stops it |
| [ and ] | Slower or faster, from 100 to 175 BPM |
| { and } | Less or more swing (Shift with the tempo keys). 0% is straight |
| F3 and F4 | Less or more pump: how far each kick turns the chords down, from 0% to 100% |
| F1 and F2 | Less or more echo on the chords, in time with the beat. A new chord fades out the old repeats. Some laptops need Fn held for the F keys |
| N and M | Less or more reverb on the chords and clap |
| Q or Esc | Quit (terminal version only) |

## Chains

To make a longer tune, click "Chain", click up to 8 pattern numbers in order (repeats are fine), then "Done". You can change genre while picking, to mix them: the button then shows the first letter of the genre (J for Jungle) before each number. Each plays once, for its one or two bars, with its own tempo and knob settings, round and round. Choosing a pattern by hand, on the computer or a phone, stops the chain. Chains aren't saved when you close the app.

While a chain plays, turning a knob (in the window, on a phone or on the MPK Mini) changes that setting for every pattern in the chain, and isn't saved. When the chain stops, each pattern has its own settings back. Clear, Clear row and Paste are off until then, because the pattern keeps changing. Steps, row on/off and "Surprise me" still change whichever pattern is showing.

## Patterns and saving

Patterns save themselves about a second after each change, in `Documents\FourOnTheFloor\patterns.json`. Each pattern has its own tempo, swing, filter, squelch, pump, echo and reverb, which are saved, copied and pasted with it. Apart from Back and undoing Defaults, there is no undo, so copy a pattern to a slot you don't need before trying something wild. Stutter, build up, Big drop, Aftershock and the four effects never change a pattern or its knobs. Stopping the loop ends the stutter, build up, tape stop and echo out, without a drop. A drop also ends the stutter, tape stop and echo out, so it's always heard. In the terminal version, T, Y, U, I, O and P each switch on with one press and off with the next.

Run from the code, the app is a test build instead: it keeps its patterns next to itself, not in Documents, and every new build starts with all the defaults. Patterns you want to keep need a file of their own.

To use a different file, add `-- --patterns <file>` to the end of the command.

## Without the window

The first version runs in a terminal, with the same keys. As a test build, it has its own patterns unless you name a file. It also shows the last few MIDI messages instead of just one. Don't run both at once with the same file, because they would save over each other's patterns.

```powershell
dotnet run -c Release --project src/FourOnTheFloor.QuickTest
```

To check the sound output and MIDI inputs without making a sound, add `-- --check` to the end of that command.
