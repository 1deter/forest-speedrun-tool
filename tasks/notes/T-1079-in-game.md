# T-1079 in game: official runs record the runner

Dev build of the accepted commit. Uploads off, speedrun.com key and site token
empty in the test config, one backup of the save slot. Delete the test runs after.

1. `deploy.ps1 -NoPractice` (the run file alone). Load a save
   and wait 5 s. The log has one `Replay runner: ready to record this player,
   listed in X ms before a run.` Note X. No `Screen effects: not found`,
   `Held lights: not found` or `Body look: not recorded` line.
2. Start an official run from a new game with a category: the `ready to record`
   line comes before the clock starts, and no `Screen effects: not found` line
   comes with it or after it. Then for
   about two minutes: walk, sprint, jump, crouch, swing the axe, take out the
   lighter and light it, change weapon three times, look around with the real
   mouse, go under water if it is near. Finish it (F12, or the category's end).
3. The log's `Replay runner: the run recorded ...` line: looks, animation keys,
   parts of the body all above 0. Note the us a frame and the ms at the most.
   Expected: under 50 us a frame. If the most is over 1 ms, note it: it is an
   item listed as it first came to the hand, and can be done before the run.
4. Note the size of the new `.run.fpk` and the run's length.
5. Close the game, `deploy.ps1` (with the practice file), load the same place
   and WATCH that run from its attempts. In first person and from outside:
   the jumps, crouches, swings, the lighter's flame, the weapon in hand and the
   clothes are the run's, and the view turns as it did.
6. Frame time: the run file alone, the same two minutes with `[Runs]
   RecordRunner = true` and `= false` (alone on the PC): mean and the longest
   frames are the same within the noise of two runs each. Put it back to true.
7. With the practice file: a normal practice run and its WATCH look as before,
   screen effects too (bleed or dive once). Freecam or a replay on, off, then a
   dive: the lamp still shows.
8. Load a save in the middle of a run, if the run allows it, or die and reload:
   the replay's figure moves on after the load.
