# PC tester-3, fourth start, 2026-12-22 from 13:53 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **96cfaa75** (PR 141, holds PR 119's 15e58245), bridge and probe only, website address dead. Continues `pc-2026-12-22-tester3b` (a11489e79 on `claude/project-thread-3dul9a`). Numbers are read in the game: every renderer, bone, animator and particle within 90 m compared before and after, FMOD's master group read for the sound.

## PR 141, Part 0 (T-1216): PASS, with the gaps named below
Recording `x3\runs\sky1.run`: 127.6 s at `x1 meadow`, 5 enemies, rain on at 40.2 s and off at 101.7 s.

| Step | Result |
|---|---|
| 1 | PASS. Paused 22.5 s: scale 0, game time +0.000, 0 of 91 particles, 1 of 1222 parts moved (a copied tortoise's skin, 9 mm, once), sway, `_Time` and time of day the same, sound paused. Shots 10 and 20 s apart: 0.19 % of the pixels off, single grass pixels. `pause.jpg` |
| 2 | PASS. Paused: the four views switch, a drag from 6 to 2 s moves body and enemies, the clock steps 1/30 s. `views.jpg`. Flying the free view not tried |
| 3 | PASS. 0.1 / 0.25 / 0.5 / 2: time scale the same number, 4.04 s real = 0.41 / 1.02 / 2.04 / 8.15 s of game time, physics step 0.00167 / 0.00417 / 0.00833 / 0.01667; no `LoadWait` line at 0.1 in the last 400 log lines |
| 4 | PASS. At the end 8 s: time +0.000, two shots 0.002 % off; play starts it over |
| 5 | PASS. Scale 1 written while paused: 0 again at the next reading, 0.05 s later. Esc through the game's input opens no pause menu; opened by the game's own call: scale 0, sound on, closed: sound paused again. `menu-restart.jpg`: the replay's key row lies over EXIT TO WINDOWS (only reachable that way, so not a fault a runner sees, as far as I know) |
| 6 | PASS. Left from playing, paused, the end and 0.1: scale 1, step 0.01667, sound on, the player walks 6.3 to 6.4 m in the same press each time; the log line is there |
| 7 | PASS for RESTART, a quick load and Views off while paused. After RESTART scale 0 is the wait for the first move, 1 after it. Restores 180 to 260 ms, with or without a replay. **A Full load of a save while paused: NOT DONE** |
| 8 | PASS. `entry.run` paused, playhead from 0.8 to 6 s: scale 1 while the cave streams in, 0 again when read 3 s after the jump, then nothing moved (2 shots 0.0003 % off); back out the same. `cave.jpg` |
| 9 | PASS. Left in the first 0.03 s and at 0.1 speed: 5 of 5 enemies both times. The four sleepers stand again after it (T-1254, known) |
| 10 | Active: `Wind` on `ATG Wind Prefab`, `SetupAdvancedFoliageShader`, one WindZone. `foliageWind` and `AfsWindFake` not found. Clouds stand at scale 0 (same picture). `_TimeMult` of the volume clouds NOT DONE |

Keys were not pressed for real (a key message to the window in the background does not reach the game): play / pause was the same method the key calls, the bar's drag was its flag and a seek.

## PR 141, clock, weather and wind (T-1212): PASS as far as run; steps 6 to 10 NOT DONE
| Step | Result |
|---|---|
| 1 | 65 `wc` / `ww` lines, 1643 bytes for 127.6 s. `wc`: alpha 14, wind 8, opacity 7, clock, cover, dim, fog, level, overcast, time and the three sways 4 each; `ww` 3 |
| 2 | The log: "as recorded (clock 34.7 deg, weather held, wind held, sway held)" |
| 3 | State, type, clock, cloud opacity and sway at 20.07, 41.21, 61.29, 86.38 and 118.55 s equal the live run's: clock within 0.004, sway within 0.03. Light, shadows and clouds look alike side by side (`run-vs-watch.jpg`). 20 to 60 and back, paused: right 0.1 s later. **Not shown: visible rain.** `TurnOn Heavy` by the bridge gave the state Raining but no dark sky and hardly a drop in the live run either, so the pictures prove the values and the light, not the look of rain. Flicker during a drag not filmed |
| 4 | PASS. Speeds 2 and 0.25: clock against the recorded one within 0.01 |
| 5 | PASS. After leaving: clock 34.8 (34.7 at the start), game speed 1, wind and light overrides off, sway back at its own count, Idle, day 0, elapsed time and hunger unchanged |
| 6 dusk, 7 cave in rain, 8 old run, 9 sway picture, 10 recording cost | NOT DONE |

The red blur of a hit is in the run's pictures and not in WATCH's (86 and 118 s): not part of T-1212, noted only.
No ERROR line in the session's log.

## Stopped at the session's context cap. Not started
All on **96cfaa75**, in the coordinator's order:
1. The gaps above: Part 0 step 7's Full load, step 10's `_TimeMult`; T-1212 steps 6 to 10, and step 3 with rain that shows (let the game's own clouds grow first instead of `TurnOn` alone).
2. T-1178 (`x3\runs\boss.run`; whether it holds the 9 freezes was not checked).
3. The full e2e (`scripts/e2e.py`, slot 5; journeys launch, restart, timed, restores, tabs, runmode, inventory_fps; `runmode` with the run file alone needs a site with a new-game category, the copy's address is dead).
4. The rest of T-1179: zipline, elevator, keypad door, cutscene, run file alone, run mode, a real keyboard's first press.
5. T-1254's live reads (`tasks/notes/T-1254.md` at d3d50587 on `claude/project-thread-8ylfrp`).

## State and how to go on
Game closed, lock game-3 free, config and spots put back, window size values 1920x1080. The copy holds the Dev build of 96cfaa75, so no deploy is needed for it. Saves not written; backup `C:\ForestCopies\saves-backup-x1-start`. No checkout is aimed at the copy.
Tools `C:\ForestCopies\x3\tools`, probe `x3\rprobe\R.cs` (last number 508), output `x3\out`. They import `scripts/` of the worktree `distracted-lumiere-ed18f2` (replace the name in `tools\*.py` when working elsewhere; that worktree must stay).
1. `git checkout --detach 96cfaa75`, `game-copy.py use C:\ForestCopies\3 --slot 5`, take the lock.
2. `x3\keep\x2-segments.txt` over the copy's `segments\my-segments.txt`, `x3\keep\s-*.fosave` into `savestates\segments`.
3. `start3.py`, `small.py`, `regback.py`, `slot.py 5`, `ldr.py 509` (then 508 to 509 in `*.py` and `out\n.txt`), `setting features.Views on` (off in this copy's config: without it WATCH shows no bar and no runner), `setting features.Timing on`.
New here: `wp.py` (bridge lines from stdin; `W.` = the new probe part, `R.` = the replay part; answers whole). `W.St`, `W.Sky`, `W.Snap <m>` then `W.Diff` (what moved), `W.Tog`, `W.Pa`, `W.Speed <0..4>`, `W.Scrub`, `W.Rain <type|off>`, `W.Tod <deg>`. Scripts: `skyrec.py <name> [tod]` (records a run with rain), `p01.py` to `p08.py`, `s01.py`, `pd.py <shot> <shot>` (how two shots differ).
