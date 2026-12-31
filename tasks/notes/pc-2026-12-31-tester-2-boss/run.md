# Tester-2, 2026-12-31: the watcher's own living boss under a boss replay (T-2835)

Test copy 2, slot 5, Dev build of e6168efb1, single player, by `boss_round.py.txt` over the bridge (not a round of the plan; the kept file is
its last state, it was changed between the sittings). A replay was left by the camera's own switch, which ends it as ESC does; the real ESC key was not pressed.
A FAIL in the outputs that says something else than the table is explained under it.

| Step of `../T-2835.md` | Result |
|---|---|
| 1 | PASS: log `live enemies 1 hidden (the boss too)`; one copy, none of her own 19 renderers on; first person, third person, free camera show one boss (`in-the-fight.jpg`) |
| 2 | PASS: twice 10 s apart 0.0 m moved, 0 of 19 renderers on, health 190 and states the same, no babies |
| 3 | PASS: 0.0 m from her place, health 190 before and after, all 19 renderers back, the same music event still playing; then she attacks (eight hits on him, god mode off). In a later sitting, after three replays, an axe blow took her from 363 to 358 |
| 4 | PASS: WATCH with `weaponRightLeg` and `weaponRightLegUpper` on: the same two on right after leaving, off within 0.4 s; 0.07 m, health same, music playing after nine WATCHes in a row; then she walks and hits; at her feet for 10 s one hit, in `doCloseAttack` |
| 5 | PASS: WATCH from the start box, her in the seat: 0 of 20 renderers on in it, 20 after, 0.0 m moved; the run began in the fight, so its copy fights and nobody sits. Afterwards the cutscene, her change, the music and the fight as always (`seat-and-change.jpg`) |
| 6 | PASS: alight (`onFire` true), no flames where she stands (`alight.jpg`), afterwards not burning, health 363 both times. Blood 0.0162 before, 0.0189 after: not the same to the digit, not visible |
| 7 | PASS: `CharacterController` on, off, on; `playerCollision...` 5 on, 0 on, on again; nothing of hers but `weapon...` on in the replay. Weapon colliders on when WATCH began stay on through the replay and right after it, none is added by leaving |
| 8 | PASS: WATCH 12 s into her change, left again: the scene goes on to its end, he can walk, she is changed, the music plays |

FAIL lines that are the script's:
- output 1, `1n`: `weaponHead` was off before WATCH and on when read some frames after leaving: she goes on with the swing WATCH fell into (`doCloseAttack`), later readings have it off.
- output 1, `1p`: she turned 0 degrees because he was put back at the same side of her each time; the hits are there. `1q` (and output 2, `4a`, before any WATCH): no axe blow landed, so it says nothing.
- output 1, steps 4 and 6: void, step 1's clean-up had unloaded the lab, which also ends the music. Played again in outputs 2 and 3.
- output 2, `4b`, `4g`: the script wanted the weapon colliders off during the replay. That is not how it is built; output 3 has the right line. Off again within 3 s of leaving there.
- output 2, music lines: there was no music before the first WATCH either (below), so they say nothing. Output 3 has them with music.
- outputs 2 and 3, `5a`, `8a`: the replay did not open because of the script (no spot begun; then a run still going).

**Seen beside it, not from this change as far as seen (inbox):** twice an overworld Megan (`girlMutant(Clone)0`) was alive on the surface.
The first time (first sitting, void, its output not kept) the cutscene in the lab ran to its end and the Megan in the seat did not change: no fight.
The second time the script destroyed the other one first: she changed, but no boss music. In the three visits without one all was right. Cause not proved.

**PC:** save folder the same byte for byte as before (`C:\ForestCopies\keep-tester2-1231-0320`), nothing put back. The game's saved window size was already 1920x1080 at the start.
Rounds 36 `--only 3`, 58, 44 `4k`, 16 `2k`: NOT PLAYED, no room left in the session.
