# PC tester "tester-1", 2026-12-24 from 04:33 UTC: v0.24.502 tagged and smoked, the cave door after a loaded save (T-1712)

Stopped at the session's 250k context cap. Main install, sends off, key and token empty, build id 12345678 where a save was loaded.

## v0.24.502
- Tag on 927605e42, pushed 04:35; build green, release files up about 04:40.
- **T-2093 PASS.** `e2e.py --smoke` on the tag's Dev build 2/2. Release files, started through Steam from v0.24.501: found (at the title the first check, about a minute after the
  files were up, still said up to date; Enter checked again), DOWNLOADED, RESTART TO INSTALL: the launcher was up after 20 s, build id 20229486 (own saves). Steam's `Running` was stuck on 1, so the
  script went its exe way after 15 s, `steam_appid.txt` moved away. Both hashes equal the release's. Folder 0: spot 1.619 s, WATCH, ESC, no exception, no plugin error. An official run: NOT TESTED.

## T-2271 Part A
Answered in `tasks/notes/T-2271-questions.md`. What the prefabs hold (the `animal` flag, sounds) is left to Part B.

## T-1712-control: state 2 (a save loaded once) DONE, states 1 and 3 and the mouth NOT DONE
Dev build of 927605e42, 1920x1080, Cave 5 door on foot, forward held from before *Take*, G / M / S in turn, 5 each, `maximumDeltaTime` 9.
Times from the frame of *Take*, median (range), seconds:

| | Control back | The run timer over it | Freezes of 50 ms or more, and when |
|---|---|---|---|
| G, the game's own two clean-ups | 6.032 (6.029 to 6.036) | the same | two: 355 to 366 ms at 1.60, 1.96 to 1.98 |
| M, as shipped | 6.034 (6.030 to 6.045) | the same | one: 355 to 361 ms at 1.61 |
| S, no clean-up | 6.035 (6.031 to 6.044) | the same | none |

**No difference: the ranges overlap.** Game time equals real time, freezes included. Private memory 2680 to 2697 MB.
- **What control back is**: `enteringACave` goes false, `FpCharacter.enabled` true and `isKinematic` false in one frame; with forward held the player moves in the next physics step, 3 to 20 ms later.
  Proved by one entry without the key: the same release, no sideways move.
- My own code listings ran on the PC during the first rows (01 to about 03). Those rows do not stand out.
- One exception, on the entry before the batch: `ArgumentOutOfRangeException` from a list of GameObjects; the stack is cut in the log, so its method was not read. None in the 15.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\544983733695\scratchpad\r`: copy without `bak`, replace `544983733695` and `interesting-ritchie-aaa23e`, take your own `bak`. `t\dll\d502` = this Dev build,
  `rel502p` = the installed release files with v0.24.501 as `.bak`. Two builds in a new worktree: `scripts/build-mcp.py`, `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`.
- The logger must be built against the DLLs in the game: `ctl\Probe.csproj` names `d502`; `dotnet build -c Release -p:PName=Ctl1 -o out`.
- Start: `steam.exe -shutdown`; `slot1-out` as `0\SinglePlayer\Slot1`; in `t/tools`: `tc.sh`, the two DLLs, `spotd.py` (the spot `zz door`), `fl.sh`, `load.py 1`.
- **`python cr.py <state> GMSGMSGMSGMSGMS`** (about 17 s an entry, in the background): loads the logger itself, restarts the spot, sets G / M / S, one row an entry. Nothing else on the PC meanwhile.
- State 1: a fresh start, no load; `OnSinglePlayer`, `OnNewNormalGame` by bridge (not tried), `maxdt` in the row must read 0.3333. State 3: the three `[Fixes]` false with `cfg.py` before the start, then full loads from in game.
- A mouth walked through: `Arm <file> 12 true` starts at the cave state; no mouth picked yet.
- Then item 9 of `T-2094.md` (947312b0a) and `T-2010.md` steps 1 to 7.

## End
Game closed; v0.24.502's release files and its updater installed, v0.24.501 as `.bak`; config, runner.txt, `steam_appid.txt` and saves compared equal to the start, borrowed save out; window 2560x1664 set back.
Steam started from the terminal panel. Nothing sent. No new ids used.
