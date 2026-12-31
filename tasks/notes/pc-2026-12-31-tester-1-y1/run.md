# Session Y, the first half. "tester-1", 2026-12-31, 11:34 to 11:55 UTC

Dev build of a7666dbec (it calls itself v0.24.538), main install, both files, six starts of the game in five commands, no crash. Uploads, reports and sends off, tokens and speedrun.com key empty. Slot 1 of folder 0 was a copy of its slot 5. Nothing loaded before the slot list was looked at: ANONYMOUS at each start (`slots.jpg`), through `../pc-2026-12-31-tester-2-abc/tools/round-looked.py`. Each step played once, every picture looked at. Whole output: `output.txt`.

| Command | State |
|---|---|
| `48 --only 3r` | **PASS**: 9 of 9, 2 pictures right (`48-3r.jpg`, from the top: ahead, behind, no time to compare with, no text). The new step did not stop |
| `53` | **PASS**: 32 of 32, 27 pictures right. WORLD is not its mock any more since T-1066: one column, no preview |
| `18 --only 7 9` | **PASS**: every check, pictures right but one small thing: REPLAY's preview has its caption over the forearm, so "First" can't be read (`18-replay-caption.jpg`, I-1701) |
| `45 --only 5 6` | Step 5 **PASS**. Step 6: 4 pass, **6b FAIL, the script's fault**, see below |
| `47 --only 1` | **PASS**: 7 of 7, 6 pictures right; `1n` by eye: Speed's p whole, ESC cap with four lines |

## Script faults

- `45` step 6, 6b: `views.lines.width`, `.opacity`, `.behind` and `views.thisrun.keepdone` answered "the row is held now (greyed)". LINES is off in that round's config, and rows under a heading that is off are grey by design. The step has to switch LINES on first (I-1702). The other ten settings took their value and kept it over a new start.
- `45 --only 5 6` with the slot list's guard: step 5 leaves Settings open, so the guard's picture showed Settings instead of the list. I closed the tab over the bridge and pictured the list again, then let it load. The guard should close the overlay first.
- Each round ends with the known PROBLEM line about 1920x1080 (it reads the app's own copy), so each exits with 1.

## The tasks

- **Closed: T-0757, T-0763, T-0807, T-0773.** What was not seen today is named with its earlier note in the evidence: for T-0807 the run file's pages (30 December) and the Developer tab (17 December), for T-0773 KEY REMAPS (26 December) and Edit HUD's Timer, Finish screen, Inputs (session X).
- **Open: T-0956**: only the saving of RUN LINES' rows is missing, by 6b. T-0781, T-0955 and T-0958 are held by the same line in the script's list.

Left of Y: `49 --only 3`, `56 --only 1f`, `48 --alone --only 3k`; and `45 --only 6` once mended.

## The PC afterwards

- v0.24.538's released files, both `.bak` and the updater are byte-equal to the start; denis's config too (117 files). Saves: 0 of 48 changed, my slot 1 gone, the nested `TheForest\TheForest` not touched.
- Window 2560x1664, game closed, Steam runs and was not restarted, my locks free, `game-copy.py off` run in this worktree, `runner.txt` lists the live site alone.
- The locks `game-2`, `game-3` and `game-4` were taken by "tester-2" at 11:39:45, during my first round, and still stand. Not touched.
- Nothing went to speedrun.com or the live site. No Windows Firewall question seen. Logs: `C:/ForestCopies/t138`; my copy of the config there is deleted.
