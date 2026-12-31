# The game test before v0.24.534, on 9c432e1a6. "tester-1", 2026-12-30 23:47 to 2026-12-31 00:33 UTC

Dev build of 9c432e1a6 (it calls itself v0.24.533), main install, exe start with Steam closed, ANONYMOUS seen before the load (build id 12345678), slot 1 a copy of slot 5. Uploads, reports and sends off, the site address a dead one.
Real E, SPACE, ESC, F12 and fly keys. Whole output: `output.txt`; scripts: `tools/` (those not there are in gate534's and gate533b's folders, unchanged but for paths).
**The mushroom and the caves pass. Both sound steps of T-2814 fail, with less than before.**

| Step | Result |
|---|---|
| **T-2266.3** | **PASS**, twice through. Same session: earlier 1, later **0** at once, 2 s, 11 s, earlier 1, later 0. After a Full load of the earlier: earlier 1, later 1 at once and **0** after 2 s and 11 s (`removed 1 that appeared late`, as the note allows), later 0, earlier 1, later the same (1, then 0), earlier 1 and taken with E, later 0 |
| T-2266.1 | **PASS**: Full load 0, five Quick loads 0 at once, 2 s, 11 s; a `TwinPickups: ... is away again` line each time |
| T-2266.2 | **PASS**: three Quick loads (not five), 0 each time; 11 s looked at after the first and third |
| T-2263.1 | **PASS**: 1 at once, 2 s and 4 s after the first move, `TwinPickups:` line |
| T-2263.4 | **PASS on the counts**: mushroom 1 and 1, stick 1 and 1 (14 to 15 each take), berries 3 and 3, each taken again. The mushroom gives a `TwinPickups:` line where the note expects none, as in both gates before |
| **T-2814.1**, 19 flights | **FAIL**, finding 1: 5 with a blip of 0.09 to 0.11 s, 14 silent |
| **T-2814.2**, 7 RESTARTs, 2 ESCs | **FAIL**, finding 2: a burst of 0.1 to 0.16 s after 4 of the 7 RESTARTs and 1 of the 2 ESCs. The fading over 1 s is gone |
| T-2267.1, rope of cave 4 | **PASS**. File: `began|cave|cave04`, no `cave-enter`. `cave switch at 0.00 s to in cave04`. At 8 s `IsInCaves` True, picture as live (35.7, live 29.2) |
| T-2267.2, F12 in cave 5, walked out | **PASS**. File: `began|cave|cave05`, one `cave-exit`. Switch at 0.00 s and to the surface at 21.18 s. At 8 s 29.5 (live 28.2), outside 87 (live 94) |
| T-2267.4, start state in a cave / on the surface | **PASS**: no `cave switch` line; dark from the start, day from the start. 25.7 (live 25.8) |
| Walls missing at the start of the WATCH | **Rope: up to about 0.7 s real time** (a hole in the ground under the rock at run time 0.00, whole in the next picture at 0.23). **Door: one or two pictures, 0.2 s or less**: the world from below, then 0.00 without the cave; walls there at 0.15 s (`door-watch-start.jpg`). Pictures every 0.12 s. Both caves had been loaded earlier in this session, so a cave loaded anew was not timed |
| T-2265.3, door, rope, start on entering | **PASS**: one `cave-enter` and one `cave-exit` each with the cave's name, none unnamed; the start on entering one `cave-enter` at 8.03 s. Dark in the replay (27.6 against 24.3 live; 31.4 against 33.1), day after. The climb was begun with the game's own `enterClimbRopeTop`, not by Take |
| Plain start and loads (T-2170.md, 1) | Looked right: start, first load, Full loads, WATCH, ESC. 38 loads in place, 164 to 170 ms at one spot, 216 to 232 ms across the map; one of 292 ms, the first Quick load after a Full load. No new error |

Brightness: mean of the picture's middle, 0 to 255. The lighter was lit in the caves, live and in the replay.

## Findings

1. **The blip after a flight comes on the first flight after the replay has played, 5 of 5; the 14 flights after another flight were silent.** Paused, played about 2 s, paused, flown: 0.0074, 0.0123, 0.0073, 0.0042, 0.0043 at most (0.019 and 0.029 on 8f9a9b15e), as `_sound` goes from `Paused` to `Muted`. The replay plays there at up to 0.55, so it is faint.
   It fits something cut by the pause that gets out once: a guess. Flights 1 to 8 were 72 m, 9 to 19 90 m.
2. **The burst on the way out of a pause.** Nothing burning, paused at 5.2 s: RESTART 0.234, 0.073, none, 0.073, 0.132 (5 to 12 times what follows it), ESC 0.073. Axe lit in the run: RESTART none, ESC none (0.014). Alight from the start: 0.019 for 0.1 s, not counted. It comes with the first reading of the sound being on, then the level is the world's.
   **The same RESTART live, no replay, 3 times: no burst**, so it is not the game's own. That speaks for the note's second guess (the sound comes back a frame too early); not shown.
3. `Pickup gone, inventory unchanged: MushroomLibertyCap` with each mushroom: the long E also eats it, count 7 stays 7. As in the gates before.

Other log lines: SteamAPI (exe start), the dead site address, `GameObjects can not be made active when they are being destroyed` 5 times and `'CraftingCog' is inactive` (the scripts' crafting; three reports held, none sent, removed with my files). No `Replay world: FMOD's` line. `pickups - removed`, `PickupKeeper:`, `TwinPickups:` and `cave switch` lines: whole in `output.txt`.

A change to the scripts: the axe with cloth is lit before the film's restart, not in the wait for the first move, where the world stands still and the lighter did nothing.

## The save folder's copy of itself

**Our own tool made it, tester-1's script.** `TheForest\TheForest` came up at 23:19:21.87 UTC, all of it within 0.04 s. The previous tester-1 session ran its `restore_cs.py go` at 23:19:17. At 23:06:24 it had backed the saves up with `cp -rp <saves> start/saves`; that nests the copy when `start/saves` is already there, and the script then wrote the backup back, copy and all, and found them "equal".
That `start/saves` stood there already is inferred, not seen (the folder is gone). Not touched; it is in my backup and was put back as it was.

## Not played

T-2814.3 and 4, T-2267.3, 5 and 6, T-2266.4 to 8, the other steps of T-2263: not in the brief.

## The PC afterwards

v0.24.533's released files, updater, config (117 files) and saves (96) byte-equal to the start; my slot 1 gone; window 2560x1664; game closed; Steam started again (sign-in not checked); locks free; `game-copy.py off` run. No firewall question seen.
