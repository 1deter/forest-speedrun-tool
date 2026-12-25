# Rounds of the test plan, tester-2, 2026-12-25, fifth session

Dev build of 10a958dbf (reads v0.24.514), game copy 2, slot 5, none with `--alone`. Every picture of a `look` line was looked at.

- **19, 1h 6: all right.** Zone editor and freecam without the HUD, and it comes back; the run's line lies just over the ground, also where he crouched. T-1149 stays open: 6d (stairs, a rope, water) is by hand.
- **20, whole:** all right but these.
  - **1v, 1x, 1y, 1z, 1-28, the tool: at 1024x768 the command line's key hints are 10.7 px, under the 11 px limit.** At 1920x1080 and 2560x1440 right. In the inbox.
  - The pictures beside the mock: place, rows and words right; the mock draws a thin box round each key (TAB, ENTER), the page bold words. In the inbox, for a decision.
  - 1dg not read, script fault: Edit HUD's Clock choice is not offered any more (`ClockOnItsOwnOffered` false). Mended: the step uses Decimals.
  - T-1441, T-1442 stay open: steps with `--alone`.
- **21, 1c: all right**, no pictures. T-2192 needs the steps played earlier and `--alone`.
- **25, 2: all right.** T-1354 stays open: a real pouch over a save and a load is by hand.
- **20, 1d again: all right** with the mended step. T-1441 stays open: the 1024x768 hints and `--alone`.
- **36, first play: says nothing, script fault.** The run of each step was over before the first building came: the spots' end box (x 638, 60 m wide) reached the plot at (636, -711), so every list was taken after the finish (its time 0.0) and the replay rightly holds none of it. The runs began at 1.5 s and ended at 1.9 s. Rounds 33, 37, 38, 39 use plots near it too. Mended in `side_by_side.film`: its spots end in a box 6 m wide.
- **36, second play (2ac538cbc), all steps:** what the run built is in the replay as in the run, before and after its moment, also while all still stands. Confirmed T-0972, T-0980, T-1581. The FAIL lines hold no building of the run:
  - loose leaves, sticks, birds, a feather: the game's own, script fault, mended (`buildings.LIVES`).
  - **The tool (I-1561): an old armour mannequin 10 m away keeps its far look** (1c, 1sc, 2b, 3e: 35 parts missing, one too much).
  - A bird that landed on the runner's hand is not in the replay: known (I-0370).
  - LogCabin (1a, 1sa, 4a, 5a) was a script fault: a cabin can't be aimed, it lands 14 m off. Mended: LeafShelter. **Play `36 --only 1 1s 2 4 5` again**; it was stopped before it began, for tester-1's `alone` lock.
  - Open: T-1582 and T-1580, T-1585 (the old gate did not turn, `ToggleDoorStatusAction` changed nothing: by hand), T-1552, T-1584, T-1587 (the second thing on each rack changed nothing in the run), T-1520, T-1551 (4, 5 not read).
  - The pictures of steps 1, 1s, 2 and 5 share names (run-WallDoorway ...), so a later step's run picture lies beside an earlier step's replay. Not mended.
- **38, whole (2ac538cbc):** 1 right: cross and wall lean as in the run. 2l: the cabin's logs right; FAIL only for a flare gun on the ground, no building.
  - 3a: the raft is right in every picture. The read counts the runner's own body on it, script fault, not mended; **the tool (I-1562): the foam round the raft is missing.** One key picture (`BillBoardSteer`) too, not looked into.
  - 4a, 4c: **no count and no card in any picture, the run's neither**, so the pairs show nothing about T-2254: it stays open though the script says "closes". The cabin is why for the blueprint (it lands 14 m off); the holder's card needs him nearer or turned to it.
  - Not read, script faults, not mended: 1ta (the deadfall trap not sprung), 2a (`FoundationChunkTier` has no `Collapse`), 2ba and 4 (LogCabin; use LeafShelter as in 36).
  - No task closed: T-1589, T-1213, T-1624, T-1891, T-2152, T-1214, T-2293, T-2294 each need a step that was not read or failed.
- **To look into (I-1563): the shadows.** Run and replay are alike at 3.8 s; from about 15 s the replay's tree shadows lie elsewhere (38-wall-shadows.jpg, right half). Not known whether a play without a jump does it too.

## Still to play
`36 --only 1 1s 2 4 5`, then whole: `33`, `30`, `31`, `34`, `35`, `39`, `40`, `37`, `32`. Mend first: LogCabin in rounds 37 and 38. After that `38 --only 1t 2 2b 4`. From the session before: `45 --only 4 5`, `47 --only 1`, `48 --only 2`, `49 --only 1 4`.

## State
Stopped at the session's size limit (250k). Game 2 closed, its lock free, the copy given back (`game-copy.py off`). A round stopped half-way (the first play of 38, for tester-1's lock) left backups of Slot 5; compared, the same, removed.
