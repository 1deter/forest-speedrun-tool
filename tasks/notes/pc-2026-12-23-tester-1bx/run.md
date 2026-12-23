# PC tester "tester-1", part 66, 2026-12-23: b3065355 (Dev), e2e, command line fixes, search, my-spots, speedrun.com 17 and 18

Main install, a copy of Slot 1, 1920x1080, started from `TheForest.exe`. Goes on from part 65 (`pc-2026-12-23-tester-1bw`, on claude/project-thread-et3d2t). Stopped at the 250k context cap with item 5 (T-1552 B) not started. The task file is not touched: evidence is still to be recorded from here. Keys and clicks were real input but where "bridge" is named.

## 1. `scripts/e2e.py`: PASS, 7 of 7
`restores` too: it found its bush this time (T-0555 did not show). Game starts were made from the exe (`e2eexe.py`), and test uploads went to a local site. A first try failed at `launch` through my set-up (no Slot 1 in the folder `0`), not the build.

## 2. T-1590
| Step | Result |
|---|---|
| 1 | PASS: all three open Edit HUD; `open edit h` shows the grey `UD`, no red |
| 2 | PASS: the axe three ways: `AXE PLANE NOT ADDED, you carry all you can` (he had one; ADDED not seen). `give rope 2`: 2 ROPE ADDED. `give plane axe 2`: the hint is on `[count]` |
| 3 | `set god mode on`, `spot zz light`, `goto cave 4`, `goto 0 100 0`, `open edit hut` (red under both words, `No tab "edit hut"`): PASS. **`set timer opacity 80`: refused, `No setting "timer"`**: there is no such setting (fault 2) |
| 4 | PASS: `not done: game goto Armsy (GAME  GOTO NOT DONE, 'Armsy' not found, cancelling goto)`; `game goto player`: done, `going to player` |
| 5 | PASS, both NOT DONE: `Game console: scioneyeadaption: $> scioneyeadaption <on\|off>` and `Game console: allowasync: $> allowAsync <on\|off>` |
| 6 | PASS: done, with the game's words (`Disabled bird controller & despawned all birds`, `current day = 15`, `Item names [id]:`, `Enabled lighting time of Day override at: noon [12h0]`) |
| 7 | `Disabled occlusion culling` both times. IL: reads `Camera.main.useOcclusionCulling`, sets the other value, says which. It read True before, between and after; set to false over the bridge it read True at the next command. So something sets it back at once (not our source: that only touches other cameras) and the command has no lasting effect. By the note's rule nothing is to do for `Never` |
| 8 | PASS for the list: all 67 rows read, no Exclaim, Dollar, At, arrow, Backspace or mouse button. `bind up help` is refused, `Up has Finish screen: scroll up` (that key is taken); `bind left help` works: LEFT BOUND, then LEFT FREE |
| 9 | PASS: `timer backdrop` 69% before any Edit HUD page was open. The page itself was only read after a change (80%, as set) |
| 10 | PASS: clipboard starting with U+FEFF; the line reads `give rope 1` and runs |

### Faults
1. **`set timer backdrop <n>` answers with the old value.** `ran set timer backdrop 80 (TIMER BACKDROP  69%)`, then `ran set timer backdrop 69 (TIMER BACKDROP  80%)`. The value itself is set (the page and the next `NOW 80%` are right): `set-backdrop.jpg`. Seen after Edit HUD had been open in that start. Right for timer decimals, timer headings, inputs opacity and opacity (`80% > 70%`). My reading, not tried: `SettingsRegistry.ValueNow` takes the page's own label for a Stepper / Fraction, which is only worded again when drawn.
2. **`help set` gives the example `set timer opacity 80`, which is refused.** `CommandLineModule.cs:51`; the settings are `timer backdrop`, `opacity`, `lines opacity`, `inputs opacity`.
3. **Beside, not the command line: a teleport-only spot restarted from inside the sinkhole falls through the ground.** 2 of 2: `goto 0 100 0` (or bridge `tp`), fall to about y -190 / -296, restart `zz flat` (650, 95, -693; no start state): y 66.8 after 1 s, -16 a second later, and on to -4487. From a cave the same restart stands. Log then has only `Restart 's-28a000000008': no start state - teleport only.`, without the `Teleport to ...: left cave` line. A cave spot first, then the surface spot, puts it right. `PlayerTeleport.cs` is not in this branch's diff to main, so probably older; v0.24.493 was not tried.

