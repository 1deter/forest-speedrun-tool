# PC tester-2, 2026-12-22 01:21 UTC on - handover

Stopped at the 250k context cap after PR 105. Game copy 2 (C:\ForestCopies\2), slot 4. Before this: `../pc-2026-12-22d/run.md`
on claude/project-thread-548jrh.

## PR 105, T-0451 stage 1 (Go to): works, one corner-case fault
Dev build of 78f69f5a merged with main c5e0959d (conflicts in docs/ only, the branch's side). No real input: the row's text was set and
`GoToTyped` (what ENTER calls) called over the bridge.

| Step | Result |
|---|---|
| Page beside the mock (GO TO: TYPING) | PASS: MOVE / SHOW bands, row, grey X Y Z |
| 428 79 -4 from the endgame lab | PASS: overlay and pause menu closed, there, same yaw, daylight |
| 1283.92 -70.59 612.88 (Cave 6), and back out | PASS: "entered cave" / "left cave", light right |
| Go to inside the cave the player is in | PASS: 0 frames of 25 ms or more in the 5.5 s after |
| `1 2`, four numbers | PASS: red, nothing moves, the menu stays |
| Timed attempt under way | PASS: "unfinished after 00:03.264 (placed at a spot ...)", moving starts no clock, restart goes back and arms |
| Freecam on; replay playing | PASS: "Freecam: off (Go to)", "Replay camera: off - Go to" |
| Title screen | PASS: row grey, `CanGoTo` False |
| **Player captured (first death)** | **FAIL, twice**: moved, but the game's pause menu stays with timeScale 0 (`captured.jpg`). The log line has no "closed the pause menu". Likely cause (code): `MovePlayer` runs `DeathSequence.End()` first, then `MenuClose.IfOpen()` no longer sees the Pause view. Restart calls `MenuClose.IfOpen()` before it. The Practice tab's Go button shares `MovePlayer`: not checked |

- The mock's -312 41 1207 is under the terrain: the player falls through the world. The qa line needs another place.
- e2e: 6 of 7. `runmode` FAILED: "loads as practice - no official run while the practice pack is loaded". That is the Dev build's practice
  file, and the journey also needs the live site, so it cannot pass on a copy; not compared with a run on main. It cost 151 s: skip it here by
  naming the other journeys (`e2e.py --by tester-2 launch restart timed restores tabs inventory`).
- For tester-1 (real input): click the row, letters refused, yellow label and caret, Ctrl+V, ENTER, click GO, ESC gives the text back.

Capture on purpose: `set player PlayerStats.DeadTimes 0`, GodMode false, `call player PlayerStats.Hit 500 true Physical`, wait 12-16 s.

## IL reads
- `AirBreathingData.CurrentLungAirTimer` is a `System.Diagnostics.Stopwatch`. `PlayerStats.Update` starts it under water (stops it at timeScale 0),
  air is left while `CurrentLungAir > Elapsed seconds * Skills.LungBreathingRatio`, else damage; out of the water it is stopped, Reset and
  `CurrentLungAir` = `MaxLungAirCapacityFinal`. `UpdateDrowningEvent` only plays the sound. A `Reset()` each frame should hold the air: not tried live.
- `TheForest.DebugConsole.Awake` destroys itself when `Cheats.DebugConsole` is off. `_checkDay` only logs `Clock.Day`; `_caveLight` makes a
  Light on the player and keeps it in `_caveLightGo`: neither reads anything `Awake` sets. Idea to try live: the component on an **inactive**
  GameObject never runs `Awake`, so its methods can be called by reflection. Not tried.

## Left, in order
1. **Underground views, inbox I-0159** (reads, Dev build of main; the main build is already deployed in the copy). Not started live. Labskip spot
   s-82bcc808d1c3 is already in the copy's Online list. Ready: `tools/coll.py 20` lists every collider of the Views collider view
   (`_draw._found`) over 20 m with path, scene, layer, mesh; set `_draw.Radius` 60 and `_draw.MaxSize` 0, Colliders on, Triggers off first (never run yet).
   game-notes: the lab's collision is `EndCollision` in the main scene, layer 25 Blocker, always there. Then the black boxes (renderers over 20 m
   within 150 m, the same in Cave 6) and ILScan; `caveEntranceManager.enableCaveBlackRoutine` is the known black-wall code (game-notes *The black walls*).
   The coordinator's message in the thread has the five steps.
2. PR 106 (fl7u0t), steps in the PR body. 1024x768 needs the game's options: tester-1.
3. PR 101 (dcydgl). 4. PR 103 + 108 (mdd9px). 5. T-0974, T-0975, T-0979, T-0980, T-1055. 6. The console question above (last).

## How to drive it
`tools/`: copy to the scratchpad. `go.py` reads bridge lines from stdin with `M[id].` = a module, `VIEWS` opens Views > WORLD, `TEXT x y z` fills Go to,
`ENTER`, `STATE`. A page opens with `call M[mainwindow].OpenTabAt debugview 0 null` (`tab Views` does not know the name while features are off).
Load the slot: `type TitleScreen`, `call #274354 TitleScreen.OnLoad`, `wait 1`, `call #274354 TitleScreen.OnSlotSelection 4`. GodMode on in caves: cannibals kill.

## State left
Game 2 closed, lock `game-2` free, `game-copy.py off` run in cranky-meitner-ca04cf. STOP SOON not met. Test spots deleted; saves equal
C:\ForestCopies\saves-backup-t3-start (mine). The copy's config now has every overlay feature on and the features box answered (all were off, not
answered); sends off, dead address, token empty as before.
