# PC tester "tester-1", 2026-12-24 from 04:55 UTC: T-1712-control states 1 and 3

Main install, Dev build of 927605e42 (v0.24.502), 1920x1080, saves folder 0, sends off, key and token empty. Cave 5 door on foot, forward held from before *Take*,
G / M / S in turn, 5 entries each. Seconds from the frame of *Take*, median (range). State 2 is `pc-2026-12-24-tester-1cy/run.md`.

| State | Setting | Control back | The run timer over it | Freezes of 50 ms or more |
|---|---|---|---|---|
| 1 new game, no save loaded (`maximumDeltaTime` 0.3333) | G, the game's own two clean-ups | 6.100 (6.080 to 6.105) | the same | two of 358 to 369 ms |
| | M, as shipped | 6.069 (6.066 to 6.072) | the same (to 6.073) | one of 359 to 374 ms |
| | S, no clean-up | 6.036 (6.030 to 6.037) | the same | none |
| 2 a save loaded once (9) | G | 6.032 (6.029 to 6.036) | the same | two of 355 to 366 ms |
| | M | 6.034 (6.030 to 6.045) | the same | one of 355 to 361 ms |
| | S | 6.035 (6.031 to 6.044) | the same | none |
| 3 leaked, 9 full loads (9) | G | 6.035 (6.030 to 6.045) | the same | two of 1469 to 1520 ms |
| | M | 6.039 (6.031 to 6.043) | the same | one of 1463 to 1473 ms |
| | S | 6.037 (6.032 to 6.038) | the same | none |

- **State 1: a real difference, the ranges do not overlap.** M is 0.031 s earlier than G, S 0.064 s. Game time over the same frames is alike in all three (medians 6.033, 6.039, 6.036):
  a freeze of about 0.36 s counts as 0.333 s of game time, the rest is added to the entry.
- **States 2 and 3: no difference**, the ranges overlap. The animation takes in the whole freeze, also at 1.5 s: the second one ends about 4.6 s after *Take*, before the entry does.
- **The leak is the one denis means**: with the three `[Fixes]` off a freeze went from 0.36 s (no reload) to 1.05 s after 5 full loads and 1.5 s after 9; private memory 2663 to about 3990 MB.
- **From these numbers, not measured**: in state 3 the freezes would reach past the entry's end at about 2.2 s each for G, about 4.4 s for M.
- **A door walked through: left out.** The notes name none. The game's 23 cave triggers are 8 doors with *Take*, the rest rope, ledge and swim holes and the sinkhole.
- The logged seconds after *Take* are 7 (state 1) and 8 (state 3) instead of 8.5; nothing before the release changed.
- One `ArgumentOutOfRangeException` (a list of GameObjects) in the first entry of some rounds in state 3, before the 15; none in the 15.

`tools/cr.py` (one entry a row), `lk3.py` (full loads), `sm.py` (this table).

# Item 9 of T-2094.md, v0.24.503 (Dev build of 947312b0a), alone on the PC

- **T-1588 32 PASS.** Ten lit fires and the base: worst reading 0.484 ms in the first 3 s (624ae72d1 today, session before: 0.486). One reading of 0.506 ms on the way to the cabin.
- **T-1588 35 PASS.** The cabin breaks: 0.192 ms a reading, worst 0.403 (old 0.223, 0.704); the minute after: 0.179 to 0.185 ms (old 0.177 to 0.212).
- **T-1588 38 PASS.** Four repairs: none over 0.5 ms from the repair to 2.5 s after it (worst 0.363). One of 0.501 ms in the second before the first repair. In the extra check below one reading of 1.821 ms over the
  whole run (v0.24.502: none, worst 0.286); its moment is not known.
- **T-2151 10: frame time PASS, WATCH not met by the letter.** Ten steaks on two racks, 12 windows of 5 s a build, both from a fresh start:

| | v0.24.502 | v0.24.503 |
|---|---|---|
| Replay, median frame | 2.636 ms (2.563 to 2.850) | 2.680 ms (2.643 to 2.742) |
| Live play beside it | 2.524 ms | 2.624 ms |
| Replay less live | 0.112 ms | 0.057 ms |
| Longest frame at WATCH | 197, 198, 200, 295 ms | 225, 226, 335, 392 ms |
| Longest frame at ESC | 32 to 33 ms | 34 to 35 ms |

  About 27 ms more at WATCH (the lower values), 1.5 ms at ESC; the three scene searches fit that, not split into parts. Each build has now and then about 100 ms or more on top.
  In a process used for longer (three loads before) v0.24.503 had 328 to 497 ms at WATCH.
- **T-1670 short step 6.** The first WATCH after a load, run with OPTIONS open in it: longest frame 238 ms (538 in the process used longer; v0.24.502: 218; 705 before). As the menu first shows:
  no frame over 9 ms in the first process (v0.24.502: 9 and 18).
- **I-1171, not new** (v0.24.502 does it too): a cabin repaired four times, then the end of the run or the replay: one `ArgumentNullException` from a `Dictionary<Mesh, Vector3[]>` lookup. The plugin has no such
  dictionary; the lines beside it are the game's pathfinding update, so probably its mesh scan met a destroyed mesh. The stack is cut in the log. `tools/rx.py` makes it. No harm seen.

Restored: v0.24.502's release files, config, runner.txt and saves equal to the backup, borrowed save out, window 2560x1664 in the real registry view.
Not started: `T-2010.md` (waits for the coordinator's yes). To set up again: `r\sw.sh <d502|d503>` in this session's scratchpad (765247320262) closes, deploys, sets the test config and starts.

# T-2010 probe: prepared, NOT started (this session reached its 250k context cap)

The game was not started for it; the install is as under "Restored" above, the game lock is free again. No answer about step 3 yet: no step was run. Coordinator's order: all but step 3, on the install with
v0.24.503's Dev build, tester-2 on the copy at the same time, game lock held, input lock for real mouse and keys; a save that turns out different: say so at once.

- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\765247320262\scratchpad\r`. Copy it without `bak` and `src503`, replace `765247320262` and `infallible-kapitsa-51a5d6` in the scripts, take your own `bak`
  (config, plugins, patchers, saves, runner.txt, steam_appid.txt), build the two bridge tools in a new worktree.
- **Built, no errors**: `zt\out\Zt1.dll` (against v0.24.503's DLLs, `t\dll\d503`). Not loaded yet, so `Arm` is unproven.
- Start: `python scripts/loop.py lock take game --by <name>`; `steam.exe -shutdown`; `slot1-out` as `0\SinglePlayer\Slot1`; `bash sw.sh d503` (it calls `m.py close` first, starts, prints `TheForest/0/`
  when the saves folder is 0); `t/tools/load.py 1`. The test config is put in place by `sw.sh`.
- Load a probe DLL: the three bridge lines in `cr.py` `load()`. The others are in `mp\zs`, `mp\zp`, `mp\zq`, `mp\zr` (`out`), `Zs1.Left`, `Zp1.Snap`, `Zp1.Go`.
- Step 1: `call static:Zt1 Toggles <file>`. Step 2: `t/tools/zf.py rec`, then `see` (it imports `z5`, `zl`); `ot.py` needs the run `20261224_014811_24.968.run.fpk`, still in
  `...\s\558762254940\scratchpad\keep501b\zz7\` (spot zz7, `zl.spots()`), to be put into the test config's `runs\zz7`.
- Steps 4 and 5 need a new rainy run and a base by the far end; nothing prepared. `scripts/save-diff.py` is in the repo.
- At the end: `python restore.py` (lists), `python restore.py go`, the borrowed `Slot1` out, then `launch_out.py steam` from the terminal panel.
