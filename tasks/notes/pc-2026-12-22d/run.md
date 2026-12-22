# PC tester-2, 2026-12-22 01:07 UTC on - handover

Stopped at the 250k context cap after item A. Game copy 2 (C:\ForestCopies\2), Dev build of c5e0959d (v0.24.487), Slot 4 = Slot 1.

## Set-up on Windows (T-0641 / T-1060)
- `game-copy.py use C:\ForestCopies\2 --slot 4`: works, 0.15 s; `status` then says "test copy 2 ... save slot 4, lock game-2".
- `loop.py lock take game` in this checkout takes `game-2` by itself. `alone` and `STOP SOON` were not met: not checked.
- `deploy.ps1` with no -GameRoot names C:\ForestCopies\2. `game launch` starts the exe, bridge answers after 15 s; `game close` left tester-1's game running.
- The session's `forest` MCP tools stay on the install (the server reads .forest-root once): everything went through `--call` (`tools/f.py`) or in.txt (`tools/b.py`).
- Slot 4 is private to the app: overwritten inside, the real files read from a terminal outside kept hash and date. Later checks dropped on the
  user's word (they do not mind how the saves are used).

## A. T-0451 live checks (steps: `../T-0451.md` on claude/project-thread-9npsjd)
| Step | Result |
|---|---|
| N1 | kinematic False, gravity True, detectCollisions True, interpolation None, Discrete, maxDepenetrationVelocity 1e32, mass 7; capsule height 4.7 (crouch 3), radius 0.66, centre 0; sphere (0, 1.76, 0) r 0.6; layer 18; CollisionLayers 103950337; queriesHitBackfaces False; gravity -16 (character's own 10) |
| N2 | PASS: held 3 m under the ground 2 s, every write read back exactly one read later; Grounded False, jumpingTimer 2.03 and rising |
| N3 | Released 0.5 m deep: back on the ground within 0.1 s, velocity 0 when read, health 100. Deeper not tried |
| N2b | PASS over Lake 2: 6 s in the air, camera steady (at most 0.01 m), arms and weapon in the normal pose, health 100. jumpingTimer keeps counting, so the exit must clear it (`tp` does). First try stood inside a tree crown: branches fill the view and sway |
| N4 | Triggers and water work on a kinematic body: InWater, swimming, Diving True within 1 s. **Air drains**: the bar was nearly empty after about 22 s. `CurrentLungAir` stays 25; read `CurrentLungAirTimer`. All cleared after `tp` |
| N6 | PASS: raw write into Cave 6: IsInCaves False, grounds off, void on screen; after GotoCave(true): both True, cave drawn, `_currentCave` NotInCaves. Longest hitch in the log 398 ms (another game was running: not a timing) |
| F1 | ambientMode is **Skybox** in every place, not Custom. The cave's and lab's own ambient colours are black: the probe reads 0 there |
| F2 | `CaveAmbientIntensity` 8 / 30 changes nothing: it multiplies black (temp value 0.047 / 0.090). **The probe itself lights the cave strongly**: with temp Sky / Equator / Ground colour white x 0.005, 0.02, 0.08, mean brightness 17 -> 40, 95, 204 (of 255). 1.0 is pure white |
| F3 | Night, surface: the same three values give 13 -> 33, 91, 181; sky stays black. NightAmbientIntensity 8: 129, burnt out. Lighting override to noon: day sky and sun, TimeOfDay 184 and Dark True unchanged, DelayedTimeOfDay 0 |
| F4 | Exposure tested **without** PlayerPreferences (the game's options are off limits here): ImageEffectOptimizer switched off, postExposure 2.5 -> 4 -> 6 in the cave: 17 -> 45 -> 126. No clamp. Unlit corners stay dark, the probe does not have that. The 3 s ease was not measured |
| F5 | Lab corridor: the atmosphere runs (IsInEndgame and IsInCaves True), the probe reaches the walls: 83 -> 167 (0.02), 186 (0.08); walls burn out at 0.02, so the lab needs less than a cave. Exposure 4 / 6: 176 / 218, but measured before the probe had faded (148 then) |
| F6 | No SHlighting on the surface, in the cave or in the lab: LateUpdate is late enough |
| F7 | PostProcessingBehaviour on, colour grading on, eye adaptation on in the profile, Scion present but off |

For the build: probe (lever 1) alone is enough in all three places; slider about 0.005 to 0.03 white. The game fades back by itself, slowly:
the probe fell by about 63 % every 2 s, so for a clean switch-off write the old probe back.

**Not done:** N5 / N5b need real mouse input (tester-1). F4 through PlayerPreferences: the game's options. F8: no DebugConsole object.
F2's 0.5 s against 5 s eye-adaptation compare: not made.

Pictures: `n6-cave-light.jpg` (void, cave, probe 0.005, 0.02, exposure 4, 6), `night.jpg` (base, 0.005, 0.02, 0.08, intensity 8, noon),
`lab.jpg` (base, 0.02, fading, exposure 4), `water.jpg` (under ground, in the air 6 s, water 1 s, 22 s).

Reaching the lab: `restart` a spot captured there (its .fosave copied into the copy), body kinematic, `tp -256.66 -360 814.2 45`, then
`AreaMembers.TurnOnMembers` on CorridorBasic, Lab Corridor, Meetingrooms (`tools/lab.py`). Leaving the sections by `tp` unloads the lab.

## Left, in order
B. PR 105 (otg3t6). C. PR 106 (fl7u0t). D. PR 101 (dcydgl). E. PR 103 + 108 (mdd9px). F. T-0974, T-0975, T-0979, T-0980, T-1055.
None started. A test merge of 9npsjd with main conflicts in tasks/tasks.jsonl only (aborted; A ran on main).

## State left
Game 2 closed, `game-2` lock free, `game-copy.py off` run in the old worktree (elegant-khorana-28c4ca), so a new one can `use` number 2, slot 4.
Slot 4 put back; the saves folder equals the backup C:\ForestCopies\saves-backup-t2-start (saves-backup-2026-12-22c kept too).
Copy's config: sends off, dead address, token empty. `%APPDATA%\ForestOverlay\runner.txt` was absent when I started and exists now;
not opened or touched, and I do not know which game wrote it.
