# PC tester "tester-1", 2026-12-24 from 02:48 UTC: v0.24.501's tag and smoke (T-2091), v0.24.502's e2e and what must run alone

Main install. Follows `pc-2026-12-24-tester-1cu`. Sends off, key and token empty in the test config.

## Tag
v0.24.501 on 834d9e9ca, pushed 02:50 UTC, not blocked. Release build done by 02:56: pre-release, both files and the sums.

## T-2091, the smoke of v0.24.501
| Step | Result |
|---|---|
| Update from v0.24.500, game started through Steam, `steam_appid.txt` put aside | **PASS**: AVAILABLE, UPDATE, DOWNLOADED; installed files equal the release's hashes, v0.24.500 kept as `.bak` |
| RESTART TO INSTALL (Enter), v0.24.500's script | **PASS, it came back by itself**: old game gone about 2 s after Enter, `Running` stayed 1, the script started the exe 15.5 s later; no Steam box, no appid file made. Play! in the game's own launcher window pressed by script. Log: `the restart started the game itself, not through Steam; Steam in the game: yes.` |
| Title | **PASS**: v0.24.501, build id 20229486 |
| Timed spot, WATCH, ESC, release files (exe start, 12345678) | **PASS**: 3.565 s; plays; back at the same place; 0 exceptions |
| An official run and its WATCH; e2e smoke on the tag's own Dev build; the site's practice page | **NOT TESTED** |

## v0.24.502, frozen d164887a2, Dev build (calls itself v0.24.501), exe start, Steam closed, build id 12345678, 1920x1080
| T-2092.md | Result |
|---|---|
| 1, `e2e.py`, against a local site | **PASS** 7/7 with the practice file (`runmode`: Start refused, Restart counts as practice) |
| 1, `launch` and `runmode` with the run file alone | **PASS**: the official run starts as a new game, known Steam build, no NOT OK but the bridge's flag |

Stopped at the session's 250k context cap. **Item 3 (T-2090), item 8, T-1670 step 6 and the IL read T-2151 are NOT done.**

### Item 8, T-1588 32 and 35: a trial of the script only, NOT a result
`c8.py <tag>`, on d164887a2 with tester-2's game running beside it, so its numbers do not count; the comparison build was not run. 26 of 36 buildings with
2101 meshes and ten lit fires within the recorder's 50 m; three runs, a large cabin broken in the third. Trial: 0.22 to 0.25 ms a reading, worst 0.65.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\765741464479\scratchpad`: copy it without `bak` and `base624`, replace that id and `brave-feynman-50f8e2`, take your own `bak`.
  `dotnet build tools/BridgeMcp -c Release` in your checkout. `t/dll`: `f502` = v0.24.502's Dev build, `b624` = 624ae72d1's (the comparison for item 8). `rel501` = the release.
- Steam off, `slot1-out` as `0\SinglePlayer\Slot1`, `t/tools`: `tc.sh`, `spots0.py`, `go2.sh f502 false`.
- Item 3: in `mem`: `python ent.py a 8` (now keeps every log line from the door on in `door_<label>_<n>.txt`), `mm.py b 3` (step 2), `ql.py` (Quick load).
- Item 8: in `b8`: `python -u c8.py new`, then the b624 DLLs in and `c8.py old`: about 7 min each, 2.5 of them building. No key or mouse. It takes the game
  lock itself and starts the game. Do not kill it: it leaves `Slot1.e2e-backup` in both saves folders. It sets CompareTo to Best: `tc.sh` after it.
- e2e on a local site: `gw.py`, `lsite.py <checkout> 5085`, `tc.sh http://127.0.0.1:5084`, `E2E_SITE`, `E2E_TOKFILE`, `e2e.sh <worktree> <out>`: 3.5 min.

## End
Game closed, game lock free, local site stopped. v0.24.501's release files installed, v0.24.500's as `.bak` (the updater file in `patchers` is still the one from before; the game
renews it at its next start). Config, saves, runner.txt and `steam_appid.txt` compared equal to the start; borrowed save out; window size 2560x1664 in both registry views. Nothing sent. Steam started from the terminal panel.
