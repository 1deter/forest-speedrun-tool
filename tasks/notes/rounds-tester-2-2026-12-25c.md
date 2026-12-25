# Rounds 22, 23, 44 to 50, 41 (tester-2, 2026-12-25, third session)

Dev build of 3709bc670 (reads v0.24.514), game copy 2, slot 5, none with `--alone`. Pictures: `rounds-tester-2-2026-12-25c/`.
No round was cut off. Mended lines are NOT played again yet: "mended" below means the script was changed, not that the line passed.

## The tool (or for a decision)
- **Round 41, 5l: the game's OPTIONS page lies under Edit HUD** (41-edit-hud.jpg), in the game's own look, after OPTIONS was used and everything was closed. Seen once.
- **Round 22, 15a (twice): a Quick load leaves the `cavelight` lamp and `speed 2`**; the clock comes back. A Full load clears all three (the lamp `no`, speed 1).
- **Round 41, 1-37: values don't end in one column on DISPLAY and CONTROLS** (41-options-display-title-1920.jpg): slider numbers stand right of the other values. On GAMEPLAY they line up.
- **Round 44, 1i: the title's own menu is not shaded behind the box ONLINE** (44-send-1920.jpg). The words do not mix.
- **Round 48, 3e: an item's page opens over the timer** when its value is in the left column (48-item-page.jpg). The list moves off a picked element by design (T-0862); the mock has it at the left.
- Round 48, 1q: at Size 50 the action names under the keys can't be read (at 100 they can).
- Round 49, 3l: ALL / MISSING on the 100% page stand 4 px lower than the mock. The other pages are within 2 px in height.
- Round 49, 3: words of the page rows 5 to 11 px left of the mock, gaps 29 px and not 26. The words are drawn 2 to 7 px narrower than in the mock and the gap is measured between letters, so this may be the way of measuring. Not settled.

## Script faults, mended
- 22 13a: `help` is the tool's own word, not a game command left over.
- 23 2c: the tool asks a failed website again after 45 s, the script waited 30.
- 44 2o: 4:3 is one column by design (T-0748), so GENERAL scrolls there. 44 2s: the picture was taken at 1024x768, the row was below the edge.
- 45 4d, 5m: + Item is grey while ITEM CAPS is off. 45 6b: three rows are grey while On death is DEFAULT.
- 46 1bc: the view is called `Free`, not `FreeCam`.
- 47 1f: the foot of Values is DONE (T-0912).
- 48 2n: the row reads "Load-removed time, even with no loads". 48 2o, 2p: the large time keeps two decimals at least, by design.
- 50 1f: the drawings' names start with a number. 50 1j: MISSING has no FOUND.

## Script faults or stale expectations, not mended
- 46 1-27, 1-28: with Online off the ONLINE page still opens, with a sentence that says so. Round 17 expects that, T-1250.md 6 says "No ONLINE page". One of the two is stale.
- 47 td, 48 ta: at the title the item list and the action names were already there, so "Load a game first." and "Names show once a game is loaded" had no reason to show.
- 41 4a, 4c: the step ran in the save, not at the title (the picture shows the world). 41 1be: two rows match "Shadows" (SHADOWS, FAR SHADOWS).
- 41 3c, 3ba, 3bc, 3bd, 3bf and 44 4b: the crop cuts off the thing to look at.
- 49 1a, 1c: step 4's spot was still picked, so its timer showed. Play step 1 by itself.

## Cause not known
- 22 11c: `listitems` gave one line in the log, over 50 wanted (twice). Perhaps one message of many lines; the game's log was not read.
- 45 2a: `open settings key remaps` was refused right after the start at the title. Round 21 uses the same words.
- 49 4a to 4c: no checkpoint names drawn in the world while watching.

## Confirmed
T-0862, T-0806, T-0918 (round 48).
Left open though the script would close them: T-0786, T-0812, T-0906, T-0904 (44 1i); T-1343 (the browser sign-in was not played); T-0835 (REMOVE on a picked key not seen); T-0846 (a saved size of another value not seen); T-0879, T-0801 (41 1-37); T-0998, T-0997, T-1042 (cropped away).

## Still to play
`1 --only 5r 5s`; the mended steps: `22 --only 11 13`, `23 --only 2`, `44 --only 2`, `45 --only 2 4 5 6`, `46 --only 1b`, `47 --only 1`, `48 --only 2`, `49 --only 1`, `50 --only 1`; 41's 5 once more for 5l;
then `17 --only 1b`, `18 --only 6 7`, `19 --only 1h 6`, `20`, `21 --only 1c`, `25 --only 2`.

## State
Game closed, copy 2 freed, its locks free, Steam running, saved window size 2560x1664 (read through WMI), the save folders list as before. The main install was not touched.
Upload queue of the copy: `pending` and `attempts/open` empty, only `attempts/sent.txt` of 2026-12-24. The current game log and the rounds' logs name forest.deter.cloud nowhere.
