# The zipline, the floor, a start on sitting 33: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, one start, 14:37 to about 14:58. Dev build of fff231c9f = 36ff53d7d (the coming v0.24.560, calls itself v0.24.559) with the notes of aa372ebfa.
Pieces in `tools/` (`do.sh <piece>`), what they printed in `output.txt`.

| Step | Verdict | Seen |
|---|---|---|
| T-2895 4, zipline | PASS | both ends fixed by a real click (621.7, 98.4, -663.1 and 620, 81.4, -621.8), placed by the bridge's Build key. 10 logs, 2 ropes. RESTART three times: the same object, 10 and 2, 19 meshes before and after, 0 differ; `1 standing blueprint(s) kept from being set up twice` at the first only. Finished (`BuildProbe Build`): both gates and the rope stand, no blueprint left. `zipline-restart.jpg`, `zipline-built.jpg` |
| T-2895 4, floor | PASS | on two log walls, four corners by real clicks (`floor-corners.jpg`), placed by the Build key: unfinished, 2 logs. RESTART three times: the same object, 2 logs, the same outline, the words at the first only. Finished: the logs lie on the walls. RESTART: unfinished again, 2 logs. `floor.jpg`. Compared by picture: the mesh list named none of the floor's. That he can stand on it was not seen (the world was held, waiting for the first move) |
| **T-2895** | **confirmed** | every step of the task is now seen whole (the others: `pc-2027-01-02-tester-2-s36`) |
| T-1589, the weapon rack | PASS | of before the run: hit, an axe (87) hung on it, hit again. 0 meshes differ from the run at four moments, crooked from each blow on, one rack. The blows are the script's: five strokes of the axe changed no mesh. `fire-rack-hit.jpg` |
| T-1589, a lit fire hit | NOT SHOWN | lit before the run; five strokes of the axe changed nothing, then the script's blow broke it whole (dust, and no fire left after the replay). Replay = run but for the dust (`ShelterCollapseDust`), which no run holds since T-2608. A fire hit that still stands and burns was not seen; the fire is below the edge of the pictures |
| T-1589, the axe run after the save is loaded anew; a raft hit, left, steered | NOT PLAYED | context |
| T-2152, sitting 27, the small leftovers | NOT PLAYED | context |

No error line of the plugin's in any piece. Sitting 33 was begun before 27, because the game was already running without ModAPI.

## For who plays on

- **Zipline by hand:** `Stand`, `Make Zipline`, a real click at the middle for the first end, walk on, a real click for the second. The game takes the second only 8 to 470 m off and with nothing in the rope's way: go downhill.
  `BuildingPlacer.Clear` says False all the time and tells nothing. Never `Stand` ON the first end: the placer's place becomes NaN and stays so for every later blueprint; `set static:TheForest.Utils.LocalPlayer Create.BuildingPlacer.transform.localPosition 0,0,6` puts it right.
- **Floor by hand:** it needs something to rest on: two `WallEx` side by side 5 m apart, view 12 degrees up. His game has the floor's auto-fill on, a saved option of the game: set the blueprint's own `FloorArchitect._autofillmode false`, don't press C (that saves it).
- The real E key did not place a blueprint; `press Build 3` did.
- `b.clean(r)` takes away what was put up before it.

## Sitting 27, looked up, not played

`C:/ForestCopies/t39/modapi` is the real ModAPI with UltimateCheatmenu 2.3.6. By its own code its Start goes through Steam (so the main install) only when its setting `UseSteam` is `true`; otherwise it starts `TheForest.exe` of the folder it is set to.
There it is set to `C:\ForestCopies\2` and `UseSteam` is not set, so its Start should start the copy; its log of 22 December shows it up to the check of that folder, not the start itself. READ BOTH in `configs/UserConfiguration.xml` before each start.
It asks the net for updates of its own: decline. Before it runs, keep a copy of `TheForest_Data/Managed` of copy 2, it writes there and makes a folder `Mods`.

## The PC

Both plugin files of this build are in copy 2. Game closed by the script, Steam running. Saves kept in `C:/Users/user/Documents/Claude/saves-keep-2027-01-02-s37` and put back: none of the 48 files had changed. Window size 2560x1664.
Spots `e2e-s37-zip*`, `e2e-s37-floor*`, `e2e-s37-hit` are left in copy 2. No option of the game was changed.
