# PC tester "tester-1", part 63, 2026-12-23: 731b9495 (Dev), the typed command line

Main install, a copy of Slot 1, 1920x1080, started from `TheForest.exe` (Steam left alone). Goes on from part 62 (`pc-2026-12-23-tester-1bt`, on claude/project-thread-v44hlz). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here. Every key and click was real input.

## T-1443 step 1: the log line
`Game console: 156 commands offered, 14 left out: buildallghosts (goes on after the call), placebuiltobjects (goes on after the call), placeallghosts (goes on after the call), follow (goes on after the call), followstop (needs _followCoroutine), refreshentities (left to the console's window: _activeEntities), revealcavemap (goes on after the call), killallenemies (goes on after the call), resetallenemies (goes on after the call), speedyrun (goes on after the call), enemies (goes on after the call), profile (goes on after the call), advanceday (goes on after the call), buildermode (goes on after the call).`
156 + 14 = 170. No exception at the start. `setstat`, `spawnenemy`, `spawnanimal` are offered; `enemies` is not. The hitch at the start was not measured.

## T-1441, the bar
The mock was not opened beside it (no browser here without a prompt); `bar.jpg` has the states for that: empty, half word, wrong word, list in its middle, long line, help.

| Step | Result |
|---|---|
| 1 | PASS: opens empty, mouse free, the clock goes on (286.56 to 286.72 in 1 s) |
| 2 | PASS: `noc` yellow, `lip` grey, NOCLIP ON / OFF |
| 3 | PASS: position and freecam camera equal before and after typing; W moves the camera again after |
| 4 | PASS |
| 5 | PASS |
| 6 | PASS: play, pause menu, F2 menu, title. F2 over the bar in play opens the menu and closes the bar. See "small" for F2 with both open |
| 7 | PASS: wheel 3 rows, a click takes the row, Enter loads, the restart key (R in his config) and `restart` go to the same spot |
| 8 | PASS: into a cave, out of it, `~`, a spot's name; InCaves right each time (`cave 4` is the crash site above ground: False) |
| 9 | PASS: 61 settings, no name twice; tick, slider (NOW 100, 10 to 100; 400 goes red), choice. That Settings shows the new value was not looked at |
| 10 | `open settings` PASS. **FAIL as written: `open edit hud`** goes red, `No tab "edit"`, Enter does nothing. `open "edit hud"` works |
| 11 | PASS, the refusal too: `SPOT NOT LOADED, a load or a restore is running` |
| 12 | PASS. AltGr not tried (US / UK layouts). Hold was made of repeated key-downs |
| 13 | PASS: VIEWS off 182 to 178 commands, GAME off 19 |
| 14 | PASS: replay and zone editor |
| 15 | row PASS; a moved Search key NOT TESTED |
| 16 | NOT STARTED (run file) |
| 17 | PASS: 1024x768 and 2560x1440 |
| 18 | PASS: no frame of 12 ms or more while opening and typing `give st`, `set opac`, `goto c`; no exception |

## T-1442, help, bind, alias

| Step | Result |
|---|---|
| 1 | PASS. `help set` has only `set` as its example |
| 2 | PASS: `W is a game key`, `F2 has Open Forest Overlay`, `Esc cannot be bound` (W and Esc go red at Enter, before it the list shows Left Windows / Underscore); the long line is cut in the list and wrapped in the notice. The free list: see "small" |
| 3 | PASS (F1; his F6 is Save spot here) |
| 4 | PASS (Shift + F1, `open views`: there is no `runs` tab in the practice file) |
| 5 | over the F2 menu and in a replay PASS (nothing happens); a dropdown's filter line NOT TESTED; run file NOT STARTED |
| 6 | **PASS**: moved to J, `commands.txt` has it; both rows on J red, both run; after a game restart both are there and both run. Backspace removes the row and its line. RESET ALL KEYS leaves J |
| 7 | PASS: both J lines listed, one `unbind j` frees both |
| 8 | PASS |
| 9 | PASS |
| 10 | PASS: `Command line: 2 named, 2 on keys, 1 line(s) of commands.txt not read.`; `hello` and `# note` still there after the next `alias` |
| 11 | PASS: `menu` no longer runs; it is not red, the list offers `open (menu)` |
| 12 | NOT STARTED (run file) |

## T-1443, the game's commands

