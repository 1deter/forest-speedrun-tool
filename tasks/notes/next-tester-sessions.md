# The next tester sessions, in the order of what they close

Counted from the round scripts and the task file on 2026-12-30, after tester-2's play of v0.24.530: 274 of the plan's 531 tasks were open; 240 since sessions 1, 2a and 2b, round 58's second play and round 44's step 2 (`tasks/notes/pc-2026-12-30-tester-2-s1`, `-s1b`, `-s1c`, `-s2`, `-s3`, `-s2a`, `-s2b`; one fault filed, I-1653). One tester a session, a fresh one each time, and at most about ten minutes of game in each: a tester's session fills up after that when it looks at much (session 2b). "Closes" = if every line is right; nobody has played these as listed, so the times are guesses. Commands go after `python scripts/play-round.py`, with `--by <tester>`; one with `--alone` needs the PC alone. Dev build of the head named by the coordinator.

| Session | What | Closes |
|---|---|---|
| A to F | what is left of sessions 1 and 2, all by script (*The small sessions*) | 13 |
| 3 | Round 28: the runner's body, bag, menus | 10 (4 by the script, 6 by its hand lines) |
| 4 | Rounds 27 and 29, and the lines for the ear | 10 (5 by the script, 5 by hand and ear) |
| 5 | Four short scripts, all alone | 6 (T-2648 and T-2670 stand outside the plan's 531) |

Sessions A to F and 3 to 5 are 37 of the 240. The rest is under *The other 203*. Sessions 3 to 5 are cut the same way: one command a session, its hand lines in the next one. Rounds 27 to 29 are filmed beside the run: denis wants to be told just before (the coordinator does it).

The tester who saw a thing writes its evidence and closes it (`tasks.py evidence T-n "Dev build of <sha>: ..." --by forest-tester`, then `set T-n --status confirmed`): nobody else may, so do it before the handover.

## The small sessions: A to F

In this order; each a fresh tester, each command run by itself, then its pictures looked at, the evidence written, the notes pushed. A, B and C may run beside another tester. D, E and F need the PC alone. Never two at once. Before A, once: `python scripts/build-mcp.py` (the launch tool's mend). Every step marked new was never played: if it stops, its line says where; play it once more from a fresh start, then note it and go on, nothing else by hand.

| Session | Commands | Closes |
|---|---|---|
| A | `35 --only 7` (new, the boss, about 8 minutes) | T-1074 T-1075 T-1278 |
| B | `9 --only 3g 2s`, then `10 --only 4e` (new) | T-1063 T-1408 |
| C | `19 --only 6w` (new), then `58 --only 1`, `4 --only 4 4p` | T-1149 |
| D | `58 --alone` | with C and E: T-0748 T-0759 T-0781 T-0955 T-0957 |
| E | `44 --alone --only 4k`, `16 --alone --only 2k` | the same five |
| F | `21 --alone --only 4k`, `9 --alone --only 2h` | T-2196, T-1046 (see below) |

The five of C, D and E need lines of several sessions: the tester who sees the last of a task's lines closes it and names the earlier notes for the rest. Each task's part:
- T-0748: `58 --only 1` and `--alone` (1k, 4k), 44's `4k`.
- T-0759: `58 --only 1` and `--alone` (1k, 4k), `4 --only 4 4p` (a death with each answer).
- T-0781: `58 --alone` (4k). T-0955: 4k and 5k of it, 44's `4k`.
- T-0957: `58 --alone` (6k), 16's `2k`.

"Not found on the page" is the script's fault until a look says otherwise. OPEN, GET KEY and PASTE of GENERAL are not clicked: they open the browser or read the clipboard.

What each new step does:
- **`35 --only 7`, the boss.** The way in of T-0536.md: the trigger `EndgameEntrance/LoadEndgame` and whatever is off above it switched on, the stuck action set to None, then `SetCanLoad` and `ForceLoad` (session 2a's `ForceLoad` came while it was off, which sticks). Then as on 22 December (`pc-2026-12-22x-tester2`): her seat, the cutscene (65 s), a spot in her room, eight freezes in the fight, WATCH. Undrawn walls are no fault of the replay. T-1278 closes only if she turned in a freeze and moved on (the step says so). Panels passed in replays on 22 December (`pc-2026-12-22-tester-1q`, `-1t`), so with her seen right T-1074 and T-1075 can close; say in the evidence what was seen where.
- **`9 --only 3g`, the glider crash.** The bridge's `tp` cancels the next hard landing for 30 s, which is why the forced crash of 22 December gave no stagger; the step takes that off in the air. First a crash without RESTART, which must stagger, then one with RESTART in the stagger. No stagger, or three RESTARTs that came too late: NOT READ, never a pass.
- **`9 --only 2s`, the skull on a stake (I-1653).** Lists what is drawn round the outdoor boards before twelve swings, after them and after RESTART, and prints the name of what is missing. Its FAIL is the known fault; NOT READ means the skull was not hit; before believing a pass, look whether the printed names and the picture hold the skull. Write the name it prints into I-1653. No task waits for it.
- **`10 --only 4e`, the save in the endgame.** The lab loaded as for the boss, the game's own save into the test slot, the slot loaded from the title, then a death on the surface. The suite puts the slot back.
- **`19 --only 6w`, the run line.** One run up built stairs, down the rope of Cave 10 and through the sea, then its line looked at from the side at each. If a place was not in the run, its line stays BY HAND and T-1149 open.
- **T-1046** is about small hitches after a RESTART: `2h` measures them. Beside it, that a load puts things back as before: sapling and bush (round 9 step 1), the boards and a cannibal's limb (session 2b) were seen; a plant of a zone was not, there is none where it was looked for. Close it when `2h` is right, the evidence saying that the zone's plant was not seen (the coordinator, 30 December); the plant is its own open check, I-1654.

By hand nothing is left of sessions 1 and 2. For later hand lines: `python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000` in the background, one start, then pieces of python in the running game (`play-hands.py do < piece.py`); `step("9_...", "2")` plays a round's own step (the round's file name without `.py`). A piece must not end near x 638 on the flat place: that is the finish box. It pictures the slot list and loads nothing until `play-hands.py ok`: the list must say ANONYMOUS, the path alone is not enough. If the start stops because the game reads an account's saves, close Steam (never while the other tester's game runs) and start again. Killing a cannibal: wait near him first, `EnemyHealth.Health 1`, `EnemyHealth.Hit 5`, 6 s, then `type DamageCorpse 80`.

T-2251 and T-2252 (round 35 step 6) failed or were not read four times by script, as no cannibal hit him in noclip: if one is near anyway, let it hit him by hand.

T-0971 (round 26's `2n`) needs little more: a run with its inputs taken out was seen in session 1 with INPUTS grey, its reason and no tile (T-0820's evidence); the tester who plays `2n` closes it.

## Session 3: round 28

`28`, then `28 --alone`; the first was never played. One look more, no task waits for it (T-2250.md 6): your own menu opened while the runner has the bag, then the book open; say if their cards or cursor lie over it. T-1193 T-1225 T-1523 T-2290. With its hand lines: T-1219 T-1224 T-1282 T-1291 T-1671 T-2253.

## Session 4: rounds 27 and 29, sound on

1. `27`: T-0979 T-0982 T-1221. With its hand line (the bridge spot, the lighter): T-1080 T-1184.
2. `29`: T-1192 T-1366.
3. By ear: 27 step 4's line (T-1296), 29 step 3's (T-1196), 34 step 1's crackle (T-2292). Of 31 step 1 "nothing is heard that was not in the run" (part of T-1226). T-1187 wants 27's lighter, bomb and cave lines as well.
4. One extra line, no task waits for it: T-1360 is closed (view, body, time, enemies seen), but nobody listened. With a replay on that makes sounds, its module's `Failed()` over the bridge (round 25 step 4): the game's own sounds are back, none of the replay's goes on. Wrong = a new task.

## Session 5: four short scripts, alone on the PC

1. `22 --alone --only 9n`, new, not played. T-1443. Before it a copy of the game's registry key to a file (never import it). On v0.24.530 step 9 was right (189 lines of 155 commands) and 9p too, but for the script's own undo (mended) and four commands no picture showed; 9n reads those as numbers: rain (the clouds grow some 40 s first, so 45 s was too short), the ground's own detail value, the game's count of cut trees, his health after `poison`. Whole = T-1443 closes, its evidence saying that the rest was judged by the answer only (the coordinator, 30 December). The four are the game's own commands: ours is that they run and that one which does nothing is not offered (T-1443.md 9). So one that 9n shows doing nothing goes on `ConsoleCommands.Never`, as a task of its own; its number then stays out of T-1443.
2. `36 --only 3`, mended on 30 December and not played since: T-1584 T-1587. It put nothing on the racks before: `BuildProbe.Use` only switches pictures on. Now the game's own key puts two things on each, and the holder's own fields say whether they are there. No earlier pass relied on the old way.
3. `99 --alone`, whole (gate, slot, kept, kinds): T-2648. Steps 1 to 4 were right in v0.24.529's gate. The floor, roof, foundation, stairs, dock, wall and coaster were right twice; the raft's lines are out, no raft the book has carries such lists. Its FAIL lines on v0.24.530 counted racks of the save, mended.
4. `7 --alone --only 1 2 3`, about 13 minutes: T-1234 T-2670. All of it was right in parts on several versions; only a tester's own evidence for a pass is missing.
   - T-1234: step 1's finish under 50 ms (23.3 on v0.24.528), `.run.fpk` there at once, the local site takes it (step 2), WATCH plays it (step 3).
   - T-2670: step 2 right (8 of 8, 30 ms, on f88a84e95). Its other line, a game closed within a second of the finish sends the run once at the next start, by hand (T-2670.md 2; right on f88a84e95). The finish frame did not get shorter by it (29.9 against 28.8 ms): don't promise that.

T-1234's step 4 is not owed. It read 48 of 50 ms with the allocation tracker on: a later play a little over is no proof of a fault, compare "ours" first (39.5 there, 24.5 without the tracker).

## The other 203

Sorted on 30 December. Every open task of the plan is in one session, once. A script goes first, so that the PC never waits for a list.

| What | Tasks |
|---|---|
| Sessions A to F and 3 to 5 above | 37 |
| Session S: scripts that exist (its T-2196 is session F's) | 34 |
| New scripts: rounds 56, 26 and 33 (round 58's five are C to E's) | 18 |
| Sessions 6 to 12: a tester's hand | 114 |
| Only denis, a gamepad, a second player, a real account, a long run, the moderators | 15 |
| Joins of releases, close with the rest | 16 |
| Nothing for a tester to do | 6 |

## Session S: scripts that exist

Their steps were right in parts on older builds, or one task needs two rounds' lines. Commands after `python scripts/play-round.py`, `--by <tester>` too. In any order; stop anywhere. A task closes when every line and picture of its commands is right.

| Commands | About | Closes |
|---|---|---|
| `2 --only 5`, `3 --only 5` | NOT VALID's words, and the line with the key rebound | T-0866 |
| `3 --only 4` | a run's start that fails: plain words | T-0543 |
| `5 --only 3 3s 4 4l` | attackers before the world stops; the lighter lit through the wait | T-1271 T-1418 |
| `9 --only 1 1i` | bushes and items over an older and a newer spot | T-1385 T-1563 |
| `10 --only 1` | two RESTARTs close together | T-1175 |
| `14 --only 2`, then `14 --alone --only 2e` | a cave door's walk ended by RESTART, by ESC | T-2230 |
| `15 --only 1 2 5`, `17 --only 1b` | empty lists, the sub line, the dividers, LOCAL and ONLINE | T-0826 T-0985 T-0988 |
| `18 --only 7 9`, `53` | WORLD, RUN LINES, REPLAY and Settings' pages beside their mocks | T-0763 T-0807 |
| `19 --only 1h 3`, `47 --only 1`, then `19 --alone --only 1` | the in-world modes beside their mocks, their key rows | T-0783 T-0810 T-0902 T-0923 |
| `26 --only 5` | the replay bar at other sizes | T-1617 |
| `32 --only 1`, `40 --only 3 3w` | plants by the runner; the run in a cave | T-2010 |
| `37 --only 1` | every blueprint, run against replay (long) | T-1586 |
| `38 --only 1t 2b 2l` | broken buildings | T-1624 T-1891 |
| `44`, `45 --only 5 6`, `49 --only 3` | box corners, group gaps, the Views settings (with `18 --only 7 9` above) | T-0883 T-0956 T-0962 |
| `46 --only 1 1d`, `47 --only 1`, `48 --only 1 2 3`, `6 --only 2` | switched-off features, one look for every frame, placed values, hint boxes | T-1253 T-0773 T-0757 T-0814 |
| `48 --alone --only 3k`, `45 --only 5` | the item pickers' names | T-0863 |
| `21 --alone --only 4k` | P bound to the replay's pause (T-2196.md 8); all else of it was seen, `set feature` on 24 December (`pc-2026-12-24-tester-1dd`) | T-2196 |
| `17 --only 2` | an online spot renamed on the site takes the change by itself (its Refresh row is gone) | T-0984 |
| `41 --only 3b` | the ghost tint's cubes, by eye | T-0735 |
| `45 --only 6` | the QA tab, by eye; T-2193.md 9 has nothing to look at any more | T-2193 |
| `python scripts/e2e.py launch restores` | the suite's bush; it has passed since 23 December, a tester's own evidence is missing | T-0555 |

## New scripts

A first play: a step that stops with a line about itself is the script's fault, note it and go on.

| Commands | What it plays | Closes |
|---|---|---|
| `58 --alone` | the controls of GENERAL, DEATHS, Settings, Views and Edit HUD each clicked, its value read back; with `58 --only 1`, `44 --alone --only 4k`, `16 --alone --only 2k`, `4 --only 4 4p` (*The small sessions*) | T-0748 T-0759 T-0781 T-0955 T-0957 |
| `56`, then `56 --alone` | other sizes (2560x1664, 1440p, 4K where the screen has it) and looks: notices, colours, times, timer looks; alone: held keys, the hold ring, the timer's key, typing in KEY REMAPS. T-0593 closes only if its 4K step (`1k`) was played | T-0593 T-0880 T-0881 T-0900 T-0761 T-0815 T-1052 T-0779 T-0839 T-1073 T-0993 T-0905 T-0749 T-1050 T-1386 |
| `26 --only 4s 2n` | a replay at 0.1 to 2 times the speed and left from its end; a run saved without inputs. `2n` starts the game itself: close it first | T-0971 T-1216 |
| `33 --only 3` | an effigy under a replay of 110 s, then left until it burns out, 12 min in all | T-2151 |

## Sessions 6 to 12: a tester's hand

The round and step in the first column print the full words as BY HAND lines; a task's own steps are in `tasks/notes/T-n*.md` and its evidence. Order: 9 to 11 hold the most that nothing else shows.

### Session 6: Runs, saves and loads (16)

| Where | By hand | Closes |
|---|---|---|
| a run file game, a run | On death = Reload save, a death that ends at the title: no swing as he is back, the pointer free | T-1016 |
| a run | the typed line with a spot's name in quotes; `help`, `bind`, `alias` with the run file alone; a bound practice line after the run file was used | T-1441 T-1442 |
| Cave 6, a run | a real log boost: named in the log (`Move seen: lift ... log boost`) and on the run's page | T-0244 T-0268 |
| a run without the bridge | its `marks.txt`: every named event; a wall of several pieces and a floor of 100 logs with their boxes | T-0644 T-2328 |
| an older run, practice file | a run from before hits had a kind still opens | T-2329 |
| a run with a passenger found and a drawing taken | both ticked on the 100% list as they happen | T-1358 |
| a spot by a camp | RESTART, wait 10 s, first key: nothing moved before it, no sleeper stands | T-1179 |
| a spot on a rope | RESTART: he hangs there at once, not at the old place | T-1355 |
| a new spot | TIMED ticked, a zone placed in the editor, an ITEM split that fires in a run | T-1340 |
| Runs, a board with runs | the menu's frames: no line outside its box | T-1068 |
| a cave, a run | a cave entry and a death restart: the summary's loads against the log's `Load timing` lines | T-0953 |
| spots | two of its seven steps (bug-hunt-in-game.md, bcb11fab and fc712b53): a downloaded run spot whose start arrives later, from the local site; two spots around Megan's transformation | T-1384 |
| a save in the endgame | a load left half way; a placed HUD value dropped with F2 | T-1422 |

### Session 7: Practice, Views and the typed line, by the mouse (24)

| Where | By hand | Closes |
|---|---|---|
| Practice | a click on the right end of DELETE confirms; Compare to stays shut | T-0848 |
| Views > WORLD | noclip flown by the keys, Go to typed, Fullbright by its slider | T-0451 |
| Views > RUN LINES | the pointer on Live line: a plain tip | T-1002 |
| Views > WORLD, near a creepy | aim and hide, one shape stays hidden as it moves; the box list typed and clicked | T-1066 T-1072 |
| Settings > KEYS | a key of ZONE EDITOR, REPLAY, FLY and PAINT rebound and used | T-0776 |
| the zone editor, the freecam | ESC ends it and no pause menu opens; the freecam by its key at the title, then the title's buttons clicked | T-0817 T-1293 |
| the search menu | a setting picked with Enter, `/` again; ESC on a category's page and in the speedrun.com box; its paint stroke, other runners' names, once with the run file | T-1026 T-2190 T-2192 |
| Practice > ONLINE, TOP TIMES | after `56`: a time reads the same in both, at 1 and 3 decimals | T-0922 |
| the title | after `56`: NEW LOOK (a config of an older version) with a second notice beside it, both whole | T-1053 |
| Practice > ONLINE | DELETE ONLINE of an own spot, its box used by the mouse | T-1101 |
| Practice > ONLINE | the network off; SAVE HERE, Name, DOWNLOAD and DELETE by the mouse | T-2195 T-2197 |
| Updates | opened from its notice; the switch with a real download | T-2198 |
| Settings | a list that opens upward while typing, the reply box, F2 and F7 with a list open, the caret's blink | T-0782 T-0512 T-0774 T-1005 |
| lists | the wheel over the changelog, the spots, an own long 100% list: whole rows | T-0775 |
| a notice with a key | PAINT FULL and a cap: opens KEYS on the lit row | T-0784 |
| Overlay features > Game off | hits and hard landings are not drawn; a comparison's markers | T-1252 |

### Session 8: The HUD and the game's Options, by the mouse (10)

| Where | By hand | Closes |
|---|---|---|
| Options > DISPLAY | borderless: Alt+Tab, minimise, Alt+Enter, a restart | T-0587 |
| Options, sliders | a press that goes on as a drag; a typed number; the arrow keys are known (T-1039) | T-0789 T-1294 |
| Options > BACK | ESC and BACK, then Edit HUD: nothing live behind it | T-0894 |
| Edit HUD | RENAME and RESET on the first click; the Inputs block resized beside an x; Enter adds an item | T-1138 T-0847 T-0912 |
| another screen shape | single values and a profile made on another shape keep their side | T-1619 |
| above 1080p | a replay marker's and a compared run's name | T-1651 |
| a save nearly 100% | the tab, the held list, a tracked item in the timer | T-0752 |

### Session 9: Replays: what he holds, sees and hears (21)

| Where | By hand | Closes |
|---|---|---|
| 25, 4 | a replay that enters a cave and breaks a panel there | T-1172 |
| 25, 5 | noclip into deep sea: health as it was | T-1181 |
| 25, 2 | a real pouch, a save, a load, WATCH, ESC | T-1354 |
| 25, 4c | a bomb run's explosions in its replay | T-1368 |
| 27, 1 | run 527 at the andromeda bridge spot | T-0977 |
| 27, 4 | the runner's lighter in water; an own lighter lit, an own timed bomb, a dark cave | T-1183 T-1187 |
| 27, 2 | the watcher's axe upgraded, the runner's bare | T-1189 |
| 27, 3 | a rope, a raft, a run of an old version | T-1626 |
| 28, 4 | the camera's shake after an explosion | T-1185 |
| 28, 1 | a storage in the bag, an upgraded weapon's card | T-1194 T-1281 |
| 28, 5 | the bow drawn, the camcorder up | T-1344 |
| 28, 3 | a value changed with the mouse in the pause menu | T-1670 |
| 29, 2 | a multi-thrower with bombs, a flare gun, a slingshot | T-1190 T-1195 |
| 29, 4 | a kill, food, a building: plain names on the bar and the site's list | T-2310 |
| a WATCH, practice file | T-1690-in-game.md 4 and T-1603.md 9: keys, quick slots and the game's bottom-left lines as in the run | T-1690 T-1603 |
| 29, 5 | a run over dusk, rain at a cave's mouth; the camcorder's film, two drawings, a map piece | T-1212 T-1218 |

### Session 10: Replays: plants, fires, enemies, water (17)

| Where | By hand | Closes |
|---|---|---|
| 30, 1 | trip wire, water, sap, crane, zipline, rock thrower, lab lamps, slide show; a fern's and sapling's pieces fly | T-1210 T-1220 T-1228 |
| 30, 2 | two mushrooms taken, watched from afar | T-1223 |
| 30, 3 and 4 | the rabbit trap beside the way; the pickup that starts a run is gone in the replay | T-2153 T-1369 |
| 31, 1 | a rock under him, a tree felled far off, a dragged playhead, FREE CAM 100 m off, the sounds | T-1226 |
| 33, 1 | a raft broken with its fire | T-1630 |
| 33, 2 | the pot, a cooked and a burnt start, a rack's done food, a piece on a dead fire | T-2296 |
| 34, 2 | a deer burning; one lit twice; its flames' times to 0.3 s | T-2270 T-2311 |
| 35, 6 | a cannibal's own hit: the watcher's skin clean after ESC, the red edge as in the run | T-2251 T-2252 |
| 39, 1 and 2 | fish, a shark, birds and geese beside the run; motion blur on | T-1255 T-1258 T-2331 |
| water | a real shark's kill ends the run's time | T-1598 |

### Session 11: Replays: buildings, caves, doors (14)

| Where | By hand | Closes |
|---|---|---|
| 36, 5 | an older run's white house | T-1551 |
| 36, 3 | a stew with two things in its pot | T-1552 |
| 36, 1s and 2 | a gate with two leaves, one from before the run, a stick put into a blueprint, a real victim in a trap | T-1580 T-1582 T-1585 |
| 37 | a building on water | T-1588 |
| 38, 1 | fires, traps and damage; a cross hit with a real axe, a raft hit and steered | T-1213 T-1589 |
| 38, 2 and 3 | a foundation, dock and floating raft repaired; the raft steered | T-2152 T-1214 |
| 38, 4 | step 5 of T-2254.md, the cards' size | T-2254 |
| 40, 1 | a keycard door, an endgame device | T-1211 |
| 40, 2 | a real cutscene | T-1215 |
| 40, 3 | a first death in the run | T-2297 |

### Session 12: The game's start and other programs (12)

| Where | By hand | Closes |
|---|---|---|
| a copy with ModAPI | it starts, F1 opens, a finished run is flagged, a second install, an update with ModAPI in | T-0246 T-0295 T-0308 T-1280 T-1387 |
| Steam | Steam closed, then the tool switched: one game, no console window; the box beside its mock; RESTART TO INSTALL right after a close (passed at each release's smoke: write it there) | T-0606 T-0990 T-1750 |
| the run file alone | T-1710.md list 1 E and F, the log in a problem report's zip; a second start and the load row at another text size | T-1710 T-2210 |
| long | a fight of over ten minutes kept to its end in WATCH; the long run by ear | T-1233 T-1424 |

## Only denis, or what a tester does not have (15)

| Needs | What | Tasks |
|---|---|---|
| denis's eyes or word | COMPARE by eye; the mock's thin rule between the last split and the clock (the timer has none); bare split names with every column off: keep?; the replay bar as it is now; SEND's colour (shows only with a real key) | T-0037 T-0742 T-1273 T-1601 T-1613 |
| a gamepad | the menus, the game's Options, their lit row, the box behind the typed line | T-0700 T-0996 T-1970 T-2199 |
| a second player | the first-move wait in co-op | T-1363 |
| a real speedrun.com account | signing in, GENERAL with a linked account, one real send | T-0750 T-0954 T-1010 |
| the next long run | a bundle over 4 MB reaches the site: no script makes one cheaply, look at the next real one | T-0399 |
| the moderators | the cave entry's freeze | T-1712 |

## Nothing for a tester to do

- T-0909: the fault needs a list that grows between two frames; its unit test holds it.
- T-0732: nothing to see in the game: unused code; one piece is left (I-0570).
- T-1890: only a comparison with an old build is left, which can't be made any more.
- T-2295: a real open fault: failed twice, a bush jumped back into stands upright.
- T-0227: the test of the whole tool: closes last.
- T-0712: the redesign's frame: closes with its parts.
- The 16 joins of releases, each closes with the rest: T-1349 T-1481 T-1521 T-1571 T-1594 T-1600 T-1607 T-1616 T-1771 T-1772 T-2092 T-2094 T-2095 T-2096 T-2099 T-2101.

Gone, set to wontfix on 30 December, not seen passing (the coordinator's call, not denis's word): T-0824 (WORLD's PREVIEW went with the new filter, T-1066, a5a3cb9dc), T-0597 and T-0726 (the next-death line went with the new Deaths page, T-0759, 7d255ce28).

## Single ones worth knowing

- T-1223 (round 30 step 2): on v0.24.530 a berry and a marigold were right from 179 m, but the task is about mushrooms and the meadow had none. Two mushrooms by hand; the script no longer fails for their lack. The marigold's icon that stays is I-1622.
- T-1552: a stew with two things in its pot, in a run and its replay, by hand.
- T-1424 an ear on the long run's WATCH; T-0953 a run by hand with a cave entry and a death restart; T-1710 the run file alone (T-1710.md list 1, E and F) and the log in a problem report's zip.
- T-0782 T-0954 T-0960 T-0985: open though their steps were right, for what their last lines name.
- Round 51 (the website) was played on 27 December on a local copy, 14 of its 17 tasks closed, T-0096 dropped as replaced by the redesign (ad2a21103; the coordinator's call, not denis's word). T-1353 closed on 28 December. Left: T-0037 (the COMPARE page, for denis's eyes).

## Round 7's finish

How the script measures a finish:
- A clean-up of the memory after the finish. The game cleans up once in one to three minutes, for 0.1 s, whenever what the run asks for (76 MB in the three minutes with the tracker on) has filled the heap; saving asked for 411 KB of it (27 December; the send and the finish card were not summed). In a window of some seconds it is mostly chance, and it stood in the way of the question. The script now cleans up a second before the finish. The limit stays 50 ms; in steps 1 and 4 a clean-up that still comes then was asked for by the finish and fails the line, in step 2, whose window is half a minute, it is printed and not judged (T-2670). A finish that asks for much memory without filling the heap is not caught by that: step 4's `Finish memory` lines say how much, and no limit judges it.
- He was put into the end by the bridge, so the frame of that jump was in the finish's number. He walks in now; when he can't, the output says so.
- The bombs: he was being hit. He is put 30 m off for each try. The game's own call ends in the same throw as the key, and the recording hears that throw, so such a bomb counts for what a bomb does afterwards (the run, its replay, its file), not for a line about the key itself; the line says which it was (the coordinator, 28 December). No line of rounds 7 and 29 is about the key.

# The 33 tasks not worth a game test

The plan's 33; the 34 counted before had T-1552 in it, which stays open for round 36's hand line.

denis, 28 December 2026, card "Close all 32": closed with these reasons, not as "seen in the game" (status wontfix in the task file). T-1712, the 33rd, stays open: it waits for the moderators.

What they were about is gone from the tool:
- T-0603: the name in the game; it reads FOREST OVERLAY now.
- T-0579: panels mode, a close button that was an empty square.
- T-0580: panels mode, a new panel covered the one before.
- T-0581: the first Edit HUD, a button cut by the scroll bar.
- T-0582: the old search, its empty first view.
- T-0583: the first Runs page, a long text and a category picker.
- T-0585: panels mode had no EDIT HUD, the old search found no spot.
- T-0586: the first Edit HUD, a long instruction text.
- T-0736: the old default menu had no switch to hold back runs.
- T-0767: groundwork for the old search.
- T-0772: groundwork for panels mode.
- T-1406: the old search listed keys that only act while held.
- T-1570: ESC did not leave the old search.

Replaced by a later task with its own check:
- T-0793: a shorter wait in loads; T-2210 decides now where it is used.

Only in our own test build, no runner gets it:
- T-0500: commands with which we set up a practice spot from outside.
- T-0885: the look of the button "Let deter see this game".

No game test can show it, the automatic tests do on every build:
- T-0306: small follow-ups of the redesign.
- T-0621: rare ways to lose a problem report as the game closes.
- T-0946: a test that failed now and then.
- T-1051: a refused speedrun.com send no longer removes a good key.

Measured, a known small difference at the start of a new game (exact counts are not critical: denis, 17 and 19 December):
- T-0790: the plain game keeps about 20 more trees from the opening.
- T-0832: about 4 to 9 fewer trees at one place after a save was loaded.
- T-0838: fewer plant places at one place, 498 against 1198.

Passed in the game; what is left is a small thing noted by itself in the list of ideas:
- T-0746: Edit HUD's Inputs page (left: a choice about the replay's keys, I-0099, and the pressed colour's opacity, I-0172).
- T-0777: two keys as one bind (left: long names are cut in one list, I-0173).
- T-1178: a replay over a frozen moment (left: one small jump, I-0384).
- T-1227: the gate of a defensive wall in replays (left: two rare gates, I-0432).
- T-1321: own online spots update by themselves (left: a wrong comment in the code, I-0604).
- T-1565: a spot file that could not be tidied (left: the same for a HUD profile's message, I-0620).
- T-1583: a gun on a rack, a seed in a garden (left: four small gaps, I-0630).
- T-1605: the Run timer's tick in Edit HUD (left: its row in one rare order of clicks, I-0637).
- T-1622: nothing of a building twice in a replay (left: three rare cases, I-0660 to I-0662).

Switched off until the speedrun.com moderators decide:
- T-1712: the 0.4 s freeze at a cave's entry.
