# PC tester-2, 2026-12-22 from 13:46 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zh-tester2`. The HUD scale was set live with `Settings.Ui.SetReference w h` (not saved); scale = 1080 / reference height.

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
