# PC tester "tester-1", part 73, 2026-12-23: 77fd012bc, water deaths and the replay bar

Main install, Dev build of 77fd012bc (calls itself v0.24.496), 1920x1080, started from `TheForest.exe`. Follows `pc-2026-12-23-tester-1cd` (on claude/project-thread-e1bvry). Stopped at the context cap: blocks 1 and 2 of 4 done. The task file holds none of this yet.

## T-1606 A spot restarted after a death in the water: PASS (`die6.py`)
Sharks by `HitShark 55` twice; drownings real (under water, the lungs set to 2 s and health to 25 to shorten the wait).
| Case | Restart | Log | After |
|---|---|---|---|
| Saved start, shark, 3 s | bridge | `KillMeFast pending` | fine |
| Saved start, shark, 9 s (dead camera on) | bridge, and the real key | `GameOver pending` | fine |
| Real drowning, 3 s and 9 s | bridge / real key | `KillMeFast pending` both times (at 9 s the dead camera was on) | fine; air drains again and refills at the surface |
| No saved start, shark, 3 s | real key | `Teleport to 'zz flat': ended the game's death (KillMeFast pending)` | fine |
| Go, shark, 3 s | bridge | the same | fine |
| Book open, shark, 3 s and 9 s | bridge | as without the book | fine; the book opens and closes afterwards, HUD right |
| Book open, a hit on land (`Hit 500`, a capture), 3 s | bridge | `ended the game's death (dead)` | fine |

"Fine" = health 100, walks (swims), looks up and down, jumps, bag opens (not tried as a fault under water: it stays shut there), HUD back, no dead camera and no title for about 20 s. Each next death at a spot was logged as a new one.
- After the 9 s drowning, health was 45 for the rest of the 20 s, with the player pushed about 4 m: 55 is one shark bite. The shark itself was not seen.
- The low-health grey is still on 0.5 s after a restart and gone at 1 s.

## T-1602 One drowning is one death: PASS, one point not checkable as written
- Practice file: one `Death (` line until the title. One line each for a fall (capture) and an enemy's hit (`hitFromEnemy`, DeadTimes set to 1 first, so a real death).
- "The saved unfinished run holds one `death` event": an aborted run is not saved as a recording, only its time in `unfinished.txt`, so there is no event to read. In memory the run held 1 event about 6 s after the drowning; its name was not read.
- Run file alone, New game (local site, sends off): one `Death (` line, one `death` event in the attempt's log, attempt ended once (death), title after 13 s more.

## T-1601 The replay bar steps aside: PASS, steps 1 to 9
| Step | Result |
|---|---|
| 1 | up on WATCH, away about 5 s after it is first seen, log line as written |
| 2 | SPACE, 5 s both ways, 1 s back, both frame keys, speed both ways, V, 1, 2, 3: each acts, bar back at once, gone about 3 s later, paused too. Not pressed: 1 s forward |
| 3 | cursor free: up for 4.5 s and through a 3.6 s held drag; the drag moved the time; locked again: gone after 3.0 s, fade caught by value (0.68, 0.02), not in a picture |
| 4 | played to the end: up 4.5 s later still; SPACE starts it again |
| 5 | W A S D, wheel and mouse in FREE CAM: no `the bar up` line. The keys were pressed equally in all four directions, so the camera ended where it was |
| 6 | the overlay's rectangle is the same with the bar up and away at three places; one set too low is lifted above the bar's room (`bar-and-inputs.jpg`: left away, right up). Places set through the config, not dragged in Edit HUD |
| 7 | Auto-hide off (config value, not the click on the page): still up after 5 s. KEY HINTS > Replay off: bar without the key row, still hides |
| 8 | locked CURSOR grey, ACTIONS grey with SPLITS off, FREE CAM's row there. "As before" judged by eye, no older picture beside it |
| 9 | F2 opened and closed: up, gone 3.1 s later |

For the designer (`bar-freecam.jpg`): the game's dial stands over the right end of the timeline, and the runner's lines show through the bar (the second is being fixed).

## Not started
- T-1603 steps 3, 6, 7, 8, 9, 10 and step 2 in third person and FREE CAM. Seen by the way: in FREE CAM the lines are there; no `the game has no` line was looked for in this log.
- T-0922 (all steps), T-1605, I-0638.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\789663112897\scratchpad`: `t`, `t44`, and `keep` (the recording `rr2.json` + `20261223_170854_42.275`, both logs, the two start states). Copy `t` and `t44`, replace that id and `compassionate-feistel-897036`.
- Order as in part 72: `testcfg.py`, `cfg.py set Site.SpeedrunKey= Display.BorderlessWindowed=false`, `zzspots.py`, `deploy.ps1 <worktree>`, `stlaunch.sh`, then `t44\tools\up.py`; copy the recording into `runs\s-28a000000008` before `up.py`.
- **denis' restart key is R** (scan code 13), not F7. **`Inputs OnlyPressed` is on** in the config: the input overlay is empty until a key is held; set it false to see it.
- `rb.py`: `state()`, `watch(s)` (the bar's alpha over time), `arrow(vk)`. Deaths need `_godModeCfg` of the module `deathtools` false.
- `restore.py` without an argument lists what differs from the start copy, with `go` it puts config, plugins and patchers back. It leaves the saves alone on purpose.

## End
My game closed, lock free, local site stopped. Config, plugins (hashes = the v0.24.496 release files), patchers and runner.txt equal my start copy; the 97 registry values unchanged, nothing imported. Not started again after that. Sends off throughout, speedrun.com key empty in the test config, no token printed.
**Left behind on purpose:** `TheForest\0\SinglePlayer\Slot1` (the borrowed copy of the test slot). tester-2's game (`C:\ForestCopies\2`) shares that folder and was running, so I did not take it out. The next session on the main install needs it too; take it out when both are done.
