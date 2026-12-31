# The rest of sessions W and Y. "tester-2", 2026-12-31, from 13:10 UTC

Dev build of dc1b55859 (it calls itself v0.24.539), game copy 2, slot 5 of folder 0. Uploads, reports and sends off, tokens and speedrun.com key empty. No save loaded before the slot list was looked at: ANONYMOUS each time. Each step played once, every picture looked at. Whole output: `output.txt`.

| Command | State |
|---|---|
| `2 --only 6 3l 3f` | **PASS**: 7 of 7, 8 pictures right (`02-loads.jpg`: in a run, its load; after a finish, its load). INPUTS stood in the run and went in the load; title line, code and timer stayed. After a finish the load and the title screen show nothing of the HUD but the version, bottom right |
| `48 --only 3l` | **PASS by eye**, 3 of 4 by the script. The long name ends in dots on the timer and the finish screen, its times in their columns (`48-3l-long-name.jpg`). **3ld FAIL is the script's fault**: `2 (1 finished)` stands under ATTEMPTS, the script looks beside it (I-1704) |
| `54 --only 4` | **PASS**: F7 RESTARTS THE RUN under the code, whole (`54-4b-run-spot-aborted.jpg`). Seen besides: the notice there says "the next run starts a new game", which is wrong for a run spot (I-1703) |
| `45 --only 6` | **PASS**: 5 of 5. With LINES on all 14 settings take another value and hold it over a new start; before (session Y) the four of RUN LINES refused |
| `48 --alone --only 3k` | **PASS**: `mod` by real keys: MODERN AXE, MODERN BOW, MODERN BOW FLASHLIGHT, the typed letters yellow (`48-3k-mod.jpg`). Values lists Attempts, not ticked |

## T-0883, from the pictures and tables of the two earlier sessions

Closed. `49` step 3 (2e142bf0e): 5 gaps in Settings' page row, 2 in Views', each 29 px between the letters, which is the mock's 26 between the words' boxes. `45` step 5 (a7666dbec): PAINT's bands at 250, 436, 578, the mock's own places, 26 px under the row before; GAME's ITEM CAPS band 26 px under WORLD's last row.

## The tasks

- **Closed: T-0779, T-0866, T-0863, T-0883.** For T-0863 the added cap row was seen on 17 December (`pr-checks-pr69.md` 3d); its qa line's old saved cap and a checkpoint's item list were seen by nobody.
- **Open: T-0956.** It asks that each control of the Views pages writes. Seven do. Eleven were not read back: Live line, Keep after fail, Colour, Next seconds only, Ghost, Checkpoints, MORE LINES; REPLAY's Camera, Buildings, Auto-hide bar, its values. Six of them are drawn by their module, so the bridge's `setting` can't write them: `45` step 6 needs a few lines more.
- T-2208 not played again, as asked.

## The PC afterwards

- Six starts of the game in five commands, 13:12 to 13:22 UTC, no crash, no Windows Firewall question. Each command exits with 1 for the known PROBLEM line about 1920x1080 (the app's own copy of the registry); the real size was 2560x1664 before and after.
- Saves: 0 of 48 changed, the nested `TheForest\TheForest` not touched. Copy 2's config as at the start; it now holds this Dev build (both files). The main install was not touched.
- Game closed, Steam runs and was not restarted, no lock held, `game-copy.py off` run. Nothing went to speedrun.com or the live site. Logs and pictures: `C:/ForestCopies/t142`.
