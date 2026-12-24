# PC test, tester 2 (copy 2), Dev build of e41b93561, 2026-12-24 from 15:09 UTC

## T-0816 step 3, the vault door: DONE with 2 on and 2 off per state (cut down from 3 and 5 by the coordinator)

"On" = the lab loads in the background during the door's cutscene (`EndgameLoader._inRuns` true), "off" = the game's own load.
On and off in turn, 1920x1080, forward held from before *Take*, the player put at the door by `tp`. Seconds from the frame of *Take*.
Control back = the first frame the player moves by the key after the cutscene flag fell, 3 to 16 ms after it.

| State | Try | Switch | maximumDeltaTime | Longest frame | Control back, real time | Run timer | Game time |
|---|---|---|---|---|---|---|---|
| B, new game, no save loaded | 1 | on | 0.3333 | 0.12 s | 17.050 | 17.050 | 17.050 |
| B | 2 | off | 0.3333 | 4.754 s | 21.474 | 21.474 | 17.053 |
| B | 3 | on | 0.3333 | 0.11 s | 17.052 | 17.052 | 17.052 |
| B | 4 | off | 0.3333 | 4.825 s | 21.548 | 21.548 | 17.056 |
| A, a save loaded | 1 | on | 9 | 0.15 s | 17.044 | 17.044 | 17.044 |
| A | 2 | off | 9 | 4.550 s | 17.048 | 17.048 | 17.048 |
| A | 3 | on | 9 | 0.14 s | 17.044 | 17.044 | 17.044 |
| A | 4 | off | 9 | 4.566 s | 17.043 | 17.043 | 17.043 |

- **B: control is back 4.42 and 4.50 s earlier with the switch, on the run timer too. A: no difference** (the 0.6 s of the old single timing is not there).
- **Why:** the door's own sequence takes 17.05 s of game time in all eight. The freeze (from 4.84 s after *Take*) falls inside it. With 9 the
  game counts the whole frozen frame, with 0.3333 only 0.33 s of it, so the rest is added to the sequence: 4.754 - 0.333 = 4.421, 4.825 - 0.333 = 4.492.
  So it is the freeze inside the cutscene, not a wait of the door's.
- With "on" the load took 1.11 to 1.22 s, all of it inside the cutscene, the player never held for it.
- The four B doors ran in one process: New Game, exit to the title, New Game; no save loaded since its start. A followed in the same process: slot 5
  loaded, then the `vault-door` fixture by a Full load before each door.
- B try 1 ran before I held the `alone` lock; it does not stand out. Not measured: the Release files (the `...OptIn` key and build of 94281ce84).

Tools: `tools/vd.py <A|B> <1010>` (about 60 s a door) with the logger `tools/Ctl2.cs.txt` (the T-1712 one, plus the cutscene flag and "lab loaded").

## T-2101 (v0.24.507), run O: NOT DONE, no gate passed or failed. Dev build of 238d8071e, run file alone

Stopped at the 250k context cap during the first try. What stands:

- First start's log: `Replay buildings: watching blueprints placed, structures finished, the logs of 20 kinds.`, no `not found` in it. (`Replay things: ... not found: MultiThrowerProjectile.InitProjectile` stands in another line.)
- Try 1 (a-4036660371e3b384, never finished, no run file): lines in `runO-try1.txt`. Leaf shelter, floor and dock each one `placed` and one `built` line, none twice.
- **To look at, not judged:**
  - the wall (`WallEx`, 16 m, two pieces or more, one finished) has a `built` line but **no `placed` line**. It was laid by `BuildProbe.Aim`, not by hand, so it can be the probe;
  - the floor's line says a box of 6.6 x 6.2 m from 1 mesh at (650, -675.4), while the floor on the picture is about 22 m wide round (650, -667). See what box the website draws;
  - the dock's game event says `built (Stairs)`, the game's own word.

Why the try was no use, and what to change:

1. **No DLL of ours in an official run**: `Fp4.dll` and `Go1.dll` made it `NOT VALID: Code from outside the game is loaded`. Start the game fresh, load none, and use only the Dev build's own bridge:
   - to a place on the surface: `call static:ForestOverlay.Game.BuildProbe Stand x z yaw`; in the cave the same for the yaw, then `set player Transform.position x,y,z` (this last one not tried). `tp` and `spawn` are only in the practice file.
   - a cannibal: `call static:UnityEngine.Resources Load instantMutantSpawner` gives the prefab's handle; `spawnMutants.amount_male` on it is 0. Set 1, put it at the place, `UnityEngine.Object Instantiate`, set it back to 0 (not tried).
2. In the loaded save (slot 5) the `Fp4` cannibal hit twice within 4 s, both logged `hit-by-enemy (regularMale)`; the first look at the health read 1 of 100, so set it back to 100 at once. In the new game no cannibal of the spawner was near the
   runner after 70 s (nearest 614 m; cause not found: `NoEnemies` had just been turned off).

Ready and tried: the buildings at (650, -693) and the dock at (672, 375) (`tools/ob.py`, `houses()` and `put`); **out of Cave 2 on foot**: at (-186.83, 53.45, 1011.40) facing 37.8, forward and *Take* gives a real `cave-exit-cave02`; back in from
`Stand -179.5 1015.6 217.8`, forward and *Take*, gives `cave-enter`, which is the end of the local site's category. `tools/runo.py` does the whole run in this order.

Set up again: `C:\ForestCopies\t72\tools` (the checkout's name is in `g.py`, `ins.py`); `dotnet build site/ForestSite -c Release`; in `t72\site\t\tools` `python lsite.py <checkout> 5086`; `python cfg.py Url http://127.0.0.1:5086`; move the practice DLL out of
copy 2's plugins; `python rel.py`; the sends are turned on by `runo.py`. After it: `t72\config-start` has the config, `categories.txt` and `runner.txt` to put back.

## Not begun
T-2328, T-2329's and T-2297's official halves; T-0816 steps 1 and 2; T-1588.md 40, 41, 43, 42 by axe; T-2310-in-game.md 2 and 4; T-2153.md 3's rest and 8.

## State
Game and local site closed, `game-2` free, copy 2 has the Dev build of 238d8071e with both files, config, `categories.txt` and `runner.txt` as at the start of the run O work, slot 5 equal to `saves-backup-t70-start`, Steam running.
Left in copy 2: `segments/e2e.txt` with the spot `e2e-vault`. **The registry's window size still 1920x1080, not 2560x1664.** This checkout still points at copy 2: `game-copy.py off` here before another takes it.
`runner.txt` (shared with the main install) had grown since my start; I put my start copy back without first reading which addresses the extra lines named. One is run O's (5086); a line tester-1 got in the same half hour would be gone too.
At the end the main install's game was running (tester-1's), with `Slot1.e2e-backup` in folder 0: not mine, not touched.
