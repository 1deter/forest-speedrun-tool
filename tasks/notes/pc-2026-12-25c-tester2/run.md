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
