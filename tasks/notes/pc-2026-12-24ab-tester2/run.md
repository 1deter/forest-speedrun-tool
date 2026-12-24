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

## Gate 4: both files PASS, the run file alone still to do

`e2e.py --by tester-2`, both files in: 7/7 passed (launch, restart, timed, restores, tabs, runmode, inventory_fps); slot unchanged, config put back.
`runmode` there only checks that an official run is refused with the practice file loaded. **Left:** `launch` and `runmode` with the run file alone (needs the local site's address in the config).
