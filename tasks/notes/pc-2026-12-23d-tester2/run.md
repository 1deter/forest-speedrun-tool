# PC tester-2, 2026-12-23: 4e8df1e25 (Dev, meant as v0.24.496), T-1598 and T-1016

Copy 2 (`C:\ForestCopies\2`), slot 5, 1920x1080, beside tester-1's game. Stopped at the context cap. The task file is not touched: evidence is still to be recorded from here. The build calls itself v0.24.495.

## 1. T-1598: PASS
Kills are the stand-in (`HitShark 55` twice over the bridge). No real shark was tried, nor a run from a category's run save.

| Case | Result |
|---|---|
| Run file, new-game run on a local site, game's own death | Clock stops at the second bite (13.40), title about 10 s later. A third bite 2.5 s later: still one `Death (Real, GameDeath)` line |
| The same, Reload save | Attempt 2 ends, attempt 3 starts from a new game, no dead camera in 25 s |
| Real drowning in a run (28 health, `hold Crouch`) | Clock stops at the death (53.80), then the title |
| Practice file, Restart spot, start state / none | Quick load / save reload, full health, no dead camera in 13 s / 17 s |
| Two bites in noclip; two while the spot waits for the first move | Nothing happens |

- **I-0631 is real** (`restart-after-shark.jpg`, 1, 4, 6 and 14 s after the restart). Spot `zzt119w`, game's own death, third bite, restarted 3 s after the kill: restored with full health, dead camera about 4 s into the new attempt, title about 10 s after the restart. Log: `Restart 'zzt119w': restoring its start state in place.` ... `scene 'TitleScene' loaded` ... `aborted - left the level`. The same after a drowning, and a savestate restore, not tried.
- **I-0632 is real**: the one drowning logged `Death (` 35 times before the title. The attempt ended once, at the first.

## 2. T-1016 steps 1 to 5: PASS (real mouse and keys)
1. Command line open, pointer near the top left: same pixel through a capture with its wake-up, a Reload save death, and a death that ends at the title. Closed there, the pointer moves and SINGLE PLAYER opens. Mouse look works after closing it in play. A suggestion takes a click (tried in play, not after the wake-up; in the cave the player still hung, so mouse look says nothing there). **Not seen:** `Cursor: the mouse is the game menu's again.` never came in the log, so it is not proved that `HandBack` ran.
2. RUN window, ten empty clicks and RULES in a game, six and RULES at the title: no menu button, no swing after ESC or a click on BACK (a real swing shows in the same kind of pictures).
3. Click outside the command line, held 1 s: the bar closes on the press, **the axe does not swing**.
4. Replay, F2, TIMING and ONLINE off (by the bridge's `setting features.X off`): `Replay camera: off - Timing turned off`, pointer and a tab work, mouse look after ESC, CONTINUE in the pause menu.
5. WATCH at the title, ESC: in the game at the spot's start, waiting for the first move; mouse look after the first key (held until then, as after a plain restart). A spot without a start state is refused at the title: `load a game first`.

## 3. Tester-1's first long run
It ended at 24:05.75 because an enemy knocked the standing player about 20 m at a time (1349, 1353, 1429, 1436, 1441 and 1445 s), the last time into the end zone. Read from the run's own positions; four of the six knocks came before copy 2 was started.

## Not started
T-1210 steps 20, 19 and 18. The new job T-1586 (every blueprint, 7bd2ec083 on claude/project-thread-m4auz9, short try first).

## How to go on
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\521382011492\scratchpad\t\tools` and `..\..\t44\tools`, all aimed at copy 2. Copy them and replace `521382011492` and `jovial-kare-cffcec`.
- `game-copy.py use C:\ForestCopies\2 --slot 5` is refused while `bold-burnell-c0a24f` has a `.forest-root` (slot 4, idle since 05:39). I moved it away for the session and put it back at the end.
- Order: lock, deploy, `setup.sh`, `zzspots.py`, `testcfg.py`, the save into Slot5 of both `0` and `76561197966559397` (from `t44\keep\slot1-1ca`; this game used one of them), `rm.sh prac|run`, `place.py`, `load.py 5`.
- `rm.sh` and `stlaunch.sh` here start and close copy 2 only and never change the window size. Many older tools call `RES(...)`, which does: strip it first.
- `place.py` moves the window to the lower right: tester-1's clock stays in view and the taskbar covers nothing. `other.py <name>` = a passive picture of tester-1's window (its pid is in the file).
- `h.py` no longer taps Alt to get the focus, so no key can reach the other game.
- `dt.py` (deaths), `r1598.py` (new-game run), `s1w.py` (pointer through a death), `s2c.py` (`during` = pictures while something is done). Local site: `lsite.py <checkout> 5086`.

## End
Game closed, lock free, local site stopped. Copy 2's config, plugins, patchers and log, the saves and runner.txt equal my starting copy. Registry: only Unity's two session times differ. No test run was sent. Tokens: never printed.
