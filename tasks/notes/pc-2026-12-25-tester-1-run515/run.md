# v0.24.515 on the PC, second start. "tester-1", 2026-12-25 20:11 to 20:31 UTC

| Item | State |
|---|---|
| Release: run 51790835421 | **PASS**: build and release jobs green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| T-2119: `e2e.py --smoke`, the tag's Dev build, exe start, local site | **PASS** 2/2 |
| T-2119: update from v0.24.514, started through Steam, real Enter on UPDATE and on RESTART TO INSTALL | **PASS**: both files byte-equal to the release's, updater renewed, "up to date (v0.24.515)", 0 exceptions |
| T-2119: release files, exe start, slot list ANONYMOUS, a timed spot with real R and W, WATCH (F9) to the end, real ESC | **PASS**, 1.339 s, back at the same place and result panel, 0 exceptions |
| Short `e2e.py` run: `timed first_move restores`, Dev build | **PASS** 3/3 |
| T-2514.md 8: *Logs in the inventory* on, 3 stored: RESTART, Full load, Full load from the title | **PASS**: 3 stored each time, none on the shoulder, axe in the hand, bag the same, no log on the ground |
| T-2514.md 7: slot 5 saved carrying two logs (the game's own save list, a real click), loaded from the title | **PASS**: the same as v0.24.513 |

Main install, saves folder 0 (ANONYMOUS), uploads off. Everything but the update was played from exe starts with Steam closed. Exceptions: 0 in all six logs; no `Upload:` line in any.

## Step 7, what "the same" is

On both versions after the load: no logs on the shoulder, hands empty, the two logs lie on the ground at 3.5 and 5.1 m (`Log(Clone)` 0 before the save, 2 after), the bag the same.
Pictures: `step7-v0.24.513.jpg` (carry, save list, after the click, title, loaded), `step7-v0.24.515-loaded.jpg`. v0.24.513 was a Dev build of its tag.
Two tries did not count, because nothing was saved (the slot's files had not changed): one stopped at the save list, one had the overlay's UPDATES page over it.

## Seen, not new

After a Full load the axe is red with blood, after a RESTART to the same start it is clean. v0.24.513 does it too (one Full load each, `step8.jpg` is v0.24.515). Not looked into; the gate's session 1 saw it after replays.

## Not done

- T-2119 and T-2514 are not updated in the task file. What `e2e.py --release` wrote there was taken out, so that it does not clash with the release batch.
- Full `e2e.py` suite: left out `tabs`, `runmode`, `inventory_fps`.
- T-2514.md steps 2, 5, 6 and 10 were not on this list.

## The PC after it

v0.24.515's release files; config, saves and `steam_appid.txt` byte-equal to the start; BorderlessWindowed true, window size 2560x1664; Steam running; game and local site closed; all locks free; `runner.txt` lists the live site's line only.
Three problem reports held by the plugin, all "SteamAPI_Init() failed" from the exe starts, removed with the test's files; nothing was sent.

## Set up again

Scratchpad `...\s\006612269868\scratchpad`, laid out as in smoke510.md: `bak515` + `restore515.py [go]`; `t/dll` has rel514, rel515 and the Dev builds tag513, tag515; the logs scripts are in `g/t` (`a_title.py` starts the game, then `s7a.py`, `s7b.py`, `s8.py play|title`). Spots from `C:\ForestCopies\gate514-spots`.
