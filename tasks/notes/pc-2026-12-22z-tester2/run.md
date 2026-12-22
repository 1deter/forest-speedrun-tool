# PC tester-2, 2026-12-22 from 09:07 UTC

Game copy 2, Slot 4, bridge and probe only. Follows `pc-2026-12-22y-tester2`.

## PR 119 at 765a07b4
- **Step 3, surface (t16 surf), RESPAWN, WATCH as a TIMES row calls it, god mode on: FAIL, one long frame.** Two runs: 1 of 421 and 1 of 1179 replay frames had live enemies drawn, 3 and 5 of them (c1dbc961: 719 of 1799). It is the frame about 0.2 s after the replay's start, on screen for about 0.04 s in the first run and 0.15 s in the second, while `EnemyKeeper.Restoring` is true. `surf-flash-765a07b4.jpg`: left that frame, right the next one. Both read and drawn after `WaitForEndOfFrame`.
  - Those enemies are the `*_BASE` objects the restore has just made. In that frame they are not under any object in `activeCannibals` / `activeBabies`; a probe that reads only the lists misses them. One frame later they are hidden. So neither the lists nor `RebuiltMembers` seem to have them when `BeforeDraw` runs in that frame (read from the code, not proved).
  - After the replay: same 8 objects, 0.00 m moved between the middle and the end, "8 live enemies switched back on".
- **The creepy after a STAY DEAD replay: PASS, it is the creepy's own rest.** Fresh game, no replay at all, three plain STAY DEAD restarts watched 30 s each: 0.05, 0.00, 0.00 m, then 0.00 m throughout. In another fresh game it walked 12, 6 and 10 m in the plain 30 s; after the replay that followed it walked 5.9 and 11.2 m, then stood. So it stands or walks by itself, with and without a replay.
- **Step 2** (cave, RESPAWN, 15 s apart from the captured places first): PASS. 0 of 1972 frames; the same 11 objects; the creepy was 6.58 m away before, 0.30 m from the plain place after, worst 0.41 m.
- **Step 4** (a run that leaves the cave to the surface and comes back, `h4.run`): PASS. 0 of 2505 frames, no exception, 16 switched back on, same objects, they move again.
- **Step 5, restart in the replay: PASS** (0 of 477 frames, same 16 objects, moving, replay closed). **Quick load in the replay: PASS** (0 of 471 frames until the load; enemies back at once; log "a state was restored during the replay - its enemies and breaks stop"). The replay camera itself plays on.
- **Step 7: PASS** (nothing held, enemies walk). **Step 8: PASS** (a run without recorded enemies: held 0 frames, live ones shown and walking).
- **Runner hit, god mode off:** not hit in two cave and two surface replays (health 100 in every frame, 8 to 9 s each). Weak test: nobody was seen attacking.
- **Sounds: hidden enemies are HEARD BY FMOD while the restore places them.** Enemy sound events playing in the replay: cave for the first 1.1 s (creepy steps, sleeping breath, baby hits), surface for the first 4.7 s (steps, breath, creepy limbs and a voice, nearest 17 m). After the freeze only the end of some, and about 21 `armsy_foot_shuffle` instances that never stop, also outside a replay. Playing is what was read; how loud was not measured.
- The surface frame showed again in both god-mode-off runs (1 of 947, 1 of 934; now 4 of 4 runs).
- The one frame with fewer renderers about 1 s after the end also comes in step 8, where nothing is hidden, at a screenshot: not from this PR.
- **Poses:** `fall-765a07b4.jpg`, a killed male before a fixed camera, live above WATCH: same poses standing and walking up, the far ones too. Lying, the copy has the animation's pose and goes at the end, as before.
  The boss (`boss-765a07b4.jpg`, WATCH only, the run recorded for 9fe335e2, live Megan in her cutscene in front): copy built in 6 ms, walks, rears up and strikes at the six times; not compared with a live fight again.
