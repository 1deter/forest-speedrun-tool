# The gate of v0.24.514 on the PC, 25 December 2026, third session (tester-1)

Candidate 338f6e68, Dev build deployed 08:55 UTC, both files, the game copy, slot 5 (folder 0), 1920x1080. God mode and no enemies on unless said.

## `T-2512.md`, session 0

"read" = `_logs`, the two shoulder models, the animator's `logHeld`, the right hand, about 4 s after, with a picture.

**Step 1: PASS, twice.** Own game: no logs, the axe in the hand; WATCH `e2e-g-suit` (two logs seen in the replay), left by the switch and by the real ESC key:
0 logs, both models off, `logHeld` off, axe in the hand and seen. Back after 0.46 and 0.54 s. Log: `carried before the load: logs 2 -> 0`.

**Step 2: PASS.** Own game: two logs; WATCH `e2e-g-axr` (`e2e-g-ax3` has no run, so a copy of it was run once), ESC key: two logs, both models, `logHeld` on.
Both dropped: hands free, the axe back in the hand. In the picture after the replay the left hand is a little lower than after a plain RESTART.

**Step 3: PASS.** RESTART, no replay: 2 to 0, 0 to 2, 2 to 2, 1 to 2, 2 to 1: count, models and `logHeld` right each time (one log: one model).
Two to two: no change of the models in the 30 frames read after the load reported done (the frames of the load itself were not read). Sound: not listened to.

**Step 4: from empty hands PASS, from swimming FAIL (3 of 3).** Empty hands for 3 s, RESTART to the start with two logs: two logs, carrying pose.
Swimming (`FpCharacter.swimming` true) at 620, 40.5, -150, RESTART to the same start: 0 logs, no models, both hands empty. Log of it, the logs part missing
(on land it says `logs 2 -> 0, logs 0 -> 2`):

    Savestate restore start state of 'e2e-g-log2': held at capture: SnowShoes (kept), Warmsuit (equipped past its cap), 0 ms after the load, worn, ...

**Step 5: a Full load to no logs PASS, to two logs FAIL (3 of 3).** `restore NAME load`: from two logs to none: 0 logs, axe in the hand.
From none (twice) and from swimming to `e2e-g-log2`: 0 logs, empty hands, still so 5 s later. No line of the load names logs in the hands, only
`pickups - removed 3 the scene load since the capture brought back (taken before the capture: Log x2, Small Rock x1)`.

**Step 6: PASS.** Suit, lighter and two logs (`e2e-g-sl`), RESTART from two logs and from none: two logs, `logHeld`, lighter in the left hand, suit worn and shown.

**Step 7: PASS.** *Logs in the inventory* on: 3 stored, RESTART to 3, to 2, back to 3: stored 3, 2, 3, none on the shoulder, axe in the hand.

**Step 8, what concerns logs: PASS.** The whole list compared, ESC key, about 4 s after:
- `e2e-g-own1` (modern axe, rebreather, three bone pieces), WATCH `e2e-g-suit`: no logs left, the modern axe in the hand. Back in 0.51 s. Differences only energy, stamina, fullness, thirst, clock.
- suit and two own logs, WATCH `e2e-g-arm`: two logs, both models, `logHeld`. Back in 0.48 s. The same differences, and the axe's `damageAmount` 6 -> 5 (I-1530).
