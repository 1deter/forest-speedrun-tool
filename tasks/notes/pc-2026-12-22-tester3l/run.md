# PC tester-3, thirteenth start, 2026-12-22 from 19:23 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev builds, 60 fps cap, two other games running on the PC. Continues `pc-2026-12-22-tester3k` (01ea85faf).

## The freeze at the finish
Spot `t28 flat`, four cannibals spawned per run (those of earlier runs stay in the world), seven kept runs before the first finish, a fresh start of the game per build, `gc.py` with 17, 26, 35 three times. "dropped 1" in the log at all 18 finishes. Longest frame at the finish in ms; bold = a collection fell on it.

| Round | v0.24.490: 22 / 31 / 40 s | 45c5a6e9: 22 / 31 / 40 s |
|---|---|---|
| 1 | 30.5 / 43.5 / 38.9 | 37.5 / 25.9 / under 24 |
| 2 | 28.5 / 32.4 / 41.5 | under 24 / 25.2 / under 24 |
| 3 | **185.6** / **309.2** / **213.0** | under 24 / 25.6 / 29.3 |

A trial round on v0.24.490 with nothing dropped: 16.6 / 31.6 / **147.3**. Every collection and frame over 24 ms: `gc-v0.24.490.txt` (starts with an aborted run and the trial round `v1`, then `w1` to `w3`), `gc-45c5a6e9.txt` (`n1` to `n3`).
Collections in the middle of a run stay: 132 ms at 27.6 s of a 40 s run at 45c5a6e9, 138 ms at 9.5 s at v0.24.490.

## PR 152 (T-1295) at 45c5a6e9: PASS, steps 1 to 7
Real F9 and ESC keys (`f9.py`, `key.py`). Cave run: walls in after 0.5 s, 73 pieces. Step 4: the key set through the binding, a real J pressed; the KEYS page not clicked. Step 5: width set by value (300, 360), HIDE on a second row. Step 6: WATCH called through the bridge 0.25 s after the finish; the control run without it restarts by itself. Step 7: no cap, F9 does nothing.

## PR 142 at 45c5a6e9, by night (clock 165)
| Step | Result |
|---|---|
| 21 (`lighter.jpg`) | PASS. Run with empty hands: with my own lighter lit and a bomb in the hand no light within 15 m in the replay, 17.4 mean brightness against 18.0 with empty hands (15.8 / 16.2 in third person). A run with a lighter still shows the runner's |
| 23 (`glow.jpg`) | **FAIL for the bomb's glow**, the lighter PASS. Lighter 0.2465 at every reading. Bomb light intensity 0.8 always, but its `range` differs at the same run time: 6 and 3 at 7.0 s, 0 and 9 at 6.0 s. While paused it holds still. On the live bomb the `Point light` carries `Light`, `FlickerRedLight`, `QuickSelectViewClearOut`; the live range was read as 0, 5, 7 and 9. Likely `FlickerRedLight` sets the range and the replay keeps whatever value the copy was made with; its code was not read |

The dressed copy on 45c5a6e9 is without PR 142's later skin and dive lamp commits (409e57a13).

## WATCH in the first-move wait at 45c5a6e9
`ww.py 5`: 5 of 5 play, no exception, time scale 0 back after ESC. Five more owed, and not tried with other spots. The pictures `ww0`, `ww4` were not looked at.

**The ArgumentOutOfRangeException came once in this session, but not there:** 19:45:31, a second or two after a WATCH ended (`Rep Stop` at the spot x1 meadow, no first-move wait), right after "Savestate after restoring start state of 'x1 meadow' in place", with 12 live enemies switched back on. `List<GameObject>.get_Item`, no game class in the plugin's log; no fuller stack found: no `output_log.txt` in the copy's folder. Copy of the whole log: `C:\ForestCopies\x3\out\log_45c5.txt`; held report `20261222_194531_000_532fedd0fc831831.zip`. Seen by us once before (14:37:55 the same day). About ten other WATCHes in this session ended without it.

## Not done, in this order
1. `ww.py` five more, looking at the pictures.
2. The lit lighter after a Full load: `full.py` with the `Lt` probe (`pc-2026-12-22-tester3f/run.md`, 5). In `full.py` the spot gets `restore = load`.
3. PR 145 step 12: `s12.py rec`, then `s12.py watch` (written, parses, never run). No door in it.
4. Step 23 again once the bomb's glow is fixed: `s23.py 23`.

## State and how to go on
Copy 3's game closed, lock game-3 free, config and `my-segments.txt` put back, no token or speedrun.com key value in the config, `runner.txt` unchanged, shared window size put back to 1920x1080 as found (other testers' games were running). The save slot was not saved to. 45c5a6e9 is on the copy.
1. `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3.
2. `x3\keep\x8-segments.txt` (x7 plus `x8 cp`, a spot with a checkpoint) over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `gallant-cray-39322a` with your worktree's name, 535 with 536 in `*.py`, `x3\out\n.txt` too, then `up.py`.
4. `x3\dll` has v0.24.490 and 45c5a6e9 (Dev builds); `swap.py <commit>` closes the game and puts one in, `swap.py -` only closes.
5. New runs in `x3\runs`: `dk.run.fpk` (night, empty hands), `bl.run` (night, bomb and lighter), `ww.run`. `recx.py` now picks the new run by its name: a trimmed or packed old run could be newer by date.
6. During the first-move wait the game stands still, so nothing can be equipped: walk first.
