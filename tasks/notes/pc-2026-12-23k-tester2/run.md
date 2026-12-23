# PC tester-2, 2026-12-23: pieces off broken buildings (T-1588 steps 17 to 20), a5228022c (Dev)

Copy 2, slot 5, 1920x1080, no other game, `alone` lock held. `RecordActors = true`, uploads off. New recordings only. The task file is not touched: evidence is still to be recorded from here.

**Verdict: 17, 19, 20 PASS. 18 PASS for the pieces, its second half (broken again after a load) NOT TESTED. One fault beside them: a lit fire that breaks leaves its flames and light in the replay. NOT TESTED: I-0666, 8 by eye, 11, 16, 4 beside a raft and houseboat, 14.** Stopped by the session's context cap.

## Fault: flames stay when a lit fire breaks (`flames-stay.jpg`, 0.3 to 6.9 s after the break)
Fire, FireRockPit and FireStand, lit over the bridge, burnt 3 to 5 s, then broken. In the run flames, smoke and light are gone at the first look 1.2 s or more after the break. In the replay they burn on in the air where the fire was, as long as I looked: 8 s (Fire, pit), 6.9 s (stand).
- For a moment at the break (seen at 0.3 to 0.4 s, gone at 1.1 s) the flames are there twice: their own and a copy on a piece.
- With `ReplayBuildingScene = false` the same recording does the same, so it is not the new way of drawing buildings. Whether v0.24.498 does it with its own recordings: not tried.
- The flames are the `FlamesAll` of the `Fire2` row (`PartTable`, `Gone(...)`). From the code, not proved: that row ends only when it is burnt down, and a break is not that.
- Lit and broken in one moment (stand B, `s17.py`): no light left at the looks from about 1.3 s on. Flames there were not looked at while playing.

## Step 17, fire stand (`fire-stand.jpg`, left run, right replay): PASS
Lit, burnt 5 s, broken; and lit and broken in the next frame. Every flying piece with a mesh has a piece of the run of the same mesh, vertices, size and materials within 0.25 m. Nothing large in view. The same after a second pass over all looks.

## Step 18: PASS for the pieces
Looks 0.02 to 3 s after the break, each `ForestOverlay_Part` of the replay against the run's list (counts are pieces times looks):

| | pieces looked at | without their like in the run |
|---|---|---|
| Fire, FireRockPit, SkullLight, FireStand (one run) | 350 | none; 4 lights left behind (the fault) |
| LogHolder with two logs | 108 | 0 |
| Shelter hit twice first | 137 | 0 |
| LogCabin | 980 | 0 |
| Bed (two hits first) | 156 | 0 |
| FireStand again | 221 | 0; 2 lights left behind |

- Materials the same in all of them, the fires' too.
- In the first look the layer differs (31 for 21 or 0): the replay is a few ms further than the list. Not a fault.
- For up to about 0.3 s after the break the replay has each piece twice, from the building recorder and as a flying piece, 0.03 m apart or less. Not seen by eye.
- Not in the replay, as before: the dust and splinters of the break.
- NOT TESTED: one broken after the save was loaded; I-0666. In all of these the watcher's own building was already gone, so a piece copied from a building that still stands was never drawn.

## Step 19, longest frame as a cabin breaks: PASS
Six cabins in one run, `_recordBuildings` switched live, a new cabin each time:

| recorder | longest frame |
|---|---|
| on | 28, 30, 35 ms (mean 31) |
| off | 31, 30, 29 ms (mean 30) |

Second longest 10, 11, 9 ms on, 11 ms or under 8 off. Idle before it: 10 ms or less. Readings: 0.073 ms each, worst 0.319, none over 0.5.

## Step 20: PASS (`traps.jpg`)
- Deadfall: all three sticks 0.00 m off in every one of 9 looks, 8 of them from 0.02 s after it was sprung to 3 s. Whether one of those looks fell in the middle of the fall was not checked.
- Spike trap: nothing differs but the game's danger sign.
- Noose: ropes and noose 0.2 to 2.4 m off in the list, where a skinned mesh gives the middle of its box; in the pictures they hang the same. As in the reports before.
- Sled: seat 0.12 to 0.19 m off, as before (0.14 to 0.19), not better.
- Size table of the run file: not read.

## Also seen
- A Unity exception once, as a run ended after the stand broke: `ArgumentNullException ... Dictionary<Mesh, Vector3[]>.ContainsKey`. No such dictionary in our source; which code it is was not looked into.
- In paused looks right after a jump the fire's flames are missing; played, they are there with smoke and light.

## Tools here
`g.py` holds the checkout's path (`epic-taussig-e0e295`): change it. In a new checkout first `python -c "import sys;sys.path.insert(0,'scripts');import e2e;e2e.ensure_cli()"`. `br.py`: a plot for each alias, piece by piece comparison. `look.py`: plays the replay and lists what is drawn. `s17.py`, `s18.py a`, `s18b.py`, `s19.py` are the runs above, 1.5 to 4 minutes each. The test spot is removed when a script ends, so look at a replay inside the script. A picture costs about 1 s of run time: none in fast looks.

## End
Game closed, copy 2 off, all locks free. Config and saves equal the copies made at the start (`C:\ForestCopies\saves-backup-t49-start`), uploads off, speedrun.com key and site token empty.

## Next session
Step 18 after a load together with I-0666: fire, pit and skull lamp built and saved in slot 5 (how to save over the bridge is still to be found: docs/game-notes.md *Saving*), a run that breaks them, the save loaded, then WATCH with `ReplayBuildingScene` on and off. Then 8 by eye, 11, 16, 4 on water (no other game), 14.
