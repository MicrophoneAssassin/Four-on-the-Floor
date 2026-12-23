# Four on the Floor

An instant-on house music groovebox for Windows 11, played from an AKAI MPK Mini Mk2. No DAW.

**Status:** the quick test plays a 16-step pattern you can edit from the computer keyboard. Playing it from the MPK Mini is built but not yet tried with the real thing.

## Run it
Needs Windows 11 and a .NET SDK that can build for .NET 10. In the project folder:

```powershell
dotnet run -c Release --project src/FourOnTheFloor.QuickTest
```

It opens with a house beat ready to go. Press L to play it, and change it while it plays.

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
| Q or Esc | Quit |

Patterns save themselves about a second after each change, in `Documents\Four on the Floor\patterns.json`. Tempo, swing and pump are saved too, and are shared by all the patterns. There is no undo, so copy a pattern to an empty slot before trying something wild. To use a different file, add `-- --patterns <file>` to the end of the command.

To check the sound output and MIDI inputs without making a sound, add `-- --check` to the end of the command.

## With the MPK Mini
1. Plug it in before starting, along with wired headphones or speakers. Bluetooth adds a long delay of its own.
2. Do what the app asks: hit a pad for the kick, hit another to play and stop the pattern, turn a knob for the filter. Every other key and pad then plays a chord. Tab skips a step and R starts the setup again.
3. Judge the feel: does the sound happen as you hit the pad?

The last few MIDI messages are shown, with the numbers the pads and knobs really send.

## Code
- `src/FourOnTheFloor.Core`: the sounds, the pattern and what the controls do. No Windows audio or MIDI code.
- `src/FourOnTheFloor.QuickTest`: the console app that connects it to Windows.
- `tests`: run them with `dotnet test`.

## First milestone
Plug in the MPK Mini Mk2, launch the app, switch a kick, clap and hat groove on and off with Pads 1-4, play house chord stabs on the keys, and sweep a low-pass filter with Knob 1.

## Trello
Idea card: https://trello.com/c/o8U74Hpb (AI Cookery board)
