# Session U: round 56, steps 3k 3r 4k 6k. "tester-2", 2026-12-31, 07:57 to 08:01 UTC

Dev build of f10730d64, test copy 2, slot 5, one start, `alone` held, slot list ANONYMOUS. Whole output `output-56.txt`: 11 pass, 4 look, 1 FAIL. The PC's state: `../pc-2026-12-31-tester-2-p/run.md`.

| Step | Result | What was seen |
|---|---|---|
| 3k, W held at 1440p | **PASS** | dark, readable W on white, yellow, green, red, blue; the other nine keys' edges 2 px on all four sides, measured from the drawn boxes on white and blue (`held-keys.jpg`) |
| 3r, the hold ring | **PASS** | part filled, pixels of exactly (227,195,0) and (230,64,64) (`rings.jpg`) |
| 4k, the free timer on show / hide | **PASS** | Running, Stopped, Hidden, Running; a timed spot hides it and the log says so; the key then switches the splits |
| 6k, ESC while typing | **PASS** | two letters typed, a real ESC: the old name back, the menu still open |
| 6k, ENTER in KEY REMAPS | **FAIL, cause not found** | the marked row is the first one on the screen, JUMP (`remaps.jpg`); after a real ENTER no action waited for a key |

**The ENTER:** the press was sent (`sendinput` said so) and the same step's later real keys arrived. Half a second after it `_armed` was null, the list still at row 4, no line in the log. The step opens the list by setting `_picking` over the bridge, not by a click on +, so it can be the script or the tool. Not played a second time (the session's rule), so nobody has seen ENTER take the row yet.

## Tasks

- **T-0993, T-0749 closed** by this play. T-0749's other keys: rounds of 25 and 26 December.
- **T-0905 closed:** the rings here; the notices' edges sampled now in session T's pictures (acc313e5a): 264 more pixels of exactly (227,195,0) on the yellow one, 264 of exactly (235,80,60) on the red one, none of the old dark colours.
- **T-1386 closed:** ESC was the last thing by hand; the rest is in its evidence of 23 and 25 December.
- **T-1052 closed:** red and blue keys here, PAINT in session T (`pc-2026-12-31-tester-2-t` on claude/project-thread-lxhddn), the warning box's edges on 24 December (`pc-2026-12-24-tester-1al/round1.md`, line 18). Its two changed sentences (sending off, No changelog) are not in its in-game list and I did not look at them.
- **T-1050 open:** ENTER, above; RESTART RUN without an ENTER cap is not in this round either.
