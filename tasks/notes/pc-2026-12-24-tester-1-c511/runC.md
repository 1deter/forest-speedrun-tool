# v0.24.511 candidate ee51e3fb7 (T-2110), "tester-1", 2026-12-24 from 23:28 UTC

Main install, exe start with Steam closed, build of the frozen commit (Dev, practice file, bridge), sends off, site token and speedrun.com key empty, `RecordActors = true`, no site (dead address). No evidence was recorded on any task.

## Gate 7 (T-2502): PASS
Replay `e2e-hitC`, free camera, `tools/Fl1.cs.txt`: at every camera's cull (after the plugin's own turn) and at each frame's end it reads the own animals and their flames. `g7c.py`, `g7-own-rabbit.jpg`.

| Own animal | Lit while WATCH is on, whole burn | Burning before WATCH opens | After ESC, still burning |
|---|---|---|---|
| Deer | shown to the main camera in 1 frame (the first), hidden in 3945 | shown 0, hidden 1113 | flame and animal shown in all 397 |
| Rabbit | shown 1 (the first), hidden 3832 | shown 0, hidden 1061 | shown in all 373 |

- Flame's own material (`FlameRoundYellowParticle`) at the end of every frame: 0 exceptions in 10723 readings (deer, rabbit; all three cases).
- Name of the flame object from the animal's fire marker: `AnimalFire1(Clone)`, an object of its own, layer 1, one renderer. As `AnimalFire1`.
- The run's own burning animals (`e2e-burnA`, 55.7 s, lizard and rabbit): both flames drawn (`g7-run-flames-and-body.jpg`, first two).
- An own deer that dies burning in WATCH: its body stays drawn on the ground, without flames (same picture, the other four). A body that lay there before WATCH is drawn too. Known, not covered.
- Control: with no replay on, the same reading says "shown" in every frame.
- A second deer burn with the replay paused at burnA: again 1 shown, 4665 hidden.

## Gate 8 (T-2331): PASS
`g7d.py`, 19 own animals (birds, deer, rabbits and others), same replay:

| View | Frames | Shown to a camera | Not their own material at the frame's end |
|---|---|---|---|
| Player's eyes, playing | 879 | 0 | 0 of 20194 |
| Free camera, paused | 946 | 0 | 0 of 21735 |
| After ESC | 340 | drawn in all | 0 of 7797 |

After ESC all 19 had the same material objects as before the replay.

## Gate 6, steps 4 and 5 (T-2520), fresh start: step 4 PASS, step 5 0.02 s over the limit
`tools/07_start_b.py` step 6x, `g6-crossed-blueprint.jpg`.

| Case | Load's end to the stop | Hands' line | After |
|---|---|---|---|
| Captured with both on, restarted with neither | 1.40 s | `Axe Plane, SnowShoes (worn), Warmsuit (worn).` | both worn, one of each |
| Captured with neither, restarted with both on | 1.42 s | `Axe Plane.` | neither worn, both in the bag, one of each |
| Blueprint out, both worn | **1.62 s** (limit 1.6) | `Axe Plane, SnowShoes (worn), Warmsuit (worn).` | blueprint back ("blueprint Fire pulled out"), both worn |

No `Equip refused`.

## Load series: the slowdown is in both builds, its cause is proved
Each in a fresh start, `tools/08_series.py`: the same spot that starts on the first input, restored with a Full load, plane axe held, snowshoes and warmsuit worn. Nothing else ran on the PC but this script; a memory census after the first and the last load.
v0.24.510 is the tag's Dev build (the released files have no bridge). It stopped at 9 loads, as the coordinator allowed once the cause was proved.
Seconds = from the command to the load's end; stop = from there to the world standing still; heap and private memory in MB.

