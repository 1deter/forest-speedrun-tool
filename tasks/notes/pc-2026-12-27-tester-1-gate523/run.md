# The gate of v0.24.523, commit b1d6689c3 (T-2138.md session 1). "tester-1", 2026-12-27 from 19:41 UTC

Dev build of b1d6689c3 (calls itself v0.24.522), both files, main install, slot 5 of saves folder 0 (each round checked the folder at the title), exe starts with Steam closed, `alone` held.
Test settings first: sends off, key and tokens empty, site address dead. Whole lines: `replay-start-lines.txt`. The script for what no round has: `tools/99_gate523.py` (copy into `tests/rounds/`).

| Step | State |
|---|---|
| T-2616 1, `Wake notes:` | **PASS**: 43 kinds, 44 hooks, 26 ms |
| T-2616 2, `WakeNotes Check` | **PASS**, "43 of 43 same" every time: in the world, during four replays, after a Full load, in a cave, a building put up, one broken |
| T-2616 3, large base (round 37 step 2, twice in one start) | **PASS**: 285, 226, 229; 239, 231, 218 ms (v0.24.522: 400 to 536) |
| T-2616 6, menu and blueprint in the replay | **PASS** by eye against the run: Quick load start, the same at 1920x1080, Full load start, and after a WATCH ended by a real ESC during its Full load. The late-copy line `made as the replay begins` never came |
| T-2616 7, Quick load | **PASS** for a sled (18.7 m away, back to 0.0), a raft (set 10.8 m away by the bridge, back to 0.0), and round 9 steps 1, 1i, 2 (sapling, bush, tape, cave panels). **NOT CHECKED**: loose sticks, birds, animals, pooled stalagmites. A placed crate: see below |
| T-2616 8, load times | **PASS**, table below |
| T-2616 5 and 9, the Mesh exception | **PASS**: no exception and no `Way-finding:` line in the logs looked at. Own shelter 21 parts before, 0 in the replay, 21 after. A cannibal called behind it came past it to the player; sampled each 0.4 s, so the exact way round is not proved |
| Round 32 `--alone --only 2` | **PASS**: 279, then 124 to 134 ms |
| Round 36 `--alone --only 5m` | **FAIL twice**: 5mb 406 and 328 ms, limit 300. See below |
| T-2136, exe start with Steam closed | **PASS**: `SteamAPI_Init() failed` in the log, no report line, nothing in `problems/held`, no entry for it in the ledger, while other errors were counted there as usual (`HeldProblemsOffered = false`) |
| T-2137 | **PASS**: without `--main` refused; with `--main` and SpeedrunSend on refused. Both exit 2, the installed files unchanged, no game started |

## The click's frame

Largest `HUD and pause menu, before the load`: 225 ms of a 241 ms frame, at the first WATCH of a start, with a memory clean-up. Later 70 to 99 ms. The longest frame that holds it is 241 ms; in the second play's first WATCH it is in none of the three named, the third being 173 ms.

## Round 36: not shorter than v0.24.522

v0.24.522 played the same way tonight gave **344 ms**, so 328 and 406 are the same within the spread; the 406 has a memory clean-up in the arms' copy (139 ms, else 34).
This run has no start state: everything falls into the one frame in which the camera goes on. Largest parts in the 328: enemies and animals 95, arms 34, HUD cards 33, dial and sky 29, buildings 23, not timed 71. Far views fell from 33 to 3.
5ma fails too: recording costs 0.23 and 0.24 ms a frame (want about 0.1); v0.24.522 tonight 0.33. Not new.

## Load times

| | This build | v0.24.522, same evening |
|---|---|---|
| Quick load, whole command, s | 0.53 0.47 0.50 / 0.56 0.47 0.47 | 0.68 0.57 0.57 |
| Full load, s | 6.14 6.47 6.27 / 6.19 6.25 6.26 | 6.03 6.24 6.24 |
| First load of the save, s | 11.1 11.4 | 11.3 11.1 |

## A broken crate stays broken after a Quick load: not new

A crate placed in Cave 9, broken by the game's own call, was not back after a Quick load (3, 2, 2). v0.24.522 does the same (1, 0, 0). By its comments `BreakableKeeper` covers the pool's stalagmites only. The player was put there by the bridge, not through a cave door.

## Round 37's 2c on the second play: [3, 3] again, and what differs

First play [0, 0]. In the second, the **run's** list holds the fire twice: under `FireBuilt(Clone)` and once more under `ForestOverlay_ReplayBuildings`, our own root for replay buildings, at the same place. The replay's list has it once. So the replay is not short of a fire: the run's list has an extra one that carries our root's name.
Whether that extra one is really drawn during the run, and why it is there, was not looked into; after the round `find` saw no such object. Lines (the same three under `unlit:` and `lit:`); the four lists are in `2c-second-play/`:

```
unlit: 3 missing (default x2, FireBuild_LOD2)
  FireBuild_LOD2, 4836 vertices, under ForestOverlay_ReplayBuildings at 635.98 99.24 -741.11; all of it: run ['ForestOverlay_ReplayBuildings at 635.98 99.24 -741.11'], replay []
  default, 4117 vertices, under ForestOverlay_ReplayBuildings at 635.97 99.14 -741.17; all of it: run ['FireBuilt(Clone) at 635.97 99.14 -741.17', 'ForestOverlay_ReplayBuildings at 635.97 99.14 -741.17'], replay ['ForestOverlay_Building at 635.97 99.14 -741.17']
  default, 9994 vertices, under ForestOverlay_ReplayBuildings at 636.03 99.10 -741.27; all of it: run ['FireBuilt(Clone) at 636.03 99.10 -741.26', 'ForestOverlay_ReplayBuildings at 636.03 99.10 -741.27'], replay ['ForestOverlay_Building at 636.03 99.10 -741.26']
```

## Not played

`37 --alone --only 3 4`; session 2. Round 32's and round 36's logs were read only for what stands here.

## The PC afterwards

v0.24.522's released files, updater and denis's own config byte-equal to the start; saves equal; `runner.txt` lists the live site's line only; game closed, locks free, Steam started again. My copy of the config is deleted. All sends were off in every start.
**Window size 2560x1664, windowed**, read through WMI after the last game closed: the rounds put it back, also after steps at 1920x1080. No `could not be kept` line.
