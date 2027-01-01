# Two rows of sitting 2b, and sitting 4a (tasks/notes/hand-sittings.md). tester-2, 2026-12-31

Dev build of e8ff7883c (it calls itself v0.24.542), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, one start, 37 pieces, no crash.
Reports, uploads and sends off, website a local one, site token and speedrun.com key empty. About 25 minutes from the save loaded to the end. 4b was not started.

| Task | Result | Seen | Minutes |
|---|---|---|---|
| T-0775 (T-2852) | PARTLY, open | Own list of 45 groups of 14 (717 lines), 1024x768. 0, 1, 2 and 3 notches: every column has its heading, no half row (`hundred-notches-0-to-3.jpg`). End: right. In the middle, two steps in a row: the third column shows its last row with no heading (`hundred-middle-row-without-heading.jpg`, I-1717) | 1.5 |
| T-0847 (T-2852) | PASS | One click: SURE? at the same height as DEFAULT KEYS and ADD KEY (all read 389.5, `default-keys-sure.jpg`); it lapses, two clicks bring the default keys back. The sizes were seen in the last sitting | 2 |
| T-1354 | PARTLY, open | Rocks, most / held. Own bags, start without: 10 / 10, in the replay 5 / 5, after 10 / 10. No bags, start with both: 5 / 5, in it 10 / 10, after 5 / 5. No "refused" in the log. **Left:** save, load, read | 2.5 |
| T-1189 | PASS | Bare axe's run watched with an own feathered axe (`axe-bare-run-own-feathers.jpg`), and the reverse after a load to a bare axe (`axe-feathers-run-own-bare.jpg`): the runner's axe in PLAYER, zoomed out and FREE CAM, a swing too; after it the own axe, its count of 3 feathers unchanged. In the first the zoomed out pictures show his back, not the axe | 4 |
| T-1183 | PARTLY, open | Lighter lit, into the sea, out: the flame goes out under water and is back on land, in the run and in both replays, own lighter away (read False) and lit (read True) (`lighter-in-water.jpg`: run, away, lit). **Left:** round 27 step 4 stops at its flashlight, so its own lines were not played | 6 |
| T-1187 | FAIL, open | Cave 2. Own lighter lit: as dark as the run, the lighter lit after it (`cave-own-lighter.jpg`). Own burning axe: orange light on the rock (I-1718), one WATCH, both views, axe still burning after it. Own timed bomb: a pale shaft of light (I-1719), two WATCHes. `cave-own-axe-and-bomb.jpg`; `cave-brightened-4x.jpg`: run, bomb, axe / empty hands three times. **Left:** the Developer tab's RECORDINGS; the axe a second time | 7 |

Minutes are of game, rounded, with the tries that went wrong. The PASS tasks stay open: `tasks.py set ... --status confirmed` refused T-0847 and T-1189 (evidence `--by tester-2`).
The pictures of the notches are cut at the foot; the whole ones had no half row.

## Not certain

- T-1187, the axe: it could not be lit again in three tries, so there is no second WATCH with it.
- T-1354, the first try of the reverse: 10 rocks held with room for 5 before, 5 after. Taking a bag away over the bridge leaves the rocks, so that was my set-up; with 5 it was right.
- T-1183: the run's pictures have a white patch of light on the ground that the replay doesn't. I had put the flashlight away over the bridge just before; it was gone once the flashlight was taken out again. Not filed.
- Cannibals and Virginia came near in the night runs with NoEnemies on: a step's put-back had switched it off between two pieces.

## Lines of the page that were wrong

- T-0847: SURE? comes only when the keys are not the default ones: take a key off first.
- T-1354: slot 5's save owns both rock bags already, so the mat takes no recipe. Take them away and give them back: `Inventory.RemoveItem 282 1 true false` and 214, `add(282)`, `add(214)`.
- T-1189: `craft(r,(80,104,42))` puts no feather on, and neither does round 27's `sharpen`. With the bag open it works: AddItem, `press Inventory`, RemoveItem, the three `Add` on the cog, DoCraft, `wait 5`, `press Inventory` (gate514-c's `lab.py`, `craft`).
- T-1183: WATCH plays the spot's best run: after a film that stopped, use a new spot's name. After a flashlight the Lighter key takes the flashlight: `equip(48)` first.
- `r.undo` takes bridge lines, no function.
- T-1187: `wrapped` works once a start; then the mat refuses axe and cloth, also after a load of a start state.

## Changed in the repository

`tests/rounds/side_by_side.py`: item 51's name is `PlasticTorch`, the table said "flash", so round 27 step 4 stopped before its first picture. It now gets as far as the flashlight in the hand (not within 6 s).

## The PC afterwards

Game closed by the script, Steam runs, `game-copy.py off` run, my own list file deleted. Saves: 0 of 48 files had changed (backup `C:\Users\user\Documents\Claude\keep-saves-4a-1798752017`, kept).
Window size read after it: 2560x1664. `play-hands.py` ended with code 1: the app's own copy of that size, the round step's NOT READ lines and the changed file above.
