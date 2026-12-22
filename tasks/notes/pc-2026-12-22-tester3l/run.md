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
