# PC tester-2, 2026-12-22 from 14:28 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zk-tester2`.

| What | Commit | Result |
|---|---|---|
| PR 145 packed replays | 9b5b2790 as merged: e4d8e704 plus the bar line (old runs), 2521082b (frame times, upload), a88d7165 (the rest) | PASS |
| PR 144, the WATCH parts | a88d7165 | PASS |
| Combined check | recorded and uploaded on 2521082b, watched on 2521082b and a88d7165 | PASS, rain not seen by eye |
| e2e smoke | a88d7165 | PASS, 2/2 |
| PR 147, part B | | not started |

## Handover (stopped at the session's context cap)
1. **PR 147 at 73ba00fe**: the thin rules and the new finish screen, as in item 4 of the previous handover. Its build is not made. The old screen, for the comparison: `t28 flat` has no checkpoints and shows a splits table, BEST POSSIBLE TIME and ATTEMPTS.
2. **Part B**: item 5 there.
3. Rain on screen (below).

State: game closed, lock game-2 free, config, spots and runs put back, local site stopped, `runner.txt` unchanged (same checksum), Slot 4 the same as `C:\ForestCopies\saves-backup-t34-start`. The copy has a88d7165 in it.
My runs: `C:\ForestCopies\t34\made-runs\runs-after`. Tools `C:\ForestCopies\t34\tools` name this checkout (ecstatic-knuth-66a136); `t34\ren.py` shows what to rename. Probe number 611.
Local site: build `site/ForestSite` to `t34\site\bin`, start it **from `site/ForestSite`** with `FOREST_DATA=t34\site\data`, port 5086.
Uploading without touching `runner.txt`: `set ..[upload]._keptFailed true` before the first send, then `_tokenSite.Value http://test` before the restart.

## PR 145
- **Old runs**: 32 `.run` files; the 12 of at least 8 KB were packed before my first look, under a second into the pause menu. All 12 unpack to the same bytes (1,115 KB to 83 KB). The other 20 are under 8 KB or their spot was not opened, and stay text by design. A packed file gets a new file date.
- **Read times**, text: 7, 22, 112, 6, 1 ms on five spots. Not measured packed.
- **Finish**: the finish frame took 45, 112 and 134 ms at the end of three runs of 31 to 35 s, a teleport into the finish box included, and under 25 ms after a 14 s run. Not compared with a build without packing.
- **Frame times**, 12 s windows: 4.60 and 4.68 ms a frame while packing or just after, 4.71 and 4.24 ms once done.
- **First-move wait**: one run still in the queue about 6 s in, `timeScale` 0, no frame of 25 ms or more. So it goes slowly there.
- **Pin and WATCH** of a packed run from TIMES, after a restart: both work (`pr145-pin-watch-hold.jpg`).
- **Game closed right after a finish**: the run is there as text (208 KB). Not loaded again after.
- **Upload**: "sent packed, 231 KB as 19 KB". The site's text has the same lines as the local file, 3272 of 3272.
- Not done: deleting a run.

## PR 144
- Views off, WATCH from TIMES: plays, bar and key row there.
- Timing off, ONLINE > WATCH: plays; SPLITS and ACTIONS grey (`pr144-online-timing-off.jpg`). Not clicked, so the reason was not seen. ACTIONS was grey with Timing on as well.

## Combined check
A 31 s run: lighter, a thrown bomb, axe, three cannibals, a kill, a deer, heavy rain, bodies from earlier runs on the ground. Saved, uploaded, game restarted, fetched with ONLINE > WATCH, compared at nine times (`combined-live.jpg`, `combined-online-watch.jpg`; in the second the first three pictures are extra).
- Same as live: lighter and flame, the bomb in the hand and in the air, its blast in the action line, the axe, the cannibal, the body on the ground.
- Sounds: 53 recorded, 7 played in the stretch I let run. Counted from the log, not listened to.
- **Rain**: the run holds `Raining|Heavy`, and in WATCH of a local run the game's weather went to Heavy. Rain is not visible in my live shots either, so by eye it is not checked.
- Not in the replay, both already in `docs/replay-coverage.md`: birds, and the runner's clothes (live had a sleeve, the replay a bare arm).
- Log: `encounterFeedingGoFake` bodies are "not shown: the game has no such body here". I did not look into what they are.
