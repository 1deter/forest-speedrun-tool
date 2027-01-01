# Version 545, the rest of sittings 3b and 3a. tester-2, 2027-01-01

Dev build of 50b029fb4 (calls itself v0.24.544), test copy 2, slot 5 (list looked at each time: ANONYMOUS), `alone` held, site token and speedrun.com key empty.
Two starts: the run file alone on round 1's local site (pieces 1 to 23), then both files with the save loaded (50 to 52). All printed: `output.txt`; pieces: `tools/`.

| Task | Result | Seen |
|---|---|---|
| T-2210 | PASS, confirmed | Run file alone, Settings > GENERAL to its end: PERFORMANCE has `Use 4 processor cores` and `No freeze when closing the inventory`, no `Load times as in official runs` |
| T-1710 | PASS, confirmed | `problemtest` with sending off: one zip in `problems/held`, pending 0. It lists the running game's `LogOutput-<time>.log` (27322 bytes, as the kept file) and the three before it |
| T-1068 2 | PASS, confirmed | Any%, SRCRUNNER, OPEN ON SPEEDRUN.COM: the PC's browser opened a speedrun.com page. The run is made up, so the site showed a user's page instead (no picture kept). Nothing clicked or typed; that window closed |
| T-2328 | 1, 2, 3 PASS; 4 and 5 in part; open | **1.** Shelter blueprint left, leaf shelter, wall of two pieces with one finished, floors of 38, 72 and 168 logs, a dock: one `placed` and one `built` line each. **2.** `14 placed or finished in the run; reading them took 0.14 ms at the most in a frame`. **3.** `map.jpg`: a box for each from its own moment, dashed while a blueprint; `Leaf shelter (blueprint) - built at 1:32.9`, then `(built)`; `Built: Dock`. **4.** `run-and-replay.jpg`: each up once, at its time, as in the run. **5.** `ghost-and-recording.jpg`: the ghost's wall and floor are outlines of logs, the stairs faint in a shadow, no boxes; a wall put up while RECORD ran: not there before, there once after |
| T-0644 | the bridge's half PASS, open | Real keys: E at Cave 5's door in, S and E out, E at a stick. `mark` lines: built-floor, built-stairs, built-leaf-shelter, built-floor, built-floor, cave-enter-cave05 180.434, cave-exit-cave05 210.163, crafted-bomb-timed 370.171 = the final time. The timer in the pictures fits |

## Not as the page has it

- **T-0644, the stick has no mark.** By design: first pickups of items have none (T-0536.md, slice 3 as built). The log has `+1 Stick (from 5:43)`. Use a piece of clothing where a pickup's mark is asked for.
- **T-0644, `marks.txt`** answers 404 for this run: it refuses one that is not green, and the bridge's runs never are.
- **The dock's mark is `built-stairs`**, the game's event name; the page and the replay's bar say Dock.
- `zz-any` ends at the cave's entry, so piece 3 adds a category `zz-two` (end: a timed bomb) to the running local site.
- The number of logs in a floor follows its width only: 24 m = 38, 48 m = 72, 74 m = 168. It was laid by the Dev build's probe, which finishes a floor at once; God mode on.
- The `put` of `buildings.py` lays a fixed building about 6 m north of the point asked for: finish it where the log says it stands.
- `CaveDoorWalk` can't be read with the run file alone; `LocalPlayer.IsInCaves` can.
- The boxes stood at 0 and 90 degrees only: none at a slant. In 3D the boxes were seen from far and from inside one only.

## Left

- T-0644: a run without the bridge, Release file, real keys, then `marks.txt` on the local site.
- T-2328: 4, a gate or a wall door finished in an official run swings in WATCH; 5, step 1's run as the comparison.

## The PC afterwards

Both games closed by the script, no crash. Steam runs, not restarted. Window 2560x1664, read after `back`. Saves: 0 of 48 changed; backup `C:\ForestCopies\keep-tester2-0101-545d` kept.
The run itself is kept in `C:\ForestCopies\keep-tester2-0101-545d-run` (for T-2328's last step). `game-copy.py off` run here. Copy 2 holds both files of 50b029fb4; its settings, reports and recordings are as they were.
Both hands ended with code 1 for the known line about the saved window size (1920x1080).
