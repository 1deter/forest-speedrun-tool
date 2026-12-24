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
