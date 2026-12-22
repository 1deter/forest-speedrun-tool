# PC tester-3, 2026-12-22 from 12:21 UTC

New game copy `C:\ForestCopies\3` (number 3, Slot 5, lock game-3), bridge and probe only, no keyboard or mouse. Uploads off. **Stopped at the session's context cap, early in T-1179. The second start (13:31 UTC) corrects two rows of the first.**

## Set-up: done
- The copy: `game-copy.py make C:\ForestCopies\3 --number 3 --slot 5` (6.0 GB), no tool change needed.
- Three games at once: main 248 fps, copy 2 about 218, copy 3 59.5 (its cap); each from its own Perf line, read once, places not matched. No crash or bridge mix-up seen.
- Resizing the window writes its size into the shared registry values at once (1458x829); `regback.py` writes 1920x1080 back. Checked after closing: 1920x1080.

## Second start, 13:31 UTC, same build: option on against off (`wait-on-off.jpg`, left on, right off; top in the wait, bottom 4 s into the run)
- **The sleepers: NOT caused by the world standing still.** With `HoldFreezesWorld=false` they stand and crouch in the same way, in the wait and in the run. The first start's finding is withdrawn as a fault of T-1179. Whether the restore should show them lying down is a question of its own: the restore's log says 4 of 4 asleep.
- With the option on, all four were in state 1087174470 one second into the run and back in their wait states at 4 s; with it off none was in that state in the two reads after the first move. One run each.
- **The raised left hand: the same with the option off**, so not T-1179 either.
- **Looking around in the wait: not possible, with the option on or off.** The same bridge mouse move (0.5 s) turned the camera 69.5 degrees with no wait on, and 0.0 in the wait both ways. The player is `Locked` in the wait and freed after it. So step 2 "as with the option off" holds for the view, but a runner cannot look around while waiting. A real mouse was not tried.

## T-1179 at 15e582459 (main merged in by its author), 60 fps cap, spot `x1 meadow` (4 sleepers, 1 creepy)
| Step | Seen |
|---|---|
| 1 | Two looks about 9 s apart in the wait: all 5 enemies at the same place and animation time, drawn, count 5 as captured; time scale 0; log line there. PART: wait was not 20 s, god mode was on (attacks not checked), no deer, sounds not checked |
| 2 | Looking around: see the second start above. Lighter and held items NOT STARTED |
| 3 | One start by the bridge's forward axis: hold ends on the axis's first frame, time scale 1 there, 0.106 m moved one frame later, 6.2 m after 1 s. Not compared with the option off; enemies' first frame and the clock's frame not read (probe fault, mended in probe 502); 240 fps not run |
| 10, sleeper | (Withdrawn, see the second start.) The captured sleepers stand or crouch in the wait (`h2.jpg`), in another animation state than when asleep; 2 s after the first move they still do (`h3.jpg`). Without the wait (timing off) their state 4 s after the restore was the sleeping one |
| 4 to 9, rest of 10 | NOT STARTED |

Also seen in `h2.jpg`: the runner's left hand stands raised at the left edge for the whole wait. The same with the option off (second start).

A bridge `press` of a button does not end the wait (the reader asks Rewired by id, by the code's comment); only `axis Horizontal` / `Vertical` do. So "a pressed key is never lost" needs a real keyboard: tester-1.

## Not started
T-1178 (`x1\runs\boss.run`; whether it is the recording with the 9 freezes was not checked), the full e2e, PR 141 Part 0 (475712de with 15e58245 merged in; the trial merge conflicts only in docs/log-lines.md, docs/tasks.md, tasks/*.jsonl; 15e58245 has one code commit more than 7767ce15 besides main: 011c6ec36).

## State and how to go on
Game closed, lock game-3 free, the copy's config and spots put back; it holds the Dev build of 15e58245. Saves backup `C:\ForestCopies\saves-backup-x1-start`.
Tools `C:\ForestCopies\x1\tools`, probe `x1\rprobe\R.cs` (last number 502), output `x1\out`.
1. Checkout `git checkout --detach origin/claude/project-thread-8ylfrp`; `game-copy.py use C:\ForestCopies\3 --slot 5`; `loop.py lock take game --by tester-3`.
2. Copy `x1\keep\x1-segments.txt` over the copy's `segments\my-segments.txt`, `x1\keep\s-*.fosave` into `savestates\segments`.
3. `start3.py` (starts without taking the focus), `small.py`, `regback.py`, `slot.py 5`, `ldr.py 502`, `call static:RD502CapF On 60`, `setting features.Timing on` (off in a fresh config: no wait without it).
4. `hold.py <spot> [action] [wait s] [tag]`: RESTART, the wait looked at twice, the first move frame by frame (`out\ho.txt`). `RD502Hp World true|false` switches the option.
Spots `x1 cave` (cave state with a creepy) and `x1 family` (needs a capture with woken cannibals) are ready to fill.
