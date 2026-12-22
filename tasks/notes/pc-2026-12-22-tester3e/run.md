# PC tester-3, sixth start, 2026-12-22 from 14:24 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev builds, website address dead. Continues `pc-2026-12-22-tester3d` (6ffb220b1 on `claude/project-thread-hjphnp`). Two builds:
- **A** = e4d8e704 plus one local line (`ReplayBar.cs:290`, `i < L.ViewW.Length`), never pushed.
- **B** = **2521082b**, unchanged. The copy holds B.

God mode off and 60 fps cap unless said. Input came through the bridge into the game's own input, no real keyboard.

## Basic first-move wait at B: PASS
- 60 and 240 fps, option on and off, 2 of each: clock 0.0000 in the frame the hold ends, counts from the next frame, the player's first step in the next physics step; after 1 s 6.06 to 6.16 m on and 6.12 to 6.17 m off. World stops 1.5 s after the restore; nothing moved in the wait.
- Pause menu and back, RESTART in the wait, two RESTARTs 0.5 s apart, quick load in the wait: 5 of 5 cannibals, scale 0 again, scale 1 after the move.

## T-1271
| Step | Result |
|---|---|
| a, 100 health, attackers near | PASS. A: 100 at the first move 10 of 10, hit in the wait in 5 of them (to 87, 70, 80, 70, 78), log "hit while held, health back to 100". B: 4 of 4, hit in 3. `attackers.jpg` |
| b, under 50 health | PASS at A, not repeated at B. Spot captured at 20: 20 at the first move, 9 of 9; killing hits (was 0, 0, 1) put back; every death line comes after "hold ended (Input)". `low-health.jpg` |
| c, after the first move | PASS at A: 100 to 70, and killed; GodMode False. At B seen hurt (100 to 70) |
| d, surface Full load, lit lighter and axe | **FAULT**, 2 of 2 at A, 1 of 1 at B: the axe is in the hand through the wait, **the lighter is not**. At B: 0.3 s into the run the lighter is up without a flame and the axe out of sight, about 2 s in both are there and lit. The inventory lists both ids (80, 48) all the time and the log says "equipped again for the animator: Axe Plane, Lighter". `fullload.jpg` (top: wait, wait, 0.34 s; bottom: 2.10 s, 5.25 s). The coordinator: does not hold the release |
| e, quick load | PASS at A: both in the hands in the wait and after |
| f, option off | PASS at A: hurt from 0.25 s on, down in 3 of 3, no "hit while held" line |

## WATCH and the wait, at B: PASS
- Run finished, health 63, WATCH (the start state gives 100 in the replay), ESC: 63.03 before, 63.03 at 0.1 and 1.6 s after, target 63, put back in place.
- WATCH in the wait, spot with a start state (`watch-in-wait.jpg`) and with none (T-1210 part 0 step 12, `watch-in-wait-nostate.jpg`): scale 1 while it plays, jump and walk input, also in the FREE view, start nothing; the waiting line is not on screen in the replay; ESC: waiting again, scale 0, line back, health 100; the first move starts the clock and he can be hurt. The run was 2.55 s long, so the inputs fell on its last frame; SPACE itself was not pressed, and FREE did not fly by a real key.
- With a run going WATCH refuses ("finish or abort it first").
- Seen once at B, in the restore a WATCH in the wait starts: `ArgumentOutOfRangeException ... List<GameObject>.get_Item`. At A once, in a RESTART: `NullReferenceException at mutantSearchFunctions.setNewTarget`. Enemies were placed 8 of 8 after both. Whose call the first one is was not traced: report `problems\held\20261222_143756_001_532fedd0fc831831.zip` in the copy.

## Shark, at B: PASS by the call, no live shark
`PlayerStats.HitShark(55)`, what `Fish` sends: twice in the wait 100 to 100 (scale 0 both times, not tried in the 1.5 s before the stop); without protection 100 to 45; twice in noclip 90 to 90; after noclip 90 to 35. A bite by a real shark not seen: no `Fish` object was loaded.

No ERROR line of the plugin in either session's log.

## Not done: stopped at the session's context cap
1. **The live read for (d)** (coordinator, 14:36 UTC). Surface Full load of `x1 sleep`, option on; from the log line "held at capture, equipped again" every 0.1 s for 5 s unscaled, `Time.timeScale` beside each: `LighterControler.IsBusy`, left-hand slot locked; the left-hand view of item 48: activeInHierarchy, renderers on; the player animator's `lighterHeld` and `lighterIgnite`, layer 1's weight, state, in transition; a fields dump of the `LighterControler` at the start and when the flame shows, and which child or Light turns on; when the world stops, when the first input comes. Once more with the option off. Wanted: what changes when the lighter is visible and lit, and how much running time after the Equip.
   From IL, for whoever reads it: the flame is `_lighterFlame.activeSelf`; `TurnLighterOn` starts `InvokeRepeating("SparkLighter", 0.5, 0.5)`, and `SparkLighter` lights it after a random number of sparks (`_sparks`, `_maxSparksBeforeLight`), so at least 0.5 s of game time, more on a failed spark. Whether that is why it stays out of sight is not proved.
   The `Z` probe does not live through a Full load: a new part needs `DontDestroyOnLoad`.
2. T-1210 part 0 step 11 (strike, failed strike, torch: sounds once, not twice).
3. T-1212 steps 6 to 10 with rain that shows; T-1216: a Full load while paused, flying the free view while paused, `_TimeMult`; T-1179: zipline, elevator, keypad door, cutscene, run file alone, run mode, a real keyboard's first press; T-1254's reads (`tasks/notes/T-1254.md` at d3d50587).
4. Full e2e with the features on and the first-open box answered, and `runmode` with the run file alone (needs a local site copy): **held until the coordinator names the final commit**.

## State and how to go on
Game closed, lock game-3 free, the copy's config and `my-segments.txt` put back. The save slot was not saved to by me; backup `C:\ForestCopies\saves-backup-x1-start`. This checkout (`sad-swirles-7e38e0`) is still aimed at the copy, on `claude/project-thread-tjrsev`.
1. Check out the build's commit, `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3, `deploy.ps1` (not needed for B).
2. `x3\keep\x5-segments.txt` over the copy's `segments\my-segments.txt` (it has `x1 sleep` set to a Full load, `restore  = load`; take that line out for a quick load).
3. In `C:\ForestCopies\x3\tools`: replace `sad-swirles-7e38e0` with your worktree's name and 511 with 512 in `*.py` and `out\n.txt`, then `up.py` (starts the game, loads slot 5, the probe, the features, 60 fps, window size values put back). On a fresh config also `call BepInEx_Manager OverlayPlugin._host._modules[mainwindow].AnswerFeatures tester`.
New scripts: `hpa.py`, `hpb.py <tag> <true|false> <spot> <n>` (the sequence that gets the hits), `hpl.py`, `mk40.py` (makes the low-health spot `s-61a000000001`), `w271.py` / `w271b.py <a|b|c>` (WATCH and the wait), `shark.py`, `full.py <spot> <tag>` (Full load with shots at 0.3 and 1 s into the run). Noclip is `_modules[debugview].ToggleNoclip`.
