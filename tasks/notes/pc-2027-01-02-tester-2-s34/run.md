# T-2893, a clean start, T-1970, the doubled reinforcement: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, one start. Dev build of 7021c8f47 with the notes of 072e971ea merged in (ccf09aa04; the coming v0.24.559, calls itself v0.24.558).
Pieces in `tools/` (`do.sh <piece>`; `OH=1` adds the options' helpers), what they printed in `output.txt`.

| Step | Verdict | Seen |
|---|---|---|
| T-2893 1 | PASS | carried 65 s, placed, finished. Replay against run: 0 meshes differ while unfinished (twice) and finished. Before the placing 25 differ: the piece in the hands, left out on purpose. First person, free camera, a jump back. No box: all 4 buildings of the run are covered. `step1-first-person.jpg`, `step1-free-cam.jpg` (the blue line there is the replay's track of the runner, not a box) |
| T-2893 2 | PASS | begun with it in the hands, placed, the next one asked for 0.1 s after: nothing at wall 1 before, then it stands; never anything at wall 2. `step2.jpg` |
| T-2893 3 | PASS in part | start state with an unfinished one: the replay is the run's equal (0 differ). "Then gone" NOT SEEN: in the run itself an outline stays after the finish, the fault below |
| T-2893 4 | read | the field is `_wallRoot`. `Spent`, worst reading: 0.151 ms carried, 0.222 placing, 0.233 finishing, 0.239 in step 2 (limit 0.3) |
| Clean start | PASS | no error line of the plugin; one RESTART and one Quick load of a savestate at an ordinary place, he walks 6.2 m after each. `restart.jpg`. The first try at the Quick load named a spot, which `restore` does not know: it does nothing and says nothing |
| T-1970 4, paused | PASS | CONTROLS and DISPLAY: pointer on a row, a step, only the stepped one; the mouse moved, only the pointer's; off the rows none; DISPLAY's list by A, B: same row. No value changed. `one-row-lit.jpg` |
| T-0700 10, typing in a box; T-2199 8, ENTER in the switch box, RESET's question | NOT PLAYED | time |
| Sittings 28, 27 | NOT PLAYED | time |

## RESTART with an unfinished reinforcement: it asks for twice as much, its outline stays

To play it: defensive wall, reinforcement on it, not finished, a spot with a start state there, RESTART, finish. `restart-doubled.jpg` (placed, RESTART, RESTART, finished).
Not tried on an older build. Needed = `_requiredIngredients`, in = `_presentIngredients`, of stick (57) and rock (53), always 2 entries. "New roots": of this blueprint; older ones named in the next paragraph.

| Moment | Needed | In | Blueprint |
|---|---|---|---|
| 1 placed; captured | 10, 15 | 0, 0 | `_initialized` False |
| 2 RESTART untouched, 1st | **20, 30** | 0, 0 | the same object, `_initialized` True |
| 2 the 2nd and 3rd | 20, 30: does not grow | 0, 0 | the same object |
| 3 one stick in (by the blueprint's own `AddIngredient`), RESTART | 10, 15 | 0, 0 | a NEW object |
| 4 finished, RESTART | 10, 15 | 0, 0 | a NEW object |
| 5 Full load of a savestate | 10, 15 | 0, 0 | new, one outline in the scene |
| 5 two Quick loads after that | 10, 15 | 0, 0 | the same object |
| 6 wall blueprint, RESTART | 5 logs, before and after | 0 | |
| 6 platform bridge, RESTART | 4 logs, before and after | 0 | an exception in the load, below |

**Outlines:** scene roots named `WallChunkGhost`. Each doubled blueprint left one: -303936, -344880, -490700, -515398 were there to the end, also after the way back to a state without any reinforcement.
Only the Full load took them away. After the doubling RESTART the new outline hangs under the blueprint and goes with it; the old one is the root that stays.

**From the game's code, in words:**
- `Awake` starts a coroutine that, for one just placed in single player, does not call `OnDeserialized`; it turns the script on or off.
- `OnDeserialized` does nothing when `_initialized` is set. Otherwise it sets it, puts itself in the wall's middle, makes the outline and runs the placing's own coroutine (`OnPlaced`) again.
- `OnPlaced` ADDS the cost to the entry of `_requiredIngredients`, and makes an entry only where there is none. Placing by hand does not set `_initialized`: nothing but `OnDeserialized` does.
- The outline's root is `_wallRoot`. Making the outline takes the old root away only for a repair; here the field is overwritten and the old root has no owner.
- `OnDestroy` does remove the root the field holds.
- So: a blueprint placed by hand and KEPT by the load in place gets its first `OnDeserialized` then. That fits all rows above.

**Others built the same way:** `_initialized` set only in `OnDeserialized`, the cost changed in `OnPlaced`: Bridge, Crane, Dock, Floor, Foundation, Garden, Raft, Roof, Stairs, Stairs2, WallChunk, Zipline (all `...Architect`).
Whether each adds or sets, and whether its `OnDeserialized` runs `OnPlaced`, was not read. Of these only the wall and the bridge were played.
**The bridge proves nothing:** in its RESTART the log has `NullReferenceException ... at BridgeArchitect.NewLog`, right after the restore began. It may have stopped before the cost was reached. What it looked like after was not looked at.

## The PC

Both plugin files of this build are in copy 2. Game closed by the script, Steam running. Saves put back from `C:\Users\user\Documents\Claude\saves-keep-2027-01-02-s34`. Window size 2560x1664. Spots `e2e-s34-*` and savestates `e2e-s34-quick*`, `e2e-s34-full*` are left in copy 2.
A first start was made by mistake (`play-hands.py` without options, meant to read its help): closed by `no` before any save was loaded.
