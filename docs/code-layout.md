# Code layout

[Back to the README](../README.md)

- `src/FourOnTheFloor.Core`: the sounds, the patterns and what the controls do. No Windows audio or MIDI code.
- `src/FourOnTheFloor.Desktop`: connects Core to Windows sound and MIDI, saves the patterns, and serves the phone page (`Remote.html`). Both apps use it.
- `src/FourOnTheFloor.App`: the window (WPF).
- `src/FourOnTheFloor.QuickTest`: the terminal version.
- `tests/FourOnTheFloor.Core.Tests`: xUnit tests of Core.
