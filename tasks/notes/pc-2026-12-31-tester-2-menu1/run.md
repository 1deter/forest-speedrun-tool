# The menu by the mouse (1.0 plan, "A tester alone", session 1). tester-2, 2026-12-31, 18:23 to 18:33 UTC

Dev build of d5d3511ef (it calls itself v0.24.541), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, real mouse and keys, 1920x1080.
Reports, uploads and sends off, website address a local one, site token empty; no speedrun.com key was set up. One start, 7 pieces through `play-hands.py` (`tools/`), no crash.
Stopped after about 9 minutes of game, not 30: the session's own context was past its cap (250k), not for lack of tasks.

| Task | Result | Seen | Minutes |
|---|---|---|---|
| T-0848 | PASS, still open | Round 16 step 5: BACK, then a click 12 px right of DELETE's last letter on CLEAR TIMES and on DELETE: answered, no list open under it. Settings' box: PAINT, CLEAR, the same click: 30000 dots gone, box shut (`paint-clear-box.jpg`) | 1 |
| T-1002 | PASS, still open | Live line's tip: "Draws your line while you run. Off: only the finished run's line shows (needs Keep after finish)." Keep after finish off, a click: the yellow line goes from the preview (`live-line-tip-on-off.jpg`) | 0.5 |
| T-0784 | PASS, still open | PAINT FULL made by the held paint key (29990 dots from a file, the last 10 painted), F2: PAINT with MARKS lit, not lit 2.5 s later. A click on Paint's cap: KEYS, its row lit (`paint-full-notice-row-cap.jpg`). LOGS FULL and SENDING RUNS IS OFF: round 46 step 2, all pass. Held reports: 27 December | 2 |
| T-1026 | PASS, still open | Round 21 step 4k: a setting, ENTER; `/` opens an empty line; ESC closes it at once | 1 |
| T-2190 | open | ESC by real keys: On death's list first, then the menu, the game's own menu still there (it was open before). Left: step 9, the speedrun.com box | 0.5 |
| T-2192 | open | Step 6: a stroke by the held key, `do undo paint`: 1 dot, then 0; again: NOTHING TO UNDO. Step 18 in 4k. Left: step 10's other runners' names | 0.5 |
| T-0782 | open | An open zone checkpoint offers ITEM, EVENT and EDIT IN THE WORLD, no sphere or polygon (`new-zone-row.jpg`). Not seen: a list that opens upward | 1.5 |
| T-0774 | open | Only On death's list opened by a click and shut by ESC. The other lists were not played | 0 |
| T-1068 | not played | The menu's frames on a board with runs | 0 |

Minutes are of game, the pieces' own clocks; reading up and writing the pieces took about as long again. Start and load: 1.5 minutes.

**Not closed:** `tasks.py set ... --status confirmed` refused T-0848, T-1002, T-0784 and T-1026: the evidence is recorded `--by tester-2`, as this session was told, and it takes only `forest-tester`, `author` or `qa:<name>`. Nothing was relabelled to get past it.

## For the plan

- RESET ALL KEYS has no box: the word turns to SURE? and wants a second click (only the first was made). Round 16's hand line 5d still names a box there; PAINT's CLEAR is the Settings box to click.
- T-0782: only the game's own Options pages have lists that can open upward. The last three lists of DISPLAY, GRAPHICS, GAMEPLAY and CONTROLS, and all of DISPLAY, opened downward at 1920x1080. Not tried at another size.
- T-2190 step 9: `scripts/fake-src.py` and the bridge's `srcbox` open the box with nothing sent out. DevSrcApiUrl must point at the stand-in before the start.
- T-2192 step 10: round 17's local board has other runners.

No fault of the tool found; nothing filed. The first try at PAINT FULL proved nothing: the dots' file is read only when the spot is picked anew.

## The PC afterwards

Game closed by the script, Steam runs, window 2560x1664, 0 of 48 save files changed, all locks free, `game-copy.py off` run. Copy 2 holds both files of d5d3511ef. Saves' backup: `C:\ForestCopies\keep-tester2-1231-menu1`.
`play-hands.py` ended with code 1 for its known line on the saved window size alone.
