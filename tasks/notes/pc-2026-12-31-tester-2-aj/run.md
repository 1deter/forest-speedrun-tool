# Mended steps and session AJ. "tester-2", 2026-12-31, from 16:47 UTC

Dev build of d8226e1c0 (it calls itself v0.24.541), test copy 2, slot 5, reports, uploads and sends off. One try each, no second by hand. Every slot list was looked at before the load: ANONYMOUS. Whole output: `output-*.txt`.

| Command | Result | What was seen |
|---|---|---|
| `26 --alone --only 4u 5m` | PASS, 40 of 40, 7 pictures looked at | `4u`: paused in FREE CAM, real W for 1 s flies 12 m, the real mouse turns the view 37.5 degrees; time runs at 0, the day and the replay do not move. A Full load over it: no replay on, time 1, fixed step 0.0167 as before, he walks 3.1 m, his own hands, no bar (`26-fly.jpg`). `5m`: the last mark's label and the x3 mark's, FREE CAM at four sizes and PLAYER at 1920x1080: once each, over the key row where it reaches them, on nothing; 2.3 to 2.5 px of air under the count (`26-marks-1.jpg`, `26-marks-2.jpg`) |
| `38 --only 1t 2b` | 6 pass, 2 pictures right, **`1t`'s second half NOT SEEN** | `2b` PASS: a shelter that leaned, repaired among 11 others: 0 differ whole, hurt, repaired; none missing in 26 readings through the repair; a neighbour broken: 0 differ, only that one gone (`38-base.jpg`; the run's flying birds are not in the replay's pictures). `1t`: set and sprung, 0 differ, all sticks fall (`38-trap.jpg`). Set again: see below |
| `33 --only 3` | 3 pass, 1 picture right, **the last reading NOT READ** | 82 s of a playing replay: the lit effigy grew 10.3 s older, all outside it (13 allowed); lit with its end to come before and after; it burns the same (`33-effigy.jpg`). Then it burnt until the game took it away, in the middle of the script's own look at it |
| `e2e.py launch restores` | PASS, 2 of 2 journeys | GreenBush_40 stands, is cut, stays cut through Full, Quick, capture, Full; he lands 0.00 m off each time |

## The tasks

- **Closed: T-1216** (with Part 0 of 22 December, `git show 597417fcc`, `26` step 4 of 25 December, `4s` in `-af`), **T-0555**.
- **T-1617: all it asks for is seen** (labels and counts here; no dial line on size changes in `-af`), but it is still open: `set --status confirmed` says "has no in-game evidence from a checker", as `tester-2` does not count. The coordinator allowed the same evidence `--by forest-tester`; this session's permission check refused that command, and it was not tried another way.
- **Open: T-1891.** Missing: the replay of a trap set again and sprung again.
- **Open: T-2151.** Missing: the burn-out time read by the script (600, 15 more or less) and the picture after it. From the log: 19.4 s of its own time at 17:03:01, gone at 17:12:44, so about 603 s. That is by the PC's clock, not the game's.

## Script faults

1. `38` `1t`: **the trap was set again.** The step's own line: "the trap was not set again by a held Take (sprung False, then True; the game's ResetTraps found: True; its hold 1 s in: 0.3333; exceptions meanwhile: none)". The files `run-trap-reset-*.txt` say otherwise: the main log is down (y 92.6) until 19.9 s of the run, up (97.9, three sticks) from 20.0 to 21.0 s, falling at 21.1 s, down from 21.4 s. The game made a new trap object for it. The hold is right, then; the trap fell 1.1 s after it stood. Not proved: he still stands where he held Take, 1.4 m from that place, so the new trap probably catches him. To try: `tp` him away as soon as the log is up.
   - The step reads `sprung` False after its own `SprungTrap` call, so its test ("True", then "False") fails even when all goes well. The log's height tells better.
   - `ResetTraps.GrabEnter` is called with no argument and answers "no overload of GrabEnter takes these 0 argument(s)"; the hold works without it.
2. `33` step 3, `burnt`: the effigy was found, then destroyed before its `lightBool` was read; that error stops the step. "destroyed" should count as burnt out.
3. The known line "the saved window size was 1920x1080" (the app's own copy of the registry) at each round.
4. `e2e.py` leaves the game open; it was closed through the scripts' own `game close`.
