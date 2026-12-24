# PC tester-2, 2026-12-24 02:55 to 03:35 UTC: v0.24.502's gates on d164887a2 (Dev, calls itself v0.24.501), copy 2, slot 5

Build id 12345678 read at the title, saves folder 0, uploads off, speedrun.com key and site token empty, `RecordActors = true`, 1920x1080. Tester-1's
game ran beside it part of the time. Stopped by the 250k context cap. New ids: I-1191, I-1192, I-1193.

**Item 2: PASS but for I-1191 (coordinator: does not stop the release). Item 5: steps 1 and 3 PASS on DISPLAY, step 2 FAIL (I-1192), step 6 NOT TESTED.
Items 4 and 6 and T-1551's rest: NOT TESTED.**

## Item 2 (T-1588.md)
| Step | Result |
|---|---|
| 28 Fire, FireRockPit, FireStand, small effigy, lit before the run | **PASS**, own gone and own standing. At 0.06 s flames 2, smoke 1, light 1, as in the run, the runner beside the fire. Gone after the break: run 1.05 to 1.13 s, replay 1.05 to 1.11 s. Nothing twice. After ESC all three own fires lit; pit and stand drawn, flames burning, looked at from beside them (pit: one mesh more, not looked into) |
| 31 log cabin, skull lamp | **PASS**. Cabin 135 meshes, 101 after 2.7 s (run 136, 102). Lamp: own standing, light gone at 1.06 (run 1.08); own gone, dark all along, no light comes on |
| 33 load 6 s (asked at +10.4 s) and long (+94.4 s) after the break | **PASS**, for a fire from before the run and one built in it: nothing between; back at +11.25 and +11.48 (run first seen +11.55), and +95.06 (run +95.30). The shelter was never missing in the samples; the cabin's count changes with the load as in the run (128, then 53) |
| 33 repaired whole | **FAIL, I-1191** |
| 33 trap set again; repair in a large base; load through the title | **NOT TESTED**. `ResetTraps.RestoreSafe` threw a NullReference, its `Ghost` is null on a deadfall |
| 34 stand, noose, cabin, church (709 meshes with neighbours) | **PASS**: 0.02 s jumps and 1x, building + flying stays the whole. 1 to 3 "twice" at the church are flying logs near others of the same mesh, by the counts. Raft and sled **NOT TESTED** |

- **I-1191** Log cabin hit twice, `BuildingHealth.RespawnBuilding`: replay by 0.02 s jumps 237 meshes, 98, 188, 237, so part is missing for 0.06 to 0.08 s; seen at 1x too
  (`repc.py`, 2 of 2; also once in `c33.py`, 42 logs). The run's samples, 0.05 s apart, had none missing. An unhit cabin (first `repc.py`) did not flicker. Not compared with v0.24.501.
- **I-1193** `bush-upright-in-replay.jpg` (run, own world after ESC, replay): the bush the runner stands in is flat in the first two and upright in the replay, where it fills the view.
  Same with the own buildings gone or standing. That the game flattens it because the player stands there is my guess.
- Exceptions in the log: `CustomBillboard.SetAlive` index out of range once, right after our `restore`; I-0667 (Mesh key) twice; one in `BuildingHealthChunk.Start` after my failed `RestoreSafe`.
- The old tools took the plot for the building's place, up to 3 m off; the new ones read it from the list.

## Item 5 (T-1970.md), title Options > DISPLAY
- 1 **PASS** once stepping: one row lit at a time, values and slider thumbs. `press Take` on PRESET opened its list. Not pressed on a slider.
- 2 **FAIL, I-1192**: the FIRST step after the pointer moved lights nothing, though the game is on the row (`hoveredObject` = V-SYNC, scheme Controller). The second step lights its row. Twice in
  `t70c.py` (V-SYNC; CAVES AND NIGHT BRIGHTNESS), and in `t70.py`, `t70b.py`. Picture `options-first-step-not-lit.jpg`, 2nd and 7th. A guess: that step still counts the earlier pointer move.
  The rest is right: pointer on a row lights that one alone, off the rows none.
- 3 **PASS**: list opened, one down, `press Back`: PRESET lit again. Slider clicked, pointer away: thumb white. The click leaves a blinking caret in the FIELD OF VIEW number: not looked into.
- 4, 5, 6 **NOT TESTED**. My first run of `t70.py` used the real mouse without the `alone` lock (it was free when I looked after); later ones held it.

## For the next session
1. Item 5 step 6 (corner), then items 4 and 6, then T-1551's 3, 6, 7, 9. `python scripts/game-copy.py use C:\ForestCopies\2 --slot 5`; the build of d164887a2 is in the copy.
   In a new checkout build the CLI first: `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`.
2. Tools `C:\ForestCopies\t54\tools` (checkout in `g.py` line 3). `lib.Session` now keeps the game open and in the save between scripts and puts nothing back; `FRESH=1` loads the save again;
   take lock game-2 by hand. At the end `fin.py`, `back.py` (paths have t54). `op.py`, `seam.py`, `leave.py`, `sg.py`, `ic.py` as in pc-2026-12-24a's run.md.
3. For item 6, `seam.py` needs a lit fire built BEFORE the run and broken in it 300 m from the watcher. A spot redefined under the same id is not taken: give each a new id.

## End
Game closed, locks free, copy off. Folder 0 and copy 2's config equal the start, compared by bytes; the runs and log are in `C:\ForestCopies\t54`. FOV had moved to 94.93 by my click, set back to 95.
Window 2560x1664 and FOV 95 read in the tools' view and in the real one (terminal panel).
