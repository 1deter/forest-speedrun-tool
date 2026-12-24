# PC tester "tester-1", 2026-12-23 from 22:23 UTC: v0.24.499's timed spot, T-1710.md parts 1 and 3, RecordRunner

Main install, alone on the PC, sends off, key and token empty in the test config. "Next" = the Dev build of afd73c42e. RAM at 4800 (EXPO on), virus scanner's real-time protection on, 1920x1080, Steam closed the whole time. Follows `pc-2026-12-23-tester-1cm`. Stopped at the context cap.

**Verdicts: T-1710 PASS. T-1711 (the cave door fix, switch 20) PASS, two small map steps not tested. T-1712 (switch 30, off by default) passes its frame rows, its other steps are open. RecordRunner costs nothing measurable.**

## T-1627, release files of v0.24.499
PASS (`T1627-watch-esc.jpg`): `t28 crouch` with a log wall and a cross near it (built with the Dev build, saved in the test slot), 0.998 s and 4.965 s, WATCH to its end, ESC, health 100 and stamina 53 as before. "11 of the run's 11 building(s) with 247 mesh(es) made in 23 ms, 11 that stand here are not drawn meanwhile". No error line. **Not run:** the e2e smoke.

## T-1710.md part 1, the hitch every 2 s
Rounds of 40 s; "9@1.2" = 9 ms at second 1.2. Frames of 7 ms or more; 380-446 fps. The first two A rounds logged from 7 ms, all others from 4.5 ms.

| | rounds |
|---|---|
| A v0.24.499 | 9@1.2 35@2.4 9@13.2 10@15.2 38@39.2 / 9@1.0 9@5.0 11@35.0 / 9@1.9 9@9.9 |
| B, no log copy | none / none |
| C, no camera look | 9@1.8 / 9@2.0 |
| D next | none / none |
| E run file alone, attempt open, v0.24.499 | 9@0.3 9@2.3 / 38@0.4 8@1.4 7@3.4 36@11.2 |
| E next | 9@2.4 7@3.8 / none |
| F 20 s after a practice restart, v0.24.499 | 9@1.1 10@3.1 9@17.1 / 9@1.9 |
| F next | none / 11@2.5 |

- The 9-10 ms frames on v0.24.499 lie mostly whole multiples of 2 s apart; most copies stay under 7 ms, so the series has gaps. The log copy makes them (B against C).
- Next: no steady 1 s or 2 s series of 7 ms or more. Not explained: the single 35-38 ms frames, seen on v0.24.499 only.
- Kept log after quitting: all of `LogOutput.log` but the lines of the quit. **Not tested:** opening it in an editor while the game runs, the problem zip's content.

## RecordRunner, T-1079-in-game.md step 6 (next, run file alone, official new-game run, the same 55 s: walk, sprint, jump, crouch, swing, lighter, weapon changes)
| | mean ms | fps | longest frames, ms |
|---|---|---|---|
| on | 2.365 | 423 | 90, 39, 12, 12 |
| off | 2.291 | 436 | 89, 40, 12, 12 |
| on | 2.349 | 426 | 42, 12, 12, 11 |
| off | 2.398 | 417 | 93, 38, 34, 14 |

- Same within the noise. `ready to record this player, listed in` 12.2, 12.9, 13.2 ms, before the clock.
- `the run recorded 3046 look(s), 3763 animation key(s), 12 part(s) of the body, 1 screen change(s); reading them took 3 us a frame, 1.81 ms at the most, over 44310 frames` (105.380 s, 57,829 bytes)
- `the run recorded 1846 look(s), 3126 animation key(s), 12 part(s) of the body, 1 screen change(s); reading them took 4 us a frame, 2.28 ms at the most, over 27030 frames` (63.848 s, 43,684 bytes; off: 30,996 and 28,036 bytes for 64 s)
- The most is over 1 ms both times. No `not found` or `not recorded` line.
- The 55 s are shorter than the two minutes asked; looks by script, not by a real mouse. Steps 2, 5, 7, 8 not done. The run was made to end at the Cave 5 door by `end = event cave-enter` in the test's categories.txt (put back).

## T-1710.md part 3, Cave 5 door on foot
Test slot, map owned, 379 cave and 411 world cells set as seen by a probe (`M.cs`; 121 and 342 before). Watched 9 s after the door, not 14. Frames of 20 ms or more after the door:

| | in | out |
|---|---|---|
| a, 20 off, 30 off | 366 + 5 x 104, GC +5 / 363 365 + 5 x 106, GC +5 / 368 362 + 5 x 105, GC +5 | 35 + 4 x 107 + 37 39, GC +4 / 37 + 4 x 107, GC +4 / 35 + 4 x 106, GC +4 |
| b, 20 on, 30 off | 365 361 36, GC +0 / 369 366, GC +0 / 364 362 21, GC +0 | 37 41 / 42 / 35, GC +0 each |
| c, 20 on, 30 on | none / none / (from 10 ms) 14 13, GC +0 | 35 / 36 / (from 10 ms) 35 34, GC +0 |

- b in: the clean-up is mostly two frames next to each other, not one; a has the same two.
- c: two `skipped a cave entry's asset clean-up` lines an entry. What is left is one frame of about 35 ms on the way out.
- **The map looks the same** (`T1711-map-off-on.jpg`, left off, right on): all 441 colours equal 3 s after the door, both ways; the cells still come in over about a second (every cell part way at two to four looks 0.25 s apart); pictures of the map in the hand alike.
- Log at start: `Performance patch 'CaveMapFadeNoGarbage': on.`
- One exception in this session's log, 23:06:28, during the door trips: `NullReferenceException ... FMOD_AnimationEventHandler.playFMODEvent`. That is a script of the game; which switch was on then, and whether v0.24.499 has it too, was not looked at.
- **Not tested:** a cell never visited fades in (the five places tried were all known), a new game that finds the map, the hand on the map during the fade by eye, memory over five trips (private MB with c: 2778, then 2788 two trips later), c with an exit at once, a Quick load and a game save.

## Two facts asked for
- `TheForest\0\SinglePlayer\Slot1` was the borrowed test save (byte for byte `t44\keep\slot1-1ca`); the last tester-1 session removed it itself at 22:08.
- That session's commands hold nothing that closes games at about 22:12; its last game command was at 22:09. What ended tester-2's game is unknown.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\160515980672\scratchpad`: `t`, `t44`, `lay`, `restore.py`, `rel499`, `mp`; `t\dll\dev499` and `t\dll\next` (afd73c42e). Copy, replace that id and `inspiring-bhabha-221515`, take your own `bak`, run `scripts/build-mcp.py`.
- **Close Steam first (`steam.exe -shutdown`)**: every exe start then has build id 12345678 and reads folder `0` (read at three starts; the others loaded the test slot from there); and Steam cannot get stuck. Start it again at the end.
- `dep.sh next [run]`, `load.py 1`; in `mp`: `st.py <SpikeMs> [switch numbers to flip]`, `foot.py N`.
- A game save makes `__RESUME__prev` and `difficultyprev` too: remove them with the test slot.
- Left, in order: T-1710.md part 2; the open steps of part 3; T-1670.md's four live reads; the e2e smoke.
