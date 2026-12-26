# v0.24.518 tagged and played, then the gate of v0.24.519. "tester-1", 2026-12-26 from 03:15 UTC

## v0.24.518: tag and smoke T-2126: PASS

Tagged at 4b65ebf9f (its build green). Release run 51889251234 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2126 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.517, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.518)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.349 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke518-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.517, v0.24.518's spot start |

- The first look for the update, seconds after the release went out, said "up to date (v0.24.517)"; the next start offered it.
- After that first close Steam refused the next start (`AppError_16`) until Steam itself was restarted: it still counted two 1Password helper programs as part of the game.
- What `e2e.py --release` wrote on the released tasks was taken out again.

# The gate of v0.24.519, session 1 (T-2127, T-2519.md), commit d0f8bafc0: FAIL at step 10, not finished

Dev build of d0f8bafc0 (calls itself v0.24.518) against the Dev build of v0.24.518's tag (4b65ebf9f). Main install, Slot 1 of saves folder 0, 1920x1080, uploads off, `RecordActors` on, `alone` held, no other game running.

## Step 10, the cost: by the base as before, **rowing a raft costs more: FAIL, new in this build**

26 kinds of building on the shore round (720, -462), a raft at (720, -385) (`cost-places.jpg`). `SceneWatch.Spent`, ms: usual / worst (readings over 0.5 ms). Two runs in one start of each build.

| `90 --only cost` | v0.24.518 run 1 | run 2 | d0f8bafc0 run 1 | run 2 |
|---|---|---|---|---|
| Base, standing 15 s | 0.189 / 0.390 (0) | 0.183 / 0.347 (0) | 0.196 / 0.435 (0) | 0.198 / 0.364 (0) |
| Base, walking 15 s | 0.192 / 0.485 (0) | 0.186 / 0.357 (0) | 0.195 / 0.437 (0) | 0.202 / 0.367 (0) |
| Raft, standing 15 s | 0.122 / 0.210 (0) | 0.026 / 0.069 (0) | 0.121 / 0.242 (0) | 0.029 / 0.076 (0) |
| **Raft, rowing 12 s** | 0.041 / 0.250 (0) | 0.028 / 0.224 (0) | **0.052 / 0.824 (3)** | **0.040 / 1.097 (3)** |

The bases were not quite the same: 28 buildings, 2357 meshes on v0.24.518; 25 and 27 buildings, 2296 and 2337 meshes on d0f8bafc0.

Then the raft alone, no base built (`90 --only rows`): four turns of steering, 5 s of rowing, 3 s of rest, in two runs of one start.

| | v0.24.518 | d0f8bafc0 |
|---|---|---|
| Rowing, 5 s, 8 times | worst 0.222 to 0.305, **none over** | run 1: worst 0.242 to 0.322, none over. Run 2: **1.088 (3), 1.427 (2), 1.725 (2), 0.529 (1)** |
| Rest after it, 8 times | worst 0.228 to 0.248, none over | one of 8: **1.822 (1)** |
| Steering, taking the oar, letting go | worst 0.318, none over | worst 0.284, none over |

- So: 6 of the 10 rowing stretches on d0f8bafc0 have readings over 0.5 ms, none of 10 on v0.24.518. The usual reading while rowing is 0.01 to 0.03 ms higher in those.
- In the run without any reading over 0.5 ms the raft had just been built. Whether it is the time, the place it was rowed to or the second run was not looked into. The cause is not known.
- No exception in any of the runs' logs.
- The one `PROBLEM git status changed` is mine: I wrote a file in the checkout while the game ran.

## Not played (the session reached the 250k cap)

- T-2127.md session 1, items 2 to 6: the sun, the mannequin, the foam, a raft from before the run, an older run.
- T-2571 and T-2572 by eye: `45 --only 2`, `48 --only 2`.

**Prepared, never run:** `tools/91_gate519.py` with the steps `sun` (T-2519.md 1), `man` (4 by hand), `raft` (7 by eye, 8), `old` (two runs of v0.24.514's time from `C:/ForestCopies/gate514-spots`). Copy it into `tests/rounds/`, then `python scripts/play-round.py 91 --by tester-1`. Expect small script mistakes in it.
`tools/90_cost_raft_base.py` the same way, with `COST_PLOTS=<full path of tools/cost-plots.json>` set: `90 --alone --only cost`, `--only rows`; `--no-deploy` plays what is installed, for v0.24.518's build.
Rounds 36 (`--only 1 1s 2 3`) and 38 (`--only 3`) come first, from this commit.

## The PC afterwards

Released v0.24.518 files and denis's own config back, byte for byte; my copy of Slot 1 taken out, denis's own saves unchanged; `runner.txt` lists the live site's line only; window size 2560x1664, BorderlessWindowed true; Steam runs; my game is closed, all my locks free. Nothing was sent.
