# Session AK. "tester-2", 2026-12-31, 17:18 to 17:40 UTC: the game test for version 542

Dev build of 7c0f0514a (it calls itself v0.24.541), test copy 2, slot 5 (list looked at: ANONYMOUS), reports, uploads and sends off, website address a local one, site token empty.
One start of the game, 18 pieces through `scripts/play-hands.py` (`tools/`), no crash, no step stopped. All printed: `output.txt`.
Brightness = mean green of the whole picture, 1920x1080, with the HUD in it.

## Verdict: T-2268 passes, version 542 can go out

| Step of T-2268.md | Result | Seen |
|---|---|---|
| 1 (decides) | PASS | 3w: inside run 8.0, replay 8.2; later run 7.6, replay 8.2 (before: 20 and 17 against 7 and 6). Surface pairs alike. Step 3: Cave 5 run 14.8, replay 11.6; Cave 2 at the wake-up 0.9 / 0.2; later 10.3 / 8.8. Cameras 0.0 m off, no warning |
| 2 (decides) | PASS | Paused on the surface, one jump to 10.0 s after the entry: the light was there after 5.9 s, `WorldPace.Silent` True in all 11 readings, then time scale 0. Two pictures 3 s apart: both 8.2, mean difference 0.2 of 255 |
| 3 | PASS | Back to the surface: day (70.1; 68.5 before the jump), the world stands after 1.8 s, two pictures 3 s apart 70.1 and 70.1 |
| 4 | PASS | Played over the entry, paused 2.3 s after `cave switch at 11.91 s` (the step says 1 s; the bridge was slower): 17.9 in four pictures over 13 s, game time did not move |
| 5 (decides) | PASS | From 2 s before the entry in ten 1 s steps, 1 s apart: at 8 s after it 8.2, the run there 8.0 and 7.6. The time ran on by itself between the steps |
| 6 (asked only) | brighter by 5 | Start state in Cave 5, WATCH from the surface, paused at 1.33 s: 19.7. At the run's own picture (1.926 s) 19.6 against 14.8, and it stays so: the light counts as there already. After 2 s of play 13.2. "On by 5 s" (6.33 s) has no fair pair: he dies at 4.36 s and the picture is red with it |

Steps 2 to 6 set the replay's clock over the bridge, not with the bar's keys.

**Start and loads: PASS.** A clean start, then 17 m away and back by RESTART (2.6 s), Quick load (2.6 s) and Full load (8.4 s): each 0.0 m from the spot. No error of the plugin's own in the log.
What Unity said, besides Steam's and FMOD's usual lines of a copy: `ArgumentOutOfRangeException` in `get_Item` as Cave 5 loaded (the known one), and with the Full load `NullReferenceException` in `cutSceneAxeSetup.OnDisable`
and "GameObjects can not be made active when they are being destroyed" (the first is in older notes too: T-2806.md, pc-2026-12-22m-tester2).

## The boulder, 830 m from the watcher (I-1307; the questions of I-1707.md at ac560e805)

1. **Live, when is it there?** In the first picture, 1.0 s after the `tp`, and in those at 2.6, 5 and 10 s.
2. **What is it?** Not a loose boulder: the rock body of a waterfall, `NaturePlaced_WaterFalls/Waterfall/Waterfall_cave`, at (405.83, 66.64, 170.93), 75 m off. Its renderer off = the boulder is gone (`boulder-live-on-off.jpg`).
   `LOD_GroupToggle` on `Waterfall` switches it (three levels, seen to 150, 300 and 400 m).
3. **In the replay?** Never there, neither (a) late nor a slow cell. Watcher on the surface, paused: at 3.7, 7.0 and 16.5 s the object is active, its renderer off, level 3 (= out of sight), next level 3.
   A full pass (`ShouldDoFullCycle`, taken up at once) three times: no change; the frame timer counted no spike in them. Played for 3.6 s there: no change.
   **Cause: `_mpCheckAllPlayers`.** With it on, `ThreadedRefresh` measures by `sceneTracker.GetClosestPlayerDistanceFromPos`, not by `PlayerLoc`, the place a replay lends (IL). Of the 22 toggles within 400 m of the runner,
   the three with the flag (all named `Waterfall`, 75, 104 and 395 m) stood at level 3 and the 19 without it at 0 to 2.
   Proof: the flag off on the one, in the paused replay: level 0 and the boulder in the picture within 0.2 s; on again: gone within 0.2 s (`boulder-run-flag-off-flag-on.jpg`). Put back to True.
   Not played: the 2 s and 15 s pictures with the watcher in Cave 5; it is missing from the surface already.
4. **The branch?** `touchBendingCollisionGS` on `Sapling1_High(Clone)001`, 2.8 m off, 5 s after the `tp`: `intialTouchForce` 283.6, `timer` 157.5, `touched` True. Over 10, so the teleport explains it.
   **But walked in from 7 m off, run and replay are not alike either** (`sapling-walked-run-replay.jpg`): the replay has the sapling's stem upright at the right, the run has not. Not settled: the same sapling had been
   thrown by this session's teleports minutes before, and its force was not read in the walk (more than 3 m off by height). To be asked again in a fresh game, walking only.

## Scripts

- `play-hands.py` ends with exit code 1 for the known line "the saved window size was 1920x1080" (the app's own copy of the registry) alone.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, all locks free, `game-copy.py off` run here.
Copy 2 holds both files of 7c0f0514a. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ak`. No picture of Settings > GENERAL was taken. No Windows Firewall question was seen in the pictures.
