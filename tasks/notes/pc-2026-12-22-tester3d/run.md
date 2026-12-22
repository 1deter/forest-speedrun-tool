# PC tester-3, fifth start, 2026-12-22 from 14:09 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **96cfaa75** (PR 141, holds PR 119's 15e58245), website address dead. Continues `pc-2026-12-22-tester3c` (597417fcc on `claude/project-thread-s4t0ml`).

## T-1178, WATCH over a recording freeze: PASS, one small jump left over
`runs\boss.run` (it holds the keys at 1.794 / 1.962 s) watched once in the boss room at a 60 fps cap, the copy logged each frame and compared with the live log of the recording (`t27\out\bo_live.txt`) and the watch before the change (`bo_copy0.txt`). `an78.py` makes the numbers. 14 freezes of 157 to 259 ms are in it.
- 12 of 14: no one-frame jump. Biggest step near one 0.40 m (her normal running step at 60 fps goes up to 0.45 m), at most 0.22 m off the live one. Before the change 9 freezes jumped 0.8 to 4.65 m.
- Freeze ending at 15.24 s: snaps 3.60 m. She stood at the last key (0.3 m/s) and set off during the freeze: the exception the contract names (a standing actor).
- Freeze ending at 18.45 s: 0.89 m in one frame at 18.50 s, two frames after it. The key at 18.452 carries 4.0 m/s, the average over the freeze, while she had already turned back at about 15 m/s; the next key 38 ms later is 0.58 m away, the rule allows 0.51 m. It was 0.75 m before the change. The contract does not name it. Small; I would not hold the release for it.
- A 0.98 m step at 4.44 s is the watcher's own 116 ms frame, not the replay's.
- A fight (nm1), thrown cannibals (th1), deer and rabbits (na2): the distance to the live ones is the same as before the change within a few cm (`freeze-fights.jpg`).
Watched once each, 60 fps only.

## Full e2e at 96cfaa75: all 7 journeys pass, two of them only on a rerun
| Journey | Result |
|---|---|
| launch, restart, restores, runmode, inventory_fps | pass in the full run. `runmode` ran with the practice file, so it checked that an official run is refused; the run file alone NOT RUN |
| timed | **failed in the full run** ("no log line ... armed after"): the copy's bare config has `[Features] Timing = false`. With Timing on: pass (11 s) |
| tabs | passed in the full run **without showing a tab**: every picture was the first-open box "Overlay features" (`Asked = false`). Box answered, all features on, run again: pass, the 7 pictures looked at, all right (`tabs.jpg`) |

Slot 5 and git unchanged. The suite reported "config changed" twice, both first-start values the plugin fills in on a bare config (`ReferenceHeight / Width` 0 to 1080 / 1920, `LocalRunnerId` made), so its last line says FAIL for the full run and for the `timed` rerun.
Two faults of the suite, not of the plugin (not filed as tasks): on a fresh config `timed` cannot pass, and `tabs` passes while the first-open box covers every tab.

No exception or ERROR line in either session's log.

## Not done: stopped at the session's context cap
**Everything below goes on the combined release build**, branch `claude/project-thread-fkgxi3` at **e4d8e704** (says 0.24.490; the coordinator names a newer one if there is one). The copy still holds 96cfaa75, so it needs a build and `deploy.ps1`. The coordinator's order of 14:18 UTC:
1. Full e2e, and `runmode` with the run file alone (`deploy.ps1 -NoPractice`; the copy's site address is dead and the journey needs a site with a new-game category: a local site copy).
2. T-1271, the first-move wait: a spot captured at 100 health with attackers 3 to 5 m away, god mode off, 5 RESTARTs: health 100 at the first move. A spot captured under 50 health: that value, no death. After the first move hurt and death work again. Full load on the surface with a lit lighter and the axe: both in hand, 2 of 2. Quick load keeps the held items. Option off: hurt as before.
3. WATCH that run, then ESC: health as before the WATCH. WATCH pressed during the wait itself, and ESC.
4. A shark in noclip and during the wait: no bite (new code of the merge).
5. T-1212 steps 6 to 10 with visible rain; T-1216: a Full load while paused, flying the free view while paused, `_TimeMult`; T-1179: zipline, elevator, keypad door, cutscene, run file alone, run mode, a real keyboard's first press; T-1254's reads (`tasks/notes/T-1254.md` at d3d50587).

## State and how to go on
Game closed, lock game-3 free, the copy's config and `my-segments.txt` put back, this checkout no longer aimed at the copy. The spots' start states and `x3q.fosave` are left in the copy's `savestates`. Saves not written by me beyond what the suite put back; backup `C:\ForestCopies\saves-backup-x1-start`.
The shared window size values read 2560x1664 at the end (1920x1080 at my start). My game ran at 1920x1080 and the two other testers' games were running, so I left them alone.
Tools `C:\ForestCopies\x3\tools`, probe `x3\rprobe\R.cs`, output `x3\out`. They import `scripts/` of the worktree `relaxed-solomon-7f29a2` (replace the name in `tools\*.py`).
1. Check out the build's commit, `game-copy.py use C:\ForestCopies\3 --slot 5`, take the lock (`loop.py lock take game-3 --by tester-3`), `deploy.ps1`.
2. `x3\keep\x2-segments.txt` over the copy's `segments\my-segments.txt`.
3. `start3.py`, `small.py`, `regback.py`, `slot.py 5`, `ldr.py 511` (last number loaded 509; replace 509 in `*.py` and `out\n.txt`).
4. `setting features.<Timing|Views|Collectibles|Paint|Game|Online> on`, and `call BepInEx_Manager OverlayPlugin._host._modules[mainwindow].AnswerFeatures tester` (answers the first-open box). Do this before the e2e too: start the game, set them, then run the suite; its `launch` keeps the config.
5. The boss room: `call EndgameEntrance/LoadEndgame SceneLoadTrigger.SetCanLoad true`, then `.ForceLoad`, 8 s, `tp -398 -348 432 180`. Without it a replay of the boss shows no boss.

New, **built but not run in game**: probe `W.Wx` (which rain objects are on, drops alive), `W.Cost <n>` (ms for one reading of the sky; the recorder reads twice a second), `W.Fly <0..7|-1>` (holds a fly key of the free view for the probe, 0 = forward, -1 = off), `W.View` (camera place, time scale). Scripts `recx.py` (records a run), `rain1.py` (heavy rain from 8 s, shots `rl0` to `rl4`), `dusk1.py` (over dusk with the clock 12 times as fast, shots `dl0` to `dl4`).
Rain, from the build thread, not tried: `AllOff()` then `TurnOn(3)` outdoors under 160 m, wait 5 s, look level at something dark, `Scene.RainTypes.RainHeavy` active; end with `AllOff()` and `Raining = false`. `ForceRain` only rains about 40 s later.
Run and used: `w78.py <spot|none>` (boss.run watched and logged), `w78b.py <runs...>`, `an78.py`.
