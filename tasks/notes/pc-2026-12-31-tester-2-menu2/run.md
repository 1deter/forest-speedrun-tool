# The menu by the mouse, the rest (1.0 plan, "A tester alone", session 1). tester-2, 2026-12-31, from 19:00 UTC

Dev build of 196c47314 (v0.24.542), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, real mouse and keys, 1920x1080 unless said.
Reports, uploads and sends off, website a local one, site token empty. Two starts: both files (20 pieces), then the run file alone at the title on round 1's local site (3 pieces, no save loaded). No crash. Pieces in `tools/`: they build on each other, in number order.

| Task | Result | Seen | Minutes |
|---|---|---|---|
| T-2190 | PASS, confirmed | The speedrun.com box over the game (`src-box.jpg`): a click on Time and one beside the box keep it open; BACK closes it; opened again, a real ESC closes it alone, back in the game, no pause menu | 0.5 |
| T-2192 | PASS, confirmed | `/compare ` typed: Best, Last, Average, Best segments, #1 Other A, #2 Other B (`compare-names.jpg`). A click fills the line, ENTER races him, NOW is at his row. After a run the finish panel says VS OTHER B, after `compare average` VS AVERAGE (`compare-panel.jpg`) | 2.5 |
| T-0774 | PASS, still open | A click opens, a letter filters in yellow, a real ESC shuts it and the pick is the old one: Compare to, Group, checkpoint item and event (`item-event-lists.jpg`; 3 notches = 3 rows), + Item cap, Edit HUD's profile, QA's list, Runs' three (`runs-lists.jpg`). Not played: LiveSplit's two | 6 |
| T-0782 | open | No list can open upward now, see below | 7 |
| T-1068 | PASS for what was played, open | A board with runs at 1920x1080, 1366x768, 1024x768 (`board-1024.jpg`): the page, a picked run, COMPARING and its line, an SRC run; at the first two also Back to Best and CHECK NOW. No line outside its frame | 2.5 |

Minutes are of game, from the pieces' own clocks, rounded.

**Not closed:** `tasks.py` refused `confirmed` for T-0774: its evidence is `--by tester-2`. T-2190 and T-2192 it took. Nothing was relabelled.

## The upward list (T-0782)

Only the game's own Options have lists that can open over their row. The menu is always 800 units high, so a small window does not help. Lowest ends: Language 761 at 1280x720, 2520x1080 and 2400x900, 694 at 1024x768; Color Grading 744 and 679. All opened downward (`_coverSide` 0). Opened at 1280x720: DISPLAY and GRAPHICS whole, the rest of the pages' lists; at 1024x768 the two lowest of GRAPHICS and those of GAMEPLAY and CONTROLS. What is left of the step is the unit test `AnUpwardListKeepsItsSideWhileTypingShrinksIt`: whether that is enough to close the task is the coordinator's call.

## The key for the box

The box needs a saved key. With the coordinator's word: the made-up key of `scripts/fake-src.py`, set only after `SrcSend.Api` read back as `http://127.0.0.1:8767`. SEND and ENTER were not pressed; the stand-in saw no request of the game. Before the address was changed, `srcbox` was tried once with the key empty: refused, nothing opened. Afterwards read back: key empty, sending off, address the usual one; in the config file key, token and DevSrcApiUrl are empty.

## Found

- I-1711: `compare #2 Other B` typed in full is refused, "No run"; the list's name has two spaces. TAB or a click works.
- At 1024x768 the open PLANE SPAWN list hides the whole board: known, I-1507.

## Left of session 1

- T-1068: COMPARE during a run, the click on the board link (opens a browser), a long rejection reason.
- T-0774: the LiveSplit lists, if wanted.

## The PC afterwards

Game closed by the script, Steam runs, window 2560x1664, 0 of 48 save files changed, `game-copy.py off` run. Copy 2 holds the run file alone of 196c47314 (the second start's deploy). Saves' backup: `C:\ForestCopies\keep-tester2-1231-menu2`. Both starts ended with code 1: the known line on the saved window size, and in the first also this session's own untracked log files.
