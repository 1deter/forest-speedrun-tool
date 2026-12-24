# PC tester "tester-1", 2026-12-24 from 06:27 UTC: two IL reads, v0.24.503's e2e gate, tag and smoke

Stopped at the session's 250k context cap (277k as the smoke ended). Main install, sends off, key and token empty.

## Reads (no game)
- `T-2290-il.md` (e400a167b): the meat's clock. All of it runs at once, so T-2290's fix holds; its steps 4 and 6 need a run without a replay to compare with.
- `T-2292-answers.md` (b3be1efee): burning bushes and trees, part A. Part B (live) is open and must read the prefab values named at its end.

## v0.24.503's e2e gate (Dev build of 947312b0a, local site): PASS
- Both files 7/7. Run file alone, `launch` and `runmode`: 2/2.
- One exception, "Steamworks is not initialized", as `runmode` loads its spot with the game started from the exe; the same report signature as in v0.24.502's e2e.

## v0.24.503
- Tag on 2dec30a2e, pushed 07:46; a pre-release, files up before 07:51.
- **T-2097 PASS.**
  - `e2e.py --smoke` on the tag's Dev build 2/2, no exception.
  - From v0.24.502's release files, started through Steam: found, downloaded in 3 s, RESTART TO INSTALL: the launcher up after 21 s, title after 34 s, build id 20229486. Both hashes equal the release's.
    The log says the restart started the game itself, not through Steam, with Steam in the game: yes.
  - Started from the exe (build id 12345678, folder 0): spot 0.932 s, WATCH (F9), ESC back at the place and the panel, no exception, no error line.
- NOT TESTED on the release files: an official run (the run file alone did one in the gate, on the Dev build before the version bump).

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\693361390792\scratchpad\r`: copy it without `bak`, replace `693361390792` and `cool-tesla-1e7536` in `t/tools` and `restore.py`, take your own `bak`.
  `t\dll\d503t` = this tag's Dev build, `t\dll\d503` = the gate's; `rel502p` = v0.24.502's release files.
- In a new worktree build **both**: `scripts/build-mcp.py` (`m.py` needs it to close the game; without it the close fails without a word) and `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`. For a local site: `dotnet build site/ForestSite -c Release`.
- e2e on a local site, from `r`: borrowed save `slot1-out` as `0\SinglePlayer\Slot1`; in `t/tools` `gw.py`, `lsite.py <checkout> 5085`, `tc.sh http://127.0.0.1:5084`; then `E2E_SITE=http://127.0.0.1:5085` (**not 5084**: `gw.py` drops the admin header,
  the delete of the test attempt gets 403), `E2E_TOKFILE` = `ltok.txt`, `e2e.sh <worktree> <out>`: 3 min.
- Release files, no bridge: `g.py` (clicks at 960-wide places, keys, `s:<name>` pictures), `gs.py`. Start through Steam: `Start-Process 'steam://rungameid/242760'`, then `play.py <pid>`; it worked though `Running` read 1 with no game.
- Window size: `regset.py` from this app sets only the app's own copy of the registry. `setreal.ps1` sets the real one, `realreg.ps1` reads it.

## End
Game closed, locks free, local site stopped, Steam left running. v0.24.503's release files and its updater installed, v0.24.502 as `.bak`. Config, saves and `steam_appid.txt` equal to the start, borrowed save out, window 2560x1664 in the real registry.
`runner.txt` has one line less than at 06:43: a leftover of an old local test site (port 5095). It was written at 07:15, when my game was closed; the live site's line is unchanged. Nothing sent. No new ids used.
