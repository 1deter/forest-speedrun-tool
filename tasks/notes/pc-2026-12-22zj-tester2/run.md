# PC tester-2, 2026-12-22 from 14:06 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zi-tester2`.

| PR | Commit | Result |
|---|---|---|
| 146 finish card and Options | e559fbf4 | PASS, e2e smoke 2/2 |

## PR 146 at e559fbf4: PASS (`pr146-options.jpg`)
A made spot with six checkpoints, the card set to three rows and scrolled two down (CHECKPOINT 3 to 5).
- ESC: the card is there with its two buttons, still at 3 to 5.
- OPTIONS, then GAMEPLAY: no card. Down, Down, Up, Down moved the page's own highlight (SHOW PROJECTILE RETICLE to SHOW PLAYER NAMES) and the card stayed at 2.
- BACK: the card is there, at 3 to 5. Out of the menu: Down scrolls it again (to the end).
- Keys were key messages posted to the copy's window (`key.py`); OPTIONS, GAMEPLAY and BACK were opened by the menu's own `OnClick`, not by a mouse.
- e2e smoke: launch and restart pass, no exception line.
