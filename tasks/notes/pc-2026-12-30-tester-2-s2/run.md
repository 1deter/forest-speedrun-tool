# Round 58: `--alone`, then `--only 3`. "tester-2", 2026-12-30, 20:15 to 20:35 UTC

Dev build of 7c6bd48d2 (it calls itself v0.24.530), test copy 2, slot 5, Steam closed for it, no other game. Whole output: `output.txt`.
Each load: the game's own path read by the script just before, saves folder 0. The slot list with ANONYMOUS was not looked at by eye; the title's build id reads 12345678.

| Step | Result | What was seen |
|---|---|---|
| 1k, run file: GENERAL, DEATHS | PASS | 7 of 7, 2 of 2 controls changed by a real click and went back |
| 4k, practice file: GENERAL | first FAIL (the script's), then PASS | 16 of 17, the 100% switch "not found"; mended, 17 of 17 |
| 4k: DEATHS, GAME, PAINT | PASS, twice | 3 of 3, 5 of 5, 1 of 1 |
| 5k: Views, RUN LINES and REPLAY | PASS | 6 of 6, 6 of 6 |
| 6k: Edit HUD, Timer, Finish screen, Inputs | PASS | 9 of 9, 13 of 13, 5 of 5; pages in `clicked-pages.jpg` |
| 3a, 3b, 3c: the title at 1920x1080, 1366x768, 2560x1440 (`first-start.jpg`, rows 1 to 3) | PASS | one line of ours, bottom right beside the game's build id: F2 TO OPEN OVERLAY - FOREST OVERLAY V0.24.530. Nothing else of the overlay |
| 3e, 3g, 3i: in play at the three sizes (rows 4 to 6, the mock in row 7) | PASS | only FOREST OVERLAY V0.24.530, top left; its end at 10.5, 10.5, 10.4 % of the width, the mock's at 10.4 |
| 3j: the HUD's scale | PASS | 1, 0.71, 1.33 |
| 3d, 3f, 3h: texts beside the title line | say nothing | see below; the pictures carry it |

Closed: T-0739 T-1652. Evidence, still open: T-0748 T-0759 T-0781 T-0955 T-0957.

## Why the five stay open

The script clicks no row that holds more than one control; its BY HAND lines (4kb, 4kd, 4kf, 4kh, 5kb, 5kd, 6kb, 6ke) were not played.
- T-0781: the item caps' rows, PAINT's colour and keys. T-0955: the same, On death's list, the held reports row, Views' rows of 5kb and 5kd.
- T-0748: step 1 in one checkout with 1k and 4k (it was right in `../pc-2026-12-30-tester-2-s1c`), the held reports row.
- T-0759: step 1, On death's list, a death with each answer (round 4, 4 and 4p). T-0957: the Practice edit rows, 6kb, 6ke.

## The script

- Mended (e3de8375e): `controls.py` took a row only if its words stood once on the page; 100% is a tab too. Of several it now takes the one in small type.
- Not mended: 3d, 3f, 3h can't fail. The measured frame holds the round's own notice only, not even the title line, so a HUD text too many would not be read either.
- The first `--alone` stopped at the start: `game launch` threw a NullReferenceException within a second, before the plugin's log began. The same command right after it worked. Cause not looked for; not seen again in the five starts after it.
- "PROBLEM the saved window size was 1920x1080" is the known reading from inside the app: `window-size.py show` said 2560x1664 before and after.

Seen, not judged: the HUD title has a hard black outline, the mock a soft shadow and a dimmer version number.

## The PC at the end

Game closed, all locks free, `game-copy.py off`, Steam started through explorer.exe and running, window size 2560x1664. The copy has the run file alone installed. Nothing went to the live site or speedrun.com.
