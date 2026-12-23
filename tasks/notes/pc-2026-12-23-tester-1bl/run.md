# PC tester "tester-1", part 54, 2026-12-23: b943a754 (Dev)

Main install, Slot 1, through Steam, 1920x1080. Goes on from part 53 (`pc-2026-12-23-tester-1bk`). Stopped at the 250k context cap (275k at the end).

| Item | Result |
|---|---|
| T-1193, the book in the hand | **FAIL**: missing for 0.15 to 0.2 s at the start of the opening and of every closing. The rest PASS, below |
| PR 142 step 27, bomb glow | PASS; the burning torch NOT DONE |
| PR 142 step 28, dive lamp, mouthpiece | PASS on a new run; the old run 8.763, and the figure built before the WATCH, NOT DONE |
| T-1418, lit lighter in the wait after a Full load | PASS, 3 of 3; option off and the times against 589203dd NOT DONE |
| How a replay ends: counts, hands, bigger bag, capture refused, WATCH twice | PASS, with the limits below |
| **Carried logs after a replay** | **FAIL**: 2 before, 0 after |
| T-1389 step 6, Esc with a key down | waits only when the key is let go with Esc; from 30 ms later it counts as the first input |
| T-1389 step 5; frame time with RecordActors on / off | NOT STARTED |

## T-1193 (`bkp1.jpg`, `bkseek.jpg`: run above, replay below; `tpb.jpg` from the front)
- 2.5 s (opening), 5.28, 8.0 and 19.4 s (closing): the run has the book, the replay empty hands. Same at 1x and paused after a seek; back at 2.59 and 5.35 s.
- The file has it from the first frame (`m|2.362|a|`, `m|5.177|a|`). At 2.5 and 5.28 s the copy's `book_geo2` is active, its `SkinnedMeshRenderer.enabled` False; at 2.62 and 5.4 s True.
- Cause, from the file and the code, no fix tried: the figure's look record holds `book_geo2` too (`la|13`, part 8) and shows it late (`lk|2.558|8=13,14`, `lk|5.341|8=13,14`); until then `BodyLookCopy.Show` keeps the renderer off.
- PASS: page change (opened on FIRE, closed on the index), swap to the open book, the bag opened out of it, seeks both ways, third person, the live book after ESC, no `ForestOverlay_Book` root, no "page ... was not found".
- The game opens no book under water. Not done: 0.25x, the ghost of a live run.
- Seen while playing too: the red sticks above the mat are bright yellow in the replay's bag.

## PR 142
- Range of the copy's bomb light at 8.5, 8.6, 8.75, 9.0, 9.3, 10.1 s: 8, 9, 5, 7, 3, 7 in three replays, with a bomb in the watcher's hand (two) and without (one).
- `A_all.jpg` watcher's rebreather on, `B_all.jpg` off. Mouthpiece in first person only, also with the lamp off (28.5 s). The watcher's own lamp worked on the next dive.

## T-1418 (`zzfl.jpg`)
- `equipped again for the animator: Axe Plane, Lighter - the hands came up 0.4 s later` (0.3 twice); the world stood within 0.2 s of the line. Axe alone and empty hands: it stood too.
- My own trap: with the NoEnemies cheat on and enemies in the state, `EnemyKeeper.Restoring` stayed True and the world did not wait for the 18 s watched. Off: it waits.

## The ends (`ends.jpg`; `en1.py`, `en2.py`)
- Own bag before WATCH: 7 sticks and 3 rocks fewer than the start. ESC, Go, WATCH twice, failed start: own counts, once. RESTART, quick load: the loaded state's.
- Spear in the hand and a bigger bag (`SetMaxAmountBonus`): back after ESC and the failed start; not tried with Go.
- Capture right after ESC: `error: your items are still coming back from the replay, try again`. No "putting the ... back failed" line.
- Logs: `logs not set back (LogControler not found)`, also when none were carried. `PlayerKeep.cs:108` asks for `PutDown(bool, bool, bool, bool)`; the game's last one is `GameObject preSpawned`, so `_putDown` is null.
- The log model stays on the shoulder with 0 logs, after every end, RESTART and quick load too. The logs were given with `AddItem`; not checked with ones picked up by hand.
- Not judged: a bomb's `ActiveBonus`, set by hand, is the start's afterwards.

## T-1389 step 6 (`e7.py`, W and Space, let go 0 / 30 / 60 / 120 ms after Esc went down)
0 ms: he stood at the spawn 1.1 s later, though the time scale read 1. 30 ms and more: the log has `held after the restart` and then `hold ended (Input)`; with W he had walked 0.07 to 0.55 m. Whether that is wanted is a design question. `e7.py` prints "waits" for all: its log test is wrong, go by the place and the log.

## Next, in order
T-1389 step 5; RecordActors on / off; the not-done parts above; then part 53's T-1520 list.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\503665272237\scratchpad\t\tools` (copy, replace that id and `dazzling-ptolemy-086e34`; build `scripts/build-mcp.py`). Setup as in part 52. `.ps1` files: run them from the PowerShell tool.
- `gcur.py`: `goto(x, y)` moves the game's own cursor in the book or bag by relative moves (an absolute one does nothing there). `alias.py <spot> <file part> <new id>`: a run as the only one of a new spot, as WATCH takes the best run. `won()` restarts first; to keep your own bag use `en1.py`'s `watch()` after `AbortRun`.
- Dive: `tp 330 33 1405`, `hold Crouch 2`, `Stats.UseRebreather true`. A spot in its first-move wait undoes a `tp`: tap W first.

## End
Game closed, lock free. Config, plugins, patchers and log equal my starting copy (v0.24.492), saves unchanged. Real registry: 2560x1664, only Unity's session times differ. Sends were off, site address dead, speedrun.com key empty.
