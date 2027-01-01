# MPK Mini Mk2 House Groovebox

Project brief, as of 2026-12-31.

**Problem**
Opening a full DAW kills spontaneous music-making with menus, track setup, and plugin clutter. I want an instant-on, single-app desktop groovebox on Windows 11 where I can plug in my AKAI MPK Mini Mk2 and immediately jam fun house music.

**Idea**
A lightweight, zero-DAW Windows 11 app (C# .NET 8/9 + NAudio / NAudio.Sampler) pre-loaded with a 124 BPM house beat, one-finger minor-7th chord stabs, sidechain pumping, and DJ filter knobs—optionally supporting free 909 .wav samples or .sf2 SoundFonts (no external files required to start).

**Latest release:** 0.7.1 (2026-12-27)

**Planned Controls (AKAI MPK Mini Mk2)**
- Pads 1–4 (Bank A): Toggle quantized drum layers — 1: 4-on-the-floor Kick, 2: Clap/Snare (2 & 4), 3: Off-beat Open Hat, 4: Shaker/Closed Hat.
- Pads 5–8 (Bank A): 5: Rec/Overdub (4-bar MIDI loop), 6: Play/Pause, 7: Hold for Stutter/Fill, 8: Clear Synth Loop.
- 25 Keys: One-finger house chord stabs (white keys = lush minor 7th/9th stabs; Bank B Pad 1 toggles normal vs. chord mode).
- Knobs 1–8: 1: Master Low-Pass Filter, 2: Master High-Pass Filter, 3: Synth Filter Cutoff, 4: Synth Decay/Pluck, 5: Sidechain Pump Amount, 6: Reverb/Space, 7: Delay/Dub Echo, 8: BPM (118–132).
- Thumbstick Up: Momentary build-up filter sweep + reverb wash.

**First Milestone**
Plug in the MPK Mini Mk2, launch the app, toggle a 4-on-the-floor kick/clap/hat groove with Pads 1–4, play house chord stabs on the keys, and sweep a master low-pass filter with Knob 1.

**Quick Test**
Read live MIDI Note/CC events from the MPK Mini Mk2 in a minimal console app and trigger a synthesized 909 kick + chord stab with Knob 1 wired to a low-pass filter cutoff.

**Progress**
- 2026-12-23: Quick test built (.NET 10, synthesized sounds). Kick, 124 BPM kick loop, minor 9th chord stabs and low-pass filter work in automated tests. Not yet played with the real MPK Mini.
- 2026-12-23: Playable from the computer keyboard. Added a 16-step pattern grid (kick, clap, closed and open hats, chords) that can be edited while it plays, 8 patterns that save themselves, tempo (100–140 BPM) and swing.
- 2026-12-23: Added sidechain pump, a dark window (step grid, pads, knobs, chord keys), and echo and reverb.
- 2026-12-23: Pads can turn the drum rows on and off. Other players can join from a phone or laptop browser on the same Wi-Fi ("Invite a player"), with sound from the PC.
- 2026-12-23: Added a screenshot gallery to the repo (README and GALLERY.md).
- 2026-12-23: All 8 patterns now start with their own beat, and each has its own tempo, swing, filter, pump, echo and reverb. Added clearing a whole pattern, a cleaner echo and an app icon. Everything is pushed.
- 2026-12-23: Played on a PC with the phone page: both work great. TouchThatDial 0.1.4 also has a GrooveBox mode that works the filter from the dial.
- 2026-12-24: Added a build-up with a drop on the beat, a stutter, pattern chaining, "Surprise me" with Back and Forward, and tempo and swing on phones. Added a jam night checklist and two-player games (JAM.md). Everything is pushed.
- 2026-12-24: Phones join by scanning a QR code. Chains no longer change or wipe saved patterns, and a slightly late drop still lands. Released 0.1.0.
- 2026-12-25: Four genres (acid, tech, 90s and French house), each with its own 8 patterns, and a choice of sounds for every row. Opens on acid house.
- 2026-12-25: Added a squelch pad, a big drop, tape stop, echo out, jet sweep and crush, and "Save that!", which keeps up to the last 5 minutes as a WAV file. Phones can play the pad, drops and effects too.
- 2026-12-25: 2-bar patterns by default, "Whole new groove", and "Original" to bring back the pattern you started with.
- 2026-12-25: Released 0.2.0, ready to run without installing .NET, and installed it. Retook the gallery screenshots.
- 2026-12-25: Released 0.4.0. Added "Defaults", which puts one pattern or everything back to how it came. It has since replaced "Original".
- 2026-12-26: Released 0.5.0. Jungle (160–172 BPM) replaced 90s house, French house was rebuilt, and tempos go up to 175 BPM.
- 2026-12-26: Released 0.6.0. Big beat is a fifth genre, with clavinet, horns, scratch and surf guitar sounds. "Aftershock" gives the big drop without the build-up. The sound follows the Windows default output when it changes. Everything is pushed.
- 2026-12-27: Released 0.7.0 and 0.7.1. Aftershock is now three separate toggles: Octave jumps, Threes and Rolling.
- 2026-12-27: Since 0.7.1 (pushed, not released): all of the MPK Mini's knobs, pads and stick are used and its setup is remembered, patterns save in Documents\FourOnTheFloor, and the README has a new banner.

**Next Step**
Plug in the MPK Mini and wired headphones or speakers, go through the setup, and decide whether the sound feels immediate when a pad is hit. The MPK Mini setup still hasn't been tried on the device. Follow the checklist in JAM.md (Bluetooth output adds a long delay).

**Other ideas for the MPK Mini** (merged from the "AKAI MPK Mini Mk2 Control Surface / Synth" card; not part of the groovebox yet)
- **Windows control surface:** per-app volume on the knobs, OBS/LineChange scenes and a soundboard on the pads, and a macro launcher. Quick test: log pad and knob messages in a small script and trigger one Windows action, like muting an app or playing a sound.
- **Standalone, no PC:** an ESP32-S3 as USB-MIDI host, as a pocket synth or ambient loop box.
- **Still to decide:** PC utility or standalone? What should the 8 knobs and 8 pads control first? Should the pad LEDs show on/off states, such as muted vs live?

**Open Questions**
- Start with pure synthesized sounds (zero external files) or drop in free 909 .wav samples / a house .sf2 SoundFont?
- Minimal dark-mode GUI (big beat pads, BPM, filter meters) or pure console/tray + tiny HUD?
