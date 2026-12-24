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

