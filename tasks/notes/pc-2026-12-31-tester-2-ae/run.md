# Session AE. "tester-2", 2026-12-31, 15:37 to 15:43 UTC

Dev build of 01eecc8fa (it calls itself v0.24.541), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. Four commands, one try each, no crash, no step stopped by its script. Only `17` loads a save: its slot list was looked at before and said ANONYMOUS. The other three stay at the title. Whole output: `output-*.txt`. Every picture of the four steps was looked at.

| Command | Result | What was seen |
|---|---|---|
| `3 --only 4` | PASS, 4 of 4, 2 pictures | RUN NOT STARTED "the site's save is not the official one, tell the moderators" and "the site does not have this run spot, tell the moderators"; no checksum, no exception text, no run started (`run-not-started.jpg`) |
| `17 --only 1` | PASS, 4 of 4, 1 picture | the website slow: "Asking the website..." under the second spot's name, visible grey (white at 70 %), no table; then its two runners, none of the first spot's (`asking-the-website.jpg`) |
| `1 --only 3w` | PASS, 4 of 4, 4 pictures | Runs tab, list and page, 1920x1080 and 1366x768: every long line 1 px. In the pictures the upright line between board and picked run and the level line above are 1 px each and the same grey (30, 30, 30) at both sizes (`runs-tab-lines.jpg`, 8 times enlarged) |
| `44 --only 1` | PASS, 11 of 11, 11 pictures | the ENTER cap and the corners of the box Online enlarged: one even line (`box-corners.png`) |

`44`, the pixels read from the 1920x1080 pictures, all four sides with their corners: ENTER's cap on Online (108, 108, 108) throughout; the box Online (51, 51, 51) throughout; the box Overlay features (51, 51, 51), its ENTER cap (112, 112, 112) throughout. ESC BACK's cap, from `1 --only 3w`'s page picture: (71, 71, 71) throughout. No corner pixel is brighter anywhere. Both boxes are whole at 1024x768 too, A ticks everything and reads NOTHING, answered they are gone and the menu is not dimmed.

## The tasks

- **Closed: T-0543** (both refusals say what to do; a failed game save needs no play, see its evidence), **T-0826** (the asking line was the last one missing; the others: `../pc-2026-12-31-tester-2-adz/run.md`), **T-0988** (the Runs tab was the last one missing; Practice and Views: the same notes).
- **Open: T-0962.** Its two verify lines are met. Its QA line also names a Runs quick panel (the RULES box or the box THIS RUN WILL NOT BE VALID): no step of this session opens one, and the only whole picture of one in the notes is of v0.24.467, before the fix. `1 --only 1` shows both boxes; read their edge there.
- T-2213: its new words were seen, evidence written, its status left alone.

## Script faults

None that stopped a step. Each command ends with exit code 1 because of the known line "the saved window size was 1920x1080" (the app's own copy of the registry). `44`'s 1c still says "2 of 9 shared texts in place" against a mock that is older than the box: not a fault of the page.

## The PC afterwards

Game closed by the scripts, Steam runs and was not restarted, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, `game-copy.py off` run here. Copy 2 holds both files of 01eecc8fa. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ae`.
