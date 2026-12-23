# T-1691 in game: no longer reading in a run as an item is first held

Uploads off, keys and tokens empty in the test config, one backup of the slot.
Read `Replay runner:` lines only.

1. Run file alone (`deploy.ps1 -NoPractice`), a new game as an official run. Before
   the clock starts: `ready to record this player and N item(s), listed before a
   run in X ms, Y ms at the most in one frame.` Note N, X, Y (Y up to about 12
   is the player itself). No `not recorded` or `could not be listed before` line.
2. The same 55 s as for T-1079 (walk, jump, crouch, swing, lighter, three or
   more weapons, each for the first time in this load). Finish.
   `the run recorded ...`: the most should be under 1 ms (it was 1.81 and 2.28).
3. Its replay with the practice file: weapons, the lighter's flame, a burning
   torch or molotov and feathers on a weapon show as in the run. One item that
   was never held before the run must be among them, and the camcorder with a
   film playing, if the save has one.
4. Load a save and start a run at once, within 2 s, and take out a weapon: its
   replay shows it (this run lists as it goes; its most may be over 1 ms).
5. By eye, standing still 2 to 5 s after a load: no stutter.
