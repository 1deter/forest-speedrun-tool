# v0.24.521 tagged and played, then the gate of v0.24.522 (T-2134.md session 1). "tester-1", 2026-12-27 from 18:01 UTC

## v0.24.521: tag and smoke T-2132: PASS

Tagged at 3a77ee293 (its build, site and bot runs green). Release run 52149351481 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2132 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.520, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.521)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.343 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke521-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.520, v0.24.521's spot start |

What `e2e.py --release` wrote on the released tasks was taken out again.

**The live site, viewing only:** older runs open. The run of 28 Nov on "andromeda bridge" in 2D, in 3D and playing; the pages of the other seven spots with their times. The newest run shown is of 20 December, so **a run recorded by v0.24.521 is still owed**. Nothing was uploaded.

# The gate of v0.24.522, commit 44d8cb1aa

Dev build of 44d8cb1aa (calls itself v0.24.521), both files, main install, slot 5 of saves folder 0, uploads and sends off, key and site token empty, site address dead, `alone` held.

## T-2133: PASS

- Round 21 `--alone --only 4k`: 4 of 4 lines pass, 4kd among them. The log has `REPLAY PAUSE  SPACE > P`.
- Typed with real keys (`tools/96_typed_by_hand.py`, step `k`), the log after ENTER: `p`: SPACE > P. `pa`: SPACE > PAUSE. `n`: PAUSE > N, not "none". `space` between and at the end: back to SPACE.

## T-2615: PASS

Step `p` of the same script, by eye. Over a spot's page with a time in it (`typed-line-over-page.jpg`: page, `/`, `/` with a word): none of the page's words behind the line or ENTER Run, the panel is solid. Over the game (`typed-line-over-game.jpg`: game, `/`, with a word): the trees and the cabin show faintly through.

## T-2614: the lines are there and right: PASS (2b fails as known)

Round 37 `--only 2 --keep-open` twice in one start of the game: six WATCHes, six `Replay start:` lines. For the first five the longest frame is the one `Spikes` names, same number, same ms (536, 417, 400, 521, 494). After the sixth (509) the round does not ask `Spikes`, so that one is not compared.
Line 2b: buildings off / on 536 / 417 ms, second play 521 / 494 (known, T-1588). All lines, whole, in order: `replay-start-lines.txt`; 1 to 3 first play, 4 to 6 second, 7 and 8 the Quick load, 9 and 10 the Full load below.

**Step 4, ESC (real key) right after WATCH** (`tools/97_watch_esc.py`): PASS for the Full load, at 0 and 0.3 s: `not started - cancelled`, one `Replay start:` line once the load had ended, his own game back, no exception.
With a start that comes back by a Quick load the replay was already on when the key arrived (the start took 0.2 s), so ESC left a running replay, and **a cancel during a Quick load was not hit**. That went right too, with one line each.
A restart without a WATCH, Quick and Full: no such line.

The Full load's three longest frames are all "not timed" (1163, 971, 588 ms; 1265, 1118, 705): no part is named there.

## Round 37's 2c on the second play in one start: FAIL, but not new

First play [0, 0]. Second play [3, 3]: `default` twice and `FireBuild_LOD2` missing in the replay, unlit and lit. By eye the fire burns the same in run and replay. **The tag's Dev build of v0.24.521, played the same way (twice in one start), gives the same**: [0, 0], then [3, 3] with the same three missing. So it does not come with v0.24.522; why the second play differs was not looked into. Its 2b: 527 / 407, then 494 / 476 ms, so the new line costs nothing that shows there.

## Exceptions

One kind, twice (once a play of round 37): `ArgumentNullException`, `Dictionary<Mesh, Vector3[]>.ContainsKey`, just after a building was removed. Known since v0.24.519 or before (`pc-2026-12-26-tester-1-run521/run.md`). The same one twice in v0.24.521's two plays. None in rounds 21, 96, 97.

## Result

**Session 1 passes: nothing found that holds v0.24.522.** Not tagged, not merged. Left: session 2, a cancel during a Quick load, a site run recorded by v0.24.521.

## The PC afterwards

v0.24.521's released files, denis's own config byte-equal to the start, patchers the release's; saves equal to the start, my `Slot1` removed; `runner.txt` lists the live site's line only; window 2560x1664, BorderlessWindowed true; game closed, locks free, Steam runs. My copies of the config are deleted. Nothing was sent.
