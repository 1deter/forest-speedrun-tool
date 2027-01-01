# The last test for v0.24.553: the labels after a new best, then what was left: tester-2 (a fresh one), 2027-01-01

Dev build of ca256e16a (2ca0060da with 62c113f16's notes; calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, round 17's local site (`ROUND = 17` in `scripts/play-hands.py`, not committed).
All printed: `output.txt`; pieces in `tools/` (behind s13's `pre.py`, `lib9.py`, `hand.py`, `lib11.py`, `m.py`).

## T-2870.md 11 and 12 (T-2877): PASS

Labels read as drawn (`_markText`, `_markDText`) and looked at (`labels.jpg`); the finish screen with all five columns on; the page's DELTA column.

| Case | Labels | Finish screen | Page |
|---|---|---|---|
| Best, no times yet, 4.093 | the times, no difference | none | none |
| then 2.572, a new best | -1.523, -1.521, green | -1.523, -1.521 | -1.523, -1.521 |
| RESTART, waiting | the same | | |
| the clock runs, before the checkpoint | the times alone | | |
| slower, past the checkpoint; finished at 5.591 | +0.603; +0.603, +3.019 | +0.603, +3.019 | the same |
| a best with five checkpoints, 4.170 then 3.396 | +0.012, -0.773, -0.773, -0.770, -0.774, -0.774 | the same | the same |
| a new best at 2 and at 1 decimals | -1.01, -1.01; -1.0, -1.0 | keeps its own 3 decimals: -1.009, -1.009 | -1.01, -1.01; -1.0, -1.0 |
| Last: 3.397, then 2.874 | +0.499, +0.502; -0.521, -0.523, also after RESTART; with the clock none | the same | |
| Average, the run is the line (3.406) | +0.284, -0.015, also after RESTART | +0.284, -0.015 | |
| Average, another run is the line (2.572 against 3.371) | -0.800, -0.799: against that line | -0.579, -0.847: against the average | |
| Best segments, a new best (3.396 then 2.572) | -0.010, -0.822, -0.822, -0.825, -0.823, -0.824: on the best before | against the golds: +0.002, -0.811 ... -0.809 | as the labels |

Setting a comparison over the bridge: `call ... runtimer SelectComparison Last`; writing `_compareCfg` alone does nothing (piece a3 stayed on Best).
Start and log: one clean start, no error or warning of the plugin's own (SteamAPI's line of a copy, `FirstPersonCharacter not found yet`).

## T-0789, the game's sliders: closed

Its evidence left some of step 1 and 2 open (GAMEPLAY and CONTROLS, the list and Esc), so they were looked at; real mouse (`sliders.jpg`).
Pause menu: DISPLAY, GAMEPLAY (audio, ghost building opacity), CONTROLS: grey line, white thumb, number, only the slider under the pointer yellow. FIELD OF VIEW clicked to 78, pointer away: white; WINDOW MODE's list opened, Esc, pointer away: still white. Put back to 95.
Title: GAMEPLAY and CONTROLS the same (DISPLAY: s13). Edit HUD > Timer's Backdrop, where Settings > TIMER went: the same line, thumb and number. Steps 3 and 4 were seen before.

Seen beside it: the labels of the spot's line (`2.587 6.3 m/s -1.009`) are drawn over the game's Options page, over the row LANGUAGE too. Not looked into.

## T-2284, 4 and 9: PASS, closed

The cave captured anew: a pair, and a skinny one alone in its family, all asleep.

| Step | Seen |
|---|---|
| 4 | The lone one killed, RESTART with a wait: three in the wait, right kinds. A noise (the sleeping FSM's `toNoise`) in the wait wakes none of the three, nor do they wake from it after the first move: the world stands then (scale 0). A noise to the lone one after the first move: awake within 3 s and up, the pair sleeps on. The next RESTART: asleep on its place again |
| 9 | Lone one killed, out by `tp` for 50 s, a surface family of three there, Quick load: three, right kinds, `1 made again`, 184 ms; without a kill 177 ms; killed and 14 s out 178 ms; the same with RESTART 181 ms. Then the next caves, 208, 272 and 602 m off: 3, 4 and 3 cannibals there. No error of the game's |

Step 9 had failed on b7f651375 and was not in the second play's list. All steps of the page have now been seen (M1 to M5, 5 to 8: `pc-2027-01-01-tester-2-551b`).

## T-2285, 5 and 6: in part, open

| Step | Result | Seen |
|---|---|---|
| 5 | PASS but for the old run | Round 29 step 2 (arrow, spear, molotov, flare, bomb): all checks pass, run and replay alike in each pair. A log dropped with the key beside two molotovs: log and fire as in the run (`log-and-fire.jpg`), no warning. **Left:** a run from before this version with a molotov: no such run was at hand here |
| 6 | no frame of 25 ms or more | Two lit throws in a run and two without, 2.2 s from each throw: `Spikes` names none in all four. It counts from 25 ms, the step asks for 20: 20 to 25 ms **not read** |

## The PC afterwards

Closed by the script, 20:23 to shortly before 20:51. The round's PROBLEM lines: the known 1920x1080 one, and the time of day, which could not be put back at the title.
Saves against `C:\ForestCopies\keep-mj-start`: 0 of 48 files had changed. Window 2560x1664.
Copy 2 holds both Dev files of ca256e16a. `game-copy.py off` run. Field of view 95, Steam running, not restarted.

Left: T-2285's two lines above; sitting 4a and T-2875, not begun (the context was full).
For the next one: `r.real("hover", 0.05, x, y)` moves the pointer; a cave state without `ql26` needs s551's `c0`; `cdo.sh` takes the cave's or the molotov's heads.
