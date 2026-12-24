# PC tester "tester-1", 2026-12-24 from 01:17 UTC: v0.24.501, the rest of T-1772.md item 2, then 7 and 3

Main install, frozen 93f7075f4, Dev build (calls itself v0.24.500), exe start, Steam closed, build id 12345678. Sends off, key and token empty in the test
config. Follows `pc-2026-12-24-tester-1cs`.

## Item 2, T-1226
| Step | Result |
|---|---|
| 5, start state, Quick load | **PASS**: ESC then RESTART about 0.5 s later, and RESTART while it plays, runner 210 m off: 0 of 1688 zones differ 1 s and 10 s later from the same RESTART without a replay; no zone near the player lost its plants (`z5.py q`) |
| 5, the same as Keep loaded | **PASS**, the same numbers (`z5.py k`) |
| 5, a checkpoint row's RESTART, a savestate loaded in place, while it plays 250 m off | **PASS**: 0 differ at 1 s and 10 s (`z5c.py`, `z5.py s`). The runner was at the end of a 300 m run |
| 4, a run into Cave 5 and out | **PASS**: ESC at the end, and ESC while the runner is in the cave: 0 differ at 1 s and 15 s, plants near the watcher as before. The replay itself changed no zone on this run, so nothing had to be put back; the manager listed 1688 zones at each look, so a plants' scene gone and back was not seen (`zc.py`) |
| 2, plants left standing | **PASS**: ESC 0.3, 0.6 and 0.9 s after a jump of about 540 m, zones still filling: none of the plants near the jump's place stays, by count and by a camera of my own there before and after; 0 zones differ, 3 put back each time, no exception (`zj.py`) |
| 2, save and load after ESC | **NOT TESTED** by itself; 1cs's step 4 covers a save in the replay |

No `not all kept`, `not put back` or exception in any of it.

## I-0970, the sea plants: still there in v0.24.501, and wider
After a fresh load, watcher at (650, -693), plants within 80 m of the runner (`zf.py`):
| Runner from the watcher | in the run | in the replay |
|---|---|---|
| 400 m | 113 | 76 |
| 800 m | 59 | **0** |
| 1200 m | 76 | **0** |
| 1600 m | 31 | **0** |
| 2122 m, the sea bed at (330, 1405) | 270 | **0** |

- The sea plants are ordinary plant zones (201 of 203 near the dive belong to showing zones). On land it is the same. 6 s paused at the place does not bring them.
- With `ReplayFarViews` off they are missing in the dive too, so T-1226 does not cause it; it does not reach that far. Limit somewhere between 400 and 800 m.
  Likely the game's 5 x 5 cells around the body (T-1226.md, *Read (IL)*); not proved.
- Once the watcher has been there in the same load the plants stay, and the replay shows them. So a replay watched right after its run looks right.
- Picture: `dive-run-left-replay-right.jpg`.
- **Large trees too:** runner 700 m from the watcher, four seconds at the place: the three big trees beside the run's start are gone, with `ReplayFarViews` on and
  off alike; on brings a few bushes that off does not. `trees-run-on-off-on.jpg`: the run, on, off, on again (`ot.py`).

## Item 7, T-1691 (`T-1691-in-game.md`)
| Step | Result |
|---|---|
| 1, run file alone, official new game | **PASS**: `ready to record this player and 160 item(s), listed before a run in 46.2 ms, 8.62 ms at the most in one frame`. No `not recorded`, no `could not be listed` |
| 2, 53 s of walk, jump, crouch, swings, lighter, seven items, each first held in this load | **PASS**: the most 0.75 ms in the first game after the start (222 s run, flagged by my own god mode), 0.22 ms in a clean one of 60.177 s |
| 3, its replay with the practice file | **PASS** at 11 moments: lighter with its flame, plane axe, stick, rock, spear, molotov, bow, katana as in the run (`official-run-left-replay-right.jpg`). Watched in slot 1's world. **NOT TESTED**: a burning torch or lit molotov, feathers, the camcorder; a swing seen side by side |
| 4, a run 0.7 s after a load | **PASS**: axe and molotov show in its replay as in the run; the most 0.89 ms. The listing had finished before the run |
| 5, standing still after a load | **PASS by numbers**: no frame of 25 ms or more from 0 to 6 s after the load screen |

- Seen twice in seven loads: the listing's worst frame was 116.83 ms (a second new game) and 147.75 ms (the load of step 4), against 7 to 9 ms in the other five.
  The first was before its run's clock, the second fell as the spot was picked. Cause not looked into; a memory clean-up in the same frame would fit.

## Item 3 (T-1713) and T-1710 part 2: **NOT TESTED**
The session reached its 250k context cap. Both need the PC alone; tester-2 is done.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\558762254940\scratchpad`: copy it, replace that id and `elegant-bohr-5e5067`, take your own `bak`.
  Steam off, `slot1-out` as `0\SinglePlayer\Slot1`, `tc.sh`, `spots0.py`, `t\dll\n501` into plugins, `fl.sh`, build id, `load.py 1`.
- Then `mp\foot.py` (the walk through the Cave 5 door) and T-1713.md 2, 1, 3; then part 2 of T-1710.md.
- `scripts/e2e.py` helpers need the test CLI once per checkout: `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`.
- An official run by bridge has no `tp`: `set player Transform.position`; `fin.py` ends one through the Cave 5 door. Local site: `lsite.py <checkout> 5085`, `gw.py`.

## End
Game closed. Config, plugins (v0.24.500's release files), patchers, runner.txt, saves and `steam_appid.txt` compared equal to the start; borrowed save out; window
size 2560x1664 written in the app's and the real registry view; local site stopped; nothing sent. The three problem reports held in my test config were
all `SteamAPI_Init() failed`, from starting with Steam closed. Steam started from the terminal panel.
