# T-1000 repro attempt, shipped v0.24.482 (Dev build of the tag), bridge 2026-12-19, forest-tester

Result: NOT reproduced as a distinguishable bug. Caveat: the bridge's screenshots never show the game's own pause menu (a plain Esc pause, no overlay, also shows only the blur: tasks/notes/T-0978-repro r12 and the same blurred frame), so "a blur with no menu" cannot be told from a normal pause by a shot.

1920x1080 windowed, Slot 1. Edit HUD opened by a real click on EDIT HUD (top right of the overlay window); Esc by SendInput.

| # | Steps | After | State |
|---|---|---|---|
| 1 | overlay window open (view Pause, cursor free), click EDIT HUD (h2: Edit HUD panel, world not blurred), Esc | back in the overlay window on the Practice tab (h3, h5), nothing blurred | PanelOpen True, view Pause, IsMouseLocked False, lockState None, timeScale 0 |
| 2 | pause menu open, overlay window opened on it, EDIT HUD (h4: panel, unblurred), Esc | the overlay window returns (h5) | view Pause, cursor free |
| 3 | then Esc again | window closed, blurred game with the overlay's HUD only (h6) | PanelOpen False, view Pause, timeScale 0, lockState None, IsMouseLocked False: the same state as the game's plain pause menu |

Log: `PauseBlur: 2 blur(s) under MainCamNew off while Edit HUD shows.` then `UiMode: Esc left Edit HUD` - the blur comes back on leaving; no warnings.
So: Esc leaves Edit HUD for the window (not a bare blur); the final blurred frame in step 3 is the pause menu state, which this capture cannot show. A pause-menu object could not be found over the bridge (`find PauseMenu` by name and by type: 0). To settle it, someone needs to look at the real screen (the author's own report is the only sighting).
Shots: h2-h6 in this folder.
