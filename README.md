# Four on the Floor

An instant-on house music groovebox for Windows 11, played from an AKAI MPK Mini Mk2. No DAW.

**Status:** a window plays a 16-step pattern you can edit with the mouse or the computer keyboard. Playing it from the MPK Mini is built but not yet tried with the real thing.

## Run it
Needs Windows 11 and a .NET SDK that can build for .NET 10. In the project folder:

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App
```

It opens with a house beat ready to go. Click Play, and change it while it plays:

- **Grid:** click a step to add or remove it. Chord steps get the last chord you played.
- **Pads:** turn each row on or off. "Hit kick" plays one kick.
- **Knobs:** drag up or down, or use the mouse wheel. Double-click to reset one.
- **Bottom row:** plays minor 9th chords.

Everything has a key too:

| Key | Does |
|---|---|
| L | Play or stop the pattern |
| Arrows | Move around the grid |
| Enter | Add or remove a step |
| 1 to 5 | Mute or unmute a row |
| Backspace | Clear the row you're on |
| A to K | Play a minor 9th chord. Enter on the chord row adds the last one played |
| Space | Kick |
| + and - | Open or close the filter |
| , and . | Go to the previous or next of 8 patterns, even while playing |
| C and V | Copy the pattern, or paste it over the one you're on |
| [ and ] | Slower or faster, from 100 to 140 BPM |
| { and } | Less or more swing (Shift with the tempo keys). 50% is straight, 70% is the most |
| O and P | Less or more pump: how far each kick turns the chords down, from 0% to 100% |
| U and I | Less or more echo on the chords, in time with the beat |
| N and M | Less or more reverb on the chords and clap |
| Q or Esc | Quit (terminal version only) |

Patterns save themselves about a second after each change, in `Documents\Four on the Floor\patterns.json`. Tempo, swing, pump, echo and reverb are saved too, and are shared by all the patterns. There is no undo, so copy a pattern to an empty slot before trying something wild. To use a different file, add `-- --patterns <file>` to the end of the command.

## Without the window
The first version runs in a terminal, with the same keys and the same patterns. It also shows the last few MIDI messages instead of just one. Don't run both at once, because they would save over each other's patterns.

```powershell
dotnet run -c Release --project src/FourOnTheFloor.QuickTest
```

To check the sound output and MIDI inputs without making a sound, add `-- --check` to the end of that command.

## With the MPK Mini
1. Plug it in before starting, along with wired headphones or speakers. Bluetooth adds a long delay of its own.
2. Do what the app asks: hit a pad for the kick, hit another to play and stop the pattern, hit four more to turn the kick, clap, open hat and hat rows on and off, then turn a knob for the filter. The app forgets these when you close it. Every other key and pad then plays a chord. Tab skips a step. Shift+R starts the setup again, or just R before it is finished.
3. Judge the feel: does the sound happen as you hit the pad?

The latest MIDI message is shown, with the numbers the pads and knobs really send.

## Two players
One computer and one pair of speakers is enough. One of you takes the MPK Mini and the other takes the computer.

1. Finish the MPK Mini setup above first, then press L to start the beat.
2. **On the MPK Mini:** play chords on the keys, add kicks, turn the drum rows on and off with the pads, and sweep the filter with the knob.
3. **On the computer:** build the beat on the grid, turn rows on and off with 1 to 5, and work the pump, echo and reverb.
4. **Together:** when the MPK Mini player finds a good chord, the other clicks a step in the chord row to keep it. The row's name shows which chord that will be. It's always the last one either of you played.

Then swap. There is no undo, so copy the pattern to an empty slot when you have something you like.

No MPK Mini? Share the computer: one on the mouse for the grid and knobs, one on the keys for chords (A to K) and kicks (Space).

## Code
- `src/FourOnTheFloor.Core`: the sounds, the pattern and what the controls do. No Windows audio or MIDI code.
- `src/FourOnTheFloor.Desktop`: connects it to Windows sound and MIDI, and saves the patterns. Both apps use it.
- `src/FourOnTheFloor.App`: the window.
- `src/FourOnTheFloor.QuickTest`: the terminal version.
- `tests`: run them with `dotnet test`.

## First milestone
Plug in the MPK Mini Mk2, launch the app, switch a kick, clap and hat groove on and off with Pads 1-4, play house chord stabs on the keys, and sweep a low-pass filter with Knob 1.

## Trello
Idea card: https://trello.com/c/o8U74Hpb (AI Cookery board)
