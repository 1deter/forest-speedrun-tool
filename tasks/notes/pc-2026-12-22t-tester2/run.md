# PC tester-2, 2026-12-22 06:05 UTC on: PR 119's panel and live enemies, PR 117 at 8054e083

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22s-tester2`. No plugin code changed. Stopped at the 250k context cap.

## PR 119 at 7d0d739f (bare head), reported to the coordinator
**Panel break in WATCH: PASS** (`panel-watch.jpg`). Panel (39.47, 82.01, 668.9), broken by the probe at 4.04 s of 8.08 s. In WATCH: whole at 2.7 s, broken at 4.04 s, whole after a seek back to 2 s, broken again on passing 4.04 s, still broken at the last frame, whole after the end and after a restart. NOT CHECKED: a CIE_LowerRoom panel, a break by hand.

**`ReplayClearsEnemies = true`** (`clears-surface.jpg`, `clears-cave.jpg`):
| Where | In the replay | Restart, RESPAWN | Restart, STAY DEAD |
|---|---|---|---|
| surface, 5 from the instant spawner | all gone within 1.5 s | all 5 back, twice | none back; the same restart with no replay also removes the 5 |
| L1 cave, the game's own 11 (7 babies, 4 big) | **FAULT**: 3 go, 8 stay (same objects, 4 of 4 replays) | the 3 come back: 11 | the 3 stay away (8 after 9 s); with no replay STAY DEAD keeps all 11 |
- Why the 8 stay: not found. `despawnGo` has branches on more than 70 m and on off camera (IL); CHASE did not make them go.
- **GAP**: WATCH on a TIMES row never takes enemies out (`WatchAttempt` plays a recording, `_watchTake`); the log then says "no start state here". Only the replay key does. Read in the code; seen through `WatchAttempt`, the button was not clicked.
- `Cheats.NoEnemies` was False again after every replay.

## PR 117 at 8054e083 (main v0.24.488 in it)
- **Dock: PASS** (`dock-new-and-old-run.jpg`). Placed and finished by the probe: log `Dock placed`, `Dock built`; the run file has `built|Dock`. WATCH: blueprint at 3.0 s, finished dock alone at 6.5 s, nothing at 0 s. An older run (`big72`, `built|Stairs`): its blueprint goes too when the stairs appear.
- The replay bar and the game event still say BUILT STAIRS for a dock: the game's own word (`Game event: built (Stairs)`).
- **Preview: PASS** (`preview-100-and-50.jpg`): CHASE, TOP, FIRST PERSON, FREE at 100 and 50; person, clothes, cabin readable, nothing burnt out (at most 0.1 % of the figure area over 250). The nape is the brightest spot.
- **Short WATCH: PASS**, CHASE and FIRST PERSON, no error line.
- **e2e without runmode:** PASS 6 of 6 (launch, restart, timed, restores, tabs, inventory_fps; the suite's own report, 06:19 UTC).
- NOT CHECKED: an old run's wall keeps its box, the lighter in CHASE from the front, TOP and FREE in a WATCH.

## Unfinished queue, in this order
1. **T-1152's probe** (the coordinator's words): a replay should hide and freeze live enemies instead of removing them. No replay needed, on any PR 119 build; in the L1 cave with its 11, and with a surface family.
   > A. Whole object. For every entry of Scene.MutantControler.activeCannibals and activeBabies, note the instance id, position, the animator's state hash per layer and each PlayMakerFSM's ActiveStateName. SetActive(false), wait 10 s, SetActive(true). Report:
   > - Are the two lists emptied while they are off, and refilled after? Same objects, same places?
   > - Do the animator and the FSMs carry on from the noted state, or restart?
   > - Did the game spawn any new enemy during the 10 s?
   > - Do they behave normally 10 s later (walk, notice the player)? Any exception in the log?
   >
   > B. Parts only, if A resets or loses them. On each, switch off all Renderers, the Animator, every PlayMakerFSM, every Collider, every AudioSource and whatever moves it (name the mover components, e.g. RichAI / Seeker / CharacterController); 10 s; all back on in reverse order. Same report, plus: did any move or make a sound while off, and could one still hit the player?
   >
   > C. After either: do STAY DEAD and RESPAWN restarts of the spot still give 11?
2. **PR 124** (T-0974, claude/replay-title-1797916550) at **09d54478** (not 2b10c0d7): at the title WATCH a saved attempt: the game loads, the replay plays in the real world; end it: at the spot's start, armed. The recordings list's Watch and the replay action at the title both say "load a game first".
3. **PR 127** (claude/replay-layout-1797918619, 37cdfba9, on main v0.24.488):
   - T-1130: a blueprint placed (the game shows its GATHER line), WATCH: no GATHER line crosses the bar's key row, and it is back after the replay, on every way out;
   - T-1131: at 1366x768 restart a timed spot, open the overlay before moving: "WAITING FOR THE FIRST MOVE" is clear of the SETTINGS tab. Turn the config's borderless option off first (it is off now);
   - T-1100: god mode off, WATCH where cannibals reach the start: no damage in the replay, "Deaths: god mode off." after it. Health goes to 100, as intended;
   - then e2e.
4. **PR 119's rest, at its newer head 6b356e51** (main v0.24.488 and animals in it, enemy code unchanged):
   - the log says "Replay actors: reading animals:True"; a run near a deer and a rabbit has x lines of kind animal:...; WATCH shows them in place and moving. A stripped animal copy has 0 components left (else the kind isn't shown and the log says so). Worms, fish, sharks and birds aren't recorded, by choice;
   - the copy's 25-30 ms lateness in a fast charge: the last tester's logger or the recording?
   - the boss fight, if it can be recorded without much setup;
   - a kill in a run;
   - the skinny test after a full load and with cannibals the game spawned itself (22s, 1e).
5. The rabbit's Animator path, controller and scale (one read); T-1055 (sound candidates in 22n), T-1048, T-1017 (22q, items 7 and 8). Never change game files.

## Tools and state
- `C:\ForestCopies\t17\tools` (from t16; `mcp.py` line 3 names the checkout), probe `t17\rprobe\R.cs` = `probe-R.cs.txt`, last number 90. `ldr.py <n>` builds and loads it.
- New: `lg.py [regex]` (log lines since the last call), `cap.py <spot> <n>` (go, save the start state), `clr.py` / `who.py <n> <spot> RESPAWN|STAY` (enemies counted / followed by id through a replay by the replay key), `ctl.py` (STAY DEAD without a replay), `panel.py`, `pwatch.py`, `dock.py`, `prev.py` (the preview in all cameras; its own crop is wrong, crop 680,275,1175,805). `RD<n>Rep Cap`, `Clears true|false`; `RD<n>En Brief`, `Mark`, `Since`.
- The replay key from the bridge: `call BepInEx_Manager OverlayPlugin._host._modules[practicerun].ToggleReplayCamera`. Views' page: `set ..._modules[debugview]._page 2`.
- Spots with start states, kept in `C:\ForestCopies\t17\keep` (segments file and `.fosave` files into `segments` and `savestates/segments`): `s-16a000000001` t16 surf (five enemies), `s-17a000000001` t17 panel, `s-17a000000002` t17 cave (L1, the game's own 11), `s-7e572a000001` t2 meadow (none). Runs: `t17\runs`.
- `RecordActors` must be true for item 4 (game closed).
- Left: game closed, copy unbound, lock game-2 free, PR 117's Dev build in the copy, my spots and start states out of the copy, `RecordActors` and `ReplayClearsEnemies` false. God mode was set for the session only. Saves backup: `C:\ForestCopies\saves-backup-t16-start`.
