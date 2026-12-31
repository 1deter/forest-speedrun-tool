# Sittings 2a and 2b (tasks/notes/hand-sittings.md). tester-2, 2026-12-31

Dev build of be8ab5e33 (it calls itself v0.24.542), test copy 2, slot 5 (list looked at in both starts: ANONYMOUS), `alone` held, real mouse and keys, 1920x1080.
Reports, uploads and sends off, website a local one, site token and speedrun.com key empty. Two starts (round 19 step 2 restarts the game), 38 pieces, no crash.

| Task | Result | Seen | Minutes |
|---|---|---|---|
| T-0776 | PASS, still open | KEYS has the bands ZONE EDITOR, REPLAY, FLY and PAINT, each with its keys. GRID on H, UP on T, PAUSE on O: the key row shows the new key (`rebound-key-rows.jpg`) and the key works; Paint on K paints; a click on its cap opens KEYS at its row | 2.5 |
| T-0817 | PASS, still open | ESC out of the zone editor from F2, from ESC > OVERLAY, and out of freecam: menu closed, timeScale 1, 3.1 / 3.1 / 3.2 m walked | 1.5 |
| T-1293 | PASS, still open | Left by ESC, by KEYPAD *, by the row's tick, and quit to the title with it on: SINGLE PLAYER's page opens by a click, BACK works (`title-after-freecam.jpg`) | 3.5 |
| T-1005 | PASS, still open | Practice's search and KEY REMAPS' filter: `rope` lit whole, BACK empties, the caret on in some pictures and off in others (`ctrl-a-*.jpg`) | 1.5 |
| T-0894 | PASS, still open | Pause menu: the list after BACK, after ESC, after OPTIONS and ESC. Edit HUD: the game alone behind it. Log: "BACK took effect (1 frames)", no warning. Title: BACK works, ESC does nothing (see below) | 2 |
| T-0912 | PASS, still open | `+ Item`, ROPE in capitals, ENTER adds it, its page as wanted but for the foot (see below); the bag is as before after ESC twice (`bag-after-edit-hud.jpg`) | 1.5 |
| T-1138 | PASS, still open | RENAME by one click, `rig`, ENTER. RESET: SURE?, then the timer is back (`profile-reset.jpg`). DELETE: Default again | 1.5 |
| T-0847 | PASS, still open | At 50, 100 and 198 % no x on a letter; the x of S and of CTRL takes that key alone; edge dragged 40 px: 50 to 65, 100 to 115, 198 to 200 %, all keys stay | 2 |
| T-0775 | PARTLY, open | Changelog and spot list right. 100% tab with a 717-line list: one notch takes the groups' bands away, two bring them back (`hundred-own-list-notches-0-to-3.jpg`, I-1324) | 3 |

Minutes are of game, by the pieces' own clocks, rounded. `tasks.py set ... --status confirmed` refused T-0776 and T-0817 (evidence `--by tester-2`); the others were not tried, for the same reason.

## Faults filed

- I-1324: the 100% tab's bands at one notch; a blank gap under the band at three. Severity 1.
- I-1325: Edit HUD > Inputs, SURE? of DEFAULT KEYS stands about 3 px higher than ADD KEY (`default-keys-sure.jpg`). Severity 1.

## Lines of the page that were wrong

- T-0776: `settings._frame.S` answers `{BlockScroll}`, no number; seven single notches show every band.
- T-0817: EDIT opens the spot's page; the zone editor is EDIT IN THE WORLD at its foot.
- T-1005: KEY REMAPS shows only a `+`; a click on that row opens the list, with the filter ready to type in.
- T-0894: at the title ESC on Options does nothing. The task's `keep` line leaves the title's Options page as it is, so not filed.
- T-0912: an item's page has the foot ESC BACK, and ESC goes back to the list; ESC DONE is the Values page's. The real key I opened no bag here: `call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory` does.
- T-1138: NEW opens the naming at once. RENAME keeps the old name, so CTRL+A first. SURE? runs out after a few seconds: two clicks close together.
- T-0847: DEFAULT KEYS wants two clicks. After an edge drag the block keeps its top left corner, so its edge stands elsewhere at the next size. The slider's end gave 198 %.
- T-0775: the changelog is empty until a check: round 42's `ready`, `offer("0.99.2", LONG*4)` and `check` fill it from this PC. The 100% tab fits 255 lines and does not scroll; 45 groups of 14 made it.

## The PC afterwards

Game closed by the script, Steam runs, all locks free, `game-copy.py off` run, saves put back from the backup `C:\Users\user\Documents\Claude\keep-saves-2a-1798748566` (kept).
Window size put back and read: 2560x1664. `play-hands.py` ended with code 1 for its line on the app's own copy of that size alone.
