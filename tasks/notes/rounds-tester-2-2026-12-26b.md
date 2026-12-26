# Rounds of the test plan, tester-2, 2026-12-26, seventh session

Dev build of 52120a08a (reads v0.24.516), game copy 2, slot 5, none with `--alone`. Every `look` picture was looked at, on the sheets, doubtful ones at full size.

- **45, 4 5: all right.** T-0875 confirmed. KEY REMAPS is step 2, not played here: see 49.
- **47, 1: all right.** T-0813, T-0895, T-0920, T-0969, T-1653 confirmed. Values' foot says ESC DONE, as decided (T-0912). T-0743 stays open (Inputs' mock and forest-ux not seen), T-1618 too (Next split's title not pictured; Speed and Inputs are whole).
- **48, 2: all right.** The sample at Decimals 0, 1, 2, 3: every time, delta and saved / lost has that many; the large time keeps two at least. T-0836, T-0849 confirmed.
- **49, 1 and 4: all right.** Step 4's log: `Replay labels: checkpoint labels drawn - 6 checkpoints, 5 in view; texts: '0.277  6.3 m/s' | '0.777  6.3 m/s' | '1.274  6.3 m/s' | '1.777  6.3 m/s' | '2.274  6.3 m/s' | '2.309  6.3 m/s'`; the labels are seen in both pictures.
- **49, 3: 6 FAIL (3a, 3b, 3d, 3g, 3j, 3l), all the same two small things, a steady measure:** BACK stands 4 px right of the mock's; the words of a page row drift left by up to 11 px (GENERAL), because the font's words are narrower than the mock's while the gaps are right (29 px). Heights are within 2 px. T-0880, T-0881, T-0883, T-0900 ask for heights, gaps and no line, and those are right; their 2560x1664 part is not in the round. A decision, not a second play, is needed: does the script measure too much, or is BACK to move 4 px.
- 49, 1f: on Edit HUD > Inputs DEFAULT KEYS ends 8 px right of the column's edge (1080p). Small, seen in passing.
- **50, 1: all right.** T-0892, T-0899, T-0934 confirmed.
- **18, 6: right in the pictures** (12 boxes hidden, the slabs back when off). T-1072 stays open: 6f, the lab, is by hand.
- **1, 5s: all right**, closes nothing alone.
- **33, whole again:** as last session; its mended lines pass now (1ga, 1e, 1pc, 2b, 2wc).
  - **1a, FAIL a second time (I-1564): the fire built and lit in the run lies without flames and smoke in the replay** (4 missing: Smoke, P_FireMain, P_FireMain_Horizontal ...), seen in the picture. A paused jump came right before it, as before; the two lit before the run burn after the same kind of jump.
  - 2cc: raw meat on a fire that is out reads Cooked 30 s on, as last time: the game's own doing, the line's expectation is doubtful.
  - 3c: `enableEffigy.lightBool` False after the replay, still not read before it: not known to be a fault.
- **31, whole:** first person far away, roof, water, cave, ESC right. T-1226 stays open (by hand).
  - 1b proves less than it says, script fault, not mended: in FREE CAM the camera stays at the last place, so two of its three pairs show another place than the run's picture.
  - 1a at 18.7 s: a small dark thing in the air in the run (a bird or leaf) is not in the replay. Seen in passing.
  - 1t not read: no stick within 40 m of the rounds' place.
  - 2a, FAIL: 1 of 17 plants and pickups round the cave door gone after ESC and the walk in and out. Played again, see below; the script now prints which.
- **34, whole: no FAIL.** T-2271 confirmed. T-2270, T-2311 have evidence, stay open: the lit animal was a turtle, which shows no flames in the run either.
  - 1, 1e: the bush in the replay stands upright round the camera (I-1565), so its flames are half hidden. At 5.9 s (1eb) the run has a tall flame above the bent bush, the replay a small one behind the leaves: not told apart from the known fault. T-2292 stays open.
- **35, whole: no FAIL.** T-1152, T-1171, T-1413 confirmed. T-1176, T-1150, T-1352, T-1342, T-1151 stay open: by-hand lines (male and vags did not come, the boss, a skinned deer); in 1d no blood could be made out on the ones seen.
  - 6 not read: noclip did not start. Played again, see below; the script now says the tool's reason.
- **45, 2:** all right; no raw name such as FIRE1 in KEY REMAPS. T-1007, T-1025 confirmed.
- **32, 1:** all right. With ReplayFarViews off the near trees of the far place are missing, as meant. T-2010's step 2 is `--alone`.
- **39, whole:** no FAIL. T-1367 confirmed. The shark, a bird at 23.2 s and the sled stand as in the run. T-1255 (no fish can be made out in the pictures), T-1258 (no goose came), T-1214 stay open.
  - **3e, doubtful: at 10.66 s, 0.4 s after `Ride ended glider`, the replay from behind still shows the glider's frame round the runner, his hands on it;** in first person neither the run nor the replay shows it. At 16.3 s it lies left of them in both. Not looked into.
  - 4r not read, script fault, mended: `_lastUpdateTime` belongs to RainCollector, not to its water source.
- **Birds, seen in passing: in 31 and 32 (15.8 / 16.0 s, 18.7 s) and 38 (10.7 s, 27.8 s) the run's picture has one or two dark birds near, the replay's has none.** RecordActors is on; round 39's birds were there. Not looked into.
- **40:** 1 and 2 not read: the test save does not stand in the endgame. 2z (sleep), 3 (death into Cave 2), 3b, 3w right, the camera 0.0 m off. Cave pictures of the run are darker than the replay's shortly after a teleport: the eye's getting used to the dark. T-1211, T-1215, T-2297 stay open.
  - 3r not read: after a revive at the spot the run's clock stands at 0 and waits for a new first move, so the walk to the finish ended no run. Script or meant so: to be decided; the step must move once after the revive.
- **37, 2 not read:** the church's blueprint was placed, nothing of it stood there afterwards. 1 and 2b by hand. Played again, see below.
- **38:** 1t right. Its FAILs are all loose things, no building part is missing:
  - 2bb: two sticks lying from a cut sapling (`Sapling5_Cut`) are not in the replay.
  - 2la: a flare gun that fell when the cabin broke (`FlareGunEmpty`, a weapon rack stands beside it) is not in the replay, both times.
  - 3a, rowed: one stick of the raft's 4 (`StickHeld` in `RaftBuilt`) is missing at 20.4 s, not at the other three moments; besides the known foam.
  - 4a, 4d not read (the script's own reading); in the pictures the count, the keys and the holder's mark are the same at both sizes.
- **31, 2 again, FAIL, script fault, mended:** the "gone" bush stands 41 m from the door, a new one came in: he stood some metres off the second time.
- **35, 6 again:** not read, no cannibal came this time.

## Second plays
- **31, 2: all right with the mended script.** T-2291 confirmed. (Its `PROBLEM git status changed` was the edit of these scripts while it ran.)
- **38, 2b, 2l, 3: the same FAILs a second time, the same things missing:** two sticks of a cut sapling; the fallen flare gun, both times; one stick of the raft at the `rowed` moment.
- **39, 4r:** his own rain's water and clock stand still while a dry run is watched (0.022, 15.533 before and after). T-2150 stays open:
  - 4rb: no rain can be made out in the replay's picture of the wet run, which is sunny; the round takes no picture of the run beside it, so not judged.
  - 4rc FAIL: after RESTART out of the wet replay 0.784 against 0.791, the clock 15.57 against 15.557. Perhaps only the seconds that passed after RESTART; not played again.
  - 4rd not read: the collector did not fill again within 90 s of his own rain after that. Not looked into.
- **37, 2 again not read:** nothing of the church stands, twice the same. The step needs another way to put it up, or to go on without it.
- **35, 6 again not read:** no cannibal came, played alone, twice; in the whole round they came, but noclip did not start. The reason is not known yet.

## Not played or left
Rounds 27 to 29 and every `--alone` step, as asked. Of the list: 40's steps 1 and 2 (need a save in the endgame), 40's 3r, 37's 2, 35's 6 and 31's 1t gave no result.

## State
Game 2 closed, its lock free, the copy given back (`game-copy.py off`). runner.txt lists the live site alone.
