# T-2892, a clean start, sittings 23 and 24: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. Dev build of 221635fe1 (the coming v0.24.558; it still calls itself v0.24.557) with f9aeb2eb0's notes merged in. Pieces in `tools/`, what they printed in `output.txt`.

## T-2892, the feathers: PASS

- **1, a spot with a start state** (`f1`): in the paused replay a living bird of the watcher's, put 6 m before the eye, `Hit 5`: three `Feather_High` with lower ids at (657, 97.3, -673), in the middle of the view. Not in the picture, no shadow (`feathers-state.jpg`: before, at once, 0.7 s later). No feather lay there right after WATCH. ESC: `removed 4 item(s) ... Feather x3`, as the notes say.
- **2, a spot without one** (`f2`, `f3`): killed live, WATCH: `3 club(s), teeth and feathers they dropped`. As they blow away in the wind, in `f3` they were held still 3 m before the run's eye: drawn live, not in the replay, drawn after ESC, the same view each time; E took one, 113 to 114 (`feathers-no-state.jpg`).
- **3, a look** (`g3`): 46 s from behind and above the runner, the run's first 2.3 s over and over. Nothing fell, splashed or flew in the four pictures looked at; roots named Blood or Splash: none. One `Feather_High(Clone)` came by itself (#-292160, 10.6 m off); whether it was in the view was not read.
- 1b not played: that spot is not this start's.

## A clean start: PASS

No exception, no error and no warning of the plugin's but `FirstPersonCharacter not found yet` at the title; Unity's `SteamAPI_Init() failed` (a copy). An ordinary spot from 180 m off: RESTART 178 ms, Quick load 236 ms, axe in the hand, he walks 6.3 and 6.4 m (`restart-quick.jpg`).

Later in the same start, when the save was loaded again through the title: Unity lines of the game alone (`cutSceneAxeSetup.OnDisable`, five sounds `Failed to unload`), and `BridgeArchitect` as the script tried to place a bridge.

## T-2252, a run in which a real cannibal hits him: PASS

`h2`, `red-edge.jpg` (run left, replay right; jumped to, paused): 14.70, 16.87 and 19.25 s, drawn blood in the run 0.50 to 0.45, 0.39 to 0.25, 0.21 to 0.13. The red edge has the same shape and strength in each pair. A jump back to 2.13 s: clean. Left at the red moment: the own screen clean, its own number 0.0008 before and after. No warning.
The number read by the bridge in a replay is the watcher's own (0.0008): the run's is there only while a frame is made. The picture decides.
With 1 to 4 and 6 of 24 December, and 5 (the bag) in T-2253's 1 to 4: closed.

## T-2297, begins in Cave 2, holds the first death: PASS

`k2`, `k3`, `cave2-first-death.jpg`. The save loaded afresh, Cave 2 entered on foot by its door from outside (`tp -179.53 62 1019.43 217.8`, 2.5 s forward, Take): no death needed. Killed in it at 4.76 s, woke at (-692, 108, 1111), moved to the door, walked out.
Replay, watched from the surface: Cave02 at 0.05 s, at 2.1, 15.9 and 18.6 s, the surface at 30.8 and 33.6 s, Cave02 again after the jump back. After ESC where he was, not in a cave. No `taken from its path`, no warning. Its list: Death 4.760, Cave left 20.67. At 15.9 s run and replay are both black. The replay's first cave picture is a little darker than the run's, as on 26 December.
Round 40's `killed` can't be used in Cave 2 (it asks only for a place in a cave, true at once): the first try went wrong by that.
Nothing of T-2297.md is left: closed.

## Sitting 24

| Step | Verdict | Seen |
|---|---|---|
| 37 2, the fire beside a base | PASS | WATCH's longest frame **216 and 216 ms** (buildings off, on), limit 300; 27 December: 550 and 424. Lit and unlit: 0 meshes, flames or lights differ. The Church was not put up by the script, so the base is LeafShelter, Tower and the fire: smaller than wanted |
| the unlit stick (T-2611), T-1588.md 8 | PASS | `fire.jpg`, from above: the same burning logs once, no unlit stick |
| 37 2b, five loose stones | PASS after a mend | `Inventory.DropItem` is no method of the game: `FakeDrop <id> null` is. And after a replay the stones are made again with new handles, so the step now counts by place: 5 of 5. A start-state spot and one without: 5 of 5 as well (`n2`) |
| 37 1, the kinds nobody could build | NOT SEEN | DryingRack, FloorHole, PlatformBridge and WallDefensiveReinforcement: the script builds none of them. By hand |

## Left

- T-1586: those four kinds, each by hand in a run where the game offers it.
- T-1588: 33 (a broken building back with the load, a trap set again, one repaired whole) and 11 (the file's size against the last whole test's).
- 37 step 2 with the Church up: it was not built, so 216 ms is not for the full base.
- After step 2 the tower stands on the rounds' place and the next step stops at `the ground ... is not where it was`: `BB.clean(r)` first.

## A fault a runner would notice

None found.

## The PC

Game closed by the script, Steam running, not restarted. Saves kept in `C:\Users\user\Documents\Claude\saves-keep-2027-01-02-s31`. Both plugin files of this Dev build are in copy 2.
