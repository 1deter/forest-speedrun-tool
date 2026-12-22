# PC tester-2, 2026-12-22 from 13:46 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zh-tester2`. HUD scale = 1080 / reference height, set live with `Settings.Ui.SetReference w h` (not saved).

## Handover (stopped at the session's context cap)
| PR | Commit | Result |
|---|---|---|
| 138's checks, 137 | c6b6ee02 | PASS, full e2e 7/7 |
| 143 key caps | c6b6ee02 | FAIL between scale 1 and 1.5 |
| 143 key caps | daf750d3 | PASS at 32 scales, e2e smoke 2/2. The thin rules still vanish below scale 1 (below) |

Next, in this order:
1. **PR 146, e559fbf4** (built, already on the copy). NOT STARTED. Finish a spot, ESC: the card is there. OPTIONS > GAMEPLAY: no card, Up / Down do not scroll it. Back: the card is there, unchanged.
2. **PR 144, 2fe59ed9** (built). Steps in `tasks/notes/T-1250.md` on its branch. Done: only the search menu and key lists with Views, Timing and 100% off, each against all on (below). Not done: everything on screen, Paint, Game, Online, Timing + Online, all on with the full e2e.
3. **PR 145, 9b5b2790** (built; stay on that commit). Six steps in the PR body; uploads only to a local site; also open recordings made before that build.
4. Part B: enemy states, sounds, fire, babies, worms, the shark's bite (`swimBite`); see the previous handover.

State: game closed, lock game-2 free, config and spots put back, my ten runs moved to `t32/made-runs` (six older fixture folders untouched; empty folders s-28a...1, 7, 9 and s-29a...1 are left in `runs`). Saves backup `C:\ForestCopies\saves-backup-t30-start`; the slot is unchanged.
Tools `C:\ForestCopies\t32\tools` (copy of t31's), probe `t32\rprobe\R.cs`, last number 606. They name this checkout (loving-noether-343443): change it in `mcp.py` and `push.sh`.
- Builds: `t32\dll\<commit>`; `dll.py <commit>` puts one on the copy (game closed). Then `setup.py on`, `fresh.py 606 4`, `spots.py`: about 40 s in all.
- In the old checkout `game-copy.py off` (done), in the new one `game-copy.py use C:\ForestCopies\2 --slot 4`, `build-mcp.py`, `loop.py lock take game --by tester-2`.
- `ticks.py all`, then `ticks.py Views` (or Timing, Collectibles, Paint, Game, Online, several with commas): sets the ticks, dumps every search row, key and tab, prints what went. `call static:RD606Se Run <key id>` runs a key through the menu's own gate.
- `caps.py <tag>`, `caps2.py <tag> <ref..>`, `capz.py`, `rules.py`: the finish screen at many scales. `rules.py` and `UP=24 capz.py` are for a run that is no best (the best's card is taller).

## PR 143 at daf750d3
- **Key caps: PASS.** All four edges of F7 RESTART and F3 HIDE at scales 0.675 to 1.6, 32 of them (`keycaps-daf750d3*.png`); looked whole at real windows of 1280x720 and 1600x900 too.
- **SPLIT heading** over the names, the rule over the summary lines there at scale 1.
- **Thin rules vanish at some scales below 1** (`rules.png`): `RunResultsModule.Band` draws them as plain 1 unit rects.
  | scale | gone |
  |---|---|
  | 0.9 | under the headings |
  | 0.703 | under the title |
  | 0.675 | over the summary lines |
  | 1280x720 window (0.667) | over the summary lines |
  | 1600x900 window (0.833) | under the title and under the headings |

  The other 13 scales measured have all three, 0.75 among them. c6b6ee02 lost the same two at 0.9 and 0.703, so it is not from the new drawing. `RunTimerModule.Body` draws its separators the same way: not checked.
- Not seen: Edit HUD's own page (my script only switched the mode, the window did not open). The replay bar was looked at on c6b6ee02 only.

## PR 144 at 2fe59ed9: lists only
All on: 298 search rows, 79 keys.
- **Views off:** 268 rows. Gone: the Views tab, freecam, noclip, fullbright, trajectory, volume, black box, run line, ghost and replay rows. Keys hidden: those four, the tab's and `rec.toggle`.
- **Timing off:** 195 rows. Gone: timer, splits, finish screen, zone editor, run lines, comparison replay, segment sounds. 24 keys hidden.
- **100% off:** 294 rows. Gone: the tab, SHOW WHAT IS MISSING, TOTALS ON HUD, TIMER LINES.
- Nothing left in these lists looked out of place in what was removed; I did not read through what stays.

## PR 143 key caps at c6b6ee02: FAIL above scale 1, pass below it
The finish screen's F7 RESTART and F3 HIDE, read from full-size shots (`keycaps-*.png`, enlarged without smoothing).

| | PR 138's build (87c3143d, no fix) | c6b6ee02 |
|---|---|---|
| 0.75 (reference 1440, denis's case) | **no top edge on both caps** | all four |
| 0.8 | no bottom edge on both, F3 no right edge | all four |
| 0.9, 0.844 | F3 no right edge | all four |
| 0.831 | F7 no right, F3 no left | all four |
| 0.675 | both no right edge | all four |
| 0.703, 0.938, 1 | all four | all four |
| 1.125 (960) | all four | **F7 no left edge** |
| 1.2 (900) | all four | **F7 no right, F3 no left** |
| 1.25 (864) | all four | **both caps no left and no right** |
| 1.406 (768) | all four | **F7 no left and no right** |
| 1.029, 1.055, 1.5 | all four | all four |

More scales on c6b6ee02 only: lost edges at 1.08, 1.102, 1.286, 1.35 (top), 1.385, 1.44 (bottom), 1.459 (top and bottom); all four at 1.009, 1.019, 1.149, 1.174, 1.227, 1.317, 1.333, 1.543, 1.6.
- All the losses are between 1 and 1.5, where a line is one screen pixel and so less than one HUD unit (1 / 1.2 = 0.83). From 1.5 on the line is two pixels. Below 1 a one pixel line is more than one unit, and nothing was lost.
- My own float32 sum of `FrameScaled` says every line covers one pixel centre there, so the sum looks right and something in how the engine draws a rect under one unit is the likely cause. That is a guess, not proved. The old 1 unit line never lost an edge above 1.

## PR 138's checks at c6b6ee02: PASS
- **Beach line** (60 m walked, 1334 -580): 76 points, 0.11 to 0.13 m over the sand, none under it; seen from the start, while walking and from the side.
- **Trajectory view of that replay:** the bright stretch at 2.6, 6.7 and 10.6 s is 0.11 to 0.13 m over the sand, at the runner's feet, in one piece with the blue line.
- **Slope** (390 -701): 0.19 to 0.23 m, none under. **Cave** (1277 588): median 0.11 m; 1.5 of 9.2 m dips at most 0.10 m into the pile of bodies the run walked over.
- **Name tags** (best run, last run, best segments at `t29 tags`): "Best segments" sits above the checkpoint label with its delta, "Last run" beside it; no two texts overlap from the start, walking, and from three sides.
