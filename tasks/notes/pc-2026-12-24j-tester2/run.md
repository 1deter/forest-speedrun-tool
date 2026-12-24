# PC tester-2, second session, 2026-12-24 from 08:42 UTC: v0.24.504, the rest of T-2095 items 5, 7, 9

f3e457d8e, Dev build (calls itself v0.24.503), copy 2, build id 12345678, slot 5. Uploads off, keys empty. Goes on from `pc-2026-12-24i-tester2/run.md`. Files: `C:\ForestCopies\t62`.

## Item 5, the rest

| T-2153 | State |
|---|---|
| 5 | PASS. Own body 6.4 m from the second bush, outside its sphere: upright up close 1 s and 6 s after the replay was ended in it (by the module's `ToggleReplayCamera`, not a real ESC), after RESTART, and after a Quick load during the replay. As many bushes as before (4), visitor parked, no exception |
| 6 | PASS, the rabbit only from code. Run `e2e-seen6` walked where a deadfall, a spiked wall, a swinging rock and a rabbit trap were then built, by the Cave 5 door and into the pond. In the replay `sprung` stayed false on all four, the door did nothing, one splash and one noose sound, both in the run file. The noose is the slot's own rope trap, sprung by the runner in the run |

- Rabbit: one was spawned on the path, but none was found near it during the replay, so its reaction was not seen. Layer 1 does not meet the animals' layer (T-2153-answers.md).
- A `bird_flyaway_small` that is not in the run file came in 2 of 3 replays with the visitor's collider on and in 0 of 2 with it off. `lb_Bird.OnTriggerEnter` answers only to the tags `lb_bird`, `soundAlert`, `enemyRoot` or a
  `pushRigidBody`; the visitor has none, so it should be chance. Too few replays to prove it.
- Once, right after the first replay ended, the own body moved up to 6 m by itself several times within a minute, with no key pressed (last input 3 minutes before) and no pad connected when looked at. Not seen again in two tries with the
  body's place read for 25 s, one after a replay and one without. Cause unknown.

The drift (last point above) is **I-1204**. It was seen about 08:47 UTC, two minutes after tester-1's last real input (08:45:02). Just before: the first replay of `e2e-bush3` was ended by the toggle at about 19 s and the
own body put at 661.3, -691.5, 3.8 m from the nearer bush's middle and 6.4 m from the other, on level ground. With `Rigidbody.velocity` and `FirstPersonCharacter.inputVelocity` read afterwards: both 0, body still.

## Item 7, run C (`e2e-hitC3`, 36.0 s): in part

The hits are four calls at once of `PlayerStats.hitFromEnemy 12`, the method a cannibal's weapon calls; **no cannibal hit the player**. Two tries with spawned ones gave no hit (they ran off, or stayed switched off).
`BloodAmount` and each camera's `prevBloodAmount` were written every 0.03 s in the run, pictures at 8 moments.

| T-2252 | State |
|---|---|
| 1, 2 | PASS in the pictures: paused, jumped to 8.41, 25.85, 10.08 (red) and 5.27, 34.34 (clean), also clean to red. Redness of the whole picture: run 32.0 / 32.2 / 23.9 / 22.6 / 22.7, replay 32.9 / 34.2 / 23.1 / 21.9 / 22.4. The view camera's `prevBloodAmount` was NOT read (cut off by my own output) |
| 5 | **FAIL, I-1205**: the bag opened at a red moment is deep red at the edges in the run and nearly clean in the replay, paused after a jump and played. At 16.75 s the bag camera's value is 0.500 in the run, 0.323 in the replay; at 21.7 s 0.001 (effect off) against 0.070 (on) |
| 6 | No `blood in a paused replay`, no `not found` among the lines looked at (exceptions and the replay's known faults); the whole log not searched for the two texts |
| 3, 4 | NOT DONE |
| T-2251 1 to 4 | NOT DONE |

- **I-1205, cause read from the run file:** `sx` lines come every 0.04 s, but none is written while the bag is open: 16.339 s (0.689, still rising to 1.5) is followed by 23.078 s (0.000). The replay draws a straight line between them. So
  the fault is in the recording: runs made with this build keep it, whatever the replay does.
- **I-1206, not looked into:** a recorded crow's copy (`ForestOverlay_Actor_animal:lb_crow`) sits at 649.9, 93.4, -691.6, 1.5 m in front of the runner; its dark wing is in the replay's pictures at every moment outside the bag and in none of the
  run's. Pictures `t62\d.jpg`, `t62\e.jpg`. To settle: where the run file's crow is at 5.3 s, and whether the live one was drawn there.

## Left, in this order

1. **Item 7:** T-2252 3, 4 and the log of 6; T-2251 1 to 4. Run `e2e-hitC3` will do.
2. **Item 9**, NEW RUN E, not begun. After ESC own fire and food go on from the start state; the parked visitor is right.
3. Not blocking: questions 15 and 16 and the three on the house's size (T-2252.md); T-2153 3's rest and 8.

## Set up again

As in the last session, with `t62` for `t61` and this checkout's path in `t62\tools\g.py` and `t62\al.sh`. `python launch.py` fell over at Unity's start window; `python relaunch.py` pressed Play.
- `c1.py`: `dll5()` loads `t62\probe5\out\Fp5.dll`; `b5("Blood")`, `b5("Skin")` (`_Damage1` to `_Damage4`, armour, health), `b5("Rec <file> <seconds>")`, `b5("Stop")`. Long answers are cut at about 200 characters: use `Rec`.
- `c4.py` = the paused jumps, `c5.py` = the bag, `dec.ps1 <spot> <out>` = a run file as text.
- `restart` the spot and `SelectComparison Best` before each WATCH. The noon light is `TimeOfDay 0`.
- `al.sh` needs `alone`, which is refused while another tester's game lock is held; the replays here were ended with `ToggleReplayCamera`.

## End

Copy 2 closed, game-2 free. Saves folder 0 the same as at the start. Uploads off, keys empty. Backups: `saves-backup-t62-start`, `t62\config-start`. Left in copy 2: spots and runs `e2e-seen6`, `e2e-hitC`, `e2e-hitC2`, `e2e-hitC3`,
savestate `e2e-t62-ql`. The window size (2560x1664) is still to be put back when the last tester ends.
