# PC tester "tester-1", 2026-12-24 00:06 to 00:35 UTC: v0.24.500's four last gates

Dev build of the frozen 4f14356a9 (calls itself v0.24.499), main install, 1920x1080, sends off, key and token empty. Follows `pc-2026-12-24-tester-1cp`. Stopped at the session's 250k context cap.

| Gate | Result |
|---|---|
| 1. The restart, T-1750 (T-1771.md item 6) | **PASS**, Steam free and Steam stuck |
| 2. T-1079-in-game.md 7 | **PASS**, a practice run |
| 2. T-1079-in-game.md 8 | **PASS on a practice run** (a savestate loaded in the run). **A load inside an official run is NOT TESTED** |
| 3. T-1588.md 23, the raft | **PASS** for the lit fire that sails and is broken. The raft itself broken with a fire on it, and a fire that goes out by itself after sailing: **NOT TESTED** |
| 4. Map: a cave cell never visited / a new game that gets the map | **PASS** / **PASS** |
| T-1626 10 and 12, T-1588 22, T-1771 items 8 to 10 | **NOT TESTED** |

## 1. The restart
By the tool switch (PRACTICE to RUN, box, Enter), `steam_appid.txt` moved aside, Play! pressed by script, `mon.py` for the times.

| Before | What happened | Title |
|---|---|---|
| Steam counts the closed game (`Running` stays 1; two times, `sw2.sh b` and `c`) | the script starts the exe 15.5 s after the game is gone (20 s after Enter); Steam then tracks that process. No "Game already running" | build id 20229486 (seen in `b`); log in both: `started the game itself ... Steam in the game: yes` |
| Steam free (`Running` 0) | the game is started by steam.exe 1.8 s after the old one is gone | build id 20229486; no "the restart started the game itself" line |

- The script ran hidden through wscript: no console window in the window list, so no text to look at. It deleted itself. No new `steam_appid.txt`.
- The saves themselves were not opened there; that they are the account's follows from the build id and the log line.
- Steam stuck after each of the three ends of a game it tracked, also of one started by the exe. For the free case the game was started with Steam closed, then Steam.
- **Not a fault of the script, but it cost a round, and may explain earlier odd results: a Steam started from this app's shells (Bash / PowerShell tool) writes its registry values to a private copy.** Everything outside, the restarted game too, reads `ActiveProcess pid 0`; its `SteamAPI_Init()` fails, build id 12345678, saves folder 0. `ctx.py` run in the tool shell and in the terminal panel shows the two views. **Start Steam from the terminal panel (`launch_out.py steam`).** The same holds for the window size: a game started by the tools stores 2560x1664 in the private copy only (`regchk.py`, both views).
- In that round the notice STARTED WITHOUT STEAM was due by the log line; I looked too late to see it.

## 2. Replay by eye (`w8.py`, `practice-run-replay.jpg`: run, replay first person, replay third person)
33.5 s run: walk, axe, hit, dive with rebreather, savestate, walk, load, walk and jump.
- Replay like the run at all eight places, water blur, air bar and lamp included. The hit showed no blood in the run either.
- After the load the figure goes back 11.7 m with the run, then walks on, by jumps and played through at 1x.
- Lamp: on in the dive in the run; off on land once the replay is closed; on again in the next dive.
- In the dive the plants and corals near the runner are missing in the replay. Not compared with v0.24.499: **I-0970**.

## 3. The raft (`r23.py x`, `r23b.py x`)
Fire built and lit on the raft, 10.4 m of sailing (the raft's body given 3 m/s, not rowed), stands, fire broken.
- Played: flames, smoke and light within 0.03 m of the logs at all eight samples of the way; once each (2 flames, 1 smoke, 1 light, as in the run); nothing left where it was lit.
- Gone after the break: run 1.10 and 1.08 s, replay 1.00 and 1.09 s.
- Paused after a jump the replay shows the light but no flames. A fire on land does the same, in v0.24.499 too (1cp's `b25.py` logs), so neither new nor the raft's.

## 4. The map
- `cell3.py`: the borrowed save had both places visited, so the list of visited cells was emptied in memory and redrawn first. Then two places in the cave, by a jump, not on foot: one corner each from 0 to 1 in 0.97 and 0.92 s, in about 8 steps.
- `nm.py`: new game, run file alone, official run. Map given by the bridge (item 196): 4 corners, partly there after about 1 s, full about 0.8 s later; the map in the hand shows.
- That run is flagged by my own helper DLL ("Mods Detected"), as it should be.

## In the logs, not looked into, not compared with v0.24.499
- **I-0971** `NullReferenceException ... DynamicFloor.refreshPlayerOffset`, once, on the way to the title from the raft's world.
- **I-0972** `ArgumentOutOfRangeException ... List<GameObject>.get_Item`, once, as Cave 5 was loaded after a jump to its door.
- No FMOD_AnimationEventHandler exception seen.

## How to go on
- Order: a load inside an official run (T-1079 8), T-1626 10 and 12, T-1588 22, the rest of 23, items 8 to 10 of T-1771.md.
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\499020143632\scratchpad`: copy, replace that id and `affectionate-morse-791def`, take your own `bak`, build the test CLI. As in 1cp.
- `dep.sh` did not close the game after a long session and went on: read its output, and end every pid `mypid.py` prints before copying.
- For an official run: `end = event cave-enter` in the test's `categories.txt` in place of `src`, `dep.sh n500 run`, `nr1.py`.

## End
Game closed; borrowed save out; config, plugins (v0.24.499's release files), patchers, saves, runner.txt and `steam_appid.txt` compared equal to the start; window 2560x1664 in both registry views. Nothing sent. Steam runs, started from outside the app, `Running` 0.
