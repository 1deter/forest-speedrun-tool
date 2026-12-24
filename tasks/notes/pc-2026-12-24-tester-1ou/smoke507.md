# v0.24.507: tag and smoke T-2104. "tester-1", 2026-12-24 16:48 to 16:58 UTC

Tagged at 7714946ba (the code of 238d8071e plus the version number) and pushed; files up by 16:51, SHA256SUMS right, a pre-release; GitHub's "latest" is still v0.24.441.

| T-2104 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start, local site | **PASS** 2/2 |
| Update from v0.24.506, started through Steam, signed in (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.507)", 0 exceptions |
| Release files, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.346 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel, 0 exceptions |

- Steam first refused to start the game (`AppError_16`, "Running" 1 left over from 15:25); a restart of Steam cured it.
- My script pressed Play! in the launcher after RESTART TO INSTALL.
- The health dial's red part also comes and goes in the live game at low health, not only in a replay: the note in `run.md` is no fault of the replay as far as seen.

## End
v0.24.507's release files and updater installed, v0.24.506 as `.bak`. Config, saves, `runner.txt`, `steam_appid.txt` equal to the start; borrowed save out; game and local site closed;
all locks free; Steam running; registry 2560x1664 (the game had left 1920x1080, set back). Nothing sent to speedrun.com or the live site.

## Next session
Scratchpad `...\400844941323\scratchpad`: tools point at the checkout `hopeful-wilson-9bf8e0` (bridge server built there). `bak507` is the PC as it is now, `restore507.py go` puts it back. `t\dll\tag507` the Dev build, `rel507` the release files.
