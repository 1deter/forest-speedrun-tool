# Session AO. "tester-2", 2026-12-31, from 19:50 UTC: second part of the game test for version 543

Dev build of this checkout (`src` as at e5aa225cf; it calls itself v0.24.542), test copy 2, slot 5 (list looked at: ANONYMOUS), reports, uploads and sends off, website address a local one, site token and speedrun.com key empty.
One start of the game, 30 pieces through `scripts/play-hands.py` (`tools/`, `pre.py` goes before each), no crash. All printed: `output.txt`.

## Verdict: by what was played here and in session AN, version 543 can go out

No step that decides failed. Beside them: two new faults (below), I-1711 and I-1712.

| Step | Result | Seen |
|---|---|---|
| T-2847.md 7, sapling (decides) | PASS for the jump, not alike to the run | Paused jumps from 5.6, about 16 and 49 m off: the same picture as played, force 0.669 / 0.669 / 0.669, played 0.665 (`sapling-run-jumps-played.jpg`). The game's time ran 0.50 s after the short jump and 1.50 s after the two long ones, then `timeScale` 0; `WorldPace.Silent` True, not listened to. **In the run the stem is bent further** (force 0.946), see I-1713 |
| T-2847.md 8 (decides) | PASS | Third person at 7 m, half round in 30 steps, by the sapling and at the replay's end (run to its end by itself): `timeScale` 0 in every reading, no game time given (`step-turns.jpg`, rows 2 and 3) |
| T-2847.md 4 (decides) | PASS | Batteries taken, cloth left, watcher 4.6 m off, the run about 870 m off. ESC: the same object, lid, things left and taken as before WATCH, 1 s and 6 s after (`own-suitcase-esc.jpg`). Quick load out of the replay: as the state has it (`own-suitcase-quick.jpg`, last two), but see I-1714. The run into a cave and the 95 m case: not played |
| T-2847.md 3, the rest (decides) | PASS | Saved right after ESC from a run at the zone 200 m off, to the title, loaded: the suitcase opened in the first run is shut, with its cloth in it (`after-save-load.jpg`). `Data`: see below |
| T-2847.md 5 (decides) | PASS | Watcher 200 m off, second run typed in while the first is watched: suitcases there in both; opened in the first, shut again in the second as in that run (`two-runs-run-replay.jpg`) |
| T-2269.md 1 (decides) | PASS | Start state in Cave 5, WATCH from the surface. Paused at 1.52 s, and once at 0.63 s: at the run's own picture 7.0 / 10.7 / 11.5 (red / green / blue) against the run's 8.0 / 14.2 / 14.7, so not brighter; 3 darker, as known. At 4.43 s 7.0 / 10.7 / 11.5 against 6.9 / 11.1 / 11.8 (`cave5-paused-run-replay.jpg`) |
| T-2269.md 2 (decides) | PASS | After 9 s in the pause, two pictures 3 s apart: mean difference 0.1 to 0.3 of 255 |
| Quick load, log | PASS | Back to the place, walks. 17289 lines, no error of the plugin's own. Unity's: Steam's and FMOD's usual lines of a copy, "GameObjects can not be made active when they are being destroyed" (known) |
| T-2847.md 6, 9; T-2269.md 3 to 5 | not played | none decides |

The replay's clock was set over the bridge (`_clock.T`, `BarStep`), the view turned by `_orbit.Turn`, not with the keys and the mouse.

## The two questions

- **Does the paused world move longer than about 6 s after a jump into a cave?** No: 6.1, 5.9 and 5.9 s of game time in three jumps from the surface, then none to the end of 14 s watched. Paused right at the start of a run that begins in the cave: 4.5 s from the first reading on. Back out: 1.4 s.
- **How much does it visibly move when stepping?** Hardly. Steps of 1 s: four of five gave no game time and the picture stood (difference 0.7 to 1.1, as in a still one). The one that came into the sapling gave 0.5 s: the stem swings from its old place to the bent one, the rest of the
  picture stays (`step-turns.jpg`, first row: just after the step, 2 s on). Five quick steps back: 0.5 s once, after the last. A step of 5 s past the sapling: 0.5 s.

## Read for the maker: at least 45 of the 83 zones' `Data` are not in the manager's array

Read twice. After ESC (piece 22): `Data.GZMid` is 0 for 45, 35 have a number of their own, 3 could not be read. In the replay (piece 20): 33 stand in the array at their own number with the same seed; those with 0 lead to another zone's place, a gasoline one. Why 33 and not 35 was not looked into.
With 0: all `SuitcaseClothing*`, all `*_Caves`, 4 `SuitcaseReal_floating`, 1 `SuitcaseReal`, 1 `FlareCase`. So by the code `ZoneLoan` can't keep or give back marks for those; what that does to them was not looked at. The four zones the two sessions used are all in it.

## Two new faults, both filed

1. **I-1713: the sapling bends less than in the run, played too.** T-2847.md's guess (a leftover of the `tp`) is wrong: he stood 15 s after the `tp`, `Player_Speed` 0, and the run's force was 0.946 again. Walked live, the game's listener climbs from 0.41 to 0.99 within half a second at about 6.4 m/s (0.8 by the note's 8 m/s);
   the replay works out 0.67. Not new in this version: session AM saw it in the one before.
2. **I-1714: every second Quick load of a state takes the suitcases away**, all eight of the zone, while he stands there; the next brings them back. In plain play too, no replay on. By the code not from this version (without a replay the switch is read as the game's own), not proved on v0.24.542.
   Both Quick loads out of a replay fell on a turn that brings them back, so step 4's Quick load shows only that the opened suitcase comes back right when it comes back.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, `game-copy.py off` run here, locks free. Copy 2 holds both files of this build. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ao`.
The round's line "saved window size was 1920x1080 before this round" came again; `window-size.py` read 2560x1664 before and after. No picture of Settings > GENERAL was taken.
