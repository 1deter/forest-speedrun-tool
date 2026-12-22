# PC tester-3, seventh start, 2026-12-22 from 14:42 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **a88d7165** (the release candidate, `claude/project-thread-fkgxi3`), unchanged. Continues `pc-2026-12-22-tester3e` (8d6587d60 on `claude/project-thread-tjrsev`).

## Full e2e at a88d7165: PASS, 7 of 7 journeys in one run
Features on, first-start box answered. launch, restart, timed, restores, tabs, runmode (practice file: the official run is refused), inventory_fps. The 7 tab pictures show their tabs (`tabs.jpg`). Slot 5 and git unchanged.
The suite's last line says FAIL for one reason: "config changed", the runner id and the `migratedDefaults` line the plugin fills in once on this copy's bare config. No journey failed.

## runmode with the run file alone at a88d7165: PASS
`deploy.ps1 -NoPractice`, website address = a local site with one new-game category (`tools/site5.py`). New-game run started, game code a known Steam build, no NOT OK but the bridge's own flag, slot and config unchanged. Sending was off, so the attempt was not sent. The suite's clean-up call went to the local site too (`tools/e2elocal.py`).
A first try failed on my set-up: the copy's bare config has the startup checks off, so the game never fetched the categories. `call ..._modules[runmode].FetchCategories` before the suite.
`%APPDATA%\ForestOverlay\runner.txt` is unchanged (`Site.TokenSite` set to another address keeps the plugin from writing it).
No exception in either log.
