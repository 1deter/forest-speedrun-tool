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
