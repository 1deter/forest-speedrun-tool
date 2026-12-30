# v0.24.526 tagged and played after release. "tester-1", 2026-12-28 from 03:07 UTC

| Step | State |
|---|---|
| Tag v0.24.526 | **PASS**, at 9e5f4b6e8 (its build and site runs green) |
| The release | **PASS**: run 52214688196 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2145: PASS

**Corrected 2026-12-28 (merge thread, from run527/run.md):** the restart below was not one through Steam. Its log says "the restart started the game itself, not through Steam; Steam in the game: yes". The install passed, the way back through Steam was not tested.

| Step | State |
|---|---|
| `e2e.py --main --smoke --release v0.24.526`, the tag's Dev build, exe start with Steam closed, `alone`, test settings, slot list ANONYMOUS seen before the load | **PASS** 2/2, on the second start (see below) |
| Update from v0.24.525, denis's own settings, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.526)" |
| Release files, test settings, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 1.186 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke526-watch.jpg`) |
| Errors and exceptions in the four logs | **PASS**: 0 (only the known `SteamAPI_Init() failed` warning of a start with Steam closed) |

- **The first smoke start did not run a test:** the `game launch` tool ended with a NullReferenceException of its own, right after the game had been closed, before it pressed Play!. The game stood at its launcher window
  (picture taken), no journey was played. Closed and started again: 2/2. The tool's fault, seen once, not looked into.
- The two `TitleScreen` calls of the old slot-list script opened no list here; real clicks on SINGLE PLAYER and CONTINUE did.
- What `e2e.py --release` wrote on the released tasks was taken out again.
- The timed spot was a spot file put in the spots folder by hand, taken out after.

## T-2146 session 1 (v0.24.527 at a61a66017): nothing played, all of it is left

The Dev build was made and deployed once, then taken out again; the game was never started on it. The session came to its context cap while the first step was being written.
Left: items 1, 2, 3, 4 and 5 of `T-2146.md`, session 1, and both looks beside the gate (I-1618, round 98).

- `tools/97_gate527.py` is a **draft that was never played** for items 1 and 2 (it compiles, no more). Unproved in it: the thrown bomb moved to the wall by its `Transform`, a bird moved the same way before `Hit`, `ThrowWatch.Breaks.Count` read over the bridge as the sign of the break.
  The mended way is only taken for a body with a `PickUp` and no `Animator`, within 4 game seconds of the break (`ThrowWatch.Fell`, `BreakFor`).
- Item 3: round 50's step 2k (`play-round.py 50 --alone --only 2k --main`) holds the 100% list's key in play. Item 5: `t2636.py` (TIMES) and `eh3.py` (DELETE) in `pc-2026-12-28-tester-1-gate526b/tools/`; both do 1920x1080, `t2636.py` 2560x1664 too.
- `tools/`: `prep.py` puts the test settings in, `restore.py` puts the PC back (`go`), `smoke.py` starts through the exe. Paths say C:/ForestCopies/t98.

## The PC afterwards

v0.24.526's released files and updater; denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; saved window size 2560x1664, not full screen (read through WMI after the last game closed);
game closed, Steam runs, my locks free. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site.
