# What sitting 5a had left, and sitting 5b. tester-2, 2027-01-01

Dev build of 231df7305 (calls itself v0.24.545), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, address a local site. One start. All printed: `output.txt`; pieces: `tools/`.
"Differ" = meshes, flames and lights that differ between the run's list and the replay's at the same moment.

## Sitting 5a

| Task | Result | Seen |
|---|---|---|
| T-2254, the log holder's card | PASS | Holder finished, three logs put in by the script. Card and key at 3 m and 2 m, at 1080 and 1440 lines: as large and in the same place in the replay (`cards.jpg`). Off at 12 m in the run |
| T-2152, the log cabin's repair | PASS | Cabin of before the run hit, a part off, repaired: 19 things changed at the hit and 19 at the repair, 0 differ at the three moments, no mesh missing in 26 looks through the repair (`cabin.jpg`) |
| T-2152, the raft's repair | PASS | Rowed 49 m, hit, repaired: 0 differ at four moments, no mesh missing in 26 looks (`raft.jpg`). The hit is the script's light one, 1 of 300 health |

**Why they had failed before (the script, not the plugin):**
- Holder and cabin stayed blueprints because `buildings.put` finishes what lies within 6 m of the WANTED place, and the blueprint lay elsewhere (the cabin 12 m off). `up()` in `tools/pre.py` asks `Craft_Structure` where it lies and finishes it there.
- The built log holder is an `ItemHolder`, not a `LogHolder`; its logs are `Items` and `ItemsRender`.
- The raft's health stayed at 299 because round 38 calls `RespawnBuilding`, which gives the health back only for a multiplayer client (IL). The game's own `Repair()` sets the health, then calls it.

## Sitting 5b

| Task | Result | Seen |
|---|---|---|
| T-1580, T-1585, gates | PASS for the gates | A two-leaf gate of before the run, shut, opened, shut: 22 log places change each time, 0 differ, the slanting logs go with their leaf (`gates.jpg`). A two-leaf gate built in the run, shut once: 0 differ. A one-leaf gate right beside the old one, turned by itself: its logs are the run's too |
| T-1585, the stick | PASS | A blueprint placed in the run with pieces put in: 0 differ, no black stick in the picture |
| T-1580, a cannibal in a spike trap | NOT PLAYED | `tools/15.py` is written for it, never tried |
| T-1582 | PASS | The gate left shut: at 0 s every log as the run found it (open), after ESC as it was left. A weapon rack left with an axe on it: empty at 0 s and at its moment before, full after, after ESC as it was left |
| T-1213, log holder | PASS | Two logs taken by the game's Take button, pressed over the bridge, 4 to 2: 0 differ (`holder-wall.jpg`) |
| T-1213, a wall filled log by log | PASS | 0, 1, 2, 3 solid logs in the run and in the replay, 0 differ |
| T-1213, a noose sprung | PASS by eye | From 12 m, set and sprung: alike (`noose.jpg`). The list says its ropes are metres off; they are skinned meshes, whose place in the list is the middle of a box whose size differs between run and replay, so the list does not decide it |

Two `FAIL` lines in `output.txt` besides the noose's (pieces 9 and 11) are the game's lock pictures at a gate (`BillBoardDoorLock...`), which a replay draws apart from the building; no log is among them.
**A gate is built OPEN.** Round 36's step 2 and this page turn it "open" first, which moves nothing. In piece 11 the gate therefore never moved; piece 16 shuts it first and stands for T-1580 and T-1582.
Two leaves: the placed blueprint's `_p2` moved out to 9 logs before it is finished (`gate()` in `tools/9.py`); from 8 logs on the game makes two.
Sprung and filled by the game's own calls, not by hand: the noose, the gates, the wall's logs.

## Left

- T-1580: the spike trap with a cannibal (`tools/15.py`).
- Sitting 5c, all of it: `tools/13.py` (a building of the save broken, the save loaded through the title) and `tools/14.py` (sled and raft moved, then broken) are written, NEVER PLAYED. T-1588's 4, 22 (`step("33_fires_food","1p")`) and 14 have no piece.
- Start as `tools/do.sh <piece>`, which puts `tools/pre.py` before it.

## The log

No error of the plugin's own. Exceptions of the game, each named by the plugin: `WallDefensiveGateArchitect.InitAdditionTrigger` as the script takes a gate into the hands; once `FoundationArchitect.CreateStructure` and once `BuildingHealthChunk.Start`, both while a start state was being put back around the cabin. Not looked into; the cabin's replay was right afterwards.

## The PC afterwards

Both games closed by the script, locks free, Steam not restarted. Saves put back from `C:\ForestCopies\keep-tester2-0101-5bc` (0 of 48 files had changed), kept. Window size read: 2560x1664. Copy 2 holds both Dev files of 231df7305.
A second start was my mistake (a fallback in my own command started the script again when it ended with FAIL lines): it stood at the slot list, was answered `no`, nothing was loaded.
The round's `PROBLEM` line about 1920x1080 is the known one.
