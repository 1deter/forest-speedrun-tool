# PC tester-2, 2026-12-22 06:25 UTC on: T-1152's probe, PRs 124, 127, 119

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22t-tester2`. No plugin code changed.

## T-1152: hide and freeze live enemies (PR 119 at 140ec7af, probe RD104 `Hf`)
Off 10 s, on, compared at once / 2 s / 10 s later. L1 cave with its own 11 (4 big, 7 babies), and the surface with 5 (plus the cave's 7 babies far away).
**The one that works: B-ALL** = on every entry of activeCannibals and activeBabies: `RestartOnEnable = false` on each PlayMakerFSM, every non-kinematic Rigidbody kinematic, then off: Renderers, Animator, PlayMakerFSMs, Colliders, AudioSources (none found) and **every other MonoBehaviour**; back on in reverse.
| | A: SetActive(false) | A with RestartOnEnable false | B-ALL |
|---|---|---|---|
| lists while off / after | keep all / same objects | same | same |
| place | same | same | same in the cave; surface: 3 of 12 shifted by up to 0.27 m |
| Animator | restarts at time 0, often in another state | same | carries on, state and time |
| FSMs | restart from their first state | keep the state | keep the state |
| 10 s after | cave creepy fights again within 2 s; surface: crouched ones **stand up and stay up** | the cave creepy **hangs** in `resetAnimator`, did not move for 10 s | crouched ones stay crouched, creepy walks / attacks |
| new enemies in the 10 s | none | none | none |
| exceptions | none | none | none |
- `RestartOnEnable` is true on all of the game's enemy FSMs (28 of 28), so B without it restarts them too.
- Harm (cave creepy, player 1.2 m in front of it, god mode off): B-ALL 8 s: health 100 to 100; 6 s after it was back on: 0. It notices the player again.
- Restarts after it: RESPAWN 11, STAY DEAD 11 (cave), twice. Surface after a B with fewer scripts off: RESPAWN 5 back, STAY DEAD none.
- **What the game switches back on by itself while off:** with only the movers off (mutantAI, mutantAI_net, Seeker, mutantAnimatorControl, mutantBabyAnimatorControl, creepyAnimatorControl) `mutantMeshSwitcher` turns the bodies' SkinnedMeshRenderers on at once on the surface: they are visible. With every script off none of that. In the cave the brain FSM of the 3 far sleepers (115 m) comes back on after 0.1-4.4 s even in B-ALL: hold it off each frame, or leave those out.
- Without the kinematic step 7 of 11 slid up to 3.4 m while off. Coroutines go on in a switched-off script: with only the movers off the creepy was once carried 2.1 m level, and on the surface far ones dropped 3 to 8 m. So note each place and put it back every frame or at the end.
- NOT CHECKED: sound while off (the enemies have no AudioSource, theirs are FMOD events; not listened to), a live hit by the player on a hidden one, the boss, two players.
- Seen beside it, not caused by it: `activeSkinnyCannibals` and `activeInstantSpawnedCannibals` grow with restarts (3 to 20 / 0 to 20) with the same number of enemies.
- Pictures: `freeze-surface.jpg` (top A, bottom B-ALL: off, 2 s, 10 s after), `freeze-cave-harm.jpg` (off, 8 s, 6 s after on).

## PR 124 at 09d54478 (T-0974, main v0.24.488 in it)
- **WATCH at the title: PASS** twice, a fresh launch each time (`title-watch-surface.jpg`, `title-watch-cave.jpg`): the TIMES row picked, then the method ENTER calls. Surface (t16 surf, 29.2 s) and L1 cave (t17 cave, 7.1 s). The game loads (about 13 s), the replay plays in the real world with its enemies.
- **Its end: PASS**: stopped in the middle (surface), stopped at the last frame (cave): at the spot's start, timer 0.00 and Armed, cave state right. Surface: a jump works and leaving the start box starts a run.
- **Refusals at the title: PASS** (`title-refused.jpg`): the replay action shows REPLAY NOT STARTED, load a game first; the recordings list's Watch gives the status line "Load a game first." (read from the module, its list row was not on a screenshot). No camera in either.
- **GAP, T-1100's**: the cave's live creepy hit the hidden runner during the replay (god mode off): it ended at the start with health almost gone and "LOW HEALTH". PR 127 is meant to stop that; the two together are not tested.
- The runner is a wire capsule here: this branch hasn't PR 117's figure.
- NOT CHECKED: a real click or ENTER key, a run spot, a spot with no start state.

## PR 127 at 37cdfba9 (main v0.24.488 in it): two of three items, e2e not run
- **T-1130: PASS** (`replay-gather-lines.jpg`: before, in the replay, after the end, after Go, after RESTART). A Fire blueprint, GATHER LEAVES / STICKS and two status lines shown. In the replay none is on screen, the key row is clear; back in the same place after: the replay turned off, Go during it, RESTART during it, Go to another spot during it.
- **T-1100: PASS** (`replay-no-harm.jpg`). Cave spot, god mode off, the live creepy on the player: health 100 all through the replay (12 s, on its last frame at the end), log "god mode on (..., for noclip or a replay)", then "Deaths: god mode off." at its end, and 6 s later health 1. God mode is also off again after the four ways out above.
  - Seen: the red hit effect still covers the screen in the replay each time the live enemy strikes, though no health is lost. Hiding live enemies (T-1152) would end that.
- NOT CHECKED: a real Esc key, a load or practice off during a replay, sharks and falls, T-1131, e2e.

## Unfinished queue, in this order (stopped at the 250k context cap)
1. **PR 127's rest** (its Dev build is in the copy):
   - T-1131: at 1366x768 restart a timed spot, open the overlay before moving (`tab Practice`): "WAITING FOR THE FIRST MOVE" is clear of the SETTINGS tab; also with the menu closed. `BorderlessWindowed` is false already. The game's own options are shared: set the size over the bridge for the session (UnityEngine.Screen SetResolution) and put 1920x1080 back before closing;
   - then e2e without runmode, `--by tester-2`; read the suite's own report.
2. **PR 119's rest, at 140ec7af** (6b356e51 plus docs):
   - the log says "Replay actors: reading animals:True"; a run near a deer and a rabbit has x lines of kind animal:...; WATCH shows them in place and moving. A stripped animal copy has 0 components left (else the kind isn't shown and the log says so). Worms, fish, sharks and birds aren't recorded, by choice;
   - the copy's 25-30 ms lateness in a fast charge: the last tester's logger or the recording?
   - the boss fight, if it can be recorded without much setup;
   - a kill in a run;
   - the skinny test after a full load and with cannibals the game spawned itself (22s, 1e).
   - `RecordActors` must be true for this item (set it with the game closed).
3. The rabbit's Animator path, controller and scale (one read); T-1055 (sound candidates in 22n), T-1048, T-1017 (22q, items 7 and 8). Never change game files.
4. Once PRs 124 and 127 are in one build: WATCH "t17 cave" from the title with god mode off, health stays 100 and the runner ends at the start with full health.

## Tools and state
- `C:\ForestCopies\t18\tools` (from t17; `mcp.py`'s `W` line names the checkout, change it to yours), probe `t18\rprobe\R.cs` = `probe-R.cs.txt`, last number 107. `slot.py 4` loads the save, `ldr.py <n>` builds and loads the probe (a new number after each change).
- New: `hfa.py <n> <spot> CTL|A|AK|BK|RST [movers|ALL]` and `hfh.py` (hide and freeze, harm), `w124.py` (WATCH at the title, polled), `gat.py <n>` (the game's lines and god mode over the ways out), `harm.py <n>` (health in a replay); probe `RD<n>Ti Pick <i>` / `Enter` (a TIMES row and its ENTER), `RD<n>Hf Hp`. `push.sh "<message>"` in t18 commits the notes folder to the branch in it without touching the checkout (change branch and folder).
- Spots with start states in `C:\ForestCopies\t18\keep`: copy `my-segments.with-t17-spots.txt` over `segments\my-segments.txt` and the three `s-1*.fosave` into `savestates\segments`, game closed. `s-16a000000001` t16 surf, `s-17a000000001` t17 panel, `s-17a000000002` t17 cave.
- Restarting a cave spot and then the surface one: the 5 surface enemies are not there yet at 4 s the first time; restart once more before counting.
- Left: game closed, copy unbound, lock game-2 free, PR 127's Dev build in the copy, my spots and start states out of it, `RecordActors` and `ReplayClearsEnemies` false. Saves backup: `C:\ForestCopies\saves-backup-t16-start`.
