# Session AQ, part 1. "tester-2", 2026-12-31, from 22:07 UTC: I-1714, second read (I-1714-read2.md)

Dev build of 432caada4 (it calls itself v0.24.542), test copy 2, slot 5 (list looked at: ANONYMOUS), website address a local one, site token empty, no replay.
One start, 6 pieces (`tools/`, `pre.py` goes before each), no crash, no error or warning of the plugin's own. All printed: `output.txt`. The recorder's files, whole: `probe1.txt` to `probe5.txt`.

## Verdict: proved. The old suitcases still lie there, switched on, as the new zone fills, and each blocks its own place

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | the cause is seen | Three Quick loads: gone, there, gone (`probe1.txt`) |
| 2, `Fill` on a gone turn | works, for 7 of 8, twice | The 7 at their places, shut. The red one's place stays empty both times: a flower stands there by then. The next Quick load turns it round: only the red one is there, the 7 are gone |
| 3, `Hide` first | works only if the old ones have time to go AND the zone does not fill in between | From 8 there: `Hide`, 1.3 s, Quick load: **8 of 8 there**. See below for the trap |
| 4, the code | later, by 1 second | see below |

### What step 1's file says, load by load

- **Gone turn:** the zone goes off and gives its things back (116.395 s). The new zone is on and fills at 116.957 s, **0.56 s later**. All 8 places: NOTHING.
  At that moment all 8 old suitcases are `ON` at their places. The ray down meets water (layer 4, trigger; in no mask), then the suitcase or its `trigger`, **layer 28**, 0.7 to 1.1 m above the ground (`MainTerrain`, layer 26).
  The zone's masks: surface 67239936 = layers 17 and 26; **kill 268435456 = layer 28 alone**. So the suitcase is what kills its own place.
  At 117.388 s, 0.99 s after they were given back, all 8 go off. Nobody tries again.
- **There turn:** the same 0.5 s between off and fill, but nothing was standing, so all 8 come.
- The third load is like the first.

### Step 3's trap

`Hide` alone does not hold: the zone goes on again one frame later by itself and fills. From 8 there, that fill finds the old ones still on: 0 of 8. They go off 0.98 s after `Hide`. The Quick load then finds bare ground: 8 of 8.
Played first from a turn with only the red one there, the fill after `Hide` put the other 7 up at once, and the Quick load then gave the red one alone. So "put away, then load" only helps when nothing stands at the moment the new zone fills.

### The flower (place 2, the red one)

A marigold's `Trigger` stands 0.7 m beside the red one's spot: layer 28, a ball of 1.5 m (0.5 at scale 3). On a load the red one is up before the flower or the flower is not in the way yet; on a `Fill` seconds later it is, both times.
So a second try after the load is not the same as the load's own fill: a place beside a plant can stay empty. By the picture the flower is the only thing there (`there-gone-fill-hide.jpg`: there, gone, after `Fill`, Quick load after `Hide`).

### Step 4, the code in words

- `GreeblePlugin.Destroy` only hands the thing to the pool's `Despawn`; it switches nothing off itself.
- The pool (`PathologicalGames.SpawnPool` / `PrefabPool`, in `Assembly-CSharp-firstpass`) has a delayed way: a routine that waits a fixed **1 second**, then switches the thing off. The two readings (0.99 and 0.98 s) fit it.
- `DespawnInstance` tells the thing `OnDespawned`, then looks at a mark on the pool, `SpawnPool.DelayNextDisable`: set, it is cleared and the thing goes the delayed way; not set, the thing is switched off at once.
- The mark is set in `OnDespawned` of `TheForest.Utils.TimedStippling` and `TimedStippling_Pool` (the game's fade-out) and nowhere else in the two DLLs. So only things that carry one of those wait. That a suitcase carries one was not read live; the 1 second says so.

### What it means for a mend (a thought, not played)

The 8 old things need to be off, or their colliders off, before the new zone's first `SpawnIndex`; 0.5 s of the 1 s is all a Quick load leaves. Switching off at once what the zone gave back, inside a load, would fit all readings and keep the load's own order (the flower). Whether the pool minds a thing switched off early was not played.
