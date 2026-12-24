# T-1626: the replay's camera where the run's was

Dev build, uploads off, any save on level ground. `land.py` and `s7wr.py`
(tasks/notes/pc-2026-12-23j-tester2 on claude/project-thread-40uv2l) already
compare the run's camera with the replay's at the same time.

**The run's file and log**
1. Record a spot run with some walking. WATCH: the `Replay camera: on` line
   says a number of `body place(s)` above 0; the .run has `bl|` lines.

**Camera off by (new run, first person), expected at most about 0.03 m
walking and 0.08 m running, no steady lead along the way**
2. `land.py` as it was (stick .4): it was 0.12 to 0.14 m.
3. The same at full stick and running (Run held), straight and in a curve.
4. Jump, and step off a ledge of 3 m or more: also the height.
5. Climb a rope up and down; on a raft standing, walking, and on the oar
   (it was within 0.02 m on the oar and must stay so).
6. A restart of the spot in the middle of walking, then a new run: the first
   second of its replay does not slide in from the old place unless the run
   itself showed that.
7. A cave entrance or another teleport by the game inside a run.

**Seen from outside**
8. Third person of the run of step 3: the figure stays in the middle, smooth,
   no shaking against the ground; the marker / run line are where they were.
   A thrown item leaves the hand, a swing hits the tree it hit in the run.
9. FIGURE as a ghost beside a live run: no jump, no shaking.

**A run recorded with v0.24.499 or before**
10. WATCH it: `0 body place(s)`, and it looks as it did (same camera numbers
    as before this build).

**Recording switched off**
11. `[Runs] RecordActors = false`: a new run still has `bl|` lines.
12. A recording made with Record / Done (Runs tab, Recordings) has them too.
