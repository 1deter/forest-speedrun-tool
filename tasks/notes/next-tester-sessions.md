# The next tester-2 sessions, in the order of what they close

Counted from the round scripts and the task file on 2026-12-28: 290 of the plan's 531 tasks are open. "Closes" = if every line is right; nobody has played these as listed, so the times are guesses. About half an hour of game each: stop after any round and hand over. Each line is a command after `python scripts/play-round.py`, with `--by tester-2`; a command with `--alone` needs the PC alone.

| Session | What | Closes by the script | More with its mouse or hand lines |
|---|---|---|---|
| Next | Round 7 without 4 and 5; the search's list; round 22 last | 9 | 5, and T-1443 |
| 3 | By hand and by ear: replays | - | 20, and 3 by ear (T-1196 T-1296 T-2292) |
| 4 | Replays: the runner's body, bag, menus, sounds | 9 | 8 |

## The next session

**All of it is played (rounds-tester-2-2026-12-30.md); what is left of it is in that file's *Left*. Before that:** **Lines 1, 3 and 6 were played on 28 December (rounds-tester-2-2026-12-28b.md); left: 4, 5 and 7, and T-1234's finish (60 ms in one play of five).**

Sessions 1 and 2 were played on 27 and 28 December but for this (rounds-tester-2-2026-12-28.md):

1. `7 --alone --only 1 2 2b 3 3b`, in one go, about 15 minutes, on a build with this commit. T-1234 T-1292 T-1232 T-1231. By eye on the local site: T-1230.
2. Played on 28 December on v0.24.525's code, all right (pc-2026-12-28-tester-1-gate525).
3. `45 --alone --only 2k` with the list's bar dragged and its track clicked by the mouse: T-1006.
4. `52 --only 1 1p 5`: T-0471 T-1416.
5. `47 --only i`, `47 --alone --only 3p`, `48 --only t`: T-1404, and T-1401 with the lines seen on 28 December.
6. With the mouse: `50`'s `3d` (T-0517), `17`'s `1bj` and `3j` (T-0833 T-0728).
7. Last: the registry copy, then `22 --alone`: T-1443 stays open for `bind f8 save` and the run file, which its line names; do both there.

Open though their steps were right, for what their last lines name: T-0782 T-0954 T-0960 T-0985.

