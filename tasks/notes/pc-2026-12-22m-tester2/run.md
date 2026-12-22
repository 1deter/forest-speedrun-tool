# PC tester-2, 2026-12-22 04:16 UTC on: PR 117

Game copy 2 (C:\ForestCopies\2), Slot 4, bridge and a probe DLL only, no plugin code changed.
Follows `pc-2026-12-22l-tester2`. Build: PR 117 at 5dd01b54 (main was in it), Dev.
Runs watched were recorded ones, some moved in the file (`shift.py`): the same recorded movement at a place with light, sky or sea.
The building runs are written by hand (`mkb.py`): real kinds, places I chose. Not a run somebody built.

## Faults
1. **See-through against the sky: the body is gone.** At opacity 50, and at 90, everything above the horizon by day is
   invisible (head, chest, backpack, spear); below it, over sea and ground, it shows. 100 is right. (`sky.jpg`: 100 chase, 50 chase,
   100 top, 50 top, 90 top.) Buildings at 50 do the same. The camera is HDR (deferred); likely, not proved: the sky is brighter than white, so a
   part of it left through the blend is still white.
2. **See-through loses the hair and beard**: the head looks shaved (`opacity-50.jpg`). The game's hair is a cutout (`Lux/Human/Hair Deferred`,
   `_Cutoff` 0.239, texture mean alpha 0.26); `Transparent/Diffuse` multiplies that alpha by the opacity. In a live run the ghost goes
   through the same look between 6 m and 2.5 m.
3. **The copy keeps a tilt of the live body.** WATCH pressed as cannibals had just hit the player: the whole replay lay about 45 degrees to the side
   (`tilt.jpg`). `Body.localEulerAngles` was (37.8, 16.8, 328.9); the live body's is 0 standing and swimming.
   `ArmsReplica.Place` sets only the holder. After a knock-out `_hangingRope` hung under the ghost's feet too (`climb.jpg`).
4. **Seen, may be older than this PR:** the runner can be attacked and knocked out while a replay plays (black picture 2.7-4.0 s, then they woke in a cave).
5. **The Views preview is very dark** (`preview.jpg`): in TOP the person is barely visible on the black, in CHASE the legs are near black. For the author's eye.

## The steps
| Step | Result |
|---|---|
| 1 chase by day | PASS: own materials, backpack, held spear, standing, running, jumping (`climb.jpg`, `build.jpg`). Crouch not picked out |
| 2 first person | no head or hair in the two frames looked at; the V key not pressed (view set by a call) |
| 3 opacity | FAIL, faults 1 and 2. No far arm through the chest seen. In a cave at 50: NOT CHECKED |
| 4 cave with a torch or flare | the person in Cave 6 is as dark as the cave, OK; with a lit torch NOT CHECKED |
| 5 live run | PASS: no ghost at the start, whole from about 6 m, own shadow (`live.jpg`). Hitches and its torch NOT CHECKED |
| 6 no animation | PASS: walks and runs by its path |
| 7, 12 Views preview | drawn: MARKER, FIGURE, opacity 50, Buildings off, chase / first person / top, real cabin, blue shelter. Fresh title: grey stand-in and grey house; at the title after a game: the real person and cabin stay. Fault 5. FREE NOT CHECKED |
| 8, 13 loads | quick load, full load, exit to title during a replay with buildings: one body and one building root after a load, none at the title, no plugin error. Death and F9 NOT CHECKED |
| 9 TOP, FREE | TOP PASS, FREE NOT CHECKED |
| 10 buildings | PASS with written runs: blueprint, then the real model; seeks 5 / 2 / 0.5 / 6 s right; 0 of 6,035 parts moved in 6 s; no script, collider or body on them; WallEx keeps its box. 119 kinds: 106 models, 13 boxes. A run somebody really built: NOT CHECKED |
| 11 live run beside them | PASS: all blueprints, made before the run (3.6 ms, all reused). 13 copies 8.0 ms, 93 copies 45.7 ms, with another game running |
| 14 | speed 1 in 51,307 frames (22l); swing and equip NOT CHECKED |

At the exit to the title Unity logged `NullReferenceException ... cutSceneAxeSetup.OnDisable` and 3 FMOD unload errors. Whether it does so without a replay: NOT CHECKED.

## e2e
All but runmode: 6/6 passed (launch, restart, timed, restores, tabs, inventory_fps); slot, config and git status as before.

## Next, in this order (the coordinator's, 04:31 UTC)
1. **T-0977** on this build (still in the copy): the online run on the andromeda bridge spot by sxczurass, read only.
2. **PR 118 at bf9a9c3f**, two steps: WATCH a spot's replay in CHASE: no live body at the start; after Esc and after F7 body and arms back on the first
   frame (log `Replay camera: the runner's body hidden, n renderer(s).`). Spot with no comparison: the replay key in a timed run says
   "REPLAY NOT STARTED, a run is going, finish or abort it first".
3. **PR 120 at 421c4f85** (`claude/qa-code-fixes-1797912445`, T-0971): the 5 steps in the PR.
4. Reads without real input, else list for tester-1: T-0970 (WATCH, F2, Edit HUD: shot there and after ESC DONE, LogOutput.log; F2 alone in a replay;
   `tasks/notes/T-0970.md` on that branch), T-0978 (F2 in a replay, let it end: EscTrace, Cursor lines), T-1000 (blur after Edit HUD: which screen,
   what was open, EscTrace), T-1004 (each Timmy drawing id, `tasks/notes/T-0910.md`, T-0921, then `DrawingsNamed = true`).
5. The regular / skinny cannibal test (22l, step 8). 6. Enemies in replays: steps 3, 5, rest of 6. 7. T-0974. 8. T-1055. 9. PRs 103 + 108 and their e2e.

## Tools and state
- `C:\ForestCopies\t10\tools` (`mcp.py` has the checkout path at its top); probe `t10\rprobe\R.cs`, last number 32: `python ldr.py <n>` after each game start.
  - `slot.py 4` loads the slot; **`prep.py` right after it** (god mode, no enemies, day): cannibals reach the beach in a minute.
  - `shoot.py <n> <out> <width> <run|-> <t:View:opacity>...` = a montage; `sheet.py <n> <out> <run> <view> <opacity> <t>...` = the figure cropped at each time; `crop.py`.
  - Probe: `RD<n>Rep At <t> <view> <opacity>`, `Fig` (what the copy draws, to `out\fig.txt`), `Roots`, `BSnap` / `BDiff` (did a building move), `BLook`.
  - Flat, light, open place: the beach at x 1068-1138, z 0-20, ground 42.2. Body height is ground + 2.35.
  - Bridge: `select <spot>` before `go <spot>`, or no comparison is drawn. `shot <name>` is the picture command.
- `t10\runs`: the author's own runs copied from the Steam install (read only), `build.run`, `noanim.run`, `sky.run`, `water.run`, `climb.run`; `t10\out\all.run`.
- Left: game closed, copy unbound (`game-copy.py off`), lock free, PR 117's Dev build in the copy, spots, runs and savestates as found. Saves backup: `C:\ForestCopies\saves-backup-t9-start` (none made this time).
- The 250k context cap came at the end of this one PR: pictures cost most. Look at one small montage per question.
