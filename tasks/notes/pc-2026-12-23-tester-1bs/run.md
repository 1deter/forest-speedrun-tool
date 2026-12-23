# PC tester "tester-1", part 61, 2026-12-23: fa20b25b (Dev), the last short list before its release

Main install, Slot 1, through Steam, 1920x1080 (the suite with the practice file and the send box too). Goes on from part 60 (`pc-2026-12-23-tester-1br`). All four items done. The task file is not touched: evidence is still to be recorded from here.

| Item | Result |
|---|---|
| scripts/e2e.py, practice file | 6 of 7: launch, restart, timed, tabs, runmode (refused as it must be), inventory_fps PASS; restores FAIL, "no bush within 6 m of (428.00, 78.00, -4.00)" = T-0555, the rest of that journey did not run |
| scripts/e2e.py runmode, run file alone | PASS |
| T-1382 1a9cb6b2 | PASS: "log refused - HTTP 409" once, moved to `refused`, the new attempt's log and run sent |
| T-1382 15780f31 | PASS: register 503 while away, then one POST /api/register 200 at the finish, no 409, log and run sent |
| T-1382 335d0f36 | PASS: the finish screen names the unknown install, .attempt and run wait, both sent after the token is back and a restart |
| T-1382 500ce4e9 | PASS on a build with only `SrcSend.Api` changed (below), `src-send.jpg`: SEND, F2 at 2.6 s, F8 at 4.1 s still SENDING, NOT SENT / TRY AGAIN at 30 s, one request |
| PR 166 Kind | PASS, `edit-page.jpg`: checkpoint and end show ITEM and EVENT only; an old KEY row lights none and says "Fires on the split key." |
| PR 166 old KEY checkpoint | PASS: F12 gave "checkpoint 1 split by hand", then the finish |
| PR 166 Clock row, 1024x768 | PASS: "Clock STARTS ON FIRST INPUT" one uncut line, "Any input but the camera." one line |
| PR 166 zones | PASS: Clock > Zone > EDIT IN THE WORLD moves the view to the start zone (pitch 30); the plain Zones row leaves it (0, 0, 0) |
| Website: sign in from the game | PASS with a detour (below): OPEN made the code and opened the browser; signed in as the runner; a used link is refused in words |
| Website: BEST RUNS, sign out | PASS: 4 rows with time and place, the link opens the run; after SIGN OUT /api/me has no runner and /api/me/best answers 401 |

No error or exception line in the last session's log.

## Seen beside
- BEST RUNS lists a new-game category twice: "ZZ FIRST INPUT" (the category) and "ZZ first input" (the spot `newgame-zz-fi`, the same run uploaded as a spot's). PRACTICE lists such spots too, under OTHER. A category with only NOT VALID runs (bridge on) still stands there as place 1 through its spot. Not checked whether that is meant.
- runner.txt: the testing app most likely sees a private copy of %APPDATA% and the Steam-started game the real one. The game brought back a runner for 127.0.0.1:5084 that my view of the file never held, and later wrote one that my view does not show. So "runner.txt equal" here and in earlier parts speaks for the private copy only. The real one probably holds a dead line for 127.0.0.1:5084 now, as it did at the start; nothing in the log touched the live site's line.
- The practice run of zz key was sent to the local site: sending was on.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\106704657546\scratchpad\t\tools`, same layout as part 60's (`..\..\bak` = the v0.24.492 starting copy). New ones are copied here.
- Suite on a local site: `VIA_STEAM=1 E2E_SITE=http://127.0.0.1:5085 E2E_TOKFILE=<ltok.txt> python e2eexe.py <worktree> [journey] --by tester-1`; VIA_STEAM keeps the Steam launch.
- `up.py` + `u1.py` to `u4.py`: T-1382's first three steps against `gw.py` (5084, modes drop / nobrowser) in front of `lsite.py` (5085). A run ends by setting `_currentCave`.
- speedrun.com step: `git archive` of the commit, `SrcSend.Api` = `http://127.0.0.1:5099/api/v1`, `hang.py` never answers, bridge off (else the run is not valid), category `zz-fi` ending at first-input with `src = zz000000` (`putcat2.py`), then `dsend.py`.
- Sign in: gw's `nobrowser` gives denis's own browser a plain text page, so it does not use the code up; `go.py` (5086) redirects the built-in browser to the sign-in with the code, which is never printed.

## End
Game closed, locks free, local site, gateway and helpers stopped. Config, plugins (v0.24.492), patchers and log put back and equal to my starting copy; saves unchanged. Real registry: 2560x1664 windowed, only Unity's session times differ; nothing imported. denis's browser may show two "local test page" tabs. The live site and speedrun.com got nothing from the test runs.
