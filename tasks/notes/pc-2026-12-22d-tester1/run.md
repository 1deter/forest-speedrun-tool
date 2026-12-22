# PC tester part 14 ("tester-1"), 2026-12-22 01:06 - 01:25 UTC - handover

Stopped at the 250k context cap (T-0319). PC: EXPO off, 2560x1664. Tester-2's copy ran beside every check here.

## Done
| Item | Result | Files |
|---|---|---|
| Join the "deter" ids (T-1059) | DONE on the author's own message (01:12:46 UTC, all four): 185 + 1 + 0 runs into r-f4d6f67f067a4ce7, now 215 runs, one "deter" in the admin list. Labskip 11.197 1st, Elevator Boost 7.930 2nd, L1 6.101 1st, same run ids. The Runners tab itself was not seen (not signed in); the live admin.js has the join control | copy of runs and boards from before: `C:\ForestCopies\runner-join-2026-12-22` |
| PR 107 step B1, sliding door | PASS at 88a778ee + main (local merge): captured shut, opened, restarted twice (+ once at once): shut; captured open, closed, restarted twice: open. State and leaf position, right after and 2 s on. The lab section was not drawn (reached by teleport), so read from the door, not seen | `pr107-door-88a778ee.txt` |
| PR 107 step B2, taken pickup | PASS: 10 cash / coin piles in Cave 5 taken, captured, relaunched. Full load: 10 for ~1 s, 0 from +1.06 s. Quick load into a world where they are back: 0 at the first read ("removed 11 the scene load since the capture brought back"). 10 s of running: frames of 10 ms and more after the first second are single and do not repeat (10-36 ms; the frame at 5652 is my own query). Only the Full load was run with Spikes | `pr107-coins-88a778ee.txt` |

## Seen on the way
- **Steam will not start the install while the copy runs** (it counts the copy as app 242760): `game launch` timed out after 90 s. Start it
  with `{"action":"launch","via":"exe"}`.
- The log called the world Slot 1 loads "Hard", while the spots' states are Creative: the first restart of a launch is then a Full load.
  To test a Quick load after a relaunch, restart a Creative spot first (`coin.py quick`).
- One dark screenshot after a door restart (`open restart 2`, again in `hold.py` #1): held ids and bag were right and the zone line is hidden
  where the arms are, so the arms are there with the lighter out. Read as the game's lighter flicker, not proved.
- ArgumentOutOfRangeException: the kept unity.log has only the first stack line (`List`1[GameObject].get_Item`), at 2026-12-21 23:29:25 on
  v0.24.486. It does not say whether `updateSpawns` is in it. It did not appear in the parts of the logs read here.
- "andromeda bridge" (captured mid-blueprint) shows the E / R prompts after a restart at 88a778ee. Part 13 saw them missing on its own
  capture: compare the two for step B5.

## Left, in order
1. PR 107 at 88a778ee: T-1046.md steps 4 and 7 (which suitcases and crates come back whole with `kept` / `unloaded`); e2e
   `launch restart restores`; the E / R prompts on a build without PR 107.
2. The stagger "before" at 88a778ee (item C of the coordinator's list), then the eight steps of `tasks/notes/T-1063.md` on 0d4cd0b1
   (claude/project-thread-6pvqdn), starting with step 2 and the pause menu.
3. T-1036. 4. T-0451 N5 and N5b (`tasks/notes/T-0451.md` on claude/project-thread-9npsjd), only without a permission prompt.

## State left
Game closed, game lock free, tester-2 untouched. Config folder and the v0.24.487 Release DLL pair equal to the starting copies. Slots 1 and 2
equal `C:\ForestCopies\saves-backup-2026-12-22c`. `%APPDATA%\ForestOverlay\runner.txt` held one line, the dead test address with
r-f4d6f67f067a4ce7 (no other id, nothing for the live site): removed, it was absent before. Checkout ready for PR 107:
`.claude/worktrees/pr107` (88a778ee + main, never push; tools built). The tools here work beside part 13's and t1046-tools.
