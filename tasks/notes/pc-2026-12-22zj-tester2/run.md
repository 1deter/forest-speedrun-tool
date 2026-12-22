# PC tester-2, 2026-12-22 from 14:06 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zi-tester2`.

## Handover (stopped at the session's context cap)
Next, in this order:
1. **PR 144, 2fe59ed9** (its build is on the copy). PARTLY DONE, nothing failed so far, no verdict yet. Done and left: see its section below.
2. **PR 145, 9b5b2790** (`t33\dll`): the six steps in the PR body; uploads only to a local site; also open recordings made before that build.
3. **PR 147, 0b234d43** (coordinator, 14:13; not built here): thin HUD rules. 1080 layout in a 1600x900 and a 1280x720 window: every rule on the finish screen, the timer's separators, the replay bar's outline and graph grid lines must show; scale 1 as before. Scripts `caps.py`, `rules.py`, `hud2.py`.
4. Part B: enemy states, sounds, fire, babies, worms, the shark's bite (`swimBite`).

State: game closed, lock game-2 free, config and spots put back, my two runs in `t33\made-runs` (an empty folder `runs\s-33a000000001` is left). Saves the same as `C:\ForestCopies\saves-backup-t30-start`.
Tools `C:\ForestCopies\t33\tools`. They name this checkout (interesting-mclean-9e0569): change it in `mcp.py`, `click.py`, `push.sh`.
- Copying the folder: rename the path only (`ForestCopies\t33`). A plain replace of `t32` also changed `Int32` in the probe and it would not load. Probe `t33\rprobe\R.cs`, **last number 607**; b601 to b606 there are broken.
- Start: `game-copy.py use C:\ForestCopies\2 --slot 4`, `build-mcp.py`, `loop.py lock take game --by tester-2`; then `setup.py on`, `fresh.py 607 4`, `spots.py`; n.txt holds 607.
- `key.py <vk hex>` posts real key messages to the copy's window (no focus needed); hotkeys, WASD and ESC all take them. Posted **clicks do not work**, in the overlay or the game's menu: both read the real cursor. Use `setting <id> <value>` for ticks and `call <button> GameObject.SendMessage OnClick` for the game's menu.
- `tick.py Views` (or a list, or `all`), `von.py on|off` (colliders, triggers, wireframe, trajectory, black boxes), `srch.py <pic> <words,..>` (search menu on screen), `wv.py <pic> <spot> <row>` (WATCH, fly, SPACE, ESC, walk; `restart` the spot first, as a run that is going refuses WATCH).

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

## PR 144 at 2fe59ed9: Views off, partly checked
**Seen, all right** (`pr144-views-off.jpg`, `pr144-views-off-watch.jpg`)
- Colliders, triggers, wireframe on, then the tick off: all gone 0.3 s later. The VIEWS tab goes; Freecam, Noclip and Fullbright go from the KEYS page. (The trajectory switch was on too, but I did not see its drawing before.)
- Search menu on screen: freecam, noclip, fullbright, collider, run line: NOTHING MATCHES. "ghost" lists one row, `REPLAY: FREE / LOCK THE CURSOR`; the steps say it finds nothing. It is a replay key, and replays work without Views, so it is not a dead row.
- WATCH from TIMES: bar and key row are there. Free view flew with W (12 m in 1 s) and D (7 m in 0.6 s). ESC ended it and the player walked 5 m.
- WATCH while a run is going is refused with "A run is going - finish or abort it first."

**Views off, still to do:** SPACE in the middle of a replay (mine came after its end, where it started it again), the other three views, the zone editor (flies, ESC leaves), the comparison run's markers and buildings, black boxes, the drawings back with the tick.
**Not started:** Timing, 100%, Paint, Game, Online, Timing + Online on screen; all on with the full e2e.