## 3. T-1570: PASS, every line
Title and game: type, Esc (box lets go), Esc: closed, log `UiMode: Esc closed the search`, no pause menu. After the first Esc Down, Down, Enter opened the third row (100%). `?`: Esc closes the help only; help opened from the list after the first Esc: the same, Down scrolls it. Over the pause menu: Esc, Esc back to the pause menu, a third leaves it. `/` opens the command line.

## 3. T-1565: PASS
`locations/my-spots.txt` with two spots, one renamed in the Practice tab (it is then in `segments/my-spots.txt`), the old file set read-only, DELETE, Enter: `Delete not saved.`, it stays in the list; log `... not taken out of locations/my-spots.txt, it comes back at the next start: the file is read-only` and `... not deleted (its old line in locations/ could not be taken out); it stays in the list.` After a game restart it has its new name.

## 4. T-1033 steps 17 and 18: PASS
Only against `scripts/fake-src.py` with the made-up key; `SrcSend: Dev override - speedrun.com requests go to http://127.0.0.1:8767` in the first start's log and in each later one I read. The made-up key was not in the last log, `run-reports`, `problems` or `logs`.
- 17: Difficulty NORMAL from the finish panel, from the Runs tab, and from it after a restart. With the run's report files moved away: no Difficulty row, the rest as before (`src-no-report.jpg`).
- 18: with the notice gone by itself, F2 shows the rejected run; Edit HUD, Esc, closed: the told mark stays 0 and the notice is back at the next start (`src-rejected.jpg`). A click on its row: mark 1, no notice at the start after. F2 while the notice still shows counts as opened, as in step 13.

## Not started
T-1552 B (rack, weapon rack, garden, stew, fire and their icons in a replay) and C. My probe build 719 was not loaded.

## Steam
It listed The Forest as running since 09:48:55 though that process was gone. No game or download was running, so I shut Steam down with `steam.exe -shutdown` and started it: The Forest then started from Steam (up to the launcher window, Play not pressed). After I ended that launcher Steam still listed the game as running a minute later, with every process it had tracked gone. Its log shows it also tracks two 1Password browser helper processes as part of the game; whether they are why it sticks I did not find out. I restarted Steam once more and left it with no game listed. **One start from Steam works; expect it to stick again after the game closes, and use the exe for tests.**

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\700883876614\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44` whole, replace that id and `admiring-jepsen-3237ab`, delete `t44\rprobe\b719`, new Dev build into `t\dll\new` and `t\dll\dev`. `..\..\bak` = the v0.24.493 starting copy. Build `tools/BridgeMcp`, `tools/ILScan` and `site/ForestSite` (Release) in the new worktree.
- Order: lock, `reset.sh`, `setup.sh`, `zzspots.py`, Slot1 into `0\SinglePlayer`, `rm.sh prac|run` (about 27 s; `PRE='...'` runs while the game is closed).
- e2e: Slot1 in `0\SinglePlayer` first, `gw.py` + `lsite.py <checkout> 5085` up, `testcfg.py http://127.0.0.1:5084`, `E2E_SITE=http://127.0.0.1:5085`, `E2E_TOKFILE=..\..\ltok.txt`, then `e2e.sh`: about 3 min.
- New, also here: `q1*.py`, `q2.py` (T-1590), `q70.py`, `q72.py` (search), `w1n.py` (my-spots), `pre.sh` + `z1.py`, `z3.py`, `z7.py`, `z8.py`, `unt1.py` (a run, its box, the Runs tab, the told mark).

## End
Game closed, lock free, my three servers stopped. v0.24.493 (its released files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy; the slot copy is gone. Real registry: all 94 values as before, 2560x1664 windowed; nothing imported. Test uploads went to the local site only. Tokens: never printed.
