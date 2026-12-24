# PC tester "tester-1", 2026-12-24 08:48 to 10:20 UTC: v0.24.504's gates, last part (stopped at the 250k context cap)

Main install, Dev build of f3e457d8e (calls itself v0.24.503), folder 0, borrowed Slot 1, 1920x1080. Key and token empty, sends off, local site only.
Lines went into the command line over the bridge unless "real" is said.

| Item | Result |
|---|---|
| `e2e.py` | PASS 7/7; `launch` + `runmode` with the run file alone 2/2. The suite said FAIL for one hygiene line, HTTP 403 on deleting its attempt: my gateway `gw.py` dropped `X-Admin-Token` (fixed in my copy); asked directly, the local site had no such attempt |
| T-2194 1 to 5, 7, 8 | PASS, run file alone. 6 not tried |
| T-2198 3 | PASS, real ENTER held 2 s: box stays; pressed again: restarts on the run tool, build id 20229486. Log: started by the script, not through Steam; Steam in the game: yes |
| T-2198 4 | PASS with a practice file of another build. One of another **version** is offered as a download (`ProfileSwitch.Offer`), and the updater fetches the right one by itself |
| T-2196 6 | PASS, real keypad 5 with Num Lock on aborts; with it off it does not |

## Cost, game alone on the PC (order new, old, old, new; fresh start before each part)

Longest frame at WATCH, ten steaks on two racks (`rk2.py`), first / second WATCH, ms:

| | v0.24.503 | v0.24.504 |
|---|---|---|
| round 1 | 225.3 / 232.7 | 200.8 / 202.9 |
| round 2 | 235.5 / 231.5 | 322.2 / 185.6 |

T-2154 2: three of four are back at v0.24.502's level; why one was 322 is not known. ESC 33 ms in both.
Replay less live play, medians: old +0.03, +0.14; new +0.24, +0.04 ms. Rounds differ more than versions: "not over 0.057 ms" is **not shown** either way.

Recorder (`c1.py`), `RunRecorder.SampleActors`, mean / worst ms a call:

| | v0.24.503 | v0.24.504 |
|---|---|---|
| dying, flames taken over by the body (7 to 10 killed a round; v0.24.504: 7, 8) | 0.038 / 3.29, 0.039 / 2.91 | 0.042 / 3.53, 0.042 / 2.87 |
| bodies lying | 0.037 / 0.38, 0.040 / 0.39 | 0.040 / 0.40, 0.035 / 0.39 |
| earlier part, 4 s singe: alight | 0.037 / 0.44, 0.037 / 0.60 | 0.038 / 0.38, 0.044 / 0.53 |
| just killed (13, 13; 13, 14) | 0.066 / 0.83, 0.065 / 0.64 | 0.063 / 1.09, 0.091 / 128.91 |
| bodies lying | 0.055 / 1.20, 0.050 / 0.74 | 0.052 / 0.75, 0.043 / 0.74 |

`BodyWatch.ReadFlames` 0.002 to 0.003 mean, 0.44 worst. The worst calls are over the old 0.3 limit in both versions. The 128.91 is probably a garbage collection
inside the call (GC frames 128 to 156 ms in that game, in v0.24.503 too); not proved.

## For the next one
- `Burn` alone is the 4 s singe: `setFireDouse`, `Burn`, 2.5 s, `Health 1`, `Hit 5`. In a session with many bodies already lying no flames were taken over in my trials (why: not looked into); after a fresh start they were.
- The profiler finds our own methods only as `overlay::Name` (`Diagnostics.GameProfilerExtra`), not by type name.
- An `rk*.py` stopped half way leaves `Slot1.e2e-backup` in both saves folders; the next one refuses to start.
- After the tool switch the bridge is gone (Race profile): set `Profile = Practice` with the game closed.
- Not done: T-2194 6; T-2198 7, 8; ten bodies each time; more rounds of the replay's frame time.

## End
Game closed, local servers stopped, locks free. Plugins (v0.24.503's release files), config, patchers, `steam_appid.txt`, saves and runner.txt equal to the start; borrowed save out;
2560x1664 set in the real registry; Steam running. Nothing sent to the live site or speedrun.com. No new ids used.
