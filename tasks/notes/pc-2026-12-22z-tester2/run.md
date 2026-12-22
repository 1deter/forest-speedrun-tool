# PC tester-2, 2026-12-22 from 09:07 UTC: results and the handover

Game copy 2, Slot 4, bridge and probe only. Follows `pc-2026-12-22y-tester2`. Stopped at the session's context cap.

## Unfinished queue, in this order
1. **PR 119 at 1a02f6b7:** only the open question below (hops of the copies). Everything else asked for this head is done.
2. **PR 129 at adc5551c, NOT CHECKED:** Views > REPLAY, FIRST PERSON shows the whole hand and lighter, not cut at the left edge (the forearm may run out). Hand solid at opacity 50 is meant. My pictures were void: the deploy was cut off (never pipe `deploy.ps1` into `Select-Object -First`), so they showed PR 119's build. `prev.py` makes `out/prev.jpg`. Commit a picture either way, then `e2e.py --smoke`.
3. **PR 131 at a47cee25 (rebreather), NOT RUN:** `reb131.py A`, then B, C, D (written, never run; god mode is off in A and B so the air falls). The coordinator's four cases:
   - A: spot saved in the water with it on, five Quick loads while it is on. At 0.5 and 3 s: model on, UseRebreather and RebreatherIsEquipped True, AmountOf(143, false) as at the capture, its air falls under water. Note CurrentRebreatherAir and CurrentLungAir at the capture and 0.5 s after. Log: "worn, its effect given again: item 143".
   - B: same spot, taken off first: back on with UseRebreather True.
   - C: warm suit (299) worn at the capture, five Quick loads with it on: armour and warmth the same each time, not adding up. The stat names in the script (`Armor`, `ColdArmor`, `Warmsuit`..) are guesses: check them with `fields` first.
   - D: land spot saved without it, worn, Quick load: off, slot empty, UseRebreather False, amount as captured; once with a LIT lighter at the capture: still lit. The script's `LightLighter` message is a guess too.
   - Then the full e2e.
4. **T-1139:** which flag still reads loading about 1 s after a slot is playable with the loading screen up (GameLoading.Now, LevelLoadingOperation, Scene.FinishGameLoad); restart a spot at that moment, three times. The probe class `Ld` logs all of it per frame (`RD<n>Ld On <tag>` / `Note` / `Off`, `out/ld.txt`); it compiled, never run. Load the probe at the title.
5. **T-1140:** does opening the inventory write `_equipmentSlotsPrevious` with what the hands held?
6. The skinny test, T-1055, T-1048, T-1017: steps in `pc-2026-12-22x-tester2/run.md`, items 2 to 5.

## State left
- Game closed, lock game-2 free, the copy's config file put back from the backup of the start, uploads off, my spots and start states out, my savestate deleted; my runs are still in the copy's `runs`. The copy has 1a02f6b7's Dev build. Saves backup: `C:\ForestCopies\saves-backup-t23-start`.
- Checkout goofy-bell-488976 is bound to the copy (`.forest-root`). Another one: `game-copy.py off` there, then `use C:\ForestCopies\2 --slot 4`.
- Tools: `C:\ForestCopies\t23\tools`, probe `t23\rprobe\R.cs`, last number 160. Copy the folder and change the paths (`mcp.py`, `ldr.py`, `push.sh`). `setup.py on` with the game closed.

## PR 119 at 1a02f6b7
- **Surface flash: PASS.** Four replays in a row (`surf4.py`): 0 of 543, 624, 580 and 603 frames, read after `WaitForEndOfFrame`. The new enemies outside the game's lists were there again (5 reads in each replay), now not drawn.
- **Back after it: PASS.** The same 5 objects, all shown, "5 live enemies switched back on", at the same five distances from the player after every replay (43, 29, 20, 25, 17 m) and 0.00 m moved through the end. Not compared with a plain restart: the names change and my plain list held other enemies.
- **How the copies move (two recorded runs of 27 and 21 s with woken enemies, live and copy tracks compared):**
  - No sliding: copy moving over 0.3 m/s while the live one stands in 0 to 4 of 412 to 532 looks per enemy. Turns: 0 to 10 ms late, 7 degrees or less off in 99 %. Same animation 99 %. Middle distance 0.1 to 11 cm.
  - **OPEN, hops:** a running copy at times hops back or on, mostly 0.4 to 1.2 m, where the live one runs smoothly. The live game had a slow frame of about 26 ms once a second, and the ones looked at sit on it: the keys written there carry a wrong speed (creepy, second run: key at 4.038 s says 8 m/s, live about 13). In the first run, where my screenshots made long frames, the creepy's copy went 1.3 m back, 2.3 m on, 1.3 m back within 0.1 s (4.85 to 4.93 s) and a key says 45 m/s. Some of the copy's steps are slow frames of the playback instead. Whether 765a07b4 did the same was NOT compared, nor what makes the frame once a second (my probe may).
  - Leaps: the live steps over 36 cm I saw were at slow frames, not leaps: that rule is NOT CHECKED. `fight-1a02f6b7.jpg`: live above WATCH; the live times are up to a frame or more early, so use it for the look only.
- **No boss line: PASS.** The surface run's file has none; the log has only the two start-up lines that name the boss reader.
- **e2e --smoke: PASS, 2 of 2** (slot, config and git unchanged). The full suite passed on 765a07b4: 7 of 7.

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