T-1404 and T-1401 stay open for one sentence each. At the title the game's item list and key names were there in every start so far, so it never showed. By the code it can still come: with the page opened before the game has made its lists. Rounds 47 and 48 now take the list and the names away at the title for that line and give them back. `47 --only i`, `48 --only t`, a few minutes, on a Dev build with T-2201's change to the bridge (`@` for a plain object): all right closes both (T-1404's CANCEL in a game is in `47 --alone --only 3p`).

### Round 7's eight tasks after three plays

| Task | What it still needs |
|---|---|
| T-1234 | One more play of 1 and 2: the finish under 50 ms, with the send at most 15 ms more. |
| T-1292, T-1232 | Seen in the whole play of 28 December but for one line, the warnings of two dead birds, which is I-1615 and a fault of its own. T-2641 (v0.24.527) mends it: play on a build with it, the warning is judged again. |
| T-1231 | 2b and 3 of the next play, new in them: the run of 12 s pinned, watched and cleared after a new start, two text runs from before runs were packed. |
| T-1230 | The same play, then a look at the run's page on the local site: its path and splits. |
| T-1424 | An ear: WATCH of the long run sounds as the run did. |
| T-0953 | A run by hand with a cave entry and a death restart, its summary beside the log's Load timing lines; no script does it. |
| T-1710 | The run file alone (T-1710.md list 1, E and F) and the log inside a problem report's zip; no script does it. |

What was wrong in the script, mended on 28 December and not played since:
- A clean-up of the memory after the finish. The game cleans up once in one to three minutes, for 0.1 s, whenever what the run asks for (76 MB in the three minutes with the tracker on) has filled the heap; saving asked for 411 KB of it (27 December; the send and the finish card were not summed). In a window of some seconds it is mostly chance, and it stood in the way of the question. The script now cleans up a second before the finish. The limits stay 50 and 15 ms; a clean-up that still comes then was asked for by the finish and fails the line. A finish that asks for much memory without filling the heap is not caught by that: step 4's `Finish memory` lines say how much, and no limit judges it.
- He was put into the end by the bridge, so the frame of that jump was in the finish's number. He walks in now; when he can't, the output says so.
- `FREEZE` was 150 ms, too high: the pictures freeze a run for 131 to 136 ms, so no frame was looked up on the site. It is 100 now, which asks for more rows than before, not fewer.
- The bombs: he was being hit. He is put 30 m off for each try. The game's own call ends in the same throw as the key, and the recording hears that throw, so such a bomb counts for what a bomb does afterwards (the run, its replay, its file), not for a line about the key itself; the line says which it was (the coordinator, 28 December). No line of rounds 7 and 29 is about the key.

## Session 3: a hand and an ear

Rounds 24, 25 and 26 were played on 25 December, their read lines and pictures right; 20 tasks wait only for these lines. The full words are the scripts' own BY HAND lines. A round takes its spots and runs away when it ends; whether `--keep-open` leaves them has not been tried, so try that first, else record own ones.

| Round, step | By hand | Closes |
|---|---|---|
| 24, 1m | title: WATCH by a click, ESC, by ENTER, ESC, EXIT TO MENU: the mouse is free | T-0974 T-0978 |
| 24, 2 | WATCH by the mouse and ESC at once, four times | T-1143 |
| 24, 2c | RESTART into the cave, WATCH within a second; WATCH from the surface, F2 over the paused game | T-1302 |
| 24, 4 | a finish card up, then WATCH and ESC; a free recording; an ONLINE top time | T-1284 |
| 24, 5 | Views off: V, fly, SPACE, ESC; WATCH an ONLINE top time | T-1251 |
| 25, 1 | Logs in the inventory on, 20 stored, WATCH, ESC | T-1351 |
| 25, 3 | GO on another spot while a replay loads; the same with a keycard | T-1357 T-1420 |
| 25, 4 | near live cannibals, a replay made to fail | T-1360 |
| 25, 5 | beside a berry bush: Use and Jump in a replay, then after ESC | T-1100 T-1102 |
| 26, 1 | a blueprint placed, WATCH, ESC: its GATHER line | T-0819 T-0973 T-1130 |
| 26, 2 | a run from before v0.24 without inputs | T-0820 |
| 26, 3 | V, R, F7, SPACE at the end | T-1180 T-1188 |
| 26, 6 | the ghost tint changed in a run | T-2030 T-2250 |

By ear, sound on, in the same session: 27 step 4's line (T-1296), 29 step 3's (T-1196), 34 step 1's crackle (T-2292), 31 step 1's "nothing is heard that was not in the run" (part of T-1226). T-1187 wants 27's lighter, bomb and cave lines as well.

## Session 4: replays never played by script

Rounds 27 and 29 were never played, 28 only with `--alone`. Many pairs of pictures to look at.

1. `28`, then `28 --alone`. T-1193 T-1225 T-1523 T-2290. With its hand lines: T-1219 T-1224 T-1282 T-1291 T-1671 T-2253.
2. `27`. T-0979 T-0982 T-1221. With its hand line (the bridge spot, the lighter): T-1080 T-1184.
3. `29`. T-1192 T-1366.

## Not in these four, and closing much

- Round 51 (the website) was played on 27 December on a local copy, 14 of its 17 tasks closed, T-0096 dropped as replaced by the redesign (ad2a21103; the coordinator's call, not denis's word). Left: T-1353 (COMPARE with two real YouTube videos, also in a hidden tab: after a pause the picture is the frame the number says), T-0037 (the same page, for denis's eyes).
- Rounds 42 and 43 (12 tasks) have no script.

# The 33 tasks not worth a game test

The plan's 33; the 34 counted before had T-1552 in it, which stays open for round 36's hand line.

denis, 28 December 2026, card "Close all 32": closed with these reasons, not as "seen in the game" (status wontfix in the task file). T-1712, the 33rd, stays open: it waits for the moderators.

What they were about is gone from the tool:
- T-0603: the name in the game; it reads FOREST OVERLAY now.
- T-0579: panels mode, a close button that was an empty square.
- T-0580: panels mode, a new panel covered the one before.
- T-0581: the first Edit HUD, a button cut by the scroll bar.
- T-0582: the old search, its empty first view.
- T-0583: the first Runs page, a long text and a category picker.
- T-0585: panels mode had no EDIT HUD, the old search found no spot.
- T-0586: the first Edit HUD, a long instruction text.
- T-0736: the old default menu had no switch to hold back runs.
- T-0767: groundwork for the old search.
- T-0772: groundwork for panels mode.
- T-1406: the old search listed keys that only act while held.
- T-1570: ESC did not leave the old search.

Replaced by a later task with its own check:
- T-0793: a shorter wait in loads; T-2210 decides now where it is used.

Only in our own test build, no runner gets it:
- T-0500: commands with which we set up a practice spot from outside.
- T-0885: the look of the button "Let deter see this game".

No game test can show it, the automatic tests do on every build:
- T-0306: small follow-ups of the redesign.
- T-0621: rare ways to lose a problem report as the game closes.
- T-0946: a test that failed now and then.
- T-1051: a refused speedrun.com send no longer removes a good key.

Measured, a known small difference at the start of a new game (exact counts are not critical: denis, 17 and 19 December):
- T-0790: the plain game keeps about 20 more trees from the opening.
- T-0832: about 4 to 9 fewer trees at one place after a save was loaded.
- T-0838: fewer plant places at one place, 498 against 1198.

Passed in the game; what is left is a small thing noted by itself in the list of ideas:
- T-0746: Edit HUD's Inputs page (left: a choice about the replay's keys, I-0099, and the pressed colour's opacity, I-0172).
- T-0777: two keys as one bind (left: long names are cut in one list, I-0173).
- T-1178: a replay over a frozen moment (left: one small jump, I-0384).
- T-1227: the gate of a defensive wall in replays (left: two rare gates, I-0432).
- T-1321: own online spots update by themselves (left: a wrong comment in the code, I-0604).
- T-1565: a spot file that could not be tidied (left: the same for a HUD profile's message, I-0620).
- T-1583: a gun on a rack, a seed in a garden (left: four small gaps, I-0630).
- T-1605: the Run timer's tick in Edit HUD (left: its row in one rare order of clicks, I-0637).
- T-1622: nothing of a building twice in a replay (left: three rare cases, I-0660 to I-0662).

Switched off until the speedrun.com moderators decide:
- T-1712: the 0.4 s freeze at a cave's entry.
