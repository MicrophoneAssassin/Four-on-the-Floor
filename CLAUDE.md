# Four on the Floor

House groovebox for Windows 11 played from an AKAI MPK Mini Mk2. Owner: Ryan. Idea card, with the full planned controls: https://trello.com/c/o8U74Hpb (AI Cookery board).

- .NET 10. Sound and timing go in `src/FourOnTheFloor.Core` with tests and no Windows audio or MIDI code, so they can be checked without a device. Test with `dotnet test`.
- Synthesized sounds only for now: no samples or SoundFonts.
- The audio callback must not allocate, lock or do file or console work: any of those can cause clicks.
- Don't assume what the MPK Mini sends. Note and CC numbers depend on its preset, so log them first.
