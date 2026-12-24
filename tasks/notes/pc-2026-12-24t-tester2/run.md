# PC tester-2, 2026-12-24 14:04 UTC on: copy 2, v0.24.506

Folder 0 (slot list says ANONYMOUS, build id 12345678), slot 5, sends off, keys and token empty, `RecordActors = true`. Runs recorded on 0e6a4fc17, all replays judged on the
Dev build of cce96caf0 (deployed 14:11, before any judged replay) unless said. Files `C:\ForestCopies\t70`, tools in `tools/`.

## Item 6, T-2292: PASS (and the rest of item 2)
Run `e2e-burnP` (58.2 s, at 729,-664 and 591,-540): a bush alone; then a bush, a pine and a sapling lit together, a fourth bush cut 1.4 s after its light; a bush the runner walks into and stands in. Lit with the game's `Burn`.
- Log after the first replay: `6 plant(s) burn, 6 found here now, with 23 flame(s)`; no bush script `not as expected`, no `could not be shown`, no `FoodKeeper` line, no exception. That is all of item 2 but for what a run with own fires adds.
- All 23 flames at the run's places; first and last seen within 0.1 s of the run (samples every 0.1 s), particles at their peak within 3. The jump to 0 at the start of one flame is the recorder's file, begun before the seek.
- 16 pairs of pictures at the same moments: same darkness, the pieces fall and go, the pine burns and stands there unburnt, the cut bush and its flame gone at the cut, the bush the runner stands in lies and is dark. The pieces do not fall the same way as in the run.
- Step 7: ESC at 20 s, a Quick load at 20 s, a save after an ended replay and a load of it: 5 plants near, none burning, none dark, no flame; the 18 bushes within 60 m the same before and after. Back to 3 s right after the smoke came: no smoke.
- Not seen: a plant lit by its neighbour. Two bushes 4.6 m apart did not light each other in the run.
- Seen on 0e6a4fc17: watched in the world in which the run itself was made (no start state, not loaded again), the bushes the run burnt are gone here, so their flames stand in empty air (`6 plant(s) burn, 1 found here now`). After a load of the save it is right.

