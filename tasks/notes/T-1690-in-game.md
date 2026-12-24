# T-1690 in game: an official run's keys, quick slots, deaths and pauses

Uploads off or to the local site only, keys and tokens empty in the test
config, one backup of the slot. Read `Replay keys:` and `Replay runner:` lines only.

1. Run file alone (`deploy.ps1 -NoPractice`), a new game as an official run.
   Before the clock starts the log has `ActionRecorder: N action end(s)`. No
   `Replay keys: what is pressed is not recorded` line, now or later.
2. In the run: walk, jump, crouch, swing, light the lighter, change a quick slot
   (1 to 4), craft one thing, open the pause menu for about 5 s, die once if the
   category goes on after a death. Finish. Note `Replay keys: the run recorded K key
   change(s), Q quick slot change(s), E thing(s) that happened` (all above 0) and
   `Replay runner: ... ms at the most` (under 1 ms; it was 0.22 to 0.89) and the mean.
3. With the practice file, watch it: INPUTS lights each key as it was pressed,
   ACTIONS and the bar show the pause (closed after about 5 s), the crafted thing
   and the death, each once and at its time.
4. The same run on a spot with the practice file loaded: the same kinds, each mark
   once (not twice), keys as before. A recording (RECORD, Dev build) with a pause in it:
   once too. A restart from a checkpoint after a death: the new try has no death mark.
5. Send the run of step 2 to the local site: its page shows the marks and its
   `.run` has a `keys` line. Note the packed size.
