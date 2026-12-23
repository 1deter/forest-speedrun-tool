# PC tester "tester-1", part 58, 2026-12-23: e394938e (Dev), the bug hunt's loads, spots and restarts

Main install, Slot 1 (a Hard save), through Steam, 1920x1080, practice file on. Goes on from part 57 (`pc-2026-12-23-tester-1bo`, on claude/project-thread-uox0ie). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

| Task | Result |
|---|---|
| T-1384, loads | 5 PASS (one with a fault beside it), 2 NOT TESTED |
| T-1383, spots | 3 PASS, 1 half, 1 FAIL, 3 not started |
| T-1385, restarts older then newer | 2 PASS, 1 FAIL (its second half) |
| T-1393, cleared times, untimed | 2 of 2 PASS |
| T-1390, empty pause menu | PASS, both orders |
| T-1422 | only 63956bd0: PASS |
| T-1381 (rest), T-1382, T-1387, T-1386, T-1388, T-1394, the rest of T-1422, T-1380's and T-1392's leftovers | NOT STARTED |

`Time.fixedDeltaTime` read 0.0167 (1/60) after every load and restart where it was read, some 25 of them; never 9.

## FAIL 1: d4d37c1c, a sapling stays away after a load (T-1385)
Sapling1_344 at 448.7 74.9 111.2. zsB captured beside it standing, zsA after it was cut (`CutBush2.CutDown` called over the bridge, not an axe).
- Same session: right each time. zsB `bushes: 1 back (cut since the capture)`, stands; zsA `bushes: 1 cut again (cut at capture)`, two sticks.
- Title, load Slot 1, zsA (cut, right), zsB: the log says `bushes: 1 back (every cut this scene - no mark from this world)`, but no sapling stands there: `CutBush2` within 4 m 0, nothing in the picture (`fails.jpg`, left), also 8 s later and after a trip 170 m away and back.
- Control, same steps but zsB first after the load: it stands (1). Then zsA, zsB: gone again. Seen in 2 separate loads.
- An empty `Sapling1_Cut(Clone)` object is left at the place by every zsA restart (3 after three).

## FAIL 2: 65e172de, "Delete not saved." though the spot is deleted (T-1383)
my-segments.txt made read-only, spot `test` (5 attempts) deleted: the page says "Delete not saved.", its runs folder stays, as wanted. File made writable, game restarted: the spot is NOT back, and its runs folder is left without a spot.
- The file on disk was already the new one, without the spot; the read-only copy had become my-segments.txt.bak. So the swap went through and only removing the .bak failed:
  `Could not save segments: Access to the path "...\segments\my-segments.txt.bak" is denied.` / `Practice: deleted 's-3a58ac22f1ef' here (the file was not written); any website copy stays.`
- The .bak stays read-only, and `Segments: could not tidy after an interrupted write of my-segments.txt: Access to the path ... is denied` came 6 times after it in that session.
- Read from the files and the log; the code was not looked at.

## Fault beside 0ac70328: the restart key keeps the first spot (T-1384)
The fix itself passes: `zlab` with a load, `zsur` picked the moment it was in game, restart key: NOT RESTARTED, "a load or a restore is running" (`fails.jpg`, right), he stays in the lab. A moment later the bridge's `restart zsur` goes to zsur and stays.
But the KEY pressed then, with zsur still the picked spot, restarted zlab: `Restart 'zlab': restoring its start state with a load.` Seen in 2 rounds (zsur picked over the bridge's `select`, which acts as a row click). Likely, from `PracticeModule.TargetSpot`: the place at the end of the hold stores the spot picked by then in `_selectedIdAtPlace`, so the pick no longer counts as newer. Not proved.

## T-1384
| Commit | Result |
|---|---|
| d71ed29f | PASS, the other way round (save Hard, spot captured on Normal): `in place cannot apply: the save is Hard, this game is Normal - the load sets it`, the game Hard again |
| 0ac70328 | PASS, with the fault above |
| 8e16251c | PASS: died 1.2 s after the first input; `SetupHold: a family setup went through`, 20 cannibals |
| b7d9fa8c | PASS: axe drawn, restart: `the right hand emptied for the capture's`; the lit lighter stays |
| 5eb888ce | PASS: start replaced twice, no .tmp / .bak; `ztn.fosave - put the previous copy back` at the start |
| fc712b53 | NOT TESTED. Tried with the red elevator instead of Megan; its ride would not start by `GotoRemotePoint` in a restored lab |
| bcb11fab | NOT TESTED: needs a run spot from the local site |

## T-1383
| Commit | Result |
|---|---|
| b14bc638 | PASS: from above and into a 0.3 m flat zone, no word of the end; back without the checkpoint: it says so |
| 2ca23691 | PASS: checkpoint 1 on zc1, then the key's action on zc2 loads checkpoint 2. Called over the bridge (the key is unbound); the row's "(the hotkey's)" not looked at |
| 7d88d83e | PASS: "Load a game first.", the file unchanged, the restart stands where it did |
| 65e172de | FAIL 2 above |
| b9b16b43, 5ff3bf93, 6fd97d02 | not started: file steps with the game closed |
| bebdedaf | not started: needs the local site |

## T-1385, T-1393, T-1390, T-1422
- 46963f7d PASS: Tape_Roll at 733.1 75.8 633.1 taken, B back, A gone, B back. The log has no "taken again" line, though the item is right.
- dceb47fd PASS: 36 panel boards at zzl whole, 0, whole. A thrown bomb broke them, not the axe. Log: `36 broken again (broken at capture)`.
- 9d9f02b1 PASS: `Loaded 0 attempt(s) for zc1`, the next finish, slower than the cleared one, says PERSONAL BEST.
- fd0d5e44 PASS: `aborted - the spot is not timed any more`, panel gone, F12 nothing, the free timer starts; ticked again and restarted: armed.
- 4cadd69a PASS: the full list after SAVE HERE, F2, BACK, Esc; no list over another page after OPTIONS.
- 63956bd0 PASS: + Checkpoint and TIMED at the title say "Load a game first."; in a game a row is added.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\320539937501\scratchpad\t\tools` (copy the folder with `..\dll`, `..\keep`, `..\gw`; replace that id and `friendly-neumann-b95fd5`; build `scripts/build-mcp.py`). `..\..\bak` = the v0.24.492 starting copy; its `saves` holds the slots directly.
- New here: `t.py` (spots by file, `mk` = capture as a spot's start, `W_` = wait for a log line, `u` = click at a place of an 1100-wide shot), `fin.py` (a clean finish), `a_sap.py`.
- `reset.sh`, `setup.sh`, `go.sh ../dll/new`. denis's restart key is R (scan code 13), not F7; F7 is the run start.
- After a restart press W once: the world waits for the first input, and a hit while held does nothing.
- `back.py do config plugins patchers` stops at a read-only file: clear the flag first.

## End
Game closed, lock free. Config, plugins (v0.24.492), patchers, log and saves equal my starting copy. Real registry: 2560x1664, only Unity's session times differ; nothing imported. Sends were off and the site address dead the whole time; speedrun.com key empty.
