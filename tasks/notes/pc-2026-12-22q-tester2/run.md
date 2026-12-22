# PC tester-2, 2026-12-22 05:27-05:45 UTC: PR 119's enemy steps 3 and 5

Game copy 2, Slot 4, bridge and a probe DLL only. PR 119 at 19888d21 (main in it), Dev build. Follows `pc-2026-12-22p-tester2`. No plugin code changed. All of this was sent to the coordinator.

## Step 3, looks: FAIL, four faults (the build thread has them)
14 enemies spawned with the game's instant spawner; the PR's own `ActorReader.Read`, `ActorReplica.Build`, `Dress`, compared with the live one renderer by renderer (`looks.txt`, `roster.txt`).
1. **No animator on any copy.** `Build` tests `layerCount >= layers` under the inactive holder, where it reads 0; `Anim` stays null, all animators are destroyed.
2. **Renderer numbers off by one**: the live body has lost `mutantWorldPosition (1)/Sphere` (52 / 53 male, 19 / 20 female, one fewer on armsy, virginia and cowman too). Copies show the hit box as a big cube (`copies-with-boxes.jpg`), a skinny female has no hair, a masked leader's mask gets `Default-Material`.
3. **A skinny female keeps the regular skin**: `MaterialFor` refuses a name another renderer of the copy wears.
4. **No tint**: `_Color` (0.61, 0.73, 0.81) in the pale kinds' property block.
- Right: main skins of the other kinds, props, weapons, scale, blend shapes within 2.
- The look is read once: a far model or an unburnt skin stays for the whole replay.

## Step 5, the body at death: answered (`deaths.txt`, `reader.txt`)
| Kind | What happens |
|---|---|
| skinny male (hit), skinny female (fire) | same object, death state; out of `activeCannibals` 0.5 s after health 0, limbs become loose bodies; 4 s later `mutant_*_Dummy(Clone)`, 0.08 s later the body is off |
| armsy, cowman | out of the list at once, `deathBool`, 1.6-1.9 s of a death state, then off and `*_RAGDOLL(Clone)` |
| virginia, baby | off in the frame of the hit, `*_RAGDOLL(Clone)` |
| fireman, `dieExplode` | off at once, `maleExploded2(Clone)` |
- Health is reset in the frame the body goes off, and the reader's last value is that one.
- Virginia, the baby and the blown-up one were never read at 0 or below: by health alone `gone` without `dead`. Read from the reader, not from a run file.
- NOT CHECKED: stealth kill, trap, a regular cannibal's death, a run file with kills.

## Step 6: partly
- Instant-spawned cannibals are in `activeCannibals` and in `activeInstantSpawnedCannibals`. Babies: `activeBabies`.
- NOT CHECKED: worms, animals.

## Next, in this order
1. Step 6's rest: worms; animals (`Scene.SceneTracker.allAnimals`, `allDeer`, `allRabbits`, `allBoar`, `allRaccoons`, `allSquirrel`; `animalAI.animatorTr`). `DebugConsole._spawnanimal(type)` exists.
2. Do regular cannibals come back skinny from a savestate: spawn or find regular ones, `RD<n>Kd Roster`, `capture`, `restore`, roster again. Here `storeSkinnyBool` was right on all 14 fresh ones (True on the three skinny ones only), so the wrong value 22k saw on regular ones comes later than the first spawn from the pool.
3. PR 119's playback (T-1075). **Do not WATCH enemies on 19888d21**: wait for the coordinator's new head, then run `LookTest` first, then the PR body's list "In game (T-1075)", recorded with `[Runs] RecordActors = true` near cannibals and a cave panel.
   Needs no copies, can go first: where live enemies return with `[Runs] ReplayClearsEnemies = true` after a surface spot restart, a cave spot restart and with STAY DEAD (**this answer matters most**); the panel breaks at its time and is whole after a seek back and at the end. tester-1 does the timed checks.
4. PR 124 (T-0974, `claude/replay-title-1797916550`, d42645ba, on PR 118): at the title WATCH a saved attempt: the game loads and the replay plays in the real world; end it: at the spot's start, armed. The recordings list's Watch and the replay action at the title say "load a game first".
5. PR 117's new head when it comes: the three faults in 22p, then its "not checked" list.
6. T-1055: which game sounds could serve as segment sounds (candidates in 22n).
7. T-1048: finish a run with a better time: are the "Run ... finished" line and the .run file there at the finish, and do TIMES, WATCH and the compare ghost use the new best at once?
8. T-1017, read only: `displayResolutionDialog` in the copy's `TheForest_Data/globalgamemanagers`; does starting its exe with `-screen-width` / `-screen-height` / `-screen-fullscreen` or `-popupwindow` skip the "TheForest Configuration" window?

## Tools and state
- `C:\ForestCopies\t14\tools` (from t13; `mcp.py` line 3 names the checkout), probe `t14\rprobe\R.cs` = `probe-R.cs.txt`, last number 64. The probe builds against the plugin DLLs in the copy.
- New, class `RD<n>Kd`: `Spawn <spawnMutants fields, a=1,b=1> x z` (appears after 4 s), `Roster <dist>` (also to `out\roster.txt`), `LookTest <dist> <side> <file>`, `Clear`, `Names <kind>`, `Cam <i> <dist> <side>` (off with i = -1), `Kill <i> hit|dieExplode|...`, `WatchAll <dist> <dir>`, `StopWatch`. `RD<n>Rd Go <file>` / `Stop` = the PR's reader logged. An index is by instance id: it moves when one appears or goes, so list again before a kill.
- `static:UnityEngine.Time timeScale` 0 holds everything for a comparison. Meadow (650, 95, -693): `surf.py 650 -693 0`.
- Bridge text cuts at about 160 characters: write to a file.
- `rm` with a wildcard after a `cd` is refused by the safety check: use a new folder.
- Left: game closed, copy unbound, lock game-2 free, PR 119's Dev build in the copy, nothing saved, no spot or run made. God mode and infinite energy were set for the session only. Saves backup: `C:\ForestCopies\saves-backup-t12-start`.
