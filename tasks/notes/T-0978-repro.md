# T-0978 repro attempt, shipped v0.24.482 (Dev build of the tag), bridge 2026-12-19, forest-tester

Result: NOT reproduced. In every variant tried the cursor ended free when a menu (pause menu) was up and locked only when the game was back in play (World view).

Setup: Slot 1, Practice spot 1st logboost (s-6a42bcf056fb), one 3.03 s attempt made by teleport (start zone, then end box). 1920x1080 windowed.
The Practice tab's left list drew EMPTY in this install (spot list blank even with spots present; BridgeSelect worked), so WATCH could not be clicked.
The replay was started through the same code: `PracticeRunModule.ToggleReplayCamera` (comparison run; shares StartReplayCamera / TickReplayCamera / EndReplayCamera with WatchAttempt). Esc was a real SendInput key.
It does not "end" by itself: at the end the clock holds (00:03.026, SPACE = PLAY); it ends on Esc only.
Read each time: Inventory.CurrentView, Input.IsMouseLocked, Cursor.lockState / visible, Screen.lockCursor, Time.timeScale, mainwindow.PanelOpen, _camOn.

| # | Steps | After | Cursor |
|---|---|---|---|
| 1 | Practice tab open (window), replay on (view Pause, free cursor), Esc | replay off ("off - Esc"), window closed, view World, game running (r7) | Locked, IsMouseLocked True, lockCursor True - correct, no menu is up |
| 2 | window closed, replay on, Esc | replay off, view World (r9) | Locked - correct |
| 3 | game pause menu open (real Esc; view Pause, timeScale 0), replay on, Esc | replay off, pause menu stays (r12) | lockState None, IsMouseLocked False, timeScale 0 - FREE (good) |
| 4 | replay on, left at its end (3.026 s), window toggled closed, Esc | replay off, view World | Locked - correct |
| 5 | pause menu open, window open on Practice, replay on; Esc, then Esc | 1st: replay off + window closed, view Pause, cursor None (menu stays); 2nd: view World, Locked (r15) | free while the pause menu is up |

Log: `Replay camera: on - 's-6a42bcf056fb' comparison run of 3.03 s ...` then `Replay camera: off - Esc, at 3.03 s.` each time; no `Cursor` warning lines.
Not tried: WATCH started from the TITLE screen (needs a player; StartReplayCamera says "No player yet"), a replay from a WATCH click (list blank), WATCH of an online run. If the author's "main menu" is the title screen, this needs the author's exact steps.
Shots: r6 (window + replay), r7 (after Esc), r9, r12, r15 in this folder.
