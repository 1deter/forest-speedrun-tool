# PC tester "tester-1", 2026-12-24 13:33 to 13:55 UTC: v0.24.506, gates 10, 4, 2 (part), 3 (part)

0e6a4fc17, Dev build (calls itself v0.24.505), main install, exe start, saves folder 0 (read over the bridge: `SaveSlotUtils.GetUserPath` ends in `/0/`; SteamAPI_Init failed). Borrowed save in Slot1. Stopped at the 250k context cap. T-2099.md's numbers.

| Gate | State |
|---|---|
| 10, frame times, alone | **PASS**, `cost506.txt` |
| 4, T-2330 steps 1 to 4 | **PASS** |
| 2, the log | Start: 4 hooks, nothing named as not found, no FoodKeeper line: **PASS**. After one replay (29 plants, 96 flames): neither warning. The first-start log of the release files was not looked at |
| 3, T-2296 | step 2 seen right once, step 1 **not decided**, steps 3, 4, 7 **not done** |
| 1, e2e | **NOT DONE** |

## Gate 10
26 burnable plants within 18 m of -109.44, 62, 1029.58, all lit at once by `FireDamage.Burn`. Fresh start for each round, order on, off, off, on (`[Runs] RecordWorld`), 1920x1080. Mean ms a frame:

| | on | off | off | on |
|---|---|---|---|---|
| calm, 3 s | 2.585 | 2.509 | 2.519 | 2.796 |
| first 5 s lit | 2.853 | 2.784 | 2.821 | 3.060 |
| next 6 s | 2.783 | 2.732 | 2.698 | 2.945 |
| longest at the light | 34 | 33 | 33 | 34 |

Recording costs about 0.15 ms a frame lit and 0.18 ms calm: the fires add nothing that can be measured. The last round ran after a WATCH in the same game and is slower throughout. WATCH on a fresh load: 2.87 to 2.98 ms, no frame of 12 ms or more in the 5 s blocks around the light, one of 17 ms later.
Limits: one place, one WATCH, no picture compared with the run (item 6 is tester-2's). A `dotnet build` of mine ran during the start of the second "off" round, before its measured part.

## Gate 4, T-2330
1. Captures asked 0.59, 2.91, 4.88, 5.19 and 5.42 s after Take: refused with the right words, no file. After the let-go: captured; Quick load from the surface: on the cave floor, in caves; out again: on the ground.
2. SPOT NOT SAVED seen on screen, no row; saved after the walk. 3. SAVE HERE, `starthere`, `savespot`: not saved, no file changed.
4. Checkpoint "enter Cave 5" at 2.593 s, one capture line after the let-go, restart from checkpoint 1: in the cave, clock 8.981 s, waiting for the first move.
F6 and SAVE HERE were not real input: the bridge called `QuickSaveSpot` and `CaptureStartState`. Steps 5 to 8 not done. Both collider `isTrigger` flags read False after the good Quick load (step 6 itself needs the old state).

## Gate 3, T-2296: my start state was the wrong one
`food1.py` captured `zz506foodsrc` a second time, the plugin named it `zz506foodsrc-2`, and the script copied the first file: a lizard instead of meat, taken before a load. So the food was another object than the captured one in every RESTART.
- Step 1, five RESTARTs: `0 as old as at the capture, 1 put on anew`, a new `#id` each time, where the list wants `1 as old`, the same id. **This may only be my state from before the load. Take a new one in the same game before calling it a fault.** `done` 3.65 s + age 0.33 s right after each, one piece each time.
- Step 2: cooked at 25 s, RESTART: raw, one piece, log `1 put on anew, 1 taken off`, cooked when looked at 23.4 s later (3.65 s of the 25 were done). `AmountOf 123` stayed 4, but the food was a lizard (item 35), whose count I did not read: count the item that is on the fire.
- The log has no FoodKeeper line after some RESTARTs though the food was new each time. Either my reader missed it (it reads 0.1 s after the restart) or it is not written: look.

## Next, in this order
1. Gate 3: capture under a new name each time (or delete the old file), read which file the capture wrote; then `food2.py 1`, `2`, `3` (about 100 s, run it in the background); step 4 (eat, second piece) and 7 (Full load) need a part each.
2. Gate 1: `e2e.py`, all journeys, then `launch` and `runmode` with the run file alone (`e2eall.sh` of the older tools moves the practice file out; it needs a local site and its token file for runmode).

## Tools
Scratchpad `193901005551`: `r/t/tools` (bridge scripts, `go2.sh dev506 false` = close, install, start, load slot 1), `t2/tools` (tester-2's e2e based ones, pointed at the main install), `r/t/dll/dev506` (the build), `r/bak` (everything as at my start), `r/restore.py go` (puts it back). `testcfg.py`, then `cfg.py set Site.Token= Site.SpeedrunKey= Runs.RecordActors=true`.
- From a cave use the bridge's `tp` to get out: `all-blueprints`' `Stand` leaves you in the cave state and you fall through the ground (it did here; not the plugin).
- `grep` with an empty file variable waits for input for ever: add `</dev/null`.

## End
Main game closed. v0.24.505's release files, config, saves, `steam_appid.txt` and runner.txt compared equal to the start, 2560x1664 in the real registry, borrowed save out, Steam running, locks free. Nothing sent; my runs, spots, savestates and three held problem reports (the known SteamAPI one) removed.
