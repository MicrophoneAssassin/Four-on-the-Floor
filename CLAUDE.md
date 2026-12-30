# Four on the Floor

House groovebox for Windows 11 played from an AKAI MPK Mini Mk2. Owner: Ryan. Idea card, with the full planned controls: https://trello.com/c/o8U74Hpb (AI Cookery board).

## Layout
- `src/FourOnTheFloor.Core`: the sounds, the patterns and what the controls do. No Windows audio or MIDI code.
- `src/FourOnTheFloor.Desktop`: connects Core to Windows sound and MIDI, saves the patterns, and serves the phone page (`Remote.html`). Both apps use it.
- `src/FourOnTheFloor.App`: the window (WPF).
- `src/FourOnTheFloor.QuickTest`: the terminal version.
- `tests/FourOnTheFloor.Core.Tests`: xUnit tests of Core.

## Commands
.NET 10.
- Test: `dotnet test` (on Windows).
- Run the window: `dotnet run -c Release --project src/FourOnTheFloor.App`
- Check sound output and MIDI inputs, silently: `dotnet run -c Release --project src/FourOnTheFloor.QuickTest -- --check`
- Not on Windows: test with `dotnet test tests/FourOnTheFloor.Core.Tests`, adding `DOTNET_ROLL_FORWARD=Major` if only a newer runtime is installed. Compile the apps with `dotnet build -p:EnableWindowsTargeting=true`.

## Rules and gotchas
- Sound and timing go in Core, with tests and no Windows audio or MIDI code, so they can be checked without a device.
- Synthesized sounds only for now: no samples or SoundFonts.
- The audio callback must not allocate, lock or do file or console work: any of those can cause clicks.
- Runs from the code start each new build with the default patterns, kept in `test-patterns` beside the exe. Only a release, published as a single file, uses the patterns in Documents.
- Don't assume what the MPK Mini sends. Note and CC numbers depend on its preset, so log them first.
- `LockedTests` fails if a default pattern or its sound changes. To change one on purpose, delete its genre's file in `tests/FourOnTheFloor.Core.Tests/Locked`, run the tests (they fail once and rewrite it), then check the new file.
- `Genre` and `Sound` names are saved in players' pattern files, so renaming one breaks reading them.

## Docs for players
Keep these in step with the code: [controls and keys](docs/controls.md), [genres and sounds](docs/genres.md), [MPK Mini setup](docs/mpk-mini.md), [playing together](docs/playing-together.md). A setup message in `Session.cs` names `docs/mpk-mini.md`.
