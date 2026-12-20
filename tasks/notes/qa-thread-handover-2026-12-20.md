# QA findings thread handover (2026-12-20)

Branch claude/project-thread-dcydgl, PR 101 (both cubes per tint, T-1042; passed in game per the coordinator, ready for the merge batch).
On the same branch after PR 101's tested head (c57d3315): T-1038 (Esc while typing a slider number keeps Options open) with its follow-up, checker-accepted twice, needs the PC check.

Next, in order:
1. T-1039: slider arrow keys / pad (a real keypress check on the PC; no code yet).
2. Replay findings (author QA 2026-12-19, regression list docs/tests/2026-12-19-author-v0.24.482.md; tester repro in claude/project-thread-elu3g9 tasks/notes/pc-2026-12-20e/findings.md *Replay repro*):
   T-0976 second half (Esc during a replay ends it), T-0974 (WATCH at the title plays over TitleScene, no load, no bar), T-0975 (no world restore),
   T-0979 (ghost is a capsule), T-0980 (buildings as wire boxes), T-0972 / T-0978 not reproduced, T-0977 inconclusive, plus #1 #2 #10 #33.
3. Small follow-ups: I-0324, I-0334, I-0336, I-0337, I-0338, I-0325, I-0332, I-0323, I-0340.

Status at the stop (2026-12-20 ~14:10 UTC):
- T-0976's second half (Esc during a replay ends it) is the replay's designed exit once WATCH closes the window. The task's ask (Esc with the window open closes the window only) is met, so nothing more is built.
- T-0974, T-0975, T-0979 and T-0980 each need the game's internals first: how to load a run's world from the title, which world state a recording must restore, the player model to pose, and the building models to draw. That is forest-researcher work on the PC with the bridge, then a build. None of it can be done from the cloud.
- T-1039 is a keypress check on the PC only.