| Step | Result |
|---|---|
| 2 | PASS: the light on and off, `current day = 15` |
| 3 | counts PASS (rope 0, 1, 3; stick 18, 13, 18; full: NOT ADDED, you carry all you can; `ARTIFACTKEY NOT REMOVED, you have none`). **FAIL as written: `give "plane axe"`** is `No item "plane axe"`: the item is called `Axe Plane`. The list has the game's own names (AxeRusty, StickBag, AirCanister) |
| 4 | PASS: health 80.1, 51.9 after the hit, 100 after `heal`. With the god mode setting on the hit does nothing |
| 5 | PASS: 0.5, 3, 1; over the pause menu `GAME SPEED NOT CHANGED, the game is paused` |
| 6 | PASS: night, 6, noon, morning, evening, right 0.1 s later; day 15 throughout |
| 7 | `enemies`: NOT THERE, as the log line says. `spawn`: all 23 words make their creature near the player, `deer 3` three. `dynamiteman` is a fireman to the game's own line. Killed by `killclosestenemy` / `killallanimals`, not by hand |
| 8 | `game goto` with a real object's name NOT TESTED; `game enemies` not there. A wrong name: see faults |
| 9 | 37 tried in the sweep (`sw_a.jpg`, `sw_b0.jpg`), 7 more on the way (cavelight, checkday, hitlocalplayer, killclosestenemy, killallanimals, killallworms, `game goto`). About 110 left |
| 10, 11, 12, 14, 15 | NOT STARTED |
| 13 | PASS: `STATS NOT FILLED, load a game first`; GAME off takes all of them and `god`. That the cave light goes out with it: the picture is darker after, not measured |

None of the 44 threw. In the pictures only allowpostprocessing, terrainrender and lightingtimeofdayoverride (and cavelight) show a clear change; for the others the game's answer is all I have.

## Faults
1. `open edit hud` and `give "plane axe"` (above): what a runner would type is refused.
2. `game goto Armsy` with no such object: the game says `'Armsy' not found, cancelling goto`, the bar counts it as done (`ran`, a plain notice).
3. `toggleocclusionculling` twice: `Disabled occlusion culling` both times, it never says enabled.
4. `scioneyeadaption off` / `on` and `allowasync off` / `on` answer with their own usage line and count as done. Whether they do anything was not seen.

## Small
- F2 with the bar open over the F2 menu closes the menu and leaves the bar.
- The free keys of `bind ` include names no keyboard sends alone (Exclaim, Dollar, At, Caret, Less, Greater), and Backspace, arrows and the middle mouse button, which the replay, zone editor and fly keys use. F7 is listed too; in the run file it starts a run. Not tried there.
- A pasted line that starts with an invisible byte order mark: `No command "goto"`, with nothing to see wrong.
- `set `: `timer backdrop` shows no value.
- Once, after `spawn turtle` among cannibals: `NullReferenceException ... animalSpawnFunctions.despawn ()`, game code by its name.

## Item 5 of the order (one Esc, loads, runs)
- One Esc, one thing, PASS: bar with text over play, the pause menu, the F2 menu (in game and at the title): first Esc the text, second the bar, third what is under it.
- During a load PASS: `spot` and `goto` refused. `heal` came after the load had ended, so a game command during a load is NOT TESTED.
- NOT STARTED: T-1570's list (the old search, `[UI] Mode = Search`), everything in a run.

## Next
1. Run file (`rm.sh run`): T-1441 step 16, T-1442 steps 5 and 12 (a practice line in `commands.txt`), T-1443 step 14, refusals in a run, F7 bound.
2. T-1570 with `[UI] Mode = Search`; T-1441 step 15 with a moved key.
3. T-1443 steps 10, 11, 12, 15, a game command during a load, then the rest of step 9: batches for `sw.py` (it has a and b). `inspectgo`, `diagrenderers`, `dumplobbyinfo` may write files beside the game: compare the folder. Kill the spawned enemies first.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\292318758291\scratchpad\t\tools` (copy with `..\dll`, `..\keep`, `..\gw`; replace that id and `recursing-chatterjee-419362`; build `scripts/build-mcp.py`). `..\dll\new` = this build, `..\..\bak` = the v0.24.493 starting copy.
- Start: lock, `reset.sh`, `setup.sh`, `zzspots.py`, Slot1 copied into `0\SinglePlayer`, `rm.sh prac`, `load.py 1`.
- New, also here: `cl.py` (`run(line)`, `o` / `t` / `e` / `x`, `C` = the bar, `GR` = quick picture off the screen, `LG` = its log lines), `sw.py <batch> <from> <to>` (each command once, with a contact sheet; `a >> b` puts it back), `c8.py` (`rows(text)` = the list), `c21.py`, `c26.py`, `c31.py`.
- The log is written every 2 s: read it at the end, not after each line.

## End
Game closed, lock free. v0.24.493 (its released files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy; the slot copy is gone. Real registry: all 94 values as before, 2560x1664 windowed; nothing imported. Sends off, site address dead, speedrun.com key empty the whole time. Tokens: never printed.
