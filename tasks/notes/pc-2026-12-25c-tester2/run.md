# Test plan rounds, continued: PC, tester-2, 2026-12-25 (third session)

Commit c54e13660 (v0.24.511), Dev build, game copy 2, slot 5, saves folder 0 (Steam closed). Goes on from
`pc-2026-12-25b-tester2/run.md`.

## Played

### 53: all five pages read, 1 to 4 in one go, 5 after a fix

No "no frame was written", nothing cut, nothing over another text, no line through a text, at any size. At 1920x1080
nothing failed. Every one of the 19 FAIL lines is at 768 lines high and has one cause, the smallest text:
- the ESC in its box is 10.6 px and the band titles (PRACTICE AND RUNS, MOVE ...) 9.6 px, on every page. The pictures show
  it: small, but readable. The 11 px come from docs/ux.md check 50, which is about key hints, so whether band titles have to
  keep to it is a design question. Until that is settled, the other pages would fail the same way at this size.
- 5a NOT READ at first: `open views world` can't be typed, "Nothing after tab". A fault of the tool, small: the typed line
  knows the pages of SETTINGS but not those of VIEWS (the VIEWS tab names no pages to it). The step types `open views` now, and WORLD is
  the page it opens on. RUN LINES and REPLAY can't be reached this way.
- By eye, KEYS scrolled to its end (1h, 1-34): the left column starts with "Undo split" and no band over it, while every
  other cut section repeats its band (TIMER is missing). The two columns start 8 px apart there. Small fault of the tool.
- 5b can't be judged beside its mock: the mock has Colliders and Triggers on, with the lists and the preview; the page was
  read with both off. Script: switch both on first. Its rows stand 14 px lower than in the mock.
- 4b: the mock has item caps, the page none; the rows that both have look the same.
- 2b, 3b: right apart from what `since` names. The small choices (KEEP, SKIP, RESPAWN ...) are 2.6 px larger than in the
  mocks, ESC 2.9 px.
- The second start of the game stopped with "game threw NullReferenceException" (`round53/log-part-start.txt`); the same
  command worked right after.

No task closed: the narrow size fails on each.

### 52: right but 1b, 1pb

Every journey of the suite passes, with the run file alone and with both files. T-0565, T-0566, T-0567, T-0660, T-0693,
T-0731, T-0733 and T-1023 confirmed.
- 1b, 1pb not read: script fault. The step looked for "Profile: Race", but the profile is a setting and the log says
  "Profile: Practice" with either file. Read by hand from the logs of two starts: 23 modules and 203 patched methods with
  the run file alone, 39 and 261 with both. The script takes either name now; still to be played: `52 --only 1 1p`.
- T-0471 stays open: it is about that setting on Race, which no step switches on.
- T-0564 and T-1044 wait for 1pb, T-0732 for DrawNewGameStart, T-1416 for a replay with cannibals.
- By eye, 4b: only the PRACTICE tab shows the long message, on two whole lines at the bottom. The other six show none.
- "git status changed during the suite" was my own commit of round 53.

### 2 `--only 2 3 6 7`: right

The rock is settled: the run recorded it in the hand from 32.985 s (7c), and the replay at 33.6 s shows it held in both
hands (7g, `round02/replay-slot.jpg`). The empty hand of the last two sessions was a picture taken too early, no fault of
the replay. The rest by eye right too. T-1079 confirmed; the other five it names were confirmed before.
Two small faults of the tool, seen by eye, in no line of the script:
- 7d: the label of a mark in the world ("Pause menu opened ... Crafted axe") lies across the W of the keys shown
  (`replay-walk-crop.jpg`).
- 7h: with the pause menu open in the replay, the game's EXIT TO WINDOWS shows through the replay's row of keys
  (`replay-pause-crop.jpg`).
By hand or alone: `2 --alone` (1m, 4). Not played: 1, 3l, 5.

### 9 `--only 3`: right

This time the climb begins, alone in its launch. By eye: the arm on the rock, then standing on the meadow with no arm in the
way. T-1063 waits for 3e by hand (a glider crash that staggers), not done: longer than a minute.
By reading only, not played: whether step 3 also works right after step 2.

