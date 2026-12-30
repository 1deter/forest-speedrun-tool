# Session 2b: rounds 9, 10, 19 by hand. "tester-2", 2026-12-30, first load after 22:25 UTC

Dev build of 3467cabf6 (it calls itself v0.24.530), test copy 2, slot 5, one start. Before the load the slot list was looked at: ANONYMOUS, build id 12345678 (`slot-list.jpg`). Steam was not running at the start of the session nor at its end (not closed by this session). Played with `play-hands.py`; output `output.txt`, every piece's answer `pieces.txt`, the pieces `tools/` (p1 to p4, p6 to p15 were played; **p5 was not**). Ended early: the session reached its size cap, not the game's half hour.

| Line | Result | What was seen |
|---|---|---|
| 9 step 2, by its script | PASS | 36, 33, 36, 33, 36 panels over five RESTARTs |
| 9 step 2, cave boards chopped (the 36 the game's list leaves out) | PASS | one real swing of the plane axe broke 6 of 36 (they have 0 health, so none can be "hit once"); RESTART: 36, the picture as before (`cave.jpg`: before, broken, after) |
| the same at the row (39.5, 82, 668.9), boards of 50 health | PASS | six real swings: 6 of 14 broken, 8 chipped (40 to 10 health, two of them at 40 = hit once), 7 of them turned; RESTART: 14, all 50, none turned (`row.jpg`) |
| 9 step 2, a cannibal's limb | seen in part | a captured male killed by `EnemyHealth.Hit`, a leg cut by `DamageCorpse.CutDown` (the game's calls, not the axe): body parts 5, then 4; RESTART: no body, no part, two live males as captured (`limb.jpg`). The loose leg itself could not be made out in the grass, so "the limb gone" rests on the lists |
| 9 step 2, a zone's plant | NOT PLAYED | no plant of a zone found: at (421, 78, -38), 14 m from `Greebles/Greeble_ferns`, `CutPlant`, `CutBush2`, `BushDamage` within 40 m: none, the zone's 50 places empty (the first is null) |
| 9 step 3, glider crash (T-1063) | NOT PLAYED | a way in below |
| 10 step 4e, save in the endgame (T-1408) | NOT PLAYED | |
| 19 step 6, line at the feet (T-1149) | NOT PLAYED | `tools/p5.py` is a draft |

Closed: T-1090. T-1046 stays open for the plant.

## Seen beside it

- **A skull on a stake in front of the row of boards is not back after RESTART.** It stood in the picture taken right after the capture, was gone after the axe swings, and still gone 3 s and more after RESTART (`row.jpg`, left and right). What object it is was not found out. In the inbox.
- After `EnemyHealth.Die` by call (he stayed standing) and a RESTART 5 s later, the same cannibal (same handle, still `deadBlock`) stood at the place of his restored one. A forced death that never played, so no proof of a fault; a RESTART in the first seconds of a real death is worth a look.

## For the next tester

- **Kill:** wait near him first, `set <h> EnemyHealth.Health 1`, `EnemyHealth.Hit 5`, 6 s, then `type DamageCorpse 80`. `Hit 500` and `HitReal 500` from 19 m did nothing.
- **Glider crash, why the forced one gave no stagger (read in the code, not tried):** the bridge's `tp` calls `EndFall`, which cancels the next hard landing for 30 s (`DeathTools._landingArmed`). Put him up with `set player Transform.position x,y,z` instead. The game sets `disconnectFromGlider` itself in `FlyWithGlider`; the landing must be over 28 down, 32 at the most along, in the air over 0.75 s.
- The slot list: a `UILabel - Slot Num` under `Panel - SP Save slots`, `Transform.parent.parent.parent.parent.gameObject.SetActive true`, `shot`, then false.

PC after it: the copy closed, lock `game-2` free, checkout off the copy. "The saved window size was 1920x1080" is the known reading from inside the app: `window-size.py show` says 2560x1664 before and after; a size kept earlier is still kept, not touched. No Windows Firewall question seen.
