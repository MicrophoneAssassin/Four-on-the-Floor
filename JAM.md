# Jam night

## Preflight (do this before he arrives)

**Sound**
- [ ] Plug in wired headphones or speakers and make them the Windows default output. On 24 December the default was a Bose QC45 over Bluetooth, which adds a long delay.
- [ ] Start the app and check the output named in the top corner. It warns you if it's Bluetooth. If you change the Windows default, the sound moves to it.
- [ ] Two players need to hear it, so speakers beat one pair of headphones.

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App
```

To keep your own patterns safe from the games (there's no undo), start with a separate file instead. It begins with the starter beats, 8 for each genre:

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App -- --patterns "$HOME\game-night.json"
```

**MPK Mini** (not yet tried with the real thing, so allow time)
- [ ] Plug it in before starting the app, and close other music apps.
- [ ] Follow the 9 prompts: a pad for the kick, a pad for play and stop, pads for the kick, clap, open hat and hat rows, a knob for the filter, then a pad (or the stick pushed up) for the build-up and a pad for the stutter. Hit pads, not keys, for the pad steps.
- [ ] If a pad does nothing in setup, look at the message line. A note moves setup on; a "Control" or "Other" message on a pad step means the pad is in a different mode.
- [ ] After setup, every other key or pad plays a chord. Tab skips a step, Shift+R starts again. Setup is forgotten when you close the app.

**Phone**
- [ ] Click "Invite a player" and scan the QR code with the phone's camera, on the same Wi-Fi. The code changes every time you invite.
- [ ] On 24 December this PC's network was Private and Windows Firewall already allowed the Release app on it. If the page won't open, check that the network is still Private and the phone isn't on guest Wi-Fi, mobile data or a VPN.
- [ ] Try it once tonight with your own phone.

## Games for two

Keys: L play, `,` and `.` change pattern, `/` changes genre, 9 and 0 change the row's sound, C copy, V paste, A to K chords, Space kick, T stutter (hold), Y build-up (hold, let go on the beat or just after to drop), R big drop (hold up to 4 bars), 6, 7 and 8 turn octave jumps, threes and rolling on or off (what follows a big drop, without the build-up, boom or crash), F6 save the last 5 minutes, U, I, O and P tape stop, echo out, jet sweep and crush (hold), F1 and F2 echo, F3 and F4 pump, B chain patterns, E surprise me, Shift+E whole new groove, Z back, F7 one bar or two, F9 defaults. Both players always hear the same pattern.

1. **Spot the change.** With a beat playing, one closes their eyes and the other adds or removes one step. Name the row and beat. One point each, swap, first to 5.
2. **Copycat.** Go to pattern 7, Clear it, Copy, go to 8 and Paste, so both are empty with the same settings. One builds a drum beat on 7. The other rebuilds it on 8 by ear, switching between them, with eyes closed while 7 is showing. Three minutes on the clock.
3. **One step each.** Clear a slot, press L and take turns adding exactly one step. No removing. Whoever adds the step you both agree ruins it loses. For a chord step, play the chord first.
4. **Riff echo.** One plays three chords (A to K, or the phone's chord buttons), the other plays them back with eyes closed. Add a chord each time you get it right.
5. **Which knob?** On a starter beat, one closes their eyes while the other moves one of filter, pump, echo or reverb. Name it and say up or down. Tempo and swing make it harder.
6. **Make a drop.** One runs the squelch pad and the other the row pads. One builds with Y or the Build up button while the other turns rows off and on. Count the bars, let go to drop, and bring the rows back on the one. Swap roles and try to beat it.
7. **Surprise battle.** Press E, or tap "Surprise me" on the phone, then each of you has one minute to make it better. "Back" returns to earlier versions.
8. **Acid hands.** On an acid or tech house pattern, one works the squelch pad (on a phone, if you like) while the other adds notes, accents and slides (right-click or W). Swap when it screams.
9. **Build a song.** Make two or three different patterns each, then chain them (B, the numbers, B) and take turns on stutter, build-up and the knobs over it. Knob changes last until the chain stops and aren't saved, and Clear and Paste are off, so nobody's pattern gets wiped. Steps and row on/off still change the pattern showing.

## Further ideas (not built)

- Remember the MPK Mini setup between sessions.
- Use more of its knobs: pump, echo, reverb, tempo.
- Undo, so wild experiments are free.
- A blind mode that hides the grid, for the ear games.
