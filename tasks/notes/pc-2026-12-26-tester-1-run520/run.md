# v0.24.519 tagged and played, then the gate of v0.24.520. "tester-1", 2026-12-26 from 06:03 UTC

## v0.24.519: tag and smoke T-2128: PASS

Tagged at dac6a3730 (its build green). Release run 51906735234 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2128 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.518, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.519)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.342 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke519-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.518, v0.24.519's spot start |

- What `e2e.py --release` wrote on the released tasks was taken out again.

# The gate of v0.24.520, session 1 (T-2129), commit 12971d4e4: item 1 FAILS, items 2 to 5 not played

Dev build of 12971d4e4 (calls itself v0.24.519), both files, main install, slot 5 of saves folder 0, 1920x1080, enemies on, god mode, uploads off, `RecordActors` on, `alone` held, no other game running.
Compared with the Dev build of v0.24.519's tag, one try each. "above" = 27 to 28 m over its captured place, on the land over the cave.

## Item 1, T-2603.md

| Step | 12971d4e4 | v0.24.519 |
|---|---|---|
| 1 Full load RESTART of `e2e-g-cvl` | **FAIL, 2 of 2**: try 1 at +3 s all 3 at their places, from +8 to +28 s two above; try 2 at +3 s 0 live, from +8 to +28 s two above. None twice | The same as try 1: right at +3 s, two above from +8 to +28 s. **Not new** |
| 4 Under 30 s in the cave, `CAMP=1 g86.py e2e-g-cv 1.5 5`, try 1 | **FAIL, but better than before**: 3 live at +3, +5, +10, +20 s, the same objects; two of them above all the time. They were above before WATCH already. Surface 11 of 11 placed | None in the cave at +3 and +5 s, 3 at +10 s, two of them above |
| 4 try 2 | Right from +10 s (3 at their places), two above at +3 and +5 s. There were no surface cannibals before WATCH in this try, so it is not the case of the step | not played |
| 6 Plain RESTART of `e2e-g-cv`, 3 times (extra) | **PASS**: 3 live at their places at +3 and +10 s | not played |

One thing I can't rule out as new: in step 4's try 1 the two were above before WATCH, some 7 s after a plain RESTART; in v0.24.519's try they were not (2 live, both at their places). One try each.

The lines, whole. After both step 1 tries, the same but for the counts (second try 5395 times):

    EnemyKeeper: 2 of 3 cave cannibal(s) were moved off their captured places by the game and set back: mutant_male/2/p 28.7 m up at most, 5443 time(s), 1.0 to 20.0 s after, asleep, of a ceiling family; mutant_male/2/p 27.4 m up at most, 5443 time(s), 1.0 to 20.0 s after, asleep, of a ceiling family.
    Savestate after the load: enemies (cave) 6.1 s after in game | cave: 2 of 2 cave families found, 2 spawned anew | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 0 sleeping families, members spawned in 0.06 s.

Step 4, try 1 and try 2:

    Savestate after restoring 'the watcher's own game' in place: plane: 1 old wreck(s) removed with 1 nav cutter(s) | cave: 2 of 2 cave families found | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 2 sleeping families, 3 of 3 asleep on their spot, 2 families gone or not there yet, spawned in the wait, members spawned in 0.14 s.
    Savestate after restoring 'the watcher's own game' in place: plane: 1 old wreck(s) removed with 1 nav cutter(s) | cave: 2 of 2 cave families found, 2 spawned anew | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 2 sleeping families, 3 of 3 asleep on their spot, members spawned in 0.06 s.

After the plain RESTARTs the line also came, with `0.0 m up at most, 2281 time(s), 3.0 to 20.0 s after` for the two, though they stood right.

### Why the fix does not hold them: what was measured (`tools/sp3.py`)

- The watch sees them and sets them back, thousands of times, and they stay above. So "set back" in the line does not mean that they came back.
- Both are `sleeping`, and their sleep FSM's `sleepPos` is the place above. In the game's code `setCeilingPos` looks up to 90 m up, puts the cannibal 1.2 m under what it hits, writes that into `sleepPos` and holds it there for 1 s. That is what lifts them.
- **One write from the bridge does hold**: `set <cannibal> Transform.position <captured>` at +9 s, inside the watch: it stays there, at +24 s still (15 s), with `sleepPos` still above for one of the two. The watch then stops counting (1799 and 2497 times, last at 7.3 and 9.8 s). After the 20 s one write holds as well.
- So nothing of the game's lifts them again every frame at +9 s. **Not known: why the watch's own write in `KeepPlaces` does not take and the bridge's does.** Differences to look at: `KeepPlaces` writes the rotation right after the position, does it every frame, and from a coroutine.

Exceptions: 0 on 12971d4e4, 0 on v0.24.519. The start lines are right: `PickupKeeper: hooked, collect watched, despawn timers watched.`, `Replay world: watching (12/12).`, `Replay things: watching ...` with the three building calls (`MultiThrowerProjectile.InitProjectile` not found, as on v0.24.519).

## Not played, for the next session

- Items 2 to 5 of T-2129.md's session 1 (round 38 `2b 3` and `2l`, T-2606.md 2, T-2607.md 5, T-2600.md 1 and 2) and session 3's item 11. Items 2 to 5 need no `alone`.
- Set up again: scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\848996083401\scratchpad`: `t/dll` (rel518, rel519, tag519, dev520 = 12971d4e4), `bak519` + `restore519.py go` (end state), spots from `C:\ForestCopies\gate514-spots`, `t/tools/tc.sh http://127.0.0.1:9`, then in `g/t` `swap.sh ../../t/dll/dev520`.

## The PC afterwards

Released v0.24.519 files and denis's own config back, byte for byte; saves unchanged; `runner.txt` lists the live site's line only; window size 2560x1664, BorderlessWindowed true; Steam runs; my game is closed, all my locks free. Nothing was sent.
