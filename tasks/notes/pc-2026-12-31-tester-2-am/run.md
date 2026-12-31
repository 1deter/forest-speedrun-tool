# Session AM. "tester-2", 2026-12-31, 18:05 to 18:16 UTC: the last short check for version 542

Dev build of d5d3511ef (it calls itself v0.24.541), test copy 2, slot 5 (list looked at: ANONYMOUS), reports, uploads and sends off, website address a local one, site token empty.
One start of the game, 11 pieces through `scripts/play-hands.py` (`tools/`, `pre.py` goes before each), no crash. All printed: `output.txt` (piece 10 stopped on a slip in my own script; piece 11 is the same, mended).

## Verdict: T-2846 passes, version 542 can go out

Order of the numbers: the `Waterfall` toggles 75, 104, 395 and 414 m from the runner (the fourth is new here, just past its 400 m).

| Step of T-2846.md | Result | Seen |
|---|---|---|
| 1 (decides) | PASS | No line `not all stands far from the watcher, not found` in the whole log |
| 2 (decides) | PASS | Watcher at (650, -693): levels 3, 3, 3, 3 before the jump. Paused jump to the plain: at the first read, 1.1 s after it, 0, 0, 2, 3, as live there, the boulder drawn. It is in the pictures at 4.0 and 6.9 s as in the run (`boulder-run-replay-2s-5s-played.jpg`; asked for 2 and 5 s, the bridge was slower). Played over the arrival, 4.4 s in 70 reads: drawn in all 70, level 0 in all |
| 3 (decides) | PASS | `_mpCheckAllPlayers` True on all four before, during and after. After ESC the boulder was off at the first read (1.2 s), the levels back at 3, 3, 3, 3 by 2.8 s. No warning |
| 4 (decides) | PASS | Out of the paused replay by Quick load (2.4 s) and by Full load (8.2 s): each 0.0 m from the spot, replay off, time scale 1, setting True on all four, levels 3, he walks 3.1 m, no error (`loads-before-after-quick-full.jpg`). After the Full load the toggles were looked up anew; the boulder's own renderer was not read there |
| 5 | PASS | Watcher in the pond at (722.8, 401.9), two waterfalls within 100 m. In the replay they stood at 3 and 2, undrawn; the first one back at level 0 and drawn 0.18 s after ESC (first read), both by 5 s. He had moved 0.00 m (`waterfall-live-after-esc.jpg`) |
| 6 (asked only) | one is on | `LOD_SimpleToggle` 559, on: 0. `LOD_SimpleToggleGO` 0 objects. `LOD_GroupToggleMultiPoint` 85, on: 0. **`GreebleZone` 1838, `MpSync` on: 83**, e.g. `Greebles/Greeble_SuitcaseReal` (728, 607), `Greebles/Greeble_FlareCase` (747, 622), `Caves/CaveSuitCaseGreebles/Greeble_SuitcaseClothing_Caves` (664, 309). Whether a replay lacks them was not looked at. Filed as I-1710 |

## The cave, left before the light has settled: PASS

Paused on the surface, a jump into Cave 5, left 1.5 s later while the light was still on its way (`_lightBehind` True both times).
Mean green of the picture: ESC 168 before, 187 at 1.9 s, 168 at 4.5 s, 165 at 9.6 s; Quick load 169 before, 188 at 2.0 s, 171 at 4.4 s, 168 at 9.5 s. So the picture is a little too bright for the first seconds, then as before
(`cave-esc-and-quick-before-05-3-8s.jpg`). Not in a cave, fog 0.02, ambient 1, time scale 1, he walks.
Time of day: the replay stood at 31.0 to 33.6, the live game at 46.36 before WATCH and 46.94 in the frame after ESC, then on at 0.134 a second. The same way out from the surface: 47.70 and 48.28, 0.130 a second. The live time is kept.

ESC in all of this is the camera's own switch, which ends a replay as the key does; the key itself was not pressed.

## The sapling (I-1709), fresh game, no teleport into it: not alike

Put down 8 m off, `Sapling1_High` untouched (force 0, timer 0, touched False), walked in from 6.4 to about 1.8 m: force 0.94, timer 0.74, touched True. So the teleports were not the cause (`sapling-run-jumped-played.jpg`: run, replay after a paused jump, replay played there).
- **After a paused jump** to that moment it is clearly wrong: the stem stands at the right edge, the branch lies otherwise.
- **Played** over the walk (3.5 s): bent, much nearer to the run, but still further right and more upright.

## Log

No error of the plugin's own. Unity's: Steam's usual lines of a copy, and once the known `ArgumentOutOfRangeException` in `get_Item` as Cave 5 loaded.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, `game-copy.py off` run here. Copy 2 holds both files of d5d3511ef.
The saves' backup: `C:\ForestCopies\keep-tester2-1231-am`. No picture of Settings > GENERAL was taken. No Windows Firewall question was seen in the pictures.
