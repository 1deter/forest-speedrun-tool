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
