# v0.24.512 candidate dba1ad165 (T-2112), what was left, "tester-1", 2026-12-25 from 03:20 UTC

Main install, Dev build of the frozen commit, exe start with Steam closed, saves folder 0 (the game's own slot path says `TheForest/0`), 1920x1080 window, sends off, site token and speedrun.com key empty, `RecordActors = true`. No evidence was recorded on any task.

## Gate 1, T-2541: lit at the first strike 8 of 8
One start, 8 Full loads, `T-2112/09_session1.py` step 1; all readings in `loads.json`, pictures of loads 1 and 5 in `lighter-loads-1-and-5.jpg` (flame on in both).
Count goes to 9 with the `Equip` (0.76 to 0.81 s after the load's end), the flame is on 0.46 to 0.63 s later and the count at 0. It never went to 10 or more, so no strike failed.

**The script itself says FAIL for loads 3 and 7.** It reads the count and the flame in two steps, one after the other, and asks for `9, off` followed directly by `0, on`. In these two one reading fell between them: `9, on`, and the very next reading was `0, on` (0.03 and 0.18 s later, one reading apart). The flame came on 0.49 and 0.46 s after the 9 as in the others. The check should accept `9, on`.

Load's end to the stop 1.62 to 1.74 s (limit 2.1), worn, line and hands right 8 of 8, no exception.

## Gate 7: PASS
Whole suite 8 of 8 (both files); `launch` and `runmode` with the run file alone 2 of 2. One exception, the allowed `Steamworks is not initialized`.
