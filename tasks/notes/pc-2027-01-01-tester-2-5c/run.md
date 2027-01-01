# Sitting 5b's last step (the spike trap) and sitting 5c. tester-2, 2027-01-01

Dev build of 4acaf1872 (version 546's code; it calls itself v0.24.545), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, address a local site. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`.
"Differ" = meshes, flames and lights that differ between the run's list and the replay's at the same moment.

## Result

| Task | Result | Seen |
|---|---|---|
| T-1580, a cannibal in a spike trap | PASS for the trap, one new fault with the victim | Spike wall built before the run, a cannibal called in with `run_report.spawn` walked into it: set and sprung at the run's moments. What differs in the lists: the skull icon (drawn apart) and the club he dropped 3 m off (known, I-1700, now seen in game) (`spikes.jpg`) |
| the victim | FAIL, played twice (I-1725) | In the run he hangs a good half metre to the left (by eye) for some seconds, then jumps to his last place; the replay has him in the last place from the first picture on. Second play: run left at 15.95, 17.39 and 18.82 s, right from 20.25 s; replay right at all of them (`body.jpg`) |
| T-1891 1, the save loaded through the title | ANSWERED: the tool ends the run there | A wall of the save broken in a run, gone, the save loaded through the title: it stands again in the game (`title.jpg`, in order: back, gone, before). Log: `Run 'e2e-5c-title': aborted - left the level, the game went back to the title screen (not saved).` and `unfinished after 00:16.849 (left the level, ...) - kept for PB chance and playtime`. So no replay can hold such a load, and "once with two that stay" has nothing to show |
| T-1891 2, the raft | PASS | Rowed 25 m, then broken: 32 looks over the break, 0 meshes missing; at 11 of them compared one by one the 14 pieces are there once, within 9 cm of the run's (once 41 cm, in fast flight) (`rides.jpg`, lower three pairs; `tools/fly.py`). Six foam particles and the icon are in the run's list alone: foam is left out on purpose (T-2608, I-1562) |
| T-1891 2, the log sled | PASS for the push, the break CAN'T BE PLAYED | Pushed 12.7 m twice: whole, where the run left it, seen from behind, 5 m off and from the side (`sled.jpg`), by eye. It has no `BuildingHealth` nor anything else that breaks (its parts listed in pieces 20 and 22) |
| T-1588 4, on the water | PASS | A dock in the lake at the shore, passed eight times walking and eight times running, recorder on and off by turns: no frame of 20 ms or more in any; mean 4.030 ms with, 3.983 without (walking), 3.974 and 3.880 (running; he ran against the dock). The recorder itself 0.03 to 0.05 ms a reading, worst 0.27 (`dock.jpg`). No houseboat: it hung the game in an earlier test |
| T-1588 22, `ReplayBuildingScene` off | PASS | The fire burns, flies apart, is gone, no whole fire among the logs. At the break the run still has flame and smoke, the replay has none (`fire.jpg`) |
| T-1588 22, `RecordBuildings` off | FAIL for the break (I-1726) | Burns and is gone as in the run; at the break the replay shows a large plain white box in front of him (`fire2.jpg`). No exception. Only with this setting off, which is not the default |
| T-1588 14, the file's table | DONE | Below |

## The run file (T-1588 14)

`BuildProbe Sizes`, bytes: as text, then packed (each kind by itself). The largest `.run` here (202,300, an older one without building lines): `xf` 85,871 / 7,446, `v` 34,239 / 673, `xk` 32,448 / 2,202, `s` 14,517 / 425, `xp` 11,971 / 1,725.
The largest made today, 69 s with a dock and 8 walks (52,197 on disk, 677,220 as text): `v` 208,945 / 1,261, `s` 78,225 / 2,953, `xp` 67,854 / 8,829, `l` 49,840 / 1,432, `xk` 44,426 / 4,175, `bl` 37,866 / 2,911, `xf` 33,894 / 4,731, `af` 31,071 / 4,325, `ak` 22,988 / 1,805, `sx` 21,388 / 578, `nk` 16,069 / 3,108. All kinds: `output.txt`, pieces 28 and 30.
No run of ten minutes lies in copy 2, so this says nothing about a long one.

## The scripts

- `14.py` pushed the sled through the spot's end: the run ended at 7.9 s, so that play's FAIL (19 missing) is the script's. `21.py` does it from another plot and stands for it. Its `NOT READ` is the sled: the lists leave a sled out.
- `13.py` ends in `NotRead: the finish of e2e-5c-title`: right, the run was over.
- `15.py` works as written. `19.py` is the same with pictures close together. `23.py` put a dock on the lake's floor, `26.py` by the shore.
- By the game's own calls, not by hand: the raft's and the wall's break, the grip on the sled. No step needed the real mouse.

## Left

- Nothing of sittings 5b and 5c. Next: sitting 6.
- Not looked into: why the victim stands in his last place too early.

## The PC afterwards

Game closed by the script, locks free, Steam not restarted. Saves put back from `C:\ForestCopies\keep-tester2-0101-5c`, kept. Window size read: 2560x1664. Copy 2 holds both Dev files of this commit.
The log has no error of the plugin's own; the round's `PROBLEM` line about 1920x1080 is the known one.
