# v0.24.533's gate, step 5: a paused or finished replay (T-2808 session 2). "tester-1", 2026-12-30, 21:31 to 22:06 UTC

Dev build of 8f9a9b15e (calls itself v0.24.532), main install, Steam closed, slot list ANONYMOUS seen (build id 12345678), slot 1 of folder 0 a copy of its slot 5. Whole output: `output.txt`; scripts: `tools/`.
Level: Windows' own meter of the game's session, up to 1 = full; effects volume 1, music 0.0945. **Nobody listened.** SPACE and ESC were real keys, but for the shine's first part and the first try of step 2 (the bridge's toggle, while the second game was open).
**The shine passes. The sounds pass but for a blip of 0.1 s after two of four free camera flights. No sound that stays away after a replay.**

| Step | Result |
|---|---|
| 1, the shine | **PASS.** Held and paused: `Shine._shown` the same 5 s apart, pictures 5 s and 3 s apart with 0 pixels different (`shine-held-play.jpg`: held above, playing below). SPACE: goes on from there (16.4965, 0.3 s later 16.5468). At 0.1x 0.0161 in 3.3 s, real time would be 0.1672. At the replay's end it stands. After ESC `_SheenTime` 90.365, `unscaledTime / 20` 90.368. The place is the soda can's in the plane; that the glint itself is in the picture was not made sure |
| 2, WATCH held at its start | **PASS**: 0 all through; once the 3.4 s of settling were caught (`Muted`), silent (1.2 s of it metered) |
| 2, far jump while paused | **PASS**: 0 in 10 jumps, 6 of them with the 1.2 to 1.5 s of settling |
| 2, free camera, over 80 m, then still | **2 of 4 flights silent, 2 with a blip of 0.1 s** as the camera comes to rest (max 0.019 and 0.029; the replay plays at 0.03 to 0.3). Finding 1 |
| 2, the replay's end | **PASS**: 0 for 4 s |
| 3, the level after SPACE | **PASS**: back within about 0.1 s each time, no burst (the first 0.5 s is about as loud as before the pause). The same run from the same time sounds alike never held, held at its start, and after jumps: 0.02 to 0.06 per second in all three |
| 3a, a torch (axe with cloth) lit in the run | **PASS**: `_on.Count` 1 and 1, the same emitter plays on after 5 s; after a jump to a time without it 0, no emitter plays, also after SPACE |
| 3b, a bomb's fuse | **PASS by its emitter**: `bombs/tick` is the same one before, in and after the pause, then the explosion; none after the jump. Paused in the explosion: that goes on too |
| 3c, an axe alight as the run begins | **PASS by its emitter**, the same one goes on |
| 4, ESC from a pause (twice) and early in a held WATCH | **PASS**: the level is back 0.5 to 0.7 s after the key; the burning's emitter is gone by the first reading with the sound on, and the level is the world's (0.015 to 0.06) |
| 4, RESTART from a pause (4) and early in a held WATCH | **PASS on long sounds**, the same way. Finding 2 |
| 4, WATCH from a pause (another run) and early in a held WATCH | **PASS**: silent for about 2 s, then the new replay's sounds. The same run watched again from a pause did nothing in this try: it stayed on, paused, silent (typed line; why was not looked into) |
| 4, a click in the pause menu | **NOT READ**: the menu is not silent (0.003) and OPTIONS opened, but the click cannot be told apart in the level (0.004 before, 0.006 at most) |
| 5, cannibals | not played (not deciding) |

Not measured to the letter: "within the first 2 s of a WATCH": by its state the world stood already (`Paused`, not `Muted`) in each of them. Emitters' places in their events could not be read: the bridge cuts `StandProbe Sounds` at 1500 characters, before the emitters. The proof used is the emitter's id, the same before and after, and its state.

## Findings

1. **A blip after a free camera flight**, 0.10 to 0.11 s, at the moment `_sound` goes from `Paused` to `Muted`. Before T-2808 there was up to 1.5 s of sound there. A guess, not shown: the mute and the end of the pause do not take effect in the same instant. The far jumps go through the same change and had none in 6.
2. **The rest of a short sound can be heard on the way out.** RESTART from a pause at 5.2 s of the run, nothing burning: 0.30, fading over about 1 s; in one of three with the axe burning 0.30 for under 0.25 s. The other ways out measured from a pause: not seen. It fits a one-off sound of the run that was cut by the pause and ends once sounds run again; which one was not read, and v0.24.532 was not played for comparison.
3. **By the water a replay is silent, never held or held** (level 0; live there 0.02 to 0.03). The run's own sounds play in other places. Not part of this change by its code (nothing is muted then, `_sound` is `On`); not compared with v0.24.532.

Errors in the log: SteamAPI (exe start), `GameObjects can not be made active...` once, `Coroutine couldn't be started... 'CraftingCog' is inactive` (the scripts' crafting), the site's address (a dead one on purpose). No `FMOD's ...` line, no `PickupKeeper: ... stay hidden`, no `TwinPickups:`, no `pickups - removed` in the marked parts.
At about 21:45 Windows' default sound device changed by itself; the game stayed on the old one. The meter looks at all devices since.

## Job B (T-2265): NOT PLAYED, the session was over its context cap

## The PC afterwards

v0.24.532's released files, updater and config (117 files) byte-equal to the start; my slot 1 gone, the saves as at the start but for two `Slot5.e2e-backup` folders that are not from this session (left alone; most likely tester-2's, whose game was open). My game closed, all my locks given back, `game-copy.py off` run, `runner.txt` lists the live site alone. Nothing sent. No firewall question seen.
Done at 22:19 UTC, after tester-2's game had closed: `window size: the author's window size is 2560x1664, as it was`; Steam started again through explorer.exe (its process runs, sign-in not checked); all locks free; the backup folder in saves folder 0 is gone too.
