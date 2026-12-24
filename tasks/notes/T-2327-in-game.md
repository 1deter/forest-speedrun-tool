# T-2327 in game: the boxes of floors and walls, and the run's own page

The local site, not the live one, with this version's site code. One official run (or a timed run with
the run file alone) is enough for steps 1 to 5.

1. **In the run**, put up: a floor and finish it; a second floor left as a blueprint; a wall of several pieces, of
   which one is finished; a leaf shelter; a dock or stairs. At least one wall and one floor **by hand** (the book,
   real corners), the wall once by corners and once filled in by the game; the rest may come from the probe.
2. **The log** (gate): each wall piece has its own `Replay: Ex_WallChunk... placed at ...` line, by hand and by the probe, none
   twice. Each floor, wall piece, dock and stairs has a second line, `... is (x, y, z) by its N log(s).`, with the size it
   really has.
3. **What it cost** (gate, closes T-2328's step 2): the run's last lines, `reading them took X ms at the most in a frame`,
   below 1, each on a fresh start of the game and with nothing built or placed before the run. After the save has loaded the log says once
   `Replay buildings: ready to read one in X ms.`, before the run, and no `getting ready to read one failed`.
   a. Stairs as the first thing put up. b. A wall first (another start). c. **The run file alone**, either of them first (another start).
   d. A wall of ten pieces or more placed in one go, in any of these runs. If one is 1 or more: write down X, what was put up and in which order.
4. **The run's own page** (`/attempt/<id>`, opened from the category's list), flat map and 3D (gate): the same boxes and
   markers as on the spot's page. The floor's box covers its whole floor. The wall's unfinished pieces have pale boxes that stay;
   the finished one's goes when it is finished. A floor's blueprint has the finished floor's size.
5. **The names**: hovering a wall piece says `Wall (blueprint)` and `Wall (built)`, never "chunk"; the list of what happened too.
6. **An older run** (v0.24.507's run O, if it is still on the local site): its floor's box now covers its logs, to
   within one log's length, on both pages.
7. **WATCH the run** with the practice file back in: the wall's pieces go up as blueprints and the finished one turns
   into a wall, none twice. A door or gate put into a filled-in wall and opened in the run swings in the replay.
