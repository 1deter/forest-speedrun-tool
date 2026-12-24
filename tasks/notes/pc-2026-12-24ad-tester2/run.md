# The 1.0 test plan, tester 2 (copy 2), v0.24.510 (0bdc9f7b6, Dev build), 2026-12-24 from 20:01 UTC

Plan: `tasks/notes/final-test-plan.md` at 68589940a, rounds 5, 6, 8 to 14 (not 7, not the ALONE steps). Both files in, Slot 5, the slot list says ANONYMOUS, build id 12345678, sending off.
Scripts: `C:\ForestCopies\t81\tools`, the new ones in `tools/` here. Real keys (`rk*.py`) only under the `alone` lock with no second game up.

## Round 5. When the clock starts

Spots at (250, -693), start on the first input, the end 5, 12 or 25 m on.

1. **PASS.** The restart key put on E, real keys: W held (5), W + A + Shift held (3), Space held: the clock runs from the first frames of the movement, never a movement with the clock at 0. E alone, held 1 s: it waits, also after E is let go. By the bridge 5 more with W held and a tap in the wait: the clock is above 0 in the frame after the first movement or before it.
2. **PASS.** Auto-restart on, W let go 0.50 to 0.78 s after the press in steps of 12 ms (24 tries; the restart comes at about 0.65 s): each ends in the wait or with the clock running, and held through it the clock starts once.
   The same with the restart key, W let go 0 to 132 ms after it (12), and with a spawn under 2 m away (8). A checkpoint's restart: held, it goes on from 5.532; let go before, 20 ms or 100 ms after: it waits at 5.532 and a tap goes on from there.
   ESC out of WATCH with W down, let go 20 ms after: it waits still (twice); let go 100 or 300 ms after: the clock runs.
