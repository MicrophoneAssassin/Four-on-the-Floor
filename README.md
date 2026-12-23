# Four on the Floor

An instant-on house music groovebox for Windows 11, played from an AKAI MPK Mini Mk2. No DAW.

**Status:** the quick test is built and ready to try with the MPK Mini. It checks whether pads, keys and Knob 1 feel good to play before anything bigger is built.

## Try the quick test
Needs Windows 11 and a .NET SDK that can build for .NET 10.

1. Plug in the MPK Mini, and wired headphones or speakers. Bluetooth adds a long delay of its own.
2. Close other music apps, then run this in the project folder:
   ```powershell
   dotnet run -c Release --project src/FourOnTheFloor.QuickTest
   ```
3. Do what it asks: hit a pad for the kick, hit another pad for the kick loop, turn a knob for the filter. Every other key and pad then plays a minor 9th chord.

Every MIDI message is printed, which shows the numbers the pads and knobs really send.

**What to judge:** does the sound feel like it happens as you hit the pad?

| Computer key | Does |
|---|---|
| Space | Kick |
| L | Kick loop on or off (124 BPM) |
| A to K | Chords |
| Up / Down | Open / close the filter |
| Enter | Skip a setup step |
| R | Set up the pads and knob again |
| Q or Esc | Quit |

To check the sound output and MIDI inputs without making a sound, add `-- --check` to the end of the command.

## Code
- `src/FourOnTheFloor.Core`: the sounds, the loop and what the controls do. No Windows audio or MIDI code.
- `src/FourOnTheFloor.QuickTest`: the console app that connects it to Windows.
- `tests`: run them with `dotnet test`.

## First milestone
Plug in the MPK Mini Mk2, launch the app, switch a kick, clap and hat groove on and off with Pads 1-4, play house chord stabs on the keys, and sweep a low-pass filter with Knob 1.

## Trello
Idea card: https://trello.com/c/o8U74Hpb (AI Cookery board)
