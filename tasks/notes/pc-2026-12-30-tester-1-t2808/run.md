# Doubled mushroom on v0.24.531, and the paused replay (T-2808). "tester-1", 2026-12-30, from 19:19 UTC

Main install, exe start with Steam closed, slot list ANONYMOUS seen (slot 5's save copied to slot 1 of folder 0 for the test).

## 1. The doubled mushroom: YES, v0.24.531 has it (Dev build of b904ddda6, the released code)

Liberty cap at (-435.4, 124.8, 1444.7); counts are the active `PickUp`s there. The run takes it.

| Order | Count |
|---|---|
| Full load, WATCH | 1 before the take, 0 after, 1 on a jump back |
| Full load, by it, away (M1), back | 1 |
| Full load, by it, away, Quick load of a state made elsewhere (M2), back | 1, same clone |
| Full load, by it, away, WATCH (M3) | 1, 0, 1; own after ESC: 0 near him, he was far |
| take it, away, Quick load of a state made elsewhere, back | 1, a new clone (002) |
| **take it, away 8 s, RESTART of the run's own spot (M4)** | **2 at once, and later** |
| the same after a second take without a Full load between | **3** (001, 002, 003) |
| WATCH with those three | 3 before the take, **2 stay after it**, 3 on a jump back |

Cause's test: T-2263's order is right (taken, away, brought back), its pool part is not. Right after the take, away 8 s, at once after RESTART and 3 s later, the pool's `_spawned` holds the taken clone and `_despawned` is EMPTY: the pool never counts it as free. `IsSpawned` is true for all three. So "do not switch on what lies in `_despawned`" would not stop it. What was not read: the scene object's `CurrentLodTransform` and `isSpawned`.
The last tester's order (visited, left by `tp`, nothing taken, WATCH) gave 1 here, once.
Berries (B1 to B4): not played here.
