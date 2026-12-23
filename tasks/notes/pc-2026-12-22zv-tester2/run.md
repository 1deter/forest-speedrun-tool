# PC tester-2, 2026-12-22 from 23:50 UTC

Game copy 2, Slot 4, 1920x1080 windowed, Dev builds. Follows `pc-2026-12-22zu-tester2`.

| What | Commit | Result |
|---|---|---|
| T-1222, unfinished wall | 45c5a6e9 | **no fault**: the white block came from my own tools |
| Fight beside it, 7 moments | 45c5a6e9 | PASS but for the blood below |
| Clean cannibal red with blood in the replay | 45c5a6e9 (seen, cause proved on 22153e96) | **FAIL** |
| PR 142 step 24, skin colour at 100 % and 0.67 | 22153e96 | PASS (cold skin not covered) |
| T-1342, pale cannibal | 22153e96 | PASS, no "read back off" line |
| PR 142 step 25, watcher's side | 22153e96 | PASS |
| PR 142 step 25, the runner's lamp | 22153e96 | **FAIL**: dark |
| PR 142 step 26, health | 22153e96 | PASS (Quick load or restart during a replay not done) |
| T-1210 steps 11, 13, 14, rest of 8, 12d | - | not started |

## The wall (`wallop.jpg`, `wall_live.txt`, `wall_copy.txt`)
The probe's `~Rep At <t> <view> <opacity>` wrote ReplayOpacity = 100; the scale is 0 to 1. The copy's `_TintColor` alpha was 7.840 instead of 0.078. Same moment at 1, 0.5, 100, 1: outline, outline, white, outline. Mesh, place, scale and material as in the run; five logs, none double. Other differences, without a visible effect: layer Default instead of TransparentFX, light probes on instead of off.
Copy 2's config held 100 since about t27, so replay pictures of tester-2 since then were taken at 100. `R.py`, `pw.py` and `wall.py` now write 1; `ab12 arms bagw fight fight2 hi2 m12 mark old online s10b s10d seekw thr watchc white woodw` still write 100.

## Blood (`blood.jpg`: run, replay, replay with the damage cleared, blood on the screen)
Skin `EnemySkin_Male2`: material `_Damage1-4` 0.4 / 0.6 / 1 / 0. The live block holds 0 for all, `ActorReader.ReadLook` records only `_Color`, so the copy shows the material's own. Writing 0 into the copy's block (`~Q Clean ForestOverlay_Actor_mutant_male`) makes it look as in the run. `EnemySkin_FemaleSkinny` has 0.07 and `EnemySkin_Female_Painted` 0.08 in the first. The skin is rolled at each load.

## Skin (`pale_zoom.jpg`: run, replay, replay cleared)
- Runner's arms and head: `_Color` 0.671 live, 0.670 copy.
- Pale one: 0.610 / 0.730 / 0.815 live, 0.612 / 0.729 / 0.816 copy, `EnemySkin_Pale` on both; grey within 6 of 255.
- `Stats.IsCold true` did not change the live skin in 3 s.
- Blood on the screen: missing in one paused picture 0.4 s after a jump (5.48 s), there when the same run played, and there in another run's paused picture. Not looked into.

## The dive's lamp (`cyan.jpg`: dry, wet 1, wet 2 in three views, own next dive; `dive-lamp.jpg`; `lampw.jpg`)
- `LocalPlayer.WaterViz.LightGO` = `player/player_BASE/LookObject/MainCamNew/mouthpiece/Rebreather Point light`; in a WATCH `MainCamNew` is `ForestOverlay_CamStandIn`. `mouthpiece` is off without the rebreather, then no lamp shines, in the run either.
- Runner's lamp: run orange ground and cyan mouthpiece, replay dark, jumped to and played, own rebreather on and off. Lights within 6 m of the camera while it played: none. The `sx|` lines were not read (packed file), so recording or showing is open.
- Guess, not checked: the copy's lamp hangs under a mouthpiece that is off.

## Health
40.5 before, 41.3 after 15 s of replay with no start load, then the normal healing towards the target 75. With a start load ended by `go`: 43.3. Stamina, energy, food, water as before both times.

## Handover
Next: T-1210 steps 11, 13, 14; the rest of step 8; 12d with held meat and fish; then what is "not done" above.

- Tools `C:\ForestCopies\t42\tools` name the checkout affectionate-turing-6b3cab (build `tools/BridgeMcp` in your own and change the name in `mcp.py`, `build.sh`, `click.py`, `il.sh`, `step.sh`, `t1017.py`). Write `.forest-root` (`C:\ForestCopies\2`, `slot=4`) there. Last probe number 715 (`n.txt`). Originals `t42\keep\start42`, my runs and log `t42\made43`. Dev builds `t42\dll\45c5a6e9`, `t42\dll\22153e96`; `build.sh <commit>` makes another in 3 s.
- Start: `dll.py <commit>`, `spots0.py`, `cfgset.py dead`, copy Slot4 from `76561197966559397\SinglePlayer` to `0\SinglePlayer` (Steam is not running), `mcp.py game action=launch`, `up.py`. For the fight also copy `keep\s-16a000000001.fosave` to the copy's `savestates\segments`.
- `wall.py`, `sk.py run|watch`, `pale.py`, `blood.py`, `dive2.py prep|cyan`, `hp.py`, `lampw.py`. New in the probe: `~Q Skin <path part> <file>`, `~Q Clean <path part>`, `~Q Lamp`, `~Q Lights <m> <file>`, `~Q Dmg <file>`.
- `f` in `out\<tag>.json` ends in `.run`; the file is packed to `.run.fpk` a little later.

State: game closed, lock game-2 free, plugins, patchers, spots and runs of copy 2 put back and compared, my Slot4 copy removed, Slot 4 not saved to, checkout unbound. The config is the original but for ReplayOpacity, now 1. `runner.txt` not touched. Tester-1's game was still running, so the window size is theirs to put back.
