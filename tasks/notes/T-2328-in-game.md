# T-2328 in game: an official run's buildings on the website's map

The local site, not the live one. Steps 1 to 4 with the run file alone
(`ForestOverlay.Practice.dll` out of the plugins folder); step 5 with both files.

1. **An official run** (or any timed run with the run file alone) in which you: place a blueprint
   and leave it, place and finish a small building (fire, leaf shelter), place a
   wall of several pieces and finish one, finish a floor of 100 logs or more
   (the largest the game lets you draw), and a dock at the water if it is not far.
   The log: `Replay buildings: watching blueprints placed, structures finished, the logs of N kinds.` at
   the start with no "not found", one `Replay: <kind> placed / built at ...` line for each, none of them twice.
2. **What it cost** (gate): `Replay buildings: N placed or finished in the run; reading them took X ms
   at the most in a frame.` X below 1. If it is 1 or more: write down X and what was put up in that run,
   then one run per kind to find which.
3. **The run's page on the local site**: a box for each of them, on the flat map and in 3D, from the moment it
   was put up; it stands where the building stands and turned as it is; a blueprint's box goes when its building
   is finished. Hovering says `Leaf shelter (blueprint)`, `Leaf shelter (built)`. The dock says `Dock`, also in
   the list of what happened (`BUILT DOCK`, not `STAIRS`).
4. **WATCH that run** (with the practice file back in): its buildings go up as before, none twice, and a gate or a wall
   door finished in the run swings in the replay.
5. **With both files**: a spot run with a wall, a floor and stairs finished, then the spot again with that run
   as the comparison, REPLAY's buildings on: the ghost's wall, floor and stairs are
   made of logs, no plain boxes, as before this version. The same with step 1's run as the comparison.
   Then RECORD while no run goes, place and finish a wall, DONE, watch it: its buildings are there, each once.
