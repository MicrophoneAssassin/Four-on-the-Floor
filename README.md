<img src="docs/banner.png" alt="Four on the Floor: instant-on house music groovebox" width="100%">

# Four on the Floor

An instant-on house music groovebox for Windows 11, played from an AKAI MPK Mini Mk2. No DAW.

**Status:** a window plays patterns of one or two bars, 16 steps each, that you can edit with the mouse or the computer keyboard. It works with a real MPK Mini Mk2. The stick's squelch hasn't been heard on one yet, because it [clashes with a knob](#if-the-stick-and-a-knob-clash) until that's changed in Akai's editor.

## Gallery
<p align="center">
  <img src="docs/screenshots/window.png" alt="The window: a step grid for kick, clap, hats and a bass line, with pads, a squelch pad, knobs, effects and keys below" width="640">
</p>

<p align="center">
  <a href="GALLERY.md">See French house, an edited Jungle pattern and the phone page in the gallery</a>
</p>

## Run it
**Download:** get the zip from the [latest release](https://github.com/MicrophoneAssassin/FourOnTheFloor/releases/latest), extract it and double-click `FourOnTheFloor.exe`. It needs 64-bit Windows 11 and nothing else. The app isn't signed, so Windows may say it protected your PC: click **More info**, then **Run anyway**.

**From the code:** you need Windows 11 and a .NET SDK that can build for .NET 10. In the project folder:

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App
```

The buttons at the top switch genre. Each has its own 8 patterns, mellow and squelchy ones taking turns, two bars long and ready to go with their own tempo and knob settings:

- **Acid house:** a squelchy bass line in the style of a TB-303, from 118 to 130 BPM. The app always opens here.
- **Tech house:** a growling, rolling bass between the kicks, from 122 to 129 BPM. Its low end stays even with the filter shut.
- **Jungle:** chopped breakbeats over a deep, detuned Reese bass, from 160 to 172 BPM. The kick isn't on every beat here, and the snare plays quiet ghost hits between the loud ones.
- **French house:** a heavy filtered loop of power chords, held long or chopped up, that pumps hard, from 112 to 130 BPM.
- **Big beat:** fat, funky breakbeats with a squashed snare, from 104 to 138 BPM, in the spirit of Fatboy Slim. A funk clavinet plays the riff through a wah pedal. Horns, Scratch, Twang bass and Surf guitar in the bottom row fit it too.

All five are made for playing live: press Play, sweep the filter, then build up and drop. The filter moves only the bottom row of the grid, so the drums keep going.

There used to be another genre, House, which sounded too much like the others. Its patterns are no longer shown, but they stay in your patterns file as you left them. Jungle was 90s house until it was rebuilt. Old 90s and French beats are replaced by the new ones, unless you had changed the first bar or the sounds: those keep their steps and sounds. Knob settings and second bars go with the old beats, so the file as it was is kept next to it, as `patterns.json.before-new-beats`, with a number on the end if there was one already.

All five play bass lines, one note at a time. On French house each note also sounds its fifth and octaves. On the grid, `!` is an accent (louder and brighter) and `~` slides into the next step. Right-click a note to change them.

Every row has a choice of sounds. Click its name to pick one; the ones that suit the genre are at the top of the list.

| Row | Sounds |
|---|---|
| Kick | 909, 808 boom, Hard, Deep, Thump, Tight, Break, Fat |
| Clap | Clap, Snare, Rim, Big clap, Crack, Dusty, Break, Fat |
| Hat | 909, Metal, Shaker, Tick, Tambourine, Congas, Dusty, Break |
| Open hat | 909, Metal, Ride, Splash |
| Bottom row, bass | Acid, Square acid, Growl bass, FM bass, Sub bass, Organ bass, Dark organ, Fuzz bass, Warp bass, Reese bass, Twang bass, Surf guitar, Clavinet, Horns, Scratch, Filter loop |
| Bottom row, chords | Disco loop, Talk box, Big piano, Loop chord, Piano, Organ, Rave stab, Saw chord |

The Break and Fat snares are loud on the second and fourth beats and soft everywhere else, and the Break hat is softer between eighth notes, so they sound like a drummer.

Each pattern keeps its own choice. A row where you haven't chosen has the genre's own sound. Any sound works in any genre, and the filter sweeps whichever one is in the bottom row. On Talk box it moves the mouth, from "oo" through "ah" to "ee".

Switching never changes a pattern, and works while playing. A copied pattern takes its sounds with it, so you can paste an acid line among your jungle patterns. Clearing a pattern you pasted from another genre gives it back its own genre's sounds.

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

To make a longer tune, click "Chain", click up to 8 pattern numbers in order (repeats are fine), then "Done". You can change genre while picking, to mix them: the button then shows the first letter of the genre (J for Jungle) before each number. Each plays once, for its one or two bars, with its own tempo and knob settings, round and round. Choosing a pattern by hand, on the computer or a phone, stops the chain. Chains aren't saved when you close the app.

While a chain plays, turning a knob (in the window, on a phone or on the MPK Mini) changes that setting for every pattern in the chain, and isn't saved. When the chain stops, each pattern has its own settings back. Clear, Clear row and Paste are off until then, because the pattern keeps changing. Steps, row on/off and "Surprise me" still change whichever pattern is showing.

Patterns save themselves about a second after each change, in `Documents\FourOnTheFloor\patterns.json`. Each pattern has its own tempo, swing, filter, squelch, pump, echo and reverb, which are saved, copied and pasted with it. Apart from Back and undoing Defaults, there is no undo, so copy a pattern to a slot you don't need before trying something wild. Stutter, build up, Big drop, Aftershock and the four effects never change a pattern or its knobs. Stopping the loop ends the stutter, build up, tape stop and echo out, without a drop. A drop also ends the stutter, tape stop and echo out, so it's always heard. In the terminal version, T, Y, U, I, O and P each switch on with one press and off with the next.

Run from the code, the app is a test build instead: it keeps its patterns next to itself, not in Documents, and every new build starts with all the defaults. Patterns you want to keep need a file of their own.

To use a different file, add `-- --patterns <file>` to the end of the command.

## Without the window
The first version runs in a terminal, with the same keys. As a test build, it has its own patterns unless you name a file. It also shows the last few MIDI messages instead of just one. Don't run both at once with the same file, because they would save over each other's patterns.

```powershell
dotnet run -c Release --project src/FourOnTheFloor.QuickTest
```

To check the sound output and MIDI inputs without making a sound, add `-- --check` to the end of that command.

## With the MPK Mini
1. Plug it in before starting. Use wired headphones or speakers, because Bluetooth adds a long delay of its own. You can change the Windows default output while playing, and the sound moves to it.
2. The first time, do what the app asks. It takes about a minute, and the app remembers it, so you only do it once:
   1. Hit the 8 pads in order, 1 to 8. Each plays a kick to show it was heard.
   2. Turn the 8 knobs a little, in order, 1 to 8.
   3. Push the stick all the way up, down, left and right. If a direction does nothing, skip it. See [If the stick and a knob clash](#if-the-stick-and-a-knob-clash).

   Nothing else plays until that's done. Tab skips a step, Shift+R starts the setup again, and Defaults for everything forgets it.
3. Judge the feel: does the sound happen as you hit the pad?

| Control | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
|---|---|---|---|---|---|---|---|---|
| **Pads** | Kick row | Clap row | Open hat row | Hat row | Build up | Big drop | Octave jumps | Rolling |
| **Knobs** | Filter | Low cut | Squelch | Swing | Pump | Reverb | Echo | BPM |

Pads 1 to 4 turn their row on and off. Hold pad 5 or 6 to build and let go to drop, or tap to start and tap again to drop. Pads 7 and 8 turn their change to the bass line on and off. The stick plays the squelch pad: left and right for the filter, up and down for squelch. Let go and it springs back to the pattern's own settings, which never change. If the filter is already fully open, pushing right does nothing, so turn knob 1 down a little first. Play and stop, Stutter, Threes, Tape stop, Echo out, Jet sweep and Crush are on the computer and phones.

Every key, and any pad you didn't choose, plays a chord.

Each pattern has its own settings, so a knob often isn't where its setting is. Nothing jumps when you turn it: the setting moves from where it is, and the two match once you've turned the knob all the way to either end. After starting the app, a knob's first movement only tells it where the knob is.

The setup is kept in `midi-setup.json`, next to your patterns.

### If the stick and a knob clash
On an MPK Mini Mk2 as it comes, pushing the stick up can send the same message as turning knob 1 (CC 1), so no app can tell them apart. Pushing the stick then moves the filter instead of the squelch. Setup says so when it sees this. To fix it for good, use the MPK mini MKII Editor, free from Akai:

1. Close this app, open the editor and click **Get** for the program you use.
2. Under the joystick, set **Y Axis** to **CC 2**, which gives up and down a number each. Type 20 and 21, or any two that no knob uses.
3. Click **Send** for the same program. That replaces it on the MPK Mini, so use File > Save first if you want a copy of the old one.
4. Choose that program on the MPK Mini, open this app and press Shift+R to set up again.

The latest MIDI message is shown, with the numbers the pads and knobs really send.

## Playing together
One computer and one pair of speakers is enough. Other players can use phones or laptops, or the MPK Mini.

### On phones or laptops
1. In the window, click "Invite a player". The first time, Windows may ask about the network: allow private networks.
2. On each phone, on the same Wi-Fi, scan the QR code the window shows with the camera. On a laptop, type the address next to it into any browser. Everyone uses the same code. There's nothing to install.

The page plays chords and kicks, turns rows on and off, moves the filter, squelch, pump, echo and reverb, edits the steps and chooses each row's sound. It can also switch genre and pattern, copy, paste and clear them, and clear a single row. It changes tempo and swing too. "Surprise me" gives the pattern new drum and chord steps, and "Back" and "Forward" step through its earlier ones until the app closes. "2 bars", "Whole new groove" and "Default" (for the pattern showing) are there too, and each player chooses which bar their own screen shows, so two of you can edit different bars at once. It has its own squelch pad to play with a thumb, and Stutter, Build up, Big drop and the four effects to hold, and Octave jumps, Threes and Rolling to tap on and off. Changing accents and slides, Save that! and Defaults for everything are not on the page.

Everyone hears and edits the same pattern, so when one player switches, it switches for all. Each player has their own copied pattern. Everyone sees every change. The sound comes from the computer, not the phones.

Anyone on your network with the code or address can play until you click "Stop inviting" or close the app. Both are new each time. Only the window can invite, not the terminal version.

If the page won't open, check that the phone is on your Wi-Fi and not a guest network, mobile data or a VPN, and that Windows Firewall allows the app on private networks.

### On the MPK Mini

1. Finish the MPK Mini setup above first, then press L to start the beat.
2. **On the MPK Mini:** play chords on the keys, turn the drum rows on and off and set off the drops with the pads, sweep the filter and the other knobs, and play the filter and squelch with the stick.
3. **On the computer:** build the beat on the grid, turn rows on and off with 1 to 5, and change patterns.
4. **Together:** when the MPK Mini player finds a good chord, the other clicks a step in the chord row to keep it. The row's name shows which chord that will be. It's always the last one either of you played.

Then swap. There is no undo, so copy the pattern to a slot you don't need when you have something you like.

Only the computer? Share it: one on the mouse for the grid and knobs, one on the keys for chords (A to K) and kicks (Space).

## Code
- `src/FourOnTheFloor.Core`: the sounds, the pattern and what the controls do. No Windows audio or MIDI code.
- `src/FourOnTheFloor.Desktop`: connects it to Windows sound and MIDI, saves the patterns, and serves the web page for other players. Both apps use it.
- `src/FourOnTheFloor.App`: the window.
- `src/FourOnTheFloor.QuickTest`: the terminal version.
- `tests`: run them with `dotnet test`. The `Locked` folder holds the patterns of all five genres as they come, and how they sound. A test fails if any of them changes.

## First milestone
Plug in the MPK Mini Mk2, launch the app, switch a kick, clap and hat groove on and off with Pads 1-4, play house chord stabs on the keys, and sweep a low-pass filter with Knob 1.

## Trello
Idea card: https://trello.com/c/o8U74Hpb (AI Cookery board)
