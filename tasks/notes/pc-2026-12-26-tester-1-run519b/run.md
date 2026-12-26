# The gate of v0.24.519, second part (T-2127 session 1), commit 79dee1112. "tester-1", 2026-12-26 from 04:20 UTC

Dev build of 79dee1112 (calls itself v0.24.518), both files, main install, slot 5 of saves folder 0 (ANONYMOUS), 1920x1080, uploads off, `RecordActors` on, `alone` held, no other game running, Steam closed.

## T-2604.md step 1, `90 --alone --only rows`, as written (it puts up the whole base too)

First start, two runs: **FAIL, 5 readings over 0.5 ms, in 4 of 8 stretches of rowing**; steering, resting, taking the oar and letting go have none. All lines: `rows-1.txt`.

    run 1, rowing 4: 162 readings, 0.050 ms each, worst 1.127 ms, 1 over 0.5 ms (1.127 nothing new, tick 1339)
    run 2, rowing 1: 163 readings, 0.052 ms each, worst 0.508 ms, 1 over 0.5 ms (0.508 nothing new, tick 1843)
    run 2, rowing 2: 162 readings, 0.065 ms each, worst 2.197 ms, 2 over 0.5 ms (1.439 nothing new, tick 2216; 2.197 nothing new, tick 2239)
    run 2, rowing 3: 163 readings, 0.053 ms each, worst 1.013 ms, 1 over 0.5 ms (1.013 nothing new, tick 2548)

Every bracket says `nothing new`; **no line has a `new foam` part**. So late foam is not the cause of these five.
