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
