# PC tester-2, 2026-12-23 from 00:18 UTC

Follows `pc-2026-12-23a-tester2`. Game copy 2, Slot 4, Dev build 22153e96. Steps are those of `T-1210.md`, section "everything that moves". The session reached its context cap (T-0319) after step 11.

| What | Commit | Result |
|---|---|---|
| Step 11, clothing | 22153e96 | PASS, one inexact log line |
| Step 11, defensive wall gate | 22153e96 | **FAIL**: does not move in the replay |
| Step 14, warnings | 22153e96 | no "Replay parts" warning in this session; one name not found, see below |
| Step 13, rest of 8, far things (T-1226), 12d | - | not started |

## Clothing (`clothes-gate.jpg`: run left, replay right)
A `ClothingSuitCase_tennis` was put in by the probe, opened with `SuitCase.Open_Perform` at 10.3 s, the clothes taken with a held Take (gone at 15.437 s). A new one at the same place before WATCH. Replay, paused at the run's times: suitcase shut at 10.33, lid half open at 11.60, clothes in it at 13.87, gone at 16.73 and 18.61. The watcher's worn clothes: 1 before and after; the suitcase is still there after ESC.
- The start-up line is `Replay world: watching (11/11).`
- WATCH's line, word for word: `Replay world: the run changed 1 pickup(s), 0 bush(es), 0 tree(s); 0 found here now, 0 trunk(s) fall. Not here yet: pickup clothing at (644.5, 93.4, -688.2)`. The clothes lie in the shut suitcase (`Interior` off) at that moment and the replay hides them in time all the same, so "Not here yet" reads as a gap that is none.
- Not tried: clothes lying open (`ClothingOutfit`), and whether the clothes can still be taken after ESC.

## Gate (`clothes-gate.jpg`, rows 1 and 2)
Built with the probe before the run (one leaf), shut and opened with Take. Run: leaf at 270 degrees, shut at 4.6 s, back. Replay: 270 at every one of 20 readings while it played from 1.3 to 12.1 s, and in the paused pictures.
- The file has no `wp` line for it, only three for the suitcase: it is not recorded.
- Cause: the row in `PartTable.cs:101` reads `tilt:%r`, the renderers UNDER the owner. The owner `ExLog_WallDefensiveGateTrigger(Clone)` has only its icons under it. The leaf `GateChunk1` (`_target1`) hangs beside it under `WallChunk`. `_target1` and `_target2` would reach the leaves (`_target2` is null on a gate with one leaf). The fix itself is not tried.
- Calling `ToggleDoorStatusAction` alone turns nothing: `Update` keeps its answer. Use Take beside the gate.

## Step 14
`Replay parts: watching 64 of 64 kinds (58 calls), not found: CutBush2.CutDownReal.` IL: `CutBush2` has `CutDown`, no `CutDownReal` (its methods: Awake, OnEnable, SetLodBase, Hit, CutDown, DespawnBush, Explosion). So the pieces of ferns and saplings cut by it have no call to be heard from; not looked at in game here.

## Handover
Next: step 13, the rest of step 8 (trip wire, water collector, sap, crane, zipline, rock thrower, lab card and button doors, slide show), T-1226's four reads, 12d with a bow and others, watching empty-handed.
- Tools `C:\ForestCopies\t44\tools` (a copy of t43's) name the checkout gracious-chaplygin-376826, where BridgeMcp and ILScan are built; a new session changes that name in the files listed in the last handover and runs `game-copy.py use C:\ForestCopies\2 --slot 4`. Last probe number 718.
- Start, about 35 s: lock, `dll.py 22153e96`, `spots0.py`, `cfgset.py dead`, Slot4 to `0\SinglePlayer`, `mcp.py game action=launch`, `up.py`; `movew.py 634 540` moves the window to the bottom right without taking the focus.
- New: `g.py <out> [cols]` (lines from stdin, shots pasted), `strip.py <tag>` (a run's own shots), `nx.py` (next probe), `s11.py run|watch new`, `g11.py`. `R.py` now takes the newest run by name: by time it could pick the run before, which is packed late. `~Q Of <type> <n>` also writes `out\of_<type>.txt`.
- `tp`'s pitch does not stick: use `~Q Pitch`. A prefab is put in with `~Q Make <type> <i> <ahead> <side>`. A two-point building: `~Bu Make`, `~Bu Points`, `~Bu Place`, `~Bu Build` (used for the gate).
- Prefabs seen loaded: `trapTrigger` 6, `TripWireTrigger` 2, `CraneTrigger` 2, `activateRockThrower` 2. Building names: `TrapTripWireExplosive`, `TrapTripWireMolotov`, `Crane`, `Zipline`, `RockThrower`, `WaterCollector`, `TreeSapCollector`. No lab doors are loaded at the surface.
- My runs and log: `t44\made`; originals: `t44\keep\start44`.

State: game closed, lock game-2 free, plugins, patchers, config, spots and runs of copy 2 put back and compared, my Slot4 copy removed (unchanged by the game), checkout unbound. `runner.txt` not touched. The other two games were still running, so the window size is theirs to put back.
