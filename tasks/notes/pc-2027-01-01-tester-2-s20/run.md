# T-2879 and T-2881 for v0.24.553, then T-0774 and sitting 15: tester-2 (a fresh one), 2027-01-01

Dev build of 18ec1d4be: de95c540e with 83378eebe merged in (no code of its own; calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS),
`alone`, the round's local site, sends off. Pieces in `tools/` (`do.sh <piece>`), everything printed in `output.txt`.
Clean start: no error or exception of the plugin in the log; three warnings, the known ones: HarmonyX's isBatchMode, SteamAPI_Init, FirstPersonCharacter not found yet.

## T-2879: PASS, steps 1 to 3 (`steps.jpg`)

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | 1920x1080, two steps: "Hold Left Alt to click" whole, a gap and the frame below it; steps, Done / Can't / Help, the box and Send whole. For its first seconds the notice "Live session open" lies over step 1; gone in the picture kept |
| 2 | PASS | The same session, the window changed to 1366x768, 1280x720, 1024x768 and 2560x1440: the same at each, the steps' lines too (the line's height measured anew: 23.1, 24.5, 23.1, 23) |
| 3 | PASS | A step of two lines at 1920x1080: both whole, the rest 16 pixels lower, the last line whole |
| 4 | not played | optional |

## T-2881: PASS, all four steps (`options.jpg`)

Fullbright on N, pause menu > OPTIONS > DISPLAY, 1920x1080, real mouse and keys.

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | RESOLUTION's list opened by a click: N, then `/` stand in it (`N/`, NO MATCH), Fullbright stays off, no command line. ESC: the list shut, 1920x1080 kept, OPTIONS open |
| 2 | PASS | FIELD OF VIEW's number clicked: N, `/` stand in it in red, Fullbright stays off, no command line. ESC: 95 again, OPTIONS open. Once more with N and ENTER: 95, nothing of ours |
| 3 | PASS | List shut, no number open, on the same page: N switches Fullbright on, N again off |
| 4 | PASS | List open, F2: the list shuts and our window opens; F2 again: the OPTIONS page is back |

## T-0774: PASS, closed (`on-death.jpg`)

Settings > DEATHS with the practice file, On death opened by a click, V typed: REVIVE AT SPOT and RELOAD SAVE are left, the V yellow in both. ESC: the list shut, DEFAULT kept, the window still open.

## Sitting 15, on the round's own local site

Two starts: the one above, then the run file alone (`play-hands.py --run-file`, its pieces run with `HEAD=headr`).

| Task | Result | Seen |
|---|---|---|
| T-1101 | PASS, closed (`t1101.jpg`) | 1024x768, a long split name on TIMES: cut with `...`, smaller letters, not over BEST. HUD profile, "default" typed over a new profile's name, ENTER: "There is already a profile called default.", in the same letters as the other lines. During a run, the run file's Runs page: COMPARE and WATCH grey, a click on either does nothing, "Compare and Watch: after this run." once. That line stands only once a plane spawn is picked; without one the place says "Pick a spawn first." (a run begun by the bridge's `newrun` has no pick, a runner's always has) |
| T-1355 | PASS, closed (`online-restart.jpg`) | A run finished, its finish card up, Practice > ONLINE, the spot picked, RESTART clicked: the first picture is the start, no finish card, WAITING FOR THE FIRST MOVE; camera 0.1 m from his head, time scale 0; the first move starts it |
| T-2197 | 4, 7, 10 PASS, 9 but for one button; open (`name-save.jpg`) | 7: two spots Twin, each with its id; the one named is deleted, the other stays. 4: a full run is not offered to `starthere` or `renamespot`; picked, `starthere`: START NOT SAVED, a full run's start is the category's. 10: SPOT NOT SENT, a copy of a full run can't go online. 9: Name clicked, two letters by real keys, ENTER: renamed in the list too; SAVE HERE over two times: the box, SAVE: the start is where he stood, F7's restart comes back there, TIMES empty. **Left: DUPLICATE on ONLINE, which no build draws** (`PracticeMock.ShowOnlineExtras` is false, as REMOVE) |
| T-2310 | 3 PASS but for a kill; open | The attempt's page of a run: "Crafted: Crafted axe", "Built: Leaf shelter", "Hit by an enemy: 1 hit (Cannibal)". No kill: `EnemyHealth.Hit` of 500 and 5000 over the bridge left the cannibal alive or was not counted, the log has no kill. Left: one real kill in a run, its line on the attempt's page |
| T-0399 | PASS, closed | No game (`tools/big.py`): an hour's run of 180,001 samples, 6,528,510 bytes, posted to the local site: 200 in 0.2 s, its spot is there; read back with the same samples and values line by line. Sent as plain text, as the site's smoke test does; the plugin packs its own |

**For who plays the site next:** the hands' local site can take categories and spots while the game runs: `r.site.category(id, text)`, `r.site.spots.update(...)` and `r.site.server.RequestHandlerClass.online = {...}` (`tools/d1.py`), so no change of `play-hands.py` is needed. The run file alone keeps the categories it read at its start.

## The PC afterwards

Both starts ended by the script, each with exit code 1 for the known 1920x1080 line. Copy 2 holds both Dev files of 18ec1d4be (the practice file put back by hand, checksums compared). Saves against `C:\ForestCopies\keep-tester2-0101-553b`: none changed.
Window 2560x1664; the game's options not touched, field of view 95. Website token empty. Steam running, not restarted. The local sites stopped. `game-copy.py off` run.
