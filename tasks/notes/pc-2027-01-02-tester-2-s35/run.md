# T-2894, a clean start, the rest of sitting 29, 28 in part: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at before each start: ANONYMOUS), `alone`. Dev build of 33d9b60de with the notes of 660e1f3f1 merged in (9c9c56f33; the coming v0.24.559, calls itself v0.24.558).
Four starts, 13:31 to 13:50: run file, both files, run file, run file. Pieces in `tools/` (`do0.sh` at the title, `do.sh` in the loaded save, `look.py` for pictures), what they printed in `output.txt`.

| Step | Verdict | Seen |
|---|---|---|
| T-2894 1, 2 | PASS | real mouse and keys, each position by the tab's own number and a picture: one row lit, ENTER opened it; ESC and BACKSPACE come back to the row left, the mouse on another row's height, until it moves. `runs-one-row-lit.jpg` |
| T-2894 2, F2 twice | NOT SHOWN | F2 came back on the category's page each time, never on the list |
| T-2894 3, 6 | PASS | a moved mouse lights its own row, ENTER opens that; off the rows one row. A click on an unlit row opens it, RULES opens, PLAY brings the not-valid box (the bridge: no run was started) |
| T-2894 4 | PASS | `axis Vertical`, `press Take`, `press Back`: as 1 and 2. No real pad |
| T-2894 5 | PASS | 14 categories more on the local site, 18 rows: the last row, once more, still it; two notches up, still it (out of view); the mouse moved, its own row; ENTER opens that. `runs-scrolled.jpg` |
| Clean start, both files | PASS | no error line of the plugin; RESTART and a Quick load of a savestate at an ordinary place, he stands there and walks 6.2 m after each. `restart-quick-load.jpg` |
| T-0700 10, typing | PASS | Edit HUD's RENAME, opened by the mouse: letters and SPACE go into the name, Down and Up move nothing, ESC keeps the old name (`typing-a-name.jpg`). The command line typed over RUNS: the lit row stays |
| T-0700 6, a page without the box | NOT PLAYED | the bridge always brings it: a real pad on a build without one |
| T-2199 8, RESET ALL KEYS' SURE? | PASS | ENTER does nothing to it, ESC closes the menu, nothing was reset; it lapses after 3 s |
| T-2199 8, ENTER in the switch box | PASS | one press, the switch begins once (twice seen). With this all of 1 to 9 is seen: confirmed |
| T-2198 7 | PASS | by the notice's F2 and by F2 alone: ENTER starts the download, once |
| T-2198 8 | PASS | the practice file at 56 %: `/ update` says UPDATES NOT OPENED, it is switching; the download goes on (67, 82 %) to its end. `switch-while-downloading.jpg`. What was served was no plugin, on purpose, so it ended in `Not switched` and no restart |
| T-2198 2 | open | "in a run" and "by mouse" were never tried (`pc-2026-12-24-tester-1dd/run.md`), so the task stays open |
| T-1387, an update while a run is going | PASS | a spot's run: the notice, no window by itself, 12 s of download with the menu shut, the clock runs on, both files wait. `update-in-a-run.jpg`. ModAPI, the site's installer: NOT PLAYED |
| T-0990 | NOT PLAYED | not possible in a copy, below |
| Sitting 27 | NOT PLAYED | time. A ModAPI of 22 December lies in `C:/ForestCopies/t39/modapi`; its own Start was not tried, and where it starts the game from was not looked at |

## The main install was started, by this tester's mistake

13:45:51, the first try at T-2198 8. Only `_checker.BaseOverride` was set; the practice file is fetched by `_packFetch`, which has an address of its own. So copy 2 fetched the released v0.24.558 practice file from GitHub,
the switch went through, and its script had Steam start the main install (13:45:55). That one was closed about a minute later by closing its window, which was still the game's resolution dialog: no title, no save, no key pressed in it.
Looked at after: both plugin files, the overlay's settings and the overlay's log there are older than the start. Written at the start: BepInEx's own `BepInEx.cfg` and `harmony_interop_cache.dat`. Window size 2560x1664.
In copy 2 both files were deployed again from this checkout.

## The PC

Every game closed, Steam running, locks free. Both plugin files of this build in copy 2. Spot `e2e-s35-plain*` and savestate `e2e-s35-quick*` are left in copy 2. Saves kept in `C:/Users/user/Documents/Claude/saves-keep-2027-01-02-s35` and put back.
