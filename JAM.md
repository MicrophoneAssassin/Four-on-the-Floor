# Jam night

## Preflight (do this before he arrives)

**Sound**
- [ ] Plug in wired headphones or speakers and make them the Windows default output **before** starting the app. On 24 December the default was a Bose QC45 over Bluetooth, which adds a long delay.
- [ ] Start the app and check the output named in the top corner. It warns you if it's Bluetooth. If you change device, restart the app.
- [ ] Two players need to hear it, so speakers beat one pair of headphones.

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App
```

To keep your own patterns safe from the games (there's no undo), start with a separate file instead. It begins with the 8 starter beats:

```powershell
dotnet run -c Release --project src/FourOnTheFloor.App -- --patterns "$HOME\game-night.json"
```

**MPK Mini** (not yet tried with the real thing, so allow time)
- [ ] Plug it in before starting the app, and close other music apps.
- [ ] Follow the 7 prompts: a pad for the kick, a pad for play and stop, pads for the kick, clap, open hat and hat rows, then a knob for the filter. Hit pads, not keys, for the pad steps.
- [ ] If a pad does nothing in setup, look at the message line. A note moves setup on; a "Control" or "Other" message means the pad is in a different mode.
- [ ] After setup, every other key or pad plays a chord. Tab skips a step, Shift+R starts again. Setup is forgotten when you close the app.

**Phone**
- [ ] Click "Invite a player" and open the address shown on the phone, on the same Wi-Fi. The address changes every time you invite.
- [ ] On 24 December this PC's network was Private and Windows Firewall already allowed the Release app on it. If the page won't open, check that the network is still Private and the phone isn't on guest Wi-Fi, mobile data or a VPN.
- [ ] Try it once tonight with your own phone.

## Games for two

Keys: L play, `,` and `.` change pattern, C copy, V paste, A to K chords, Space kick. Both players always hear the same pattern.

1. **Spot the change.** With a beat playing, one closes their eyes and the other adds or removes one step. Name the row and beat. One point each, swap, first to 5.
2. **Copycat.** Go to pattern 7, Clear it, Copy, go to 8 and Paste, so both are empty with the same settings. One builds a drum beat on 7. The other rebuilds it on 8 by ear, switching between them, with eyes closed while 7 is showing. Three minutes on the clock.
3. **One step each.** Clear a slot, press L and take turns adding exactly one step. No removing. Whoever adds the step you both agree ruins it loses. For a chord step, play the chord first.
4. **Riff echo.** One plays three chords (A to K, or the phone's chord buttons), the other plays them back with eyes closed. Add a chord each time you get it right.
5. **Which knob?** On a starter beat, one closes their eyes while the other moves one of filter, pump, echo or reverb. Name it and say up or down. Tempo and swing make it harder (computer only).
6. **Make a drop.** One runs the filter and the other the row pads. Close the filter, take the kick out, count 8 bars, then bring both back on the one. Swap roles and try to beat it.

## Further ideas (not built)

- Remember the MPK Mini setup between sessions.
- Use more of its knobs: pump, echo, reverb, tempo.
- Undo, so wild experiments are free.
- Record the jam to a WAV file to keep.
- A blind mode that hides the grid, for the ear games.
