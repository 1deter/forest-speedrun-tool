# PC tester-3, eleventh start, 2026-12-22 from 18:47 UTC

Game copy `C:\ForestCopies\3` (slot 5). Continues `pc-2026-12-22-tester3i` (31143d053). Input through the bridge. Stopped at the session's context cap.

## 1. The finish hitch at a88d7165: FAIL, a collection at 7 of 9 finishes
Spot `t28 flat`, four woken cannibals, god mode, 60 fps cap, runs ended by walking into the finish. Seconds since the RESTART note; the long frame is the one after the collection was counted.

| Run (order) | Collections during the run | At the finish | Longest frame at the finish |
|---|---|---|---|
| 22.0 s (1) | none | 23.69 | 131 ms |
| 31.0 s (2) | none | 32.35 | 144 ms |
| 40.1 s (3) | 26.43 | none | under 24 ms |
| 22.1 s (4) | none | 23.38 | 147 ms |
| 31.1 s (5) | 16.28 | 32.37 | 144 ms |
| 40.1 s (6) | 6.01 | 41.53 | 290 ms |
| 23.2 s (7) | 6.01 | 24.63 | 229 ms |
| 30.5 s (8) | none | 32.47 | 232 ms |
| 40.1 s (9) | 37.22 | none | 53 ms |

Two or three copies of the game ran on the PC all the time, so the milliseconds are rough. The collections in the run come at no fixed time after the restart; those at the finish follow it at every length.

## 2. The same at 9b5b2790 alone: FAIL too, 6 of 9 finishes
Same spot, script and lengths, a fresh start of the game.

| Run (order) | Collections during the run | At the finish | Longest frame at the finish |
|---|---|---|---|
| 27.4 s (2) | none | 32.48 | 251 ms |
| 40.1 s (3) | none | none | 35 ms (44 ms a second later) |
| 22.1 s (4) | none | 23.41 | 171 ms |
| 31.1 s (5) | none | none | 42 ms |
| 40.1 s (6) | 16.99 | 41.43 | 193 ms |
| 22.1 s (7) | none | none | 40 ms |
| 31.1 s (8) | 12.21 | 32.45 | 226 ms |
| 40.0 s (9) | none | 41.46 | 235 ms |
| 22.1 s (10) | none | 23.53 | 243 ms |

Run 1 did not finish within the script's time and is left out; why was not looked at.
- So the hitch is already in 9b5b2790. It was not measured here on v0.24.490, where tester 2 saw 24 to 33 ms without a collection in four runs, and 147 ms in the very first.
- No call to `GC.Collect` in our own source (searched at a88d7165). At a finish the heap was often no larger than at moments without a collection (295 MB at the first, up to 370 MB later without one). That would fit one large block being asked for at the finish that has no free place, but it is a guess: nobody has measured what is allocated there.

## Not done, in this order
1. **PR 142 at df88c7e2, steps 16 to 23:** nothing run in game. The build is on the copy. The probe class `Pv` (`probes.cs.txt`, already in `x3\rprobe\R.cs`) compiled against a88d7165 before its last small change and against 9b5b2790 after it, never called in game:
   - 16: `Pv Wheel -1` / `1` (the view's own wheel call, not a real wheel), `Pv St` (view, distance, angles, head drawn).
   - 17: `Pv Clothes`, `Wear <ids>`, `Do GotBloody -`, `Do GotMud -`, `Do GotClean -`, `Do SetCold true`, `Do AddArmorVisible LizardSkin`, `Do HitArmor 100`; `Look false|true <file> <tag>` lists every drawn part of the player or the copy by mesh, material and wounds, to compare at the same run time.
   - 18, 19: `On <file>` / `Off` logs blood, frost, grey, water and lean as the main camera draws, live and in the replay; `Do Explosion 5`, health by `set`. A lake is not picked: `t28 swim` (330, 1400) may be the sea.
   - 22: `Cache` (piece ids), `Stick <id> <n> <from>` puts pieces on the held weapon by the game's own `SpawnMirrored`, `Bare` takes them off, `Held false|true` lists them.
   - 21, 23: `Lit`, `Parts true <item id>`.
2. **WATCH in the first-move wait**, a88d7165: `ww.py 10`; needs a run of `x1 meadow` kept as `x3\runs\ww.run` first (`recx.rec("ww", ...)`). Never run.
3. **The lit lighter after a Full load**, a88d7165: `full.py` with the `Lt` probe, as `pc-2026-12-22-tester3f/run.md` says under 5.
4. From `pc-2026-12-22-tester3i/run.md`: the cape lamp, the pickup counts.

## State and how to go on
Copy 3's game closed (other games were running), lock game-3 free, the copy's config and `my-segments.txt` put back, no token or speedrun.com key line in the config, `runner.txt` unchanged (15:27 UTC), shared window size 1920x1080 as found. The save slot was not saved to. This checkout (`vibrant-chatelet-5f48a0`) no longer aimed at the copy.
1. `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3; no deploy needed for item 1.
2. `x3\keep\x6-segments.txt` (x5 plus `t28 flat`) over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `vibrant-chatelet-5f48a0` with your worktree's name, 528 with 529 in `*.py` and `x3\out\n.txt`, then `up.py`.
4. `swap.py <commit>` closes copy 3's game and puts a kept build in: `x3\dll` has a88d7165, 9b5b2790 and df88c7e2 (Dev builds).
5. The `forest` MCP tools of this session drove the **Steam install**, not copy 3 (I only read `status`). Use `b.py` and the scripts.
