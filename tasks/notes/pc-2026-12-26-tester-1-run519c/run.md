# The gate of v0.24.519, third part (T-2127 session 1, T-2608.md), commit f5f3b6edc. "tester-1", 2026-12-26 from 05:12 UTC

Dev build of f5f3b6edc (calls itself v0.24.518), both files, main install, slot 5 of saves folder 0, 1920x1080, uploads off, `RecordActors` on, no other game running, Steam closed. Exceptions in the logs: 1, a known one (below).

## T-2608.md 1, the cost of rowing (`90 --alone --only rows`, two starts of two runs, the raft alone, 229 meshes): PASS

**No reading over 0.5 ms in the 16 stretches of rowing** (limit 2). Worst 0.213 to 0.335 ms, usual 0.033 to 0.038 ms (v0.24.518: 0.035 to 0.043). All lines: `spent.txt`.

Outside rowing there was one, second start, run 2, the last rest before letting go. The log's only line in both starts:

    Replay buildings: readings over 0.5 ms since the last time asked: 101.282 nothing new, 101.246 of it lists, a memory clean-up fell in it, tick 3030.

A memory clean-up fell in that reading, so most of the 101 ms may be the clean-up's and not the reading's; that is a guess, the line does not split them.

## T-2608.md 2, base and raft (`90 --alone --only cost`, once, two runs): the usual reading as v0.24.518, one slow reading

Base, standing 0.168 and 0.187 ms, walking 0.173 and 0.193 (aim 0.19 each); raft, standing 0.112 and 0.025, rowing 0.039 and 0.029. **One reading over 0.5 ms**, base, standing, run 2; "worst under 0.5" is not met there:

    Replay buildings: readings over 0.5 ms since the last time asked: 1.288 nothing new, 1.272 of it pieces, tick 2656.

v0.24.518 had none in this place in its two runs (worst 0.390). One in 28 stretches of one start does not say whether it is this build's.

## T-2608.md 3, round 38 `--only 3`, twice

- 3a says FAIL both times, [0, 1, 0, 0]: at `rowed` one mesh is missing, the oar in the runner's hands (`polySurface1`, 4.26 long). In the pictures the replay does show the oar there. tester-2's plays on v0.24.516 say the same [0, 1, 0, 0], so **the raft's own parts are as before**.
- Foam: the run's lists hold 5 pieces at rowed, hit and mended, the replay's none, as T-2608 wants.
- 3b: one raft, under the runner, no heap. 3c: no warning. 3d by hand, not played.
- Seen in passing: three cannibals on the far shore in the run's pictures, none in the replay's.

**The own raft, ESC** (`tools/92_older_runs.py`, step `raft`): PASS. A raft from before the run, rowed 66 m; its 5 foam pieces before WATCH and after ESC are the same five at the same places.
Its two FAILs are not faults of the build:
- raftb: at `rowing` the raft had left the place the script lists; at `alone` it had not been rowed yet.
- raftc asks for no foam but the own raft's. For a raft from before the run the replay moves a copy of the own raft, `ForestOverlay_StandIn`, and that copy has the own raft's foam (5 pieces at `left`, as the run had). The run itself holds none. Not compared with v0.24.518.

## T-2608.md 4, a run with foam in it (79dee1112): NOT PLAYED

No run file made with 79dee1112 was kept in the last tester's report folders or in C:/ForestCopies.

## Older runs: PASS, the refusal was the test set-up

`e2e-g-st` is refused because **the run belongs to another runner**: gate514-spots' first runs were made on the game copy, whose config has another runner id, and WATCH only takes the own runs (`OwnRuns.Shown`). The spot files did not change (route `641f491d` in the run too). Of the 10 runs kept there 7 are the copy's, 3 this install's.

| Run | On this build |
|---|---|
| `e2e-g-ld2`, 2026-12-25 20:37, this install (v0.24.516) | opens and plays |
| `e2e-g-st`, 2026-12-25 08:11, the game copy (v0.24.514's gate) | refused as before; with that runner id set in the game's memory it opens and plays, no warning |

Pictures: `older-runs.jpg`. v0.24.518 not tried, not needed. With `e2e-g-ld2` the log had I-0667's exception once (`Dictionary<Mesh, Vector3[]>.ContainsKey`, null key), known since v0.24.499; it is the only exception of the session.

**Don't set `_localRunnerId` as `tools/92` does while the config holds a live token**: the plugin then wrote that id beside the token into `runner.txt` (05:38), and the right one a few seconds later when the step ended. Checked after: started with denis's own config, v0.24.518 found nothing to change in the file. Use the copy's run on the copy instead.
**Emptying the token in the test config does not hold**: at the next start the plugin takes it back from `runner.txt` (`BringBackRunner`). Uploads were off, no log has a line of an upload.

## The PC afterwards

Released v0.24.518 files, denis's own config, patchers and all saves byte-equal to the start; window size 2560x1664, BorderlessWindowed true; `runner.txt` lists the live site's line only; Steam started; the game is closed, all locks free.
