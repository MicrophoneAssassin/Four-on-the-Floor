# MPK Mini setup

[Back to the README](../README.md)

> The download, 0.7.1, is older than this page. It asks for fewer MPK Mini controls, forgets them when you close it, and keeps your files in `Documents\Four on the Floor`.

## Set it up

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

## If the stick and a knob clash

On an MPK Mini Mk2 as it comes, pushing the stick up can send the same message as turning knob 1 (CC 1), so no app can tell them apart. Pushing the stick then moves the filter instead of the squelch. Setup says so when it sees this. To fix it for good, use the MPK mini MKII Editor, free from Akai:

1. Close this app, open the editor and click **Get** for the program you use.
2. Under the joystick, set **Y Axis** to **CC 2**, which gives up and down a number each. Type 20 and 21, or any two that no knob uses.
3. Click **Send** for the same program. That replaces it on the MPK Mini, so use File > Save first if you want a copy of the old one.
4. Choose that program on the MPK Mini, open this app and press Shift+R to set up again.

The latest MIDI message is shown, with the numbers the pads and knobs really send.
