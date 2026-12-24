# PC tester-2, 2026-12-24 05:40 to 06:25 UTC: v0.24.503, item 3 and the seam (item 8) of T-2094 pass

947312b0a, Dev build (calls itself v0.24.502), copy 2, saves folder 0, uploads off. Goes on from `../pc-2026-12-24e-tester2/run.md` (setup is there).
Stopped at the session's context cap; no fault in the build stopped it.

## Results

| Item of T-2094.md | State |
|---|---|
| 1 `e2e.py`, all | not run |
| 2 the log | none of the four listed lines and no `back failed` in about 20 replays. Two sorts of exception line: I-0667's (three log lines), Steam's own at the start |
| 3 T-2151 1 to 5, 7, 8 | **PASS** |
| 3 T-2151 6 | save IN the replay **PASS**; a save made AFTER one not done |
| 3 T-2151 9 | the run's own fire: lit, burning, hidden once broken, **PASS** by particle counts (`fl.py`). Burning bushes are not shown: known, I-0427 |
| 3 T-2150 3, 4, 6 | **PASS** |
| 3 T-2150 5 | savestate and title **PASS**; RESTART: the fire burns on, but the collector was not given 60 s of rain after it |
| 3 T-2150 1, 2, 7 | 1 only as part of 4 (a collector fills in heavy rain); 2 done as `hold.py rec`; 7 not done |
| 8 the seam | **PASS**, with the points below |
| 4 to 7, 10 to 12 | not started |
| 9 | tester-1's |

### Numbers (seconds of the game's time)

- 14 s replay: steak 3.85 before WATCH, 4.26 all through it, 6.12 at the look after ESC while 18.9 s of game time had gone by; the log says 16.6 s stood still. The 0.41 is the time from
  the look to the replay's start. Fuel, effigies, meat in the bag the same way; sap 4 and water 3.0 unchanged. Cooked between age 19 and 26 (due at 25).
- 74 s replay: the same. The steak of the replay before it burnt between age 89.6 and 96.1 (due at 90), so two replays in a row are right too.
- Pot: second ingredient after the replay, done between 26 and 32 s later (due at 30).
- Effigy set to burn 25 s (not the 600 s of the game), WATCH in between: out at 25 s of its own time. Broken with `BuildingHealth.Collapse`: gone within about 1.5 s, lit or not,
  after a replay as without one.
- Sapling on fire: 2.36 all through the replay, 4.2 after it, then burnt apart.
- Save into an empty slot during the replay, title from inside it, load: fuel 98.90 to 97.56 after 4.5 s, rack food 13.15 in all to 16.3, water 3.0. (Steaks on a fire were not in the loaded save.)
- Seam: own menu and OPTIONS for 20 s, only the own menu on screen; `/ watch` then RESTART; `/ do watch comparison run` then `/ compare last` then ESC. 0 of 1688 plant zones differ each time.
  `/ watch` loads the run's own start, so in that case the watcher's things are not in the world during the replay; RESTART brings the spot's start back. OPTIONS' own swatches (GAMEPLAY page) were not looked at.

### For the inbox (not filed)

- **I-1198** (new): after a WATCH that restores the spot's start, the meat in the bag is off after ESC by a fixed amount: 1355.8 s left in the replay, 1383.6 after it, for a 4.4 s and a 7.9 s
  replay alike. With another start it went the other way (1376.2 to 1354.2). WATCH with no start restored is exact. Cause not found, older builds not checked. `bag.py one switch` shows it in 45 s.
- `GameStats` cooked count stayed at 2 for every steak cooked. All of those came after a replay or a load in the same game, so it is not known if a replay has to do with it. To settle: fresh game, slot 5, one steak, no replay.
- With the save made in slot 2 loaded, cannibals were about, though the NoEnemies cheat was set; a fresh load of slot 5 was quiet.

### I-1198 in numbers

Left = `_commands[i]._decayTime - Time.time`, in s; the same for all six pieces each time. The meat's own age (`_decayStartTime`, `_decayDoneTime`) was **not** read.

| WATCH | Left before | Left in the replay | Left after ESC | Right would be about |
|---|---|---|---|---|
| no start restored, 14 s | 1346.60 | 1346.19 | 1344.33 | 1344.3 |
| no start restored, 74 s | 1282.65 | 1282.25 | 1280.24 | 1280.2 |
| start restored (`e2e-own`), held 4.4 s | 1351.41 | 1355.82, 2 s later 1355.81 | 1383.56, 3.9 s later 1379.73 | 1354 |
| the same, switched to a second run in it | 1351.58 | 1355.82, after the switch 1355.82 | 1383.54, 3.6 s later 1379.91 | 1354 |
| start restored (`e2e-holdsrc`), held 16.5 s | 1307.80 | 1376.15 | 1354.17 | 1374 |

Looks after ESC are 1 to 2 s after it. In the replay the start's meat counts, so "right" is that column less those seconds. The start's lit effigy, looked at in the same
moments, is right: 0.32 in the replay, 2.09 after ESC. After ESC the time runs down at the normal rate.

## Go on from here

1. **T-1690** (item 5): `t56\srv\a\b\lsite.py <checkout> <port>`, run from its own folder; copy 2's `[Site] Url` is still `http://127.0.0.1:9`. Step 1 needs the run file alone (move `ForestOverlay.Practice.dll` out of copy 2's plugins, put it back for step 3).
2. **T-2250** 1 to 5, then T-1970 1 to 3 (item 6). `seam8.py a` opens the own menu and OPTIONS in a replay and can be the start of it.
3. Items 1, 4 and 7, then what the table above calls not done, then 10 to 12. I-1196's part F stays out.

Tools (`C:\ForestCopies\t56\tools`, copies here): `hold.py back` brings the own things back in 4 s (savestate `e2e-own`); `case`, `after`, `save`, `pot`, `eff`, `burn` are its modes, `spot` as a last word makes WATCH restore the start.
`H.cs` is the probe (`t56\probe4`). The spot `e2e-hold-054256`'s start state is now a copy of `e2e-own`. `near()` asks for every object one by one: never use it for particles. Most cases take 30 to 60 s, `case` over the whole run 2 minutes.

## End

My game closed, game-2 lock free, no local site running. Another TheForest.exe was running when I left; not mine. Slot 2 (made here) deleted, two short runs made here deleted.
Slot 1 of folder 0 is in use by someone else (gone about 05:39, back by 05:55), so its files differ from the start's backup. Slot 5 equals it by bytes.
**Not put back, on purpose:** copy 2's config (start: `t56\config-start`, by `fin.py` then `back.py`) and the window size, 1920x1080 (2560x1664 at the very end).
