# PC test, tester 2 (copy 2), Dev build of d9a90ab28 (reads v0.24.507, to be v0.24.509), 2026-12-24 from 18:40 UTC

Follows `pc-2026-12-24aa-tester2/run.md` (claude/project-thread-bfiuh1, 194a72025). Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off.
Scripts: `C:\ForestCopies\t80\tools`; the new ones are in `tools/` here. The checkout used is still `cool-morse-685aae`.

## Gate 6, the rest: PASS

Both files in, spot runs, no other game up, nothing placed in the save before. `p6.py stairs|wall|ten`.

| Case | Start | Dearest frame |
|---|---|---|
| a: stairs first, then a wall of 6 | the game started fresh | 0.10 ms after the stairs, 0.14 ms at the end |
| b: a wall of 6 first, then stairs | the game started fresh | 0.15 ms after the wall, the same at the end |
| d: a wall of 10 in one go (144 m) | the save loaded anew, the game not restarted | 0.16 ms, 10 pieces, each with its size line |

`ready to read one in 3.6 ms` / `3.8 ms` once in each start, no `getting ready to read one failed`, no exception.

## Gate 5, the rest: PASS

Run O (`a-c5e058c8412ae997`) on the local site of this commit, the run's own page and `/spot/newgame-e2e-new-game` with that run picked, the same view and times (2:08.9 and 2:43.1), flat and 3D from (655, 165, -770):

- Both pages draw the same boxes and markers at the same places, flat and in 3D. The three finished floors' boxes have the size the log gives (23.0 x 23.9, 17.6 x 17.8, 10.8 x 11.8).
- At 2:08.9 all six wall pieces are pale; at 2:43.1 the finished one is orange and its pale box is gone, the other five stay pale. The same in 3D.
- Step 5: hovering says `12.2 s · Wall (blueprint)` and `2:28.1 · Wall (built)` (own page). Nowhere "chunk".
- Step 6, by the spot's page: v0.24.507's run (1:40.588) has a floor of 21.5 x 12 there now where its `placed` had 6.6 x 6.2.
- Not seen: a floor that stays a blueprint (every floor finishes itself 0.2 s after the probe puts it down; by hand it could not be placed, see the notes before). Whether its box covers a real floor's logs was not measured beside the game.

## Gate 4: PASS

`e2e.py --by tester-2`, both files in: 7/7 passed (launch, restart, timed, restores, tabs, runmode, inventory_fps); slot unchanged, config put back.
`runmode` there only checks that an official run is refused with the practice file loaded.

**Gate 4, the run file alone: PASS.** `e2e.py launch runmode` with `ForestOverlay.Practice.dll` not in the plugins folder, the local site's address: 2/2, a clean official new-game run, known Steam build, no NOT OK but the bridge's flag. (A first try ran with the practice file still in, as the deploy had been cut short; it passed too and doesn't count for this.)

## Gate 1, the rest: PASS

- **Blood on a body and on the runner's screen** (`f8.py`, a spot run, `rp.py`: the run beside its replay): a cannibal with the game's own skin damage on all four places (`EnemyHealth.setSkinDamage`, not blows with a weapon) has the same red patches
  on head, chest and back in the replay; the blood on the runner's screen after its hits is there with the same shapes at the same moments, and gone where it was gone in the run. The axe in hand too.
- **The death that drags the player away, a Quick load during it** (`d_drag.py zzs`): `Death (Capture, GameDeath)`, the player on their back being dragged at 5.1 s, then the restart: `ended the game's death (dead; removed 2 cutscene object(s))`,
  done in 284 ms, no exception. After it: trees, grass, the camp fire's flames and the torch drawn, the camera's mask -134218019, Dead false, death count 0, the player walks, and 8 s later nothing has changed. One death, at one place, by day.

## Gate 7: the main part PASS, rain and smoke still to be looked at

`g7c.py gb 7.68` on run F recorded anew (`f2.py`, 9 recorded animals and enemies). Three live animals of the watcher's (rabbit, lizard, tortoise) put 1.6 to 1.7 m before the camera, their distance read back each time; time stopped for the two pictures in the own world, else they are elsewhere within 0.3 s.

- Own world before the replay: the lizard and the tortoise are drawn there (the rabbit not made out in the grass). Replay paused at 7.7 s, the same places: none of them drawn, no outline, hole or dark patch; the picture is the same as without them. After ESC, put there again: the tortoise at least is drawn.
- Log: 27 not drawn during the replay, `27 live animals are drawn again` after it. Blood on the runner's screen was in front of them.
- **Left:** the same with rain, smoke or flames seen behind them. In these pictures no rain and no flame can be made out, though `f2.py` asks for heavy rain. And one picture while the replay plays (they don't stay: at 0.25 s they were 4.5 to 6 m off).

## Handover (context cap, 19:10 UTC)

- **Gates:** 1, 2, 3, 4, 5, 6 passed. 7: see its *Left*. **8 not started.** After them, not holding a release: T-2310-in-game.md 2 and 4, T-2153.md 3's rest and 8.
- **State:** game closed, my local site (5086) stopped, `game-2` free. Plugin config as at the start (the address is the dead one); Slot 5 equal to `saves-backup-t80-start`. **Both files are deployed.**
  Left on purpose in copy 2: `segments/e2e.txt` and the runs `e2e-blueprints-*` of today; the last one, 190518, is the new run F (`t80\tools\last.txt` points at its pictures). The originals are in `C:\ForestCopies\t80\config-start` (4.5 GB, delete at the end).
- **`runner.txt`: nobody opens it.** The line of my local site (`http://127.0.0.1:5086`) may be in it; I haven't looked and didn't take it out. A tested script is to do that later.
- Folder 0's `Slot1` is in `saves-backup-t80-start` but not in the live saves; it was gone before my first start, I have not touched it.
- **How:** everything ran from the checkout `cool-morse-685aae` (d9a90ab28 built there, bridge and site too), as `g.py` and `ins.py` name it; notes from the own checkout. Then no moving of `game-copy.py` is needed. `rel.py` starts, `sl.py` shows the slot list (picture `t80\out\sl.jpg`), `close.py` closes.
  Don't cut `deploy.ps1`'s output with `Select-Object -First`: that stops the script before it has copied.
- **Gate 8:** RECORD with the practice file: `x_rec.py` records, places and finishes a wall and plays it back (it looks in `C:\ForestCopies\t73`); load a save with buildings just before it, then look at the log lines the list names, and go to the title and load again.
