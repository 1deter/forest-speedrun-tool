# Session AQ, part 2. "tester-2", 2026-12-31: part of version 544's test (T-2853, T-2851)

Dev build of 2421b3f3e (it calls itself v0.24.543), test copy 2, slot 5 (list looked at: ANONYMOUS), website address a local one, site token empty.
One start, 17 pieces (`tools/`), no crash, no error or warning of the plugin's own in any piece. All printed: `output.txt`. Piece 6 broke once on a command line too long for Windows, its second try is the one that counts.
The opening is the game's own `Open_Perform`, taking is `press Take` / `hold Take`, ESC is the plugin's own way out of a replay, not the key.

## T-2853: steps 1 to 3 (decide) PASS

Run `e2e-tap-r1`: opens the pink suitcase, takes the red cloth, then the chocolate bar on top. His bag was full of bars, so the game dropped that one beside the suitcase, in the run and in the replay (`run-r1.jpg`).

| Step | Result | Seen |
|---|---|---|
| 1, the cloth | PASS | Watcher 1.3 km off: there when opened, gone when taken, there again after a jump back, shut before the opening; the same played through (`replay-r1-from-afar.jpg`) |
| 2, the thing on top | PASS | The bar is drawn from the opening on, at the run's place and in its size, gone from the suitcase as he takes it; no second one, no round picture left over. Then the dropped bar lies where the run's lay. A bar that goes into the bag for good was not played |
| 3, ESC, own suitcase shut | PASS | Shut again; opened by hand it holds the cloth and its own thing, a small bottle (the watcher's differs from the run's by chance, so any mix would show) |
| 3, own open, nothing taken | PASS | Before the opening the replay shows it shut, then cloth and bar, never the bottle. ESC at the moment before the opening, at the one after the taking, and after a replay begun after the taking and jumped back: open, cloth and bottle there, each time (`own-suitcase-after-esc.jpg`) |
| 3, own open, cloth taken by the watcher | PASS | The replay shows the cloth until the runner takes it, one small thing and not two, nothing before the opening. After ESC open, without the cloth, the bottle there |
| 3, the read | done | `SuitCaseSpawnPos/ChocolateBar1(Clone)`: `MeshFilter, MeshRenderer, CoopAutoAttach, BoltEntity`; children `BillBoardPickUp`, `BillBoardSheen` (each `SheenBillboard, MeshRenderer, MeshFilter`) and `trigger` (`MeshFilter, SphereCollider, PickUp, Rigidbody`). So the body sits on `trigger`, which draws nothing, and the mesh is on the thing itself: built as the note guessed |
| 4 | not played | does not decide |

**Seen once, not again:** the first jump to the opening, 1.5 s after it, from a watcher 670 m off beside his own opened suitcase, drew the pink one still SHUT (`12-replay-open`, last picture of `zone-outside-the-list.jpg`). Three more first jumps to that moment had it open at the first picture (1.4 to 1.5 s), one of them the same calls again after a fresh load, but without the clothes taken and the suitcase pushed. No line in the log. Not explained.

## T-2851: steps 1 and 2 (decide) PASS, but the mend had nothing to do in what was played

Zone: `PickUps/Greeble_SuitcaseClothing (6)` at (423, 51, 791), `Data.GZMid` 0, seed 50507, one place, a brown suitcase of clothes.

| Step | Result | Seen |
|---|---|---|
| 1, far off | PASS, twice | Opened, nothing taken: mark 1. Opened, clothes taken: mark 2. Watcher 680 m off, WATCH of a run that goes past it (`e2e-tap-r2`) to its end, ESC, 5 s: seed, mark, `Destroyed` alike. Gone there: open, with the clothes / without them, as left |
| 2, by the watcher | PASS | He 9 m from it (5 m from its old place, he had pushed it 4 m), clothes taken, the run 670 m off: after ESC lid, inside, place and turn, mark all alike to the last digit read |

- **Did the mend have anything to do? Not seen.** The marks were the same during the replay, past the zone and at its end, as before it. No older build was played beside it. So this shows that nothing is broken, not that the fault was there.
- The line counts more than the list: `7 of 1955 plant zone(s) put back as they were` (11 and 9 in the others).
- In the replay the watcher's opened suitcase stands open though the run passed it shut. The run did not touch it; whether that is meant was not looked up.
- The clothes were held four times (`hold Take`), each put other clothes on him; after the last the suitcase's own inside was off and a garment lay on it, probably the one he had worn. It was still there after ESC in step 2 (`14-own`). After the trip far off the suitcase stands at its first place again and the last picture (`14-back`) looks there, 4 m from where the garment lay: whether that one stayed was not looked at.

**3, the reads.** 1,839 zones, 273 with number 0, 17 without `Data`. **269 with number 0 are not below `Pooling`, none of them switched off.** By name: 53 `PondGreeble`, 33 `beachhouse_one`, 26 `Cave_SH_Streaming`, 21 `Greeble_mutantEncounter`, 16 `Greeble_SuitcaseClothing`, 14 `Greeble_UnderLake`, 12 `GreebleZone_TopStash`, 10 `Greeble_SuitcaseReal_Caves`, 10 `Greeble_SuitcaseClothing_Caves`, 9 `Greeble_HorseTail` and smaller ones. Most in the scene `ForestMain_v08`; `Greeble_UnderLake`, `Greeble_HorseTail`, `Greeble_FireWeed` in `MainSceneGreebles`, two in `MainSceneWorldStorySpots`.
**Are they the same objects after a replay that goes into a cave, watched from the surface? No: 40 of 269 are new ones** (269 before and after). So the note's "left" case does happen. The places of the first eight are in `output.txt`; whether their marks were lost was not read.
In that replay the log says `a save during or right after a replay, 4 plant zone(s) written as they were before it`; no save was made by hand.

**4, readings, not compared with an older build.** Longest frame of `Replay start:`: 267, 331, 332 ms on `e2e-tap-r1` from fresh loads, 267 ms on `e2e-tap-r2`, 121 ms on `e2e-tap-r3`. The "2 ms longer" question is open.

## Left

T-2853.md 4 (flare case, a run that takes nothing); T-2851.md 4 against the build before; the rest of version 544's list.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, `game-copy.py off` run here, all locks free. Copy 2 holds both files of 2421b3f3e. The saves' backup of both parts: `C:\ForestCopies\keep-tester2-1231-aq`.
The round's line "saved window size was 1920x1080 before this round" came again. No picture of Settings > GENERAL was taken.
