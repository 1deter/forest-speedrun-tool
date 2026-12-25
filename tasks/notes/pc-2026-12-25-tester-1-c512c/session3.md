# v0.24.512 candidate ef324bf5c (T-2112), the last session, "tester-1", 2026-12-25 from 04:41 UTC

Main install, Dev build of ef324bf5c built anew (holds 8edd8b9fb), the **run file alone**, exe start with Steam closed, build id 12345678. Real mouse and keys, bridge off but for the NOT VALID run and part D. Local site, sends off, site token and speedrun.com key empty, `RecordActors = true`. Code white is counted by `tools/drag2.py` (scaled `drag.py`, crop follows the box to the edge). No evidence was recorded on any task.

## A. 1366x768: PASS
| Point | Result |
|---|---|
| Damaged run file at the title, before any run (a packed run cut to half, alone in ZZ Bravo's folder, 3 made-up board runs) | **PASS**: row NOT READ in grey (`a-list-not-read.jpg`), page note "Saved runs not all read: the log names them." (`a-page-note.jpg`), log `1 saved, 0 the runner's, 0 finished, best none, 1 not read` and `Could not read 20261223_015703_111.111.run: a packed run cut short` (the name without its `.fpk`) |
| ATTEMPT 2 STARTED under the code box from first to last frame | **PASS** (`a-attempt-started-film.jpg`; the first attempt of a start shows no such notice in the film) |
| SPLIT KEY NOT USED under the box | **PASS**; box at the bottom: notice at the top again, place kept (`a-notices-box-bottom.jpg`) |
| Box a little below its usual place (y 50 and 90 of 768) | **PASS**: the notice stands under it, or above it, never over it (`a-notices-box-near-top.jpg`). With the box at 50 the notice does not show over the menu |
| F2 in the run, all four tabs, Runs list and page | **PASS**: same place and size, readable, no tab name covered; clicks and Esc work (`a-menu-tabs.jpg`) |
| NOT VALID run (bridge on, a category that does not allow it; then the game's speed changed) | **PASS**: box, NOT VALID and reason over the menu on every tab, same box width (`a-not-valid-tabs.jpg`, `a-not-valid-long-reason.jpg`). Both reasons fit whole, so **a cut reason was not seen** |
| Drag series, 7 heights and the right edge, top and very bottom | **PASS**, all 9 places readable over the menu (`a-drag-1366x768.jpg`) |

White pixels (EDIT HUD / over the menu): 26: 361 / 532; 300: 429 / 636; 540: 2689 (bright scene behind) / 461; 700: 460 / 515; 800: 453 / 473; 900: 367 / 590; 1010: 450 / 506; right top: 398 / 579; right very bottom: 420 / 560. At 300 and at the right top some of the menu's own white is in the crop. Over the menu there is more white because the letters have no dark outline.

## B. 1920x1080: PASS
| Point | Result |
|---|---|
| A cut copy beside the good run of the e2e category, at the title | **PASS**: 2:02.323 shows (`b-list-cut-beside-good.jpg`), log `2 saved, 1 the runner's, 1 finished, best 122.323, 1 not read`. Cut file taken away |
| Drag series and right edge | **PASS**, all 9 places readable (`b-drag-1920x1080.jpg`); 900 and 1010, which had 0 on the last build, are there |
| COMPACT and clock only | **PASS**: no rule above the clock, in EDIT HUD and on the HUD (`b-looks-edit-hud.jpg`, `b-compact-panel-hud.jpg`) |
| Usual place, Runs page and Settings | **PASS** (`b-usual-place.jpg`) |

White pixels (EDIT HUD / over the menu): 26: 1176 / 1254; 300: 1194 / 1571; 540: 5421 (bright scene) / 1204; 700: 981 / 1331; 800: 1296 / 1257; 900: 1119 / 1109; 1010: 1023 / 1381; right top: 1130 / 1389; right very bottom: 1167 / 1054.

## C. 2560x1664: PASS
Borderless, because a window with a frame stands partly outside the screen at this size.

| Point | Result |
|---|---|
| Drag series and right edge | **PASS**, all 9 places readable (`c-drag-2560x1664.jpg`) |
| Usual place (`CodeX = -1`), Runs page and Settings, SPLIT KEY NOT USED under the box | **PASS** (`c-usual-place.jpg`) |

White pixels: 26: 2511 / 3216; 300: 2476 / 3261; 540: 11408 (bright scene) / 2796; 700: 2748 / 3176; 800: 2978 / 3072; 900: 2812 / 2770; 1010: 3914 / 3003; right top: 2555 / 3893; right very bottom: 2514 / 3841 (the menu's own EDIT HUD and RESTART RUN are partly in the last two).

Seen, no fault of this build as far as I can tell: a box dragged to the middle at 1920x1080 stood about 15 px right of the middle at 2560x1664. The saved place is a number, and the shape of the screen differs. The untouched place (-1) is centred at both.

## D. e2e, run file alone: PASS
`launch` and `runmode` 2 of 2, against a local site, bridge on.

## Logs
No exception in any of the ten starts. The only repeated error line is Steamworks not starting, with Steam closed (allowed; it made three local problem zips, nothing sent, taken away). `Screen effects: not found after a game update` came at two starts; the logs of the build before (c512b) have it too.

## Not covered
- A NOT VALID reason long enough to be cut (both seen fit whole).
- With the code box a little under its usual place (y 50 of 768) a notice that shows on the HUD did not show over the F2 menu; seen once, not looked into.

## End
Config, plugins (v0.24.511's release files), patchers and all saves equal to the copy made at the start; borrowed Slot 1, cut run files, logs and run reports of these starts removed. BorderlessWindowed true, 2560x1664. Game and local site closed, Steam started, locks free, no local address in the runner list. Nothing was sent.
