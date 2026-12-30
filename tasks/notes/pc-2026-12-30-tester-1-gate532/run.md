# v0.24.532's gate, session 1, begun. "tester-1", 2026-12-30, 18:02 to 18:17 UTC

Build: 283763a79, its Dev build, main install, exe start with Steam closed, slot list ANONYMOUS seen. Stopped at the session's context cap (250k), not by a fault. **No finding that holds the release so far; session 1 is not finished.**

| Step (T-2164.md, session 1) | State |
|---|---|
| 1. Start, first load, Quick loads, Full load | **PASS**: 158 to 167 ms `in place` in 14 Quick loads (5 before the Full load, 9 after), Full load 15.2 s; no new warning, no error |
| 1. WATCH and ESC | **PASS** on two spots, by the bridge (real F9 and ESC were v0.24.531's smoke) |
| T-2262, 1 | **PASS**: real `E` held 1.3 s took one; `wm|pickup|112|gone Twinberries_02|12.333|828.113|97.711|-706.556` |
| T-2262, 2 (all three standing) | **PASS**: after the take 02's renderer is off, 01 and 03 on; its mouth gone, theirs there; a jump back brings it again |
| T-2262, 3 (02 already taken in the watcher's world, he stands beside it) | **PASS**: before the take all three drawn, after it 02 alone off; after ESC his own world as before (02 gone, 01 and 03 there) (`one-berry-live-replay.jpg`: run, step 2, step 3; before above, after below) |
| T-2262, 4 (all three in one run) | **NOT FINISHED**: 02 was already missing at the run's start (my order), 03 taken and right in the replay; 01 was not taken in 5 tries from the east. Needs another side |
| T-2262, 5 | **PASS** for marigold, soda (plane) and dynamite (cave): drawn before, renderer off after, pictures as live (`others-live-replay.jpg`: run, replay before; run, replay after) |
| T-2262, 5, rock | not decided: the bag was full, the game put the rock back down; the replay shows the same. Remove rocks first |
| T-2262, 5, meds | not taken by `E` in 5 tries, stands in the replay too, as it should |
| T-2262, 5, stick, mushroom | **NOT PLAYED**: slot 5's save shows none of either within 110 m of 13 places tried |
| T-2262, 6 and 7 | **NOT PLAYED** |
| T-2805 (step 3) | **NOT PLAYED** |
| The recorder's cost with the crafting page (step 4) | **NOT PLAYED** |

`Replay world: the run changed 1 pickup(s), 0 bush(es), 0 tree(s); 0 found here now (0 pickup(s) by their scene object), 0 trunk(s) fall. Not here yet: pickup 112 at (828.1, 97.7, -706.6)`
`window size: the author's window size is kept: 2560x1664`
`window size: the author's window size is 2560x1664, put back; it was 1920x1080`

## Seen beside it, not judged

- The dynamite's cave: the run's own picture is black but for the key pictures, the replay shows the crate and the walls lit. He was put there by `tp`, not walked in. Not looked at on v0.24.531.
- The second run took five or six things; its start line says 20 pickups changed, among them places he never was near (140 at (-130.2, 17.5, 381.3), 208 at (873.5, 10.2, 804.8)). Its `wm|` lines were not read: the file is packed (`.run.fpk`) soon after the run; read it at once. Copy: `C:/ForestCopies/t114/kept-run`.
- The bush's leaves lie a little differently in the replay than live, in steps 2 and 3 alike.
- `Pickup gone, inventory unchanged: twinberry` 6 times: berries are eaten, as in the last gate.

## How to go on

`tools/`: `start.sh` (deploys this checkout's Dev build, starts, stops at the slot list: look at `pics/slots.jpg`), `ok.sh`, then pieces through `do.sh`: `box-1` (helpers, loads), `box-2` to `box-6` (berries; `box-4` is steps 2 and 3's reads, `box-5` and `box-6` the final ones), `many.txt`, `many-watch.txt`. Paths: `C:/ForestCopies/t114/h`; the worktree stands in `env.sh`. Test settings by `C:/ForestCopies/t114/tools/prep.py` from the checkout's root, before the start; make a new copy of config, saves, plugins and patchers first.

## The PC afterwards

v0.24.531's released files (sums right) and its updater in; denis's config (117 files) and saves (48) byte-equal to the start, my slot 1 of folder 0 gone; window size 2560x1664; game closed, Steam started through explorer.exe, locks free. `runner.txt` lists the live site's line only. Nothing sent to speedrun.com or the live site. No firewall question came up.
