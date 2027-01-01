# T-2878 for v0.24.553, then sittings 14 and 32: tester-2 (a fresh one), 2027-01-01

Dev build of 6a40c317b with da438aa84 merged in (no code of its own; calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS),
`alone`, local site, sends off. Pieces in `tools/` (`do.sh <piece>`; its `head.py` is sitting 16's pre, lib9, hand, lib11 and m in one).
One start, no error or exception of the plugin in the log; three warnings: HarmonyX's isBatchMode, SteamAPI_Init, FirstPersonCharacter not found yet.

## T-2878: PASS, all four steps

Spot `e2e-r6-live` (timed, one checkpoint), two runs, a spiked wall trap built in the second; CHECKPOINTS at LABELS, extra lines PB and Last run, Events on. Pictures at 1920x1080.

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | After RESTART two dots, `1.318 6.3 m/s +6.686`, `2.302 6.3 m/s +6.703` and "Last run" are in the middle (`labels.jpg`, left). Against the last run: "Built: Trap spiked wall" too. A real ESC: none over the pause list, the lines still there, blurred (`menus.jpg`) |
| 2 | PASS | DISPLAY, GAMEPLAY (LANGUAGE too), CONTROLS: none over a row. Six pictures going in and six going out, the half-faded ones among them: none. BACK, then ESC: all at their places (`labels.jpg`, right); none missing in the first picture after the close |
| 3 | PASS | F2 and F2 again: all back. Edit HUD in play: the labels show. F2 on the GAMEPLAY page, then Edit HUD: the page is seen under it, no label on it. Edit HUD was opened by the typed line, not by a click |
| 4 | PASS | WATCH of the run with the trap, held at 7.0 s: "Built: Trap spiked wall" shows; own pause menu by TogglePauseMenu: gone; closed: back, and the bar is up (`replay.jpg`). The W of the input overlay stays over the blurred world, as T-2250.md says |

Not the plugin: a trap built on the path stays and blocks later runs (two tries of mine did not finish). The run with the trap was then picked on the Practice page and watched from there.

## Sitting 14

Same start. Left unplayed: T-1053, T-0593, and the whole of sitting 32 (context full).

| Task | Result | Seen |
|---|---|---|
| T-0774 | DOWN and ENTER PASS; the cave's list can't be reached; open | Compare to, opened by one click: DOWN goes from BEST to AVERAGE, ENTER takes it and shuts the list (`list.jpg`). The cave's list is in EDIT's MORE fold, which `PracticeMock.ShowMore` (a readonly false) leaves out. Set to true over the bridge it reads True, and the page does not change |
| T-0512 | PASS in game; open | Live session against the round's local site, two steps sent over the bridge, Fullbright on N. In the reply box N, T, N give `ntn`, Fullbright stays off (`reply.jpg`); ESC leaves the box and opens no menu; N in play switches it. In an open list N filters, Fullbright stays. F2 with a list open closes the window, N works in play after it. F7 with a list open closes the window and restarts the spot: plugin.md says so (T-0986); the task's "does nothing" is older. Open because its verify step `forest-ux: Review T-0512` has no evidence (the checkers asked for it four times). The box was opened by the reply key's own method, not by Left Alt and a click |
| T-0752 | PASS, closed | Slot 5 with every item of the list given and the nature guide ticked but for one: 184 of 201. ALL, MISSING (17) and the held list (F8) are whole, done groups green or gone (`hundred.jpg`). FOUND and TOOLS AND WEAPONS under the clock: 184/201 and 17/17; the last plant ticked: notice `DEER MUSHROOM +1 185`, the line 185/201. An axe taken out over the bridge left the count at 17 (looked at only once, cause not looked for) |
| T-1053 | not begun | needs a start of its own with the config's FreshSlate at 0 |
| T-0593 | not begun | the PC's screen is 2560x1664; whether a 4K window can be shown was not tried |

**Found beside it:** in the live session's steps panel the last line, "Hold Left Alt to click", is cut off at its lower edge at 1920x1080 (`reply.jpg`, both pictures). Two steps in the list.

## The PC afterwards

Closed by the script, its clean-up done. Saves against `C:\ForestCopies\keep-tester2-0101-553`: 0 of 48 files changed, none new. Window 2560x1664, as it was. The game's options not touched, field of view 95.
Steam running, not restarted. Copy 2 holds both Dev files of this build. All locks free, `game-copy.py off` run. The hands' exit code 1 is the known 1920x1080 line.
