# PC tester-2, 2026-12-22 from 14:17 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zj-tester2`.

| What | Commit | Result |
|---|---|---|
| Release batch | e4d8e704 | FAIL: every WATCH breaks (below) |
| PR 144 feature switches | 2fe59ed9, as merged in e4d8e704 | PASS, on a local build with the replay bar line fixed; one step left (below) |
| PR 145, combined check, PR 147, part B | | not started |

## Handover (stopped at the session's context cap)
1. **PR 145, 9b5b2790**: its steps in the PR body, on the new combined commit (the coordinator sends it; until then `t33\dll\e4d8fix` = e4d8e704 plus the one line). Seen by the way: 13 old `.run` files in five spots' folders turned into `.run.fpk`, and a packed old run still gave its line, time and dock. Not checked: file times, frame times, the finish, the site.
2. With the local site up, the step left of PR 144: Timing off, ONLINE > WATCH plays, SPLITS and ACTIONS grey, a click says why.
3. **Combined check** (coordinator, 14:18): a real run with bombs, sounds, bodies, rain and the lighter, saved, uploaded to a local site only, fetched and watched, one game restart in between; nothing missing.
4. **PR 147 at 73ba00fe** (coordinator, 14:25; not 0b234d43): the thin rules (previous handover), and the new finish screen for spots without checkpoints (T-1274): no splits table, no best possible time, the delta as its own DELTA line above ATTEMPTS. First run: no DELTA line; a best: green or gold; slower: red; Delta column off: no DELTA line. A spot with checkpoints, and a run resumed at the last checkpoint: as before.
5. Part B: enemy states, sounds, fire, babies, worms, the shark's bite (`swimBite`).

State: game closed, lock game-2 free, config and spots put back, old runs put back as `.run` from `keep\runs.before`, my two runs in `t33\made-runs`. The copy has the e4d8fix build in it. Uploads point at 127.0.0.1:1, the speedrun.com key is empty.
Tools `C:\ForestCopies\t33\tools` name this checkout (cranky-merkle-1c9631): change it in `mcp.py`, `click.py`, `t1017.py`, `push.sh`. Probe number 610. The replay views are now `FirstPerson`, `ThirdPerson`, `Free`.
New: `wv2.py <pic> <spot> <row>` (WATCH, SPACE held in the middle, three views, ESC, zone editor), `voff3.py <x> <z> <yaw>` (the comparison run's building with Views on, off, on), `sw.py timing|hundred|game|boxes`.
`select` the spot before `restart`: with another spot picked in Practice, the comparison run's buildings are not drawn.

## e4d8e704: FAIL, the replay bar
WATCH from TIMES: no bar, no key row, and the run line stays on screen afterwards. Log:
`Module 'practicerun' disabled after throwing in DrawScreen: IndexOutOfRangeException at PracticeRunModule.DrawBar`.
PR 142 (9b7766f5) went from four views to three; `PracticeRunModule.ReplayBar.cs:290` still loops `i < 4` over two arrays of three. With `i < L.ViewW.Length` the bar is there and nothing threw in the rest of the session. The same line is in 9b7766f5 alone (line 286; read, not run).

## PR 144: PASS
**Views off** (`pr144-watch-zone-editor.jpg`, `pr144-comparison-building.jpg`)
- Colliders, triggers, wireframe: gone at the next shot 0.4 s later, back with the tick. Black boxes: `HiddenOn` true, false 0.1 s after the tick, true again (read, not seen).
- WATCH: bar and key row; SPACE held it at 1.18 s, SPACE ran it on; first person, third person, free. ESC ended it and the player walked 3.8 m.
- Zone editor: flew 8.4 m with W, its key row on screen, ESC left it and the player walked.
- The comparison run's dock is drawn, goes with the tick, comes back. Its markers were not seen separately.

**Timing off** (`pr144-timing.jpg`): timer, run line, ghost and zones go. During a comparison replay: it ended ("Timing turned off, at 2.02 s") and the player walked. Search list: timer, finish screen, zone editor, comparison and run line rows gone.
**100% off** (`pr144-hundred.jpg`): the FOUND line goes from the timer and comes back. Its five search rows go.
**Paint off**: `paint.undo` runs before, is refused after; no paint row in search. The mouse key itself was not pressed.
**Game off**: `hitFromEnemy 12` with god mode on: health 100, tick off 88, tick on 100. No stagger reads on, off, on. Noclip with the tick off: 100 stays 100. Not checked by eye: blood on the screen, a stagger after a landing.
**Online off**: only its own switch leaves the search list, as the notes say.
**Timing and Online off**: the replay keys and rows go too. The Views REPLAY page and KEY HINTS were not opened.
**All on**: search 301 rows, 78 of 78 keys, the same as before the ticks.
The search and key lists were read from the menu's own index, not typed one by one. Full e2e: tester-3.

Not a fault of this PR: after an aborted run a restart keeps ABORTED and the old time on the timer until the next run starts. A plain abort does the same.
