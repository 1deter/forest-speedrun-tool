# The gate of v0.24.518, second part (T-2125 session 1), commit 6264d9c7a. "tester-1", 2026-12-26, 02:12 to 02:55 UTC

**PASS for the release: nothing is worse than in v0.24.517, and the empty cave (T-2602) is gone.** Two steps are not met to the letter (T-2602.md 1 in one case, and 5); v0.24.517 does the same or worse there.

Dev build of 6264d9c7a (calls itself v0.24.517), both files, main install, slot 5 of saves folder 0, 1920x1080, enemies on, god mode, uploads off, `RecordActors` on, tester-2's game closed.
Compared with v0.24.517's Dev build in the same setup. "live" = `activeCannibals`; ESC = seconds after Enter on WATCH, real key. "above" = about 27 m over the cannibal's own place, on the land over the cave.

## T-2602.md

| Step | State |
|---|---|
| 1 `e2e-g-cv`, WATCH `e2e-g-cvl`, 3 live before; ESC 1.5 (twice), 2.0, 7.5 (still loading), 9.0 s (in the replay) | **PASS**, 5 of 5: 3 live at +3, +5, +10, +20 s, the same objects, all three at their places from +10 s (at +3 and +5 s two of them above). `3 of 3 placed`, setups after ESC: 0 |
| 1 The same under 30 s in the cave, his surface cannibals still alive; ESC 1.5 s | **Not met, not new**, 2 of 2: none in the cave at +3 and +5 s, 3 at +10 and +20 s (one 4 m from him, two above), not the ones he had. Surface ones: 13 of 13 and 11 of 11 placed. v0.24.517, one try (no cave cannibal live before): 0 at +5, 3 at +10 s, and his 11 surface ones gone |
| 2 Plain RESTART of `e2e-g-cv` 3 times; captured anew (`e2e-g-cn`), 2 times | **PASS**, 5 of 5: 3 live at +3 and +10 s, at their places |
| 3 200 m on in the cave (by `tp`) | **PASS**: 3 others there |
| 4 Nobody alive before WATCH (Cave 5, 31 s), ESC 1.5 s | Noted: 0 live at +10 s |
| 5 Full load RESTART of `e2e-g-cvl` | **Not met, not new**, 2 of 2: 3 of 3 live at +15 s, none twice, but only one at its place, two above, still so at +28 s. v0.24.517, one try: `2 of 3 placed ... 6 extra despawned`, **0 live at +15 and +28 s** |
| 5 Out and in again on foot (Cave 5) | **PASS**: 20 live outside, the count unchanged through both ways |
| 6 T-2518.md step 3 again, ESC 1.5 s, after 37 s in the cave | **PASS**: 3 live at +5, +12, +31 s, at their places from +12 s; the start's 11 sent away |
| 6 ESC at 9.7 s (I-1602) | His 3 stay, back at the captured height by +10 s |

The whole `cave:` line of the case in row 2 (first try):
`Savestate after restoring 'the watcher's own game' in place: plane: 1 old wreck(s) removed with 1 nav cutter(s) | cave: 2 of 2 cave families found | positions: 0 of 3 placed, 0 sleep blocker(s) cleared, 2 sleeping families, 3 not spawned, members spawned in 3.00 s.`
(second try: `1 of 1 cave family found | positions: 0 of 2 placed ... 1 sleeping family, 2 not spawned`). In the tries that pass it reads `2 of 2 cave families found, 2 spawned anew | positions: 3 of 3 placed`. My reading, not proved: here "spawned anew" is missing, so the families counted as there while they were not.
No line said `of another kind`.

## T-2518.md and T-2515.md

| Step | State |
|---|---|
| 5 Under 30 s in the cave, WATCH `e2e-g-cld`, ESC 1.5 s, then moving | **PASS**: his 11 surface ones rebuilt (`11 of 11 placed`) plus 3 of the cave; the same 14 at +12 and +25 s, only the cave's 3 at +38 s |
| 5 Out by `tp` at +15 s | **PASS**: 14 live at +2 and +10 s, 11 of them the same as before, no doubles |
| 2 Surface player, cave start: ESC in the replay (9.0 s), and after about 10 s in it (16.0 s) | **PASS**: 11 of 11 at their places at +3 s, the same 11 at +10 and +20 s after moving; others no nearer than 608 m |
| 7 Cave Full load, 1 s later a Quick RESTART | **PASS as step 1's rest**: 3 live to +16 s; two of them above from +3 s |
| 7 Quick, Quick | **PASS**: no new line; 0.85 s and four long frames each, v0.24.517 0.84 to 0.88 s and four or five |
| 8 Cave Full load, 2 s later RESTART of `e2e-g-camp` | **PASS**: 11 of 11 at their places, 8 others join after the first move, the same 19 at +10 and +16 s |
| 10 `NoEnemies` on, step 1 | **PASS**: 0 live after, no exception |
| 9 One death (first death, captured) | **PASS**, as v0.24.517: 0 live from +8 s and 11 s after a `tp` out, 3 of 3 here (first try without the way out), 2 of 3 in v0.24.517 (its first had 14). `SetupHold: hooked.` |
| Plain RESTART with a Full load of `e2e-g-cld`, twice | **PASS**: 11 of 11, each within 1.1 m |
| T-2515.md 3, surface to surface, ESC 2.0 s | **PASS**: 11 before, the same 11 places at +3 s, the same 11 objects at +20 s; `the start's left out, the player's own game came back` |

Exceptions: only the known `ArgumentOutOfRangeException` (`List<GameObject>.get_Item`; 4 on this build in two starts, 1 on v0.24.517 in one) and the known `Trees` one. None names a class of the release list.

## Not checked

- T-2125.md's sessions 2 and 3.
- Cannibals after a death: whether they come back later than 11 s after leaving the cave (both versions).
- v0.24.517's two comparison cases were played once each.

## Tools

`tools/`: `g86.py` (4th argument = a point deeper in the cave; `CAMP=1` = surface cannibals alive), `g85.py` with its `move()`, `g2.py cv|cn` (T-2602 step 2), `g5f.py` and `g5d.py` (5), `s7n.py`, `s7p.py` (7, 8), `g81n.py` (10), `die.py` (9). The config's `[Deaths] GodMode` overrules `Cheats.GodMode`: a death needs it off.

## The PC afterwards

Released v0.24.517 files and denis's own config back, byte for byte; slot 5 and denis's own saves unchanged; `runner.txt` lists the live site's line only; window size 2560x1664, BorderlessWindowed true; Steam runs; my game is closed, all locks free. Nothing was sent. The problem reports the plugin held went with the test's files, unopened.
