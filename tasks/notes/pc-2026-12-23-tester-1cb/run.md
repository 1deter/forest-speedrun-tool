# PC tester "tester-1", part 70, 2026-12-23: 645778b6a (Dev), doors and gates in replays, T-1596, T-1590, "/" in a run

Main install, 1920x1080, started from `TheForest.exe`. Goes on from part 69 (`pc-2026-12-23-tester-1ca`, on claude/project-thread-v4zqdo). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here. The build calls itself v0.24.494.

## 1. T-1210 step 17 (T-1582)
| Part | Result |
|---|---|
| (a) | PASS. Run `ka`: a gate built and used 4 times, seen open and shut in the run. Replay: not there at 13.0 and 13.6 s, once at 14.3 s, turns at the run's moments. After ESC it is drawn and works. Log: `5 building(s) of the run still stand here` |
| (b) | PASS. Old door at 72 degrees at WATCH: drawn shut at the start, open when pushed, shut after the jump back; open after ESC, can be pushed. Locking not tried |
| (c) | **FAIL for a gate from before the run** (`old-gate.jpg`, run left, replay right, 4.2 s). Open at the run's start, shut in the live world: its two outer logs stay shut, the others are drawn open. Log: `41 part(s) of the world, 39 found here now`. Not tried: sliding door in the lab, a rack or fire from before the run |
| (d) | PASS: spike trap and new door. Proves nothing: the deadfall (built, not sprung: its `trigger` has no `trapTrigger`) and the noose (already sprung in the save) |
| (e) | PASS: a spike trap armed before the run and sprung in it, watched without a reload: armed at the start and after the jump back, still sprung after ESC. Blueprint with one stick put in, watched after loading the save from before the run: the stick comes at its moment, is gone after the jump back, the blueprint is empty after ESC. **FAULT: the stick is drawn black**, brown in the run (`black-stick.jpg`, run left, replay right); cause not looked into. Not tested: a suitcase (`type SuitCase 3000` finds none in this world) |

Cause of (c), from the code and places read live: `PartTable.cs:106` gives `WallDefensiveGate` an arc of 6 m, and `PartStage.At` takes a log only within that of where the run had it. Shut and open are about 6.0 m apart for the fifth log and 7.6 m for the sixth (run file `wp|11`, `wp|12`; live (674.37, -693.12) and (674.37, -691.83)). A larger arc was not tried.

## 2. T-1596: PASS
Fresh start without the probe (the probe itself is named as a mod). WATCH by `ToggleReplayCamera` to 8.2 of 9.2 s, ESC, 12 s wait: no `Mods:` line in the log or on the HUD. The next spot run's file has no `Mods Detected`. `NightSwap._harmony` was set, so the patch was installed.

## 3. T-1590, after the second game test: PASS
1. `help set` shows `set timer backdrop 80`; the line runs.
2. Typed with real keys, notice and log: `69% > 80%`, `80% > 69%` before Edit HUD was opened. After it, with the slider left at 38%: `38% > 80%`, `80% > 69%`. Edit HUD's Timer page: 69%, 38% in the middle of the drag and after it, 69% again.

ESC on the help page goes back to the empty line; a second ESC closes it. A `/` typed there goes into the text.

## 4. "/" during a run, not paused: PASS
Run file alone, a real new-game run on a local site, real key: `WINDOW NOT OPENED  pause first  ESC PAUSE` in all three pictures taken over about 5 s.

## Not started
I-0631 (restart within 7 s of a drowning or a shark's kill) and step 18's garden.

## How to go on
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\739441096830\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44` without `t44\rprobe\b72*`, replace that id and `sleepy-cray-4df7cf`. `..\..\bak` = this part's starting copy, `..\..\ev` = all contact sheets.
- **The slot folder is not fixed**: with Steam running this game used `0`, part 69's used `76561197966559397`. After the start put `t44\keep\slot1-1ca` in as Slot 1 of both (after a backup), or the load is a new game without a word.
- Order: lock, `reset.sh`, `setup.sh`, `zzspots.py`, `rm.sh prac`, `up.py 721`, `ldr.py 721`. `relo.sh` = title and back, then `god.py`.
- `ka.py`, `wka.py w`, `post17.py` (gate before it is built, after ESC); `kc.py` (blueprint: sticks, action `Build`), `kd.py` (spike trap). `runsh.py <tag>` = a run's pictures on one sheet.
- `cl.py` (`line("...")` types a command with real keys). `lsite.py <checkout> 5085`, `PRE='python cfg.py set Site.Url=http://127.0.0.1:5085' bash rm.sh run`, `newrun e2e-new-game`, `sl.py`.

## End
Game closed, lock free, local site stopped. v0.24.494 (its release files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy, taken after denis closed the game at 14:06, so their new pictures and replays are in it. Registry as my shell sees it: only Unity's two session times differ, 2560x1664 windowed; nothing imported. No test run was sent. Tokens: never printed.
