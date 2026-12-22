# PC tester-2, 2026-12-22 from 11:56 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22ze-tester2`. Uploads off, speedrun.com key empty.

## Sound probe (T-1190 step 1, for T-1196) at 070ca35e4: PASS
One patch on `EventInstance.start()` sees the sounds asked about; whole lists in `sound-report.txt`, tools `snd.py`, `snd2.py`.

| Done | Seen |
|---|---|
| Walk 8 s, run 6 s | `event:/player/foots/foot_rock` 17 and 13 |
| 2 jumps | `foot_jump_default`, `jump_vox`, `player_land`, 2 each |
| 5 swings at nothing | `axe_whoosh`, `player_swing_melee`, 3 each (5 presses 1.5 s apart; whether 2 presses made no swing was not checked) |
| 3 presses at a tree | 1 swing, 1 `combat/weapons/axe/axe_plane_hits_tree` |
| Bag, book, 2 pages | `open_bag`, `close_bag`, `notebook_open`, `notebook_close`, `notebook_pageturn` 2 |
| Pickup (hairspray; no stick near) | `player/actions/pick_up`, `new_pickups/pickup_aerosol` |
| Timed bomb | `combat/bombs/tick`, `combat/bombs/explosion` (emitters, not one-shot), `player_throw_ball`, `rock_whoosh` |
| 40 s among cannibals | 1199 starts = 1809 a minute; steps, rattles, whooshes, voices |

- Cost of reading one: 0.016 to 0.031 ms mean, 1.06 ms worst (the first run). In the fight 1199 x 0.016 ms = 19 ms in 40 s. Another game was running, so the times are rough.
- 0 unreadable. Ways in: emitter 9 calls, animation 1119 calls, private PlayOneShot 47, against 241 starts. The animation calls without a start fit `playFMODEvent` leaving early when `ShouldBeCulled` says so (read in IL; not matched call by call).
- `Play` of the footstep and of the blast: both answered "played". HEARD: not checked, I have no ears here.
- Not one-shot, so they need a stop as well: `bombs/tick`, `bombs/explosion`, `mutant_running`, `mutant_sleeping`, `breathe_exert`, wind, water, `bird_small_fly`.
