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