### 12 `--only 8 9`: right

A loop with a checkpoint: 0 ends without the checkpoint, 1 after it, dropped in from above and walked in. SAVE HERE that
fails gives its reason and moves nothing; the read-only one also names the whole path of the file. T-1383 confirmed, with
the last session's steps 1, 2, 5 and 6. T-1422 stays open (7a needs a save in the endgame, 3e by hand).

### 52 `--only 1 1p`, again: right

T-0564 and T-1044 confirmed.

### 24: right but 2cd

Pictures right. T-1285, T-1027, T-1412, T-1417 confirmed.
- 2cd not read: script fault, the cave was in at once, so there was no wait to load a state in. T-1302 stays open.
- By hand: 4f, 4g, 4h, 5i, 5j, 2e, 1ma (T-1284, T-1251, T-1143, T-0974, T-0978 wait only for these).

### 25: played, then 1, 3 and 5 again with a mended script (`round25/result-again.txt`)

Right: 2a, 2b, all of 4 but the by-hand line, 1a, 1g, 1l, 3a, 3f, 3g, 5a to 5g. The rebreather across the lower edge of the
picture (1b, 4d, 4g) is there whenever he wears it and gone when he doesn't; no picture was taken of it before a replay.
Likely faults of the tool:
- 2c, twice, once in a probe: room for 7 more rocks (12 carried), WATCH, then a Go to a spot with no start state: room and
  rocks are back at 10. The same Go with no replay keeps 12. The log says "1 bag upgrade(s) set back" all the same
  (`round25/log-part-bag.txt`). T-1354.
- 1i and 3e: suit and rebreather on, two logs up, WATCH of the start with a suit and two logs, then out (3e: out by a
  restart with a broken start): his suit and rebreather are off, the logs are there. With the start that has none of it
  they stay on (1c, 3b). Seen once each. T-1135, T-1141, T-1351, T-1550, T-1357, T-1420.
- 5h, 5i, twice: after a paused replay in which he was hit, health stays at 60.0019. Hits do nothing and a value set by
  hand is back at 60 within a second (`round25/log-part-health.txt`). In the probe, after a running replay with no hit in
  it, hits count as they should. Cause not found; it may still be the script. T-1102, T-1100, T-1181.
Script faults:
- 1c, 3b: with logs up the hand reads "nothing" before and -1 after; the same thing. Take both as nothing.
- 3h: the suit is on in the start that is meant to have none; taking it off in `bare()` seems not to work (1g too).
- 3d: the log has the line about the bag coming back but not "teleported only". Which is right was not looked into.
- 5c compares with the health the replay shows now, and is right.
Not settled: in the probe (`round25/probe.txt`) he died a few seconds after a WATCH with God mode off, about 36 health lost
at once. Which thing hurt him is not known; the log is gone.
By hand: 1m, 2d, 3i, 3j, 4k, 5e (T-1360 waits only for 4k).

### 26: right but 1a; 5i right the second time

Pictures right. T-0970 confirmed. 5i was a script fault: the line comes as the replay starts, not on a size change.
- 1a, twice: no marks along the bar. The first time the bag was full; now there is room, the items are taken, and there is
  still no mark. Round 2's replay did mark a pause and a craft, so items given over the bridge may not count as actions,
  or it is a fault: not settled. T-0973, T-1130, T-0819.
- By hand: 1i, 2e, 3d, 6d (T-0820, T-1188, T-1180, T-2250, T-2030 wait only for these).

### Alone: 14 `--only 4`, 24, 26: right

T-1713 and T-0903 confirmed. T-0839 stays open: the round doesn't show the tab's whole tick.

## Next

- `2 --alone`, `9 --alone`, `14 --alone` (2e; 9 and 14 were right last session), then the by-hand lines above.
- After script or tool fixes: `53`, `25`, `26 --only 1`, `24 --only 2c`.

## State of the PC

Main install unchanged (122 files compared by hash), saves unchanged, no spots of the rounds left, the copy and all locks
free, game closed, Steam running, saved resolution set back to 2560x1664 (the rounds had left 1920x1080).
Saves backup: C:\ForestCopies\saves-backup-t82-start.
