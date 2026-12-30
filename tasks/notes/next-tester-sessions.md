# The next tester sessions, in the order of what they close

Counted from the round scripts and the task file on 2026-12-30, after tester-2's play of v0.24.530: 277 of the plan's 531 tasks are open. One tester a session, a fresh one each time. "Closes" = if every line is right; nobody has played these as listed, so the times are guesses. Commands go after `python scripts/play-round.py`, with `--by <tester>`; one with `--alone` needs the PC alone. Dev build of the head named by the coordinator.

| Session | What | Closes |
|---|---|---|
| 1 | By hand: rounds 24, 25, 26, into, in and out of a replay | 20 |
| 2 | By hand: fights and loads, rounds 35, 9, 10, 19 | 15 |
| 3 | Round 28: the runner's body, bag, menus | 10 (4 by the script, 6 by its hand lines) |
| 4 | Rounds 27 and 29, and the lines for the ear | 10 (5 by the script, 5 by hand and ear) |
| 5 | Four short scripts, all alone | 6 (T-2648 and T-2670 stand outside the plan's 531) |

Those are 59 of the 277. The rest is under *After these*. Rounds 27 to 29 are filmed beside the run: denis wants to be told just before (the coordinator does it).

The tester who saw a thing writes its evidence and closes it (`tasks.py evidence T-n "Dev build of <sha>: ..." --by forest-tester`, then `set T-n --status confirmed`): nobody else may, so do it before the handover.

## Session 1: a hand on rounds 24, 25 and 26

Played on 25 December, their read lines and pictures right; these tasks wait only for the lines below. The full words are the scripts' own BY HAND lines. A round takes its spots and runs away when it ends; whether `--keep-open` leaves them has not been tried, so try that first, else record own ones.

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

## Session 2: a hand on fights and loads

Their scripted steps were right when last played. Round 35's lines first; give the boss her own save.

| Round, step | By hand | Closes |
|---|---|---|
| 35, 1 | the kinds that did not come when called (male, vags): each once in a fight, WATCH: the right parts, clean or bloody as in the run; no blood could be made out in the script's pictures | T-1150 T-1176 T-1342 T-1352 |
| 35, 4 | a deer killed and skinned in a run: skinned at the same moment in the replay | T-1151 T-1191 |
| 35, boss | the boss's fight, WATCH: she and the panels she breaks at their moments, whole again after ESC; at a freeze in which she turned her copy does not run ahead | T-1074 T-1075 T-1278 |
| 9, 2 | a panel chopped until it breaks, another hit once, RESTART: both whole; a cannibal's limb and a zone's plant cut, Quick load: as captured | T-1090 T-1046 |
| 9, 3 | a glider crash that staggers, RESTART within 0.65 s: walks normally | T-1063 |
| 10, 4e | Settings > DEATHS in a run; a save made in the endgame, Reload save IN PLACE, a death on the surface | T-0726 T-1408 |
| 19, 6 | a timed run over stairs, down a rope, through water: its line at the feet, on the water where he swam | T-1149 |

T-2251 and T-2252 (round 35 step 6) failed or were not read four times by script, as no cannibal hit him in noclip: if one is near anyway, let it hit him by hand.

## Session 3: round 28

`28`, then `28 --alone`; the first was never played. T-1193 T-1225 T-1523 T-2290. With its hand lines: T-1219 T-1224 T-1282 T-1291 T-1671 T-2253.

## Session 4: rounds 27 and 29, sound on

1. `27`: T-0979 T-0982 T-1221. With its hand line (the bridge spot, the lighter): T-1080 T-1184.
2. `29`: T-1192 T-1366.
3. By ear: 27 step 4's line (T-1296), 29 step 3's (T-1196), 34 step 1's crackle (T-2292). Of 31 step 1 "nothing is heard that was not in the run" (part of T-1226). T-1187 wants 27's lighter, bomb and cave lines as well.

## Session 5: four short scripts, alone on the PC

1. `22 --alone --only 9n`, new, not played. T-1443. Before it a copy of the game's registry key to a file (never import it). On v0.24.530 step 9 was right (189 lines of 155 commands) and 9p too, but for the script's own undo (mended) and four commands no picture showed; 9n reads those as numbers: rain (the clouds grow some 40 s first, so 45 s was too short), the ground's own detail value, the game's count of cut trees, his health after `poison`. Whole = T-1443 closes, its evidence saying that the rest was judged by the answer only (the coordinator, 30 December). The four are the game's own commands: ours is that they run and that one which does nothing is not offered (T-1443.md 9). So one that 9n shows doing nothing goes on `ConsoleCommands.Never`, as a task of its own; its number then stays out of T-1443.
2. `36 --only 3`, mended on 30 December and not played since: T-1584 T-1587. It put nothing on the racks before: `BuildProbe.Use` only switches pictures on. Now the game's own key puts two things on each, and the holder's own fields say whether they are there. No earlier pass relied on the old way.
3. `99 --alone`, whole (gate, slot, kept, kinds): T-2648. Steps 1 to 4 were right in v0.24.529's gate. The floor, roof, foundation, stairs, dock, wall and coaster were right twice; the raft's lines are out, no raft the book has carries such lists. Its FAIL lines on v0.24.530 counted racks of the save, mended.
4. `7 --alone --only 1 2 3`, about 13 minutes: T-1234 T-2670. All of it was right in parts on several versions; only a tester's own evidence for a pass is missing.
   - T-1234: step 1's finish under 50 ms (23.3 on v0.24.528), `.run.fpk` there at once, the local site takes it (step 2), WATCH plays it (step 3).
   - T-2670: step 2 right (8 of 8, 30 ms, on f88a84e95). Its other line, a game closed within a second of the finish sends the run once at the next start, by hand (T-2670.md 2; right on f88a84e95). The finish frame did not get shorter by it (29.9 against 28.8 ms): don't promise that.

T-1234's step 4 is not owed. It read 48 of 50 ms with the allocation tracker on: a later play a little over is no proof of a fault, compare "ours" first (39.5 there, 24.5 without the tracker).

## After these

218 more, none sorted into a session yet:

| Where | Open | What they wait for |
|---|---|---|
| Rounds 1 to 23: official runs, timing, loads, Practice, Views, the typed line | 71 | mostly their hand lines; each round prints them at its end |
| Rounds 25 to 40: replays | 59 | what the hand lines name (a boss, a rope, a raft, a trip wire, a kill), and known faults |
| Rounds 41 to 53: Options, Settings, Edit HUD, screen sizes | 43 | the mouse on each control, 1440p and 4K, the run file alone |
| Rounds 42 and 43: updates, ModAPI | 12 | no script |
| Joins of releases | 16 | close with the rest |
| denis, a gamepad, a second player, a long run, the moderators | 13 | T-0037 T-0399 T-0700 T-0750 T-0996 T-1010 T-1233 T-1363 T-1598 T-1601 T-1613 T-1712 T-1970 |
| Others | 4 | T-0227 (the plan itself), T-0555 (the suite run), T-0712, T-2210 |

Single ones worth knowing:
- T-1223 (round 30 step 2): on v0.24.530 a berry and a marigold were right from 179 m, but the task is about mushrooms and the meadow had none. Two mushrooms by hand; the script no longer fails for their lack. The marigold's icon that stays is I-1623.
- T-1552: a stew with two things in its pot, in a run and its replay, by hand.
- T-1424 an ear on the long run's WATCH; T-0953 a run by hand with a cave entry and a death restart; T-1710 the run file alone (T-1710.md list 1, E and F) and the log in a problem report's zip.
- T-0782 T-0954 T-0960 T-0985: open though their steps were right, for what their last lines name.
- Round 51 (the website) was played on 27 December on a local copy, 14 of its 17 tasks closed, T-0096 dropped as replaced by the redesign (ad2a21103; the coordinator's call, not denis's word). Left: T-1353 (COMPARE with two real YouTube videos, also in a hidden tab: after a pause the picture is the frame the number says), T-0037 (the same page, for denis's eyes).

## Round 7's finish

How the script measures a finish:
- A clean-up of the memory after the finish. The game cleans up once in one to three minutes, for 0.1 s, whenever what the run asks for (76 MB in the three minutes with the tracker on) has filled the heap; saving asked for 411 KB of it (27 December; the send and the finish card were not summed). In a window of some seconds it is mostly chance, and it stood in the way of the question. The script now cleans up a second before the finish. The limit stays 50 ms; in steps 1 and 4 a clean-up that still comes then was asked for by the finish and fails the line, in step 2, whose window is half a minute, it is printed and not judged (T-2670). A finish that asks for much memory without filling the heap is not caught by that: step 4's `Finish memory` lines say how much, and no limit judges it.
- He was put into the end by the bridge, so the frame of that jump was in the finish's number. He walks in now; when he can't, the output says so.
- The bombs: he was being hit. He is put 30 m off for each try. The game's own call ends in the same throw as the key, and the recording hears that throw, so such a bomb counts for what a bomb does afterwards (the run, its replay, its file), not for a line about the key itself; the line says which it was (the coordinator, 28 December). No line of rounds 7 and 29 is about the key.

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
