<img src="docs/banner.png" alt="Four on the Floor: instant-on house music groovebox" width="100%">

# Four on the Floor

An instant-on house music groovebox for Windows 11, played from an AKAI MPK Mini Mk2, the computer keyboard, the mouse or a phone. No DAW.

**Status:** it plays patterns of one or two bars, 16 steps each, in five genres, and you can edit them as they play. It works with a real MPK Mini Mk2, though the stick's squelch hasn't been heard on one yet, because it [clashes with a knob](docs/mpk-mini.md#if-the-stick-and-a-knob-clash) until that's changed in Akai's editor.

<p align="center">
  <img src="docs/screenshots/window.png" alt="The window: a step grid for kick, clap, hats and a bass line, with pads, a squelch pad, knobs, effects and keys below" width="640">
</p>

<p align="center">
  <a href="docs/gallery.md">More screenshots</a>
</p>

## Download and run

**Download:** get the zip from the [latest release](https://github.com/MicrophoneAssassin/FourOnTheFloor/releases/latest), extract it and double-click `FourOnTheFloor.exe`. It needs 64-bit Windows 11 and nothing else. The app isn't signed, so Windows may say it protected your PC: click **More info**, then **Run anyway**.

> The download, 0.7.1, is older than these pages: its [MPK Mini setup](docs/mpk-mini.md) is shorter and isn't remembered, and it keeps your files in `Documents\Four on the Floor`.

**From the code:** you need Windows 11 and a .NET SDK that can build for .NET 10. In the project folder:

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App
```

Run from the code, it's a test build: every new build [starts with the default patterns](docs/controls.md#patterns-and-saving).

## First minute

1. Pick a genre with the buttons at the top, and click **Play**.
2. Click steps in the grid to change the beat.
3. Drag across the big square to sweep the filter.
4. Hold **Build up**, then let go to drop.

## More

- [Genres and sounds](docs/genres.md)
- [Controls and keys](docs/controls.md), including saving, chains and the terminal version
- [MPK Mini setup](docs/mpk-mini.md), and what to do [if the stick and a knob clash](docs/mpk-mini.md#if-the-stick-and-a-knob-clash)
- [Playing together](docs/playing-together.md) on phones, laptops or the MPK Mini
- [Gallery](docs/gallery.md)
- [Code layout and commands](CLAUDE.md)
