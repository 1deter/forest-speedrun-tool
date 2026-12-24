# PC tester-2, 2026-12-24 06:20 to 06:41 UTC: v0.24.503, T-1690 1, 2, 3, 5 and T-2250 1 to 5 pass

947312b0a, Dev build (calls itself v0.24.502), copy 2, build id 12345678 (saves folder 0). Goes on from `../pc-2026-12-24e-tester2b/run.md`. Stopped at the session's context cap.

## Results

| Step | State |
|---|---|
| T-1690 1, 2, 3, 5 | **PASS** |
| T-1690 4 | not done (item 10, not blocking) |
| T-2250 1 to 5 | **PASS**, but for the gaps below |
| T-2250 6 (a look) | own menu while the runner has the bag open: menu readable, the runner's cursor stays drawn over the mat (picture c_own); the book not looked at |
| T-1970 1 to 3 | not started |
| Block 3, and all after it | not started |

### T-1690

- Run file alone, official new game to the local site. `53 action end(s)`; none of the listed warning lines. 18 key changes = the 9 presses made; 2 quick slot changes; 6 things that happened
  (crafted, pause open, pause closed "open 5.0 s", death, cave left, cave entered). Reading: 6 us a frame, 0.17 ms at the most, 57286 frames. Attempt clean, green on the site.
- Site: the attempt page lists them under *Moderator details*; `marks.txt` has the three nameable ones; the `.run` has `keys` and 18 `kc` lines; packed 31,887 bytes.
- WATCH: W, SPACE, CTRL, M1 lit at their times; bar and ACTIONS each thing once, at its time. The overlay of this config has no key for lighter, bag, Esc: not seen lit.
- Made over the bridge, not by hand: input, items, the craft, the quick slot, the damage. The first death (capture) does not end a new-game run. A capture is a jump, so no cave-enter by design
  (WorldEvents): `fin2.py` sets the cave to none and back to end the run.
- An official run has no practice spot, so `/ watch` cannot find it. INPUTS: the file itself, opened by a probe (`Hw5.cs`). ACTIONS and the bar: a copy with only its `route` line changed, on a test spot with its id.
- The first `newrun` after a category change on the site still used the cached version; the second had the new one.

### T-2250 (a 44.7 s run through OPTIONS, spot `e2e-blueprints-063813`, `me.py` and `me2.py`)

- 1, 2: only the own menu, blurred, no runner's row, value, hand or swatch; closed, the runner's DISPLAY page is back 0.4 s later, playing and paused.
- 3: closed after the runner's menu had closed: blur off, dial back; the same into the runner's bag.
- 4: after a replay key no bar under the own menu, title stays; closed after 5 s: bar alpha 1, still 0.88 some 3 s later, then 0, and the runner's lines come back. At the run's end it stays up 4.5 s and more.
- 5: lines and dial away under the own menu in first and third person, and under F2; back after.
- **Not covered:** the lines flashing for single frames (stills only), a count over a building, a key prompt, the input overlay keeping its place (INPUTS drew no keys in this run's pictures).

### Seen, not filed

- ACTIONS says "Crafted axecrafted", the game's internal name.
- `game launch` threw a NullReferenceException once and left the copy at Unity's launcher window; `game restart` was fine.
- One Unity exception in the last log: `ArgumentOutOfRangeException ... List<GameObject>.get_Item`, beside a load's clean-up. Cause not looked up. Not I-0667's (that one is a Dictionary).

## Go on from here (`C:\ForestCopies\t56\tools`; my scripts are copied in `tools/` here)

1. **T-1970 1 to 3** (title Options > DISPLAY). Take `game-2`, `launch.py` (if it throws, `game restart`), read the build id.
2. Block 3: T-1588 36, 37; T-2190 1, 2, 3, 6, 7; T-2193 1 to 5; T-2192 1 to 5, 8, 9, 13, 14; `e2e.py`, all, `launch` and `runmode` with the run file alone (move `ForestOverlay.Practice.dll` to
   `t56\held`). `runmode` needs the local site: `t56\srv\a\b\lsite.py <checkout> 5095` from its own folder, then `cfg.py Url http://127.0.0.1:5095`; its category is there.
3. Rests: T-2151 6 (a save made after a replay), T-2150 5 (60 s of rain on a collector after RESTART) and 7, the cooked count on a fresh load without a replay, items 10 to 12.

`me.py` has `watch()`, `to()`, `shot()`, `sheet()` for the OPTIONS run. A replay takes up to about 6 s to come on: wait for `_camOn`. `practicerun` is the module; `_tuck._until` holds the bar up.

## End

My game closed, game-2 lock free, local site stopped. Copy 2: practice file back in, `[Site] Url` http://127.0.0.1:9, sends off, `Token`, `TokenSite` and `SpeedrunKey` empty. The official run's own file is back in `runs\newgame-e2e-new-game`.
**Not put back, on purpose:** copy 2's config (start: `t56\config-start`, by `fin.py` then `back.py`; the test spots go with it) and the window size, 1920x1080 (2560x1664 at the very end). Folder 0's saves were not compared at the end; nothing here saved on purpose.
