# v0.24.506: tag, release files, smoke T-2102 (part), handover. "tester-1", 2026-12-24 15:15 to 15:28 UTC

Tagged at c05e2d502 and pushed; files up by 15:23, SHA256SUMS right, a pre-release. Stopped at the 250k context cap.

| T-2102 | State |
|---|---|
| Update from v0.24.505, game started through Steam, signed in | **PASS**: offered at the title, Enter on UPDATE, both files staged within 5 s |
| RESTART TO INSTALL, real Enter | **PASS**: new game after 20 s, both files byte-equal to the release's, updater renewed, "up to date (v0.24.506)", build id 20229486, 0 exceptions, no SteamAPI error |
| Timed spot, WATCH (F9), real ESC, log, release files | **NOT DONE** |
| `e2e.py --smoke`, the tag's Dev build | **NOT DONE** |

Not covered by the gates: c05e2d502 has 372043bf8 (flame fade, `ActorFlames.cs`), which cce96caf0, the commit of my e2e run, did not. This session did not look at flames.

## Next
Scratchpad `088443284984\scratchpad`: `r/t/dll/tag506` the tag's Dev build (made), `rel506` the release files, `r/t/tools` the scripts, `r/slot1-out` the borrowed save, `r/bak` the PC as it was at 13:35.
1. Smoke: `r/slot1-out` to `0\SinglePlayer\Slot1`; `tc.sh http://127.0.0.1:9`; Dev build in; `E2E_SITE=http://127.0.0.1:5085`, a token file, `e2e.sh elegant-lederberg-4abb3a <out> --smoke` (it takes the game lock itself).
2. Release files back, `exs.sh`, the slot list must say ANONYMOUS, then the spot, F9, ESC. `NOINPUT` in `r/t/tools` stops real input: remove it only while you hold `alone`.
3. **Do not run `restore.py go`**: `r/bak` holds v0.24.505's plugins and patchers. `back.py do config` puts back the config alone; it also swaps the rotated logs. Plugins come from `rel506`.

## State of the PC
Main game closed, locks free, Steam up. v0.24.506's release files and its updater installed, v0.24.505 as `.bak`. Config, saves, runner.txt, `steam_appid.txt` equal to the start; borrowed save out; 2560x1664 in the real registry (only Unity's session counters differ). Steam still says `Running` 1 for the game after the close: if it refuses to start it ("already running"), restart Steam. Nothing sent.
