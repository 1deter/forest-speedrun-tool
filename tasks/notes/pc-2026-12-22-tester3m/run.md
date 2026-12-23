# PC tester-3, fourteenth start, 2026-12-22 from 23:32 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build 45c5a6e9, 60 fps cap, two other games running. Continues `pc-2026-12-22-tester3l` (6157fdd38). Stopped at the context cap in the first item of the list.

**Steam is not running.** The game then reads `LocalLow\SKS\TheForest\0\SinglePlayer`, and loading a slot that is not there silently starts a new game in the plane (HUD cameras off, "PRESS TO SKIP"). Copy only `Slot5` there before `up.py`, take only it away at the end.

## PR 139, the inventory in a replay (T-1281), a new run of 51.8 s
24 pairs of pictures, all looked at; five in `bag-45c5a6e9.jpg` (run left, replay right).

| Step | Result |
|---|---|
| 1, mouse pictures on the item card | PASS: axe, stick, water skin, soda (EQUIP, COMBINE, DRINK) |
| 1, mat hints | PASS: REMOVE ALL with G and its backing; EQUIP and REMOVE on a hovered mat item; six moves straight from one mat item to the next keep the right ones; COMBINE on the cog; gone with the bag closed |
| 1, just after a craft | A lag: at 44.37 s the replay has REMOVE ALL alone where the run has EQUIP and REMOVE too; right 1.2 s later. How long exactly was not measured |
| 1, grey cog | **FAIL**: there, but turned. Bright half below in the run, on the right in the replay |
| 1, the cog's filling part | At a half in both (`fillAmount` 0.5). Not seen at another value |
| 2, house marker (`house.jpg`) | PASS: none over the bag at 6.9 and 19.2 s; there with the bag closed and after ESC. In the replay only its yellow window shows well, the white roof hardly (at 1.0 s too, before the bag was opened) |
| 3, log | PASS: `card 0 with 23 piece(s) ...; card 5 with 15 ...; card 6 with 2 ...`, `70 of 70 recorded part(s)`, nothing "not found" or "not in the game" |
| The watcher's own bag | 0 of 1709 facts differ after ESC and after opening the real bag |

**The cog's cause** (`cog.txt`): the game's `CraftingReceipeBacking` stands at z 285 degrees, the copy at 0. `UiStage.Make` sets `Body.localRotation = Quaternion.identity`.

**The low card's cause** (`card.txt`, `vp.txt`): the card's copy has its own camera at y -2400, and `Camera.ViewportToWorldPoint` is inexact there. A test camera with the same settings:

| Camera at y | Stick card off by | Axe card off by (px of 1080) |
|---|---|---|
| 0 | 0.0 | 0.0 |
| -2400 | 7.8 | 4.4 |
| -3400 | 3.2 | 14.8 |

What the test gives at -2400 (0.66016 and 0.00366 above the camera) is where the replay's card stood (0.660 and 0.004); the run's stood at 0.68502 and 0.01775. In the run the card's height is the same in Update, LateUpdate and onPreCull. Not tried: any fix. A place worked out from the field of view and the distance, set as a local position, needs no matrix.
`ActionIconCams` draws the card in the run by the pixel places in `card.txt`; it was not switched off to see.

The first run (`c1`) was recorded in the plane by mistake: do not use it.

## The watcher's own fire (T-1196, last section): NOT DONE
`own.py` ran, but the axe never burned: it had no cloth after `set RightHand.ActiveBonus BurningWeapon`, so nothing was tested. Give it the cloth first (`fire1.py` calls the probe's `Fs Cloths` before and after; or equip item 105, the stick with cloth). Ids: flare 43, chainsaw 261, its fuel 262, molotov 71.

## Not done, in this order
1. T-1196's last section, then T-1193 step 2 (the book opening and closing).
2. PR 153, the collision filter (T-1066).
3. The lit lighter after a Full load; `ww.py` five more, looking at the pictures.
4. PR 145 step 12 (`s12.py rec`, then `s12.py watch`).

## State and how to go on
Game closed, lock game-3 free, config and `my-segments.txt` put back, `0\SinglePlayer\Slot5` taken away (tester-2's `Slot4` left there), `runner.txt` not touched, shared window size 1920x1080 as found. Keys: `Token`, `TokenSite` and `SpeedrunKey` empty.
1. As in `pc-2026-12-22-tester3l/run.md`, with worktree name `focused-hypatia-da3b3e` and probe number 540 to replace by 541.
2. `up.py big` gives a window of 2899x1639 for the bag's pictures, `up.py` alone the small one.
3. New in `x3\tools`: the scripts here. `bag1.py <tag>` records, `bagw.py <tag>` watches; `x3\runs\bag2.run.fpk` with `x3\keep\bag2.json` is this run. New probe classes in `x3\rprobe\R.cs`: `Bag` (tester 2's), and those in `probe.cs`.
4. The bridge cuts long answers: let a probe write to a file.
