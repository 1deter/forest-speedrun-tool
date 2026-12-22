# PC tester-2, 2026-12-22 05:54-06:06 UTC: PR 119 at 7d0d739f, items 1a, part of 1b, part of 1e

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22r-tester2`. No plugin code changed. Stopped early: the 250k context cap.
The bare head was tested, main not merged in: `src/Modules/PracticeModule.cs` conflicts near line 712 (PR 119's `ReplayEnemies.StateRestored()` line beside main's T-1068 text).

## 1a, the kinds against their copies: PASS (`looks.txt`, `looks14.jpg`)
14 enemies, time frozen, live beside copy, paired by the PR's own renderer names.
- Skin, hair, props, weapons, mask, scale and blend shapes match; pale tint on the copy; no hit box shown.
- All 14 have an animator, in the live one's state. Bones: cannibals 0.0 cm, baby 0.2, virginia 0.5, armsy 1.7 worst. Cowman's bones have other names: judged by the picture only.
- Left over, harmless: the grass displacement trail is stripped; virginia's copy has the near mesh, the live one its far one.
- Not on the copy: the fireman's flame (known), fresh blood on a painted leader's arms.
- NOT CHECKED: burnt skin, a far cannibal model.

## 1b, record and WATCH: the movement PASSES, the panel is NOT STARTED
A 28.8 s run at the meadow with five enemies (leader, pale, skinny female, painted female, armsy), woken by the probe; three charged and hit. 5 actors, 4102 keys, 353 KB (the same spot asleep: 1996 keys, 254 KB).
- WATCH: `5 copy(ies) for 5 recorded actor(s) of 3 kind(s), 39 ms`. Each copy followed its own live enemy, same animator state in 99-100 % of the frames, position off by 2-5 cm (median). Armsy goes at 20.9 s, as recorded.
- In a charge the copy runs about 25-30 ms behind the live one as my logger timed it: up to 1 m at 30 m/s. With that shift taken out, p99 is 7-20 cm (`watch-offsets.txt`). Some or all of it may be my logger (it reads in LateUpdate, the recorder in its own tick): NOT settled. Not visible in the picture.
- By default the live enemies stay in, so the restored sleeping ones stand beside the copies (`watch-vs-live.jpg`: live run, then WATCH at 7.2 s and at the end).
- NOT CHECKED: a kill in a run (the female had 71 health before the probe's hit and stayed in the recording to the end; why was not looked at), the panel break, a seek back, the end of a replay with a break.

## 1e, skinny after a savestate: not seen, one try
The start state (five enemies) restored twice in place. The regular leader and the painted female kept skin, scale and health, `skinnyBool` 0. Only the game's list `activeSkinnyCannibals` was wrong: the painted female was in it after both restores, the leader after the second.
The skinny female came back at scale 1.10 (1.05 before) and as type skinnyFemale (regularFemale before).
NOT CHECKED: a full load, cannibals the game spawned itself (22k saw it on those), a second capture of the restored state.

## Unfinished queue, in this order
1. **1b's rest:** a cave panel. Known ones: (39.47, 82.01, 668.9) on the surface, (-1299.29, -181.64, 1223.65) in CIE_LowerRoom; probe `RD<n>Pan Find x y z`, `Break`, `Desc`. Record a run where it breaks (log `Replay breaks: a panel broke`), WATCH: broken at its time, whole after a seek back and at the end. The spot must be armed.
2. **1c (matters most):** `[Runs] ReplayClearsEnemies = true`: no live enemy in the replay; then where they return: a surface spot restart, a cave spot restart, with STAY DEAD.
3. **PR 117 at 8054e083** (main v0.24.488 merged in):
   - finish a dock: the log says "Dock built" and the blueprint goes when it is finished; an older run's dock blueprint should go too;
   - Views > REPLAY preview in CHASE, TOP, FIRST PERSON, FREE at opacity 100 and 50: neither dark nor burnt out;
   - a short WATCH and e2e (without runmode) on this build;
   - if quick: an old run's wall keeps its box, the lighter in CHASE from the front. Armour and spear brownish below 100 opacity: known, no fault.
4. **1d** the boss fight, if it can be recorded without much setup. **1e**'s rest, above.
5. **PR 124** (d42645ba, claude/replay-title-1797916550): at the title WATCH a saved attempt: the game loads, the replay plays in the real world; end it: at the spot's start, armed. The recordings list's Watch and the replay action at the title both say "load a game first".
6. **PR 127** (claude/replay-layout-1797918619, 37cdfba9, on main v0.24.488):
   - T-1130: a blueprint placed (the game shows its GATHER line), WATCH: no GATHER line crosses the bar's key row, and it is back after the replay, on every way out;
   - T-1131: at 1366x768 restart a timed spot, open the overlay before moving: "WAITING FOR THE FIRST MOVE" is clear of the SETTINGS tab. Turn the config's borderless option off first, it puts the window back to full size;
   - T-1100: god mode off, WATCH where cannibals reach the start: no damage in the replay, "Deaths: god mode off." after it. Health goes to 100, as intended;
   - then e2e.
7. The rabbit's Animator path, controller and scale (one read); T-1055 (candidates in 22n), T-1048, T-1017 (22q, items 7 and 8). Never change game files.

## Tools and state
- `C:\ForestCopies\t16\tools` (from t15; `mcp.py` line 3 names the checkout), probe `t16\rprobe\R.cs` = `probe-R.cs.txt`, last number 82. `LookTest` pairs by name now.
- New: `looks.py <n>` (spawns the 14 and compares), `rec.py <n> <spot> <file>` (a fight recorded), `RD<n>Tr` Rec / Play / Stop / Info / WakeAll (positions, a hand bone and state of the live enemies in a run, of the copies in WATCH), `cmp.py` and `lag.py` compare the two files.
- Spawned cannibals sleep by day: `RD<n>Tr WakeAll 75`. On armsy it throws one NullReferenceException in the game's `sendWakeUp`: mine, not the plugin's.
- A spot with `start = event first-input` holds the world until a real key; the bridge's `press` does not count. Use a box start and teleport out of it.
- Test spot `s-16a000000001` "t16 surf" with its start state (five enemies): `C:\ForestCopies\t16\keep` (put the segments file and the `.fosave` in `savestates/segments`, Reload). Its run: `t16\runs\act2.run`.
- For 1b and 1c set `RecordActors = true` in the copy's config with the game closed (put back to false now).
- Left: game closed, copy unbound, lock game-2 free, PR 119's Dev build in the copy, the test spot removed. Saves backup: `C:\ForestCopies\saves-backup-t16-start`.