| Load | Candidate: seconds | stop | heap | private | v0.24.510: seconds | stop | heap | private |
|---|---|---|---|---|---|---|---|---|
| 1 | 6.64 | 1.26 | 450 | 2920 | 6.36 | 3.31 | 461 | 2911 |
| 2 | 6.82 | 1.30 | 624 | 3050 | 6.81 | 3.32 | 628 | 3047 |
| 3 | 7.24 | 1.48 | 721 | 3183 | 7.20 | 3.34 | 736 | 3181 |
| 4 | 7.84 | 1.35 | 850 | 3317 | 7.97 | 3.32 | 864 | 3319 |
| 5 | 8.53 | 1.28 | 992 | 3452 | 8.56 | 3.30 | 994 | 3453 |
| 6 | 9.00 | 1.27 | 1120 | 3590 | 8.96 | 3.31 | 1123 | 3580 |
| 7 | 9.21 | 1.31 | 1226 | 3746 | 9.21 | 3.30 | 1238 | 3719 |
| 8 | 10.06 | 1.32 | 1387 | 3861 | 10.02 | 3.32 | 1380 | 3850 |
| 9 | 10.48 | 1.28 | 1517 | 3987 | 10.46 | 3.29 | 1509 | 3985 |
| 10 | 11.10 | 1.29 | 1645 | 4120 | | | | |
| 11 | 11.86 | 1.26 | 1738 | 4233 | | | | |
| 12 | 11.60 | 1.59 | 1892 | 4382 | | | | |
| 13 | 11.98 | 1.28 | 2006 | 4530 | | | | |
| 14 | 12.44 | **1.84** | 2143 | 4659 | | | | |
| 15 | 13.39 | 1.30 | 2255 | 4777 | | | | |
| 16 | 13.43 | **1.79** | 2406 | 4930 | | | | |
| 17 | 13.92 | **1.85** | 2536 | 5063 | | | | |
| 18 | 14.40 | **1.84** | 2671 | 5194 | | | | |
| after `LoadStep Running.Clear` | **6.38** | 1.31 | 600 | 3882 | **6.24** | 3.33 | 602 | 3429 |

- `LoadStep Running.Count`: 19 after 18 loads, 10 after 9 (the load from the title is the one more).
- Heap after two full collections: candidate 2634 before the clear, 377 after; v0.24.510 1478 before, 362 after. The first collection after the clear gave 2189 and 1330, only the second the rest.
- The stop over 1.6 s comes with one long frame of 0.45 to 0.66 s, in the candidate only from load 11 on, growing with the heap. None of the first 13 stops is over 1.6 s.
- v0.24.510 has the known 2 s more (`Equip refused` 18 to 21 times).
- The log lines asked for: `series-log-cand.txt`, `series-log-510.txt`; all numbers: `series-candidate.json`, `series-510.json`.

## Lighter
Taken out after the last Full load of each series: a flame in both, small and white by day, the same (`lighter-candidate-and-510.jpg`). Hard to see in a small picture.

## Gate 9
No exception in any of these starts: candidate for gates 7 and 8, candidate series, run file alone, v0.24.510 series. The log of the gate 6 start was not kept apart.
One launch of the test tool failed with a NullReferenceException of the tool itself, before the game was up; the next one worked.

## The e2e test category's best time
- `runs/newgame-e2e-new-game` holds `20261223_005703_122.323.run.fpk`, `started.txt`, `unfinished.txt`.
- Run file alone, category list open for 5 s: no "Could not read", "own runs not read" or "Could not pack" in the log.
- The list shows **2:02.323** (`categories-list.jpg`). It was the last category played there, as in the start of run511.md that showed the time; NO RUN YET was not seen again. With the practice file there is no Runs tab; its Practice list shows 2:02.32.

## End
Config, plugins (v0.24.510's release files) and patchers equal to the start; borrowed Slot 1 removed, Slot 5 left; 2560x1664, BorderlessWindowed true; game closed, Steam started, all locks free. Nothing was sent.
Slot list read ANONYMOUS, build id 12345678 (looked at in the v0.24.510 start; the earlier starts were made the same way, Steam closed, but not looked at).
