# PC tester "tester-1", part 60, 2026-12-23: fa20b25b (Dev), the last fixes, the paths they touch, the updater

Main install, Slot 1, through Steam, 1920x1080. Goes on from part 59 (`pc-2026-12-23-tester-1bq`). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

| Task | Result |
|---|---|
| T-1560 | PASS: F7 3 s after a death and F7 on a Continue's loading screen, each with a run-save and a new-game category; the left-over step heals. Full load during a load (practice file): "the game is already loading", a later one works |
| T-1561 | PASS: death 4.702 s (run save) and 2.372 s (new game), F7 reset 11.760 s, title "left the level", a finished run stays finished |
| T-1562 | PASS: read-only file, "Delete not saved.", nothing changed, no .tmp or .bak; after writing it again and a game restart both spots are there; the real delete holds (seen after title and load, not after a game restart) |
| T-1563 | at Ultra Low draw distance the written step FAILS, by the game's own option; at Medium PASS. Below |
| T-1564 | PASS: picked in the load, picked in the hold, nothing picked, Go to another row |
| Paths beside | PASS: start with F7, death in a run, restart, a new spot from the find line, SAVE HERE, its restart, delete |
| T-1387 | 5 of 6 PASS, below |
| T-1382 | NOT STARTED (the local site and gateway ran and work) |
| PR 166's look | NOT STARTED |
| scripts/e2e.py | NOT STARTED |

Not tried: two deaths from the cave capture (T-1392's 9f580cf2 asks for it).

## T-1563: the draw distance hides the sapling (`sapling.jpg`: before the cut; zsB at Ultra Low; zsB at Medium; an untouched sapling's place at Ultra Low)
- `LOD_Base.RefreshLODs` (IL): when the object's `maxDrawDistanceSetting` is below the player's `TheForestQualitySettings.UserSettings.DrawDistance` it calls DespawnCurrent, sets currentLOD -2 and returns. Order: Ultra, VeryHigh, High, Medium, Low, UltraLow. A sapling's value is Medium; denis plays at UltraLow.
- At UltraLow, after a load, the 60 nearest saplings: 36 at -2, 23 at 2, one at 0 (Sapling1_344, drawn). Two at -2 visited at 2 m, never cut: no view, no `CutBush2`. Why 344 is drawn after a load was not found.
- So once 344 was cut and put back it has no view: LOD_Sapling enabled, isSpawned False, CurrentLodTransform null, currentLOD -2, lodWasDestroyed False. Same in the session of the capture.
- Log, once: `NatureKeeper: of 1 bush(es) a restore put back 0 are gone again, 1 near stand with no view (Nature_Spawned/Sapling1_344@448.7,74.9,111.2).` At UltraLow this is a false alarm.
- DrawDistance set to Medium over the bridge (memory only): zsA, zsB, zsA, zsB after a title load, a hand cut then zsB, zsA by Full load then zsB: stands each time, still 5 s later. A fern (Fern2 at 436.8 72.6 90.1), five restarts: right each time.
- Open: whether a restore should bring back the view the sapling had before the cut at UltraLow. The untouched one keeps it, also after a trip away.

## T-1387
| Commit | Result |
|---|---|
| 75b7d0a7 | PASS: practice file 0.24.100 beside 0.24.492: PRACTICE FILE DOWNLOADED, Updates says UP TO DATE |
| 7499be54 | PASS: 40 KB/s, the run file took 57.8 s, the bar kept moving, downloaded |
| 38d3e1f9 | PASS: Enter pressed about once a second from the download on: the restart came only after the practice file (32.5 s more); both files 0.24.900 after it, no red notice |
| 22a99040 | PASS: the files added during a run: the notice shows, the window stays closed |
| 56ed0331 | PASS: update staged, game closed, a copy of install.ps1 with the two download addresses on the local server: 0.24.100 starts, no .pending left. The practice file's .pending was put there by hand |
| 1e94aee2 | NOT TESTED: needs a ModAPI game |

## Seen beside
- Deleting a spot leaves its `savestates/segments/<id>.fosave`. Not checked whether that is meant.
- From 30 s into a run F7 must be held (Hotkeys.holdAfterSeconds); a tap does nothing and logs nothing.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\412079929424\scratchpad\t\tools` (copy the folder with `..\dll`, `..\keep`, `..\gw`, `..\upd`; replace that id and `pensive-swanson-68bce7`; build `scripts/build-mcp.py`). `..\..\bak` = the v0.24.492 starting copy.
- New here: `s1.py` (die, F7, walk), `s4.py` (F7 on the loading screen), `title.py`, `sap*.py` and `dd*.py` (sapling), `t64.py` to `t66.py` (restart key), `rmx.sh <run folder|keep> <practice folder|none>`, `upd.py` (local release on 8765; also here; versions 0.24.100 and 0.24.900 built from this commit in `..\upd`, `mode.json` sets version, speed and files; config `Network.DevUpdateBaseUrl`).
- New-game category: `RunMode.NewGamePicks = zz-ng=Normal planecrashPos1`, else F7 says "Pick a spawn first".
- For T-1382: `lsite.py <worktree> 5085`, then `gw.py`, `mkrun.py 1`; config `Site.Url=http://127.0.0.1:5084`, tokens and speedrun.com key empty.
- Do not call the MCP exe with `--help`: it starts the server and waits.

## End
Game closed, lock free, local site, gateway and release server stopped. Config, plugins (v0.24.492), patchers, log, saves and runner.txt equal my starting copy. Real registry: 2560x1664, only Unity's session times differ; nothing imported. Uploads were off the whole time.
