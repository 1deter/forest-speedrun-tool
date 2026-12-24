# The 1.0 test plan, tester 2 (copy 2), v0.24.510 (0bdc9f7b6, Dev build), 2026-12-24 from 20:01 UTC

Plan: `tasks/notes/final-test-plan.md` at 68589940a, rounds 5, 6, 8 to 14 (not 7, not the ALONE steps). Both files in, Slot 5, the slot list says ANONYMOUS, build id 12345678, sending off.
Scripts: `C:\ForestCopies\t81\tools`, the new ones in `tools/` here. Real keys (`rk*.py`) only under the `alone` lock with no second game up.

## Round 5. When the clock starts

Spots at (250, -693), start on the first input, the end 5, 12 or 25 m on.

1. **PASS.** The restart key put on E, real keys: W held (5), W + A + Shift held (3), Space held: the clock runs from the first frames of the movement, never a movement with the clock at 0. E alone, held 1 s: it waits, also after E is let go. By the bridge 5 more with W held and a tap in the wait: the clock is above 0 in the frame after the first movement or before it.
2. **PASS.** Auto-restart on, W let go 0.50 to 0.78 s after the press in steps of 12 ms (24 tries; the restart comes at about 0.65 s): each ends in the wait or with the clock running, and held through it the clock starts once.
   The same with the restart key, W let go 0 to 132 ms after it (12), and with a spawn under 2 m away (8). A checkpoint's restart: held, it goes on from 5.532; let go before, 20 ms or 100 ms after: it waits at 5.532 and a tap goes on from there.
   ESC out of WATCH with W down, let go 20 ms after: it waits still (twice); let go 100 or 300 ms after: the clock runs.
3. **Not played.** `r53a.py` is ready (it needs `alone` free, its clicks are posted to the copy's own window). T-1355 stays open.
4. **Not played.** `r54.py cap` ran once: a spot `r5l` with a start state (axe 80 in the hand; the lighter was pressed, its picture `out/l0.png` not looked at), restored with a load. `r54.py go` (cannibals beside him) is untested. T-1271, T-1418 stay open.
5. **The zones PASS, the frame time not settled.** At (650, -693) walking west: a box in the way fires 0.4 to 0.5 m before the middle of the body is in it; one hanging above the head fires by a jump and not by walking under it; one 0.25 m beside the path fires, one 0.6 m beside it doesn't. Each once.
   Frames 4.4 to 5.0 ms (median), 99 % under 6 to 10 ms, but one frame of 121 ms in the first walk after each of two edits of the spot file (`zo1.py`, `zo2.py`); not in the second walk. When in the walk it fell was not noted, nor whether the zones have to do with it. The first of the two was measured under `alone`, the second after it was freed. T-1348 stays open for that alone.
6. **PASS** (`shots/r5-6-notices-f2-f7-1366.jpg`). 1366x768, real F2 in the wait with two notices up: both go to the bottom, clear of the tabs. Real F7 with F2 open: the window closes, the spot restarts and waits.
7. **Not played.** T-1359, T-1356, T-1421 stay open, T-1340 too: its lists of kinds are only seen in this step.

**Closed:** T-1346, T-1389, T-1131, T-0986. **Faults:** none.
Small, not filed: the log says `armed after F7 restart` also when the restart is on another key.

## Round 6. Timer and finish screen

Only the free timer's keys of step 7, real keys bound to F6, F8 and E in untimed play (`shots/r6-7-free-timer-keys.jpg`): start, split, split, undo, split, stop all act, the stopped time is grey. Left of step 7: the show / hide key and a spot that hides it (T-0749), PANEL at 0 %, 70 % kept after a restart (T-1073, T-0893). Steps 1 to 6 not played.

## Rounds 8 to 14: not started

## Handover (context cap, 20:30 UTC)

- **Next:** round 5 steps 3, 4, 7 and the 121 ms frame; round 6; then 8 to 14. No task of these is recorded beyond the four above.
- **State:** game closed, no local site started, `alone` and `game-2` free. Slot 5 is equal to `saves-backup-t81-start`. The config is as at the start but for its version line and one new row at its default (HoldFreezesWorld). Both files of v0.24.510 are deployed. Backup of the config: `t81\config-start` (4.5 GB, delete at the end; so are the `t81\edge*` folders of the mock's pictures).
  Left on purpose: the spots `r5*` in `segments/zz.txt` and their runs. `my-segments.txt` was put back (four spots made by F6 are gone).
- **`runner.txt`:** not opened; `runner-file.py list` shows only the live site.
- **Sharing the PC:** tester-1 needs `alone` in whole blocks (real mouse and keys in rounds 1 to 4). Its message: after round 1 tester 2 has a turn, then one block for each round. A copy running during `alone` is not allowed, so ask when it wants the next one before starting.
- **How:** this checkout (`loving-tereshkova-46b125`, `.forest-root` names copy 2, slot 5) and `C:\ForestCopies\t81\tools`: `rel.py` starts, `close.py` closes, `sl.py` shows the slot list; then `e2e.load_slot(t,5); cheat(); dll()` from `z.py`. If the checkout is gone, put another one's path in `g.py`, `ins.py` and `click.py`.
  Spots: `spot()` of `r5.py`, not the one of `z.py` (that writes only boxes). `restart <id>` over the bridge doesn't pick the spot on the Practice page, `select` does. A setting not on its page now is refused by `setting`: set `_autoRestart.Value` instead. The path at x 250 has rocks that stop the runner now and then; the one at 650 to 632 is flat.
  F6 is the key that makes a spot; bind something else for the free timer.
- **Round 6:** `r61.py make`, then `a`, `b`, `c` (no checkpoints, five, 22 splits), all untested. The mock's screens beside each other: `C:\ForestCopies\t81\out\mocks.jpg`.
