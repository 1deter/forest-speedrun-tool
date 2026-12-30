# Next part of the 1.0 plan on v0.24.530, "tester-2", 2026-12-30, 11:46 to 12:25 UTC

Dev build of 1a96043bd (v0.24.530), test copy 2, slot 5, Steam closed, alone on the PC. Before each round's load the script read saves folder 0; the hand session's own check too. Saves folder the same as before at the end. Nothing sent out.
Registry copy before round 22: `C:/ForestCopies/t2-n1/registry-before.reg` (never imported).

| Round | Result |
|---|---|
| 22 `9` | PASS. 189 lines of 155 commands: all answered, none threw, 16 NOT DONE each with a reason |
| 22 `9p` | **not whole**: 9p-28 FAIL is the script's (its undo `killallenemies` is one of the 14 left out on purpose), mended, the step not played again. Table below |
| 7 `4` | PASS, 5 of 5. 4b: 48 ms (limit 50) |
| 99 `kinds` | lists right, holes right, no log crosswise; 4 FAIL lines are not of the buildings built (below). Raft: cannot be tested, see below |
| 30 `2` | 2a, 2e pass, **2b FAIL** as on 26 December ([3, 1, 0]); pictures right but for one icon |

`Finish frame: 47.8 ms (frame 53792: scripts 1.5, physics 38.6, drawing 7.9, waiting 0.0; ours 39.5: update 37.8, drawing 1.7 with the finish card 0.6); before it: 210 frame(s) in 1000.2 ms, 4.8 ms each (ours 0.3), the longest 8.9 ms (...); after it: 432 frame(s), the longest 6.9 ms (...); the card was prepared.`
`Finish memory: heap 330.5 of 379.5 MB, 1.0 MB asked for since the last collection; end the recording 1.4 ms 1 KB, header and performance 2.4 ms 80 KB, save 5.1 ms 370 KB, queue the upload 0.1 ms 0 KB, results 3.3 ms 6 KB, compare and log 0.2 ms 4 KB, the rest 1.0 ms 4 KB`

## Round 22: does DONE do what the name says (`commands-look.jpg`, rows 0 to 7)

- **What takes the ground away: `forcerenderingpath VERTEXLIT`** (ground, grass and trees not drawn, the game's own value still says drawn), until `forcerenderingpath USEPLAYERSETTINGS`. `terrainrender off` does it too, by its name.
- Seen: `terrainrender`, `allowpostprocessing off`, `allowsunshine off`, `lightingtimeofdayoverride night`, `cavelight on`, `spawnpickup` and `spawnitem 57`, `selectblueprint Fire` (its key pictures; the fire itself does not show), `cutgrass 20`, `killlocalplayer`, `killmefast`. By number: `timescale`, `setcurrentday`, `setstat`, `additem`, `removeitem`.
- Nothing in the picture, read by hand after: `spawnmutant armsy` (a male_creepy 8 m off, behind him), `spawnanimal deer` (14 m off), `fakehitplayer` (health 100 to 99).
- DONE, but nothing happens in single player: `capsulemode on` ("0 player_net": other players only). `togglefpsdisplay` sends its call only to an object `BlitDebug`; whether that is there was not read.
- **Not shown:** `forcerain heavy`: no rain in the picture after 45 s; by hand the weather went to GrowingClouds, dice 4, `Raining` still False after 22 s. `terrainpixelerror 200`: no difference seen. `cutdowntrees 50`: the game says 51 trees cut, none in view. `poison`: nothing seen, not read.
- `cancelallghosts` leaves the blueprint in the hand.

## Round 99, `kinds` (T-2648)

- Floor and roof with a hole, foundation, stairs, dock, log wall, coaster: same list lengths after 3 RESTARTs, 2 WATCHes, a Full load and the slot. Both holes open each time.
- **By eye no log lies crosswise after the Full load, nor after the slot** (`buildings-first-full-slot.jpg`; wall not in it, its numbers are the same).
- The FAIL lines (floor 32, 48, 24, 24; foundation 3, 0, 3, 3) count a weapon rack, a food holder and a drying rack of the save beside the plots. The floor's own parts are 6 each time, the foundation's 12. Script mended, not played again.
- **A raft with lists: the book has none.** `Ghost_Raft`, `Ghost_LargeRaft`, `Ghost_HouseBoat` and `Ghost_Ex_RaftOar` hold no RaftArchitect (`Ghost_Ex_Floor` does hold its FloorArchitect, read the same way); the large raft built and floating has none either. So round 99's raft line can never be played so.

## Found: a gun on a weapon rack gets one more copy with every Quick load

Rack of the save at (640, -714), flare gun on it. Guns drawn there: 1, then 2, 3, 4 after three Quick loads. In round 99: 2 after its first loads, 5 after three RESTARTs, 9 after two WATCHes; 1 again after a Full load or the slot.
He takes the gun once: the slot is empty (`_storedItemId` -1), the other three stay on the rack to be seen and can't be taken (a second Take did nothing; `rack-gun-left-and-raft.jpg`, left). Only a flare gun was tried.
Likely cause, by the code only: the load calls the slot's `OnDeserialized` again and nothing takes the old object away.

## Round 30, step 2 (T-1223)

Twinberry and marigold, watched from 179 m: each stands until taken; the marigold's flowers are gone after, the berry's bush stays, in the run as in the replay (`taken-things-run-replay.jpg`). **The marigold's leaf icon still stands in the replay after it was taken, not in the run.** 2b's line wants one found by its scene object at once; none was, two were "Not here yet".

## Left

- Round 22 `9p` once more with the mended undo; the four commands under "Not shown".
- Round 99 `kinds` once more with the mended script; its raft lines to be taken out.
- No plan session was begun (24, 25, 26 by hand): this session's size limit was reached.
