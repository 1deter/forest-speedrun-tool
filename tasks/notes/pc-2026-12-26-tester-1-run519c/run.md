# The gate of v0.24.519, third part (T-2127 session 1, T-2608.md), commit f5f3b6edc. "tester-1", 2026-12-26 from 05:12 UTC

Dev build of f5f3b6edc (calls itself v0.24.518), both files, main install, slot 5 of saves folder 0, 1920x1080, uploads off, `RecordActors` on, no other game running, Steam closed. Exceptions in the logs: 0.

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
