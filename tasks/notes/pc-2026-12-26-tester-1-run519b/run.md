# The gate of v0.24.519, second part (T-2127 session 1), commit 79dee1112. "tester-1", 2026-12-26 from 04:20 UTC

Dev build of 79dee1112 (calls itself v0.24.518), both files, main install, slot 5 of saves folder 0 (ANONYMOUS), 1920x1080, uploads off, `RecordActors` on, `alone` held, no other game running, Steam closed.

## T-2604.md step 1, `90 --alone --only rows`, as written (it puts up the whole base too)

First start, two runs: **FAIL, 5 readings over 0.5 ms, in 4 of 8 stretches of rowing**; steering, resting, taking the oar and letting go have none. All lines: `rows-1.txt`.

    run 1, rowing 4: 162 readings, 0.050 ms each, worst 1.127 ms, 1 over 0.5 ms (1.127 nothing new, tick 1339)
    run 2, rowing 1: 163 readings, 0.052 ms each, worst 0.508 ms, 1 over 0.5 ms (0.508 nothing new, tick 1843)
    run 2, rowing 2: 162 readings, 0.065 ms each, worst 2.197 ms, 2 over 0.5 ms (1.439 nothing new, tick 2216; 2.197 nothing new, tick 2239)
    run 2, rowing 3: 163 readings, 0.053 ms each, worst 1.013 ms, 1 over 0.5 ms (1.013 nothing new, tick 2548)

Every bracket says `nothing new`; **no line has a `new foam` part**. So late foam is not the cause of these five.

Second start, two runs: **FAIL, 4 readings over 0.5 ms, in 2 of 8 stretches of rowing**, all in run 1. `rows-2.txt` (the bridge cuts the first line off after 184 characters).

    run 1, rowing 1: 161 readings, 0.054 ms each, worst 0.833 ms, 3 over 0.5 ms (0.833 nothing new, tick 347; 0.738 nothing new, tick 393; 0.795 nothing ne...
    run 1, rowing 4: 169 readings, 0.064 ms each, worst 1.295 ms, 1 over 0.5 ms (1.295 nothing new, tick 1255)

Again no `new foam` part in any line.

The same round on v0.24.518 (Dev build of the tag, the same slot, base and places), two starts, `rows-518-1.txt`, `rows-518-2.txt`: 229 meshes there, 235 here.

| Rowing, 5 s, 16 times each | v0.24.518 | 79dee1112 |
|---|---|---|
| Stretches with a reading over 0.5 ms | 1 | 6 |
| Readings over 0.5 ms | 1 (1.066) | 9 (0.508 to 2.197) |
| Usual reading | 0.035 to 0.043 ms | 0.039 to 0.065 ms |
| Outside rowing | 1 (0.641, taking the oar) | none |

So **new in this build in how often it happens; not quite absent before**. v0.24.518 names no cause in its lines. The cause is not known; that all nine say `nothing new` only rules out a new mesh or late foam in that reading.

T-2604.md steps 2 to 4 and T-2519.md steps 7 and 8 wait for the raft to be mended.

## The items without the raft (rounds 91 and 36; no `alone`; exceptions in round 36's log: 0)

| Item | State |
|---|---|
| T-2519.md 1, the sun by numbers | **PASS**. Walking on with the view still, the run's sun trailed its clock by 1.18, 2.61 and 4.30 at 4, 15 and 28 s; the replay's sun was the run's within 0.004 at all six paused jumps (4 15 28, then 28 4 15) |
| T-2519.md 2, by eye, at 15 and 28 s only | **PASS** by paused jumps, trees in view, the shadows lie alike (`sun-and-older-run.jpg`). Not after playing there without a jump, not at 4 s |
| T-2519.md 4, `36 --only 1 1s 2 3` | **PASS for the mannequin**: 0 meshes differ in 3e, three moments. The round: 26 pass, 0 FAIL, 4 NOT READ (below), 9 by hand, not played |
| T-2519.md 4 by hand, played by script | **PASS**: from 5 m to 11.7 m, 25.1 m, back to 11.9 m, 5 m, measured from the mannequin: 0 meshes differ at the five moments; paused jumps, and played up to both 12 m moments (`mannequin.jpg`) |
| T-2519.md 11, an older run | **PASS**: a run recorded today on v0.24.518's Dev build opens and plays, no warning of the replay |

- At 12 m the run drew the far look both on the way out and on the way back, and so did the replay. The game keeping the near look past its border did not come up, so that case is not shown.
- Round 36's NOT READ (1g, 1h, 1sg, 1sh) are the dock: nothing but leaves lay at its place before, and the script reads that as no list. The dock's own lists of step 1s, compared afterwards: 7 of 7 parts alike. Step 1's list of the run is overwritten by step 1s, so it can't be compared.
- The older runs of `C:/ForestCopies/gate514-spots` are refused: `REPLAY NOT STARTED, no finished run of e2e-g-st yet`. Why was not found, and v0.24.518 was not tried with them. So **a run from before v0.24.518 was not opened**.
- `tools/91_gate519.py` is the mended script: the sun in a lane on land, the mannequin's real place (about 4 m south of the one asked for), `make` (played on the older build with `--no-deploy`) and `old`. Its step `raft` has still never been run. `OLDER` points at `C:/ForestCopies/t86/old518`, which stays.

## Not played

T-2604.md 2 to 4 and T-2519.md 7 and 8 (the cost of base and raft, the foam, round 38): they wait for the raft. Sessions 2 and 3 of T-2127.md.

## The PC afterwards

Released v0.24.518 files, denis's own config, patchers and all saves byte-equal to the start; window size 2560x1664, BorderlessWindowed true; `runner.txt` lists the live site's line only; Steam runs; the game is closed, all locks free. Nothing was sent.
