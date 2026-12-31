# The next tester sessions, in the order of what they close

Counted from the round scripts and the task file on 2026-12-31, after tester-2's sessions A to F and M to P and tester-1's R and tester-2's T, U, P, V and the first half of W, and tester-1's X, W and Y's first half and tester-2's rest of W and Y, AC, AA, AD, Z, AB, AE, AF, AG, AH, AI and AJ: 178 of the plan's 531 tasks are open (274 on 30 December before session 1). One tester a session, a fresh one each time, and at most about ten minutes of game in each: a tester's session fills up after that when it looks at much. "Closes" = if every line is right; most of it was never played as listed, so the times are guesses. Commands go after `python scripts/play-round.py`, with `--by <tester>`; one with `--alone` needs the PC alone. AG to AJ go to the main install while game copy 2 is held: see *On the main install*. Dev build of the head named by the coordinator.

| Sessions | What | Closes |
|---|---|---|
| AG to AJ | broken buildings, restarts; the first-move wait, the replay bar; far plants, the ghost tint, the QA tab; an effigy. No one needs to be there | 9 |
| G to I | round 28: the runner's body, bag, menus (session 3) | 7 |
| J to L, Q | rounds 27 and 29, and the lines for the ear (session 4) | 10 |

They are 26 of the 182. The rest is under *The other 156*. G to L are filmed beside the run: denis wants to be told just before (the coordinator does it).

The tester who saw a thing writes its evidence and closes it (`tasks.py evidence T-n "Dev build of <sha>: ..." --by forest-tester`, then `set T-n --status confirmed`): nobody else may, so do it before the handover.

## The small sessions: AG to AJ, then G to Q

In this order; each a fresh tester, each command run by itself, then its pictures looked at, the evidence written, the notes pushed. G to L may run beside another tester, the others need the PC alone. Never two at once. The slot list must say ANONYMOUS before a load. A step that stops: its line says where; play it once more from a fresh start, then note it and go on, nothing else by hand.

| Session | Commands | Closes |
|---|---|---|
| AG (what is left) | `38 --only 1t` | T-1891 |
| AI (what is left) | `45 --only 7`, close the game, `1 --only 6` | T-2193 |
| AJ (what is left) | `33 --only 3` (12 min) | T-2151 |
| G | `28 --only 1 2` | T-1193 T-1523 T-2290 |
| H | `28 --only 2m 3 4` | T-1225 T-1671 T-1224 |
| I | `28 --only 4w`, then `28 --alone` | T-1219 (with H) |
| J | `27 --only 1 2` | T-1080 T-1184 |
| K | `27 --only 2n 3g 5` | T-0982, T-0979 T-1221 (with J) |
| L | `29 --only 1 1f` (starts the game anew in between; in one command) | T-1192 T-1366 |
| Q | the three lines for the ear, below | T-1296 T-1196 T-2292 |

A script says `open ... step N not played` for a task whose steps lie in two sessions: the tester who sees the last of them closes it and names the earlier notes for the rest. Two commands of a round are two starts of the game.

Every script asks for a look at the slot list before it loads a save, once at each start of the game: run it in the background, read its `LOOK at ...` line, look at the picture, then `python scripts/play-hands.py ok` (ANONYMOUS) or `no`. `round-looked.py` of older notes is not needed any more and does not run.

R was played on 31 December (`pc-2026-12-31-tester-1-gate536`): T-1584 T-1587 T-0957 closed, T-2203 seen.
- `44 --alone --only 4k` is done. Whoever plays it again: `round-44-held-reports.md` first.

T, U, P, V and `56 --only 1f 2`, `49 --only 3` of W were played on 31 December (`pc-2026-12-31-tester-2-t`, `-u`, `-p`, `-vw`): T-0880 T-0900 T-0993 T-0749 T-0905 T-1386 T-1052 T-1234 T-0839 T-1073 T-0761 T-0815 T-0881 closed, T-2205 too.

W and Y were played on 31 December (`pc-2026-12-31-tester-1-w`, `-tester-1-y1`, `-tester-2-wy`): T-1050 T-2206 T-0779 T-0866 T-0757 T-0763 T-0807 T-0773 T-0863 T-0883 closed, T-2208 in v0.24.540's game test.

AB was played on 31 December (`pc-2026-12-31-tester-2-ab`): T-1418 T-1563 T-1385 closed. T-1271 is left: since T-2513 no hit lands in the wait, so `5` step 4 now reads that a cannibal stands within 5 m of him in five waits and that no hit took health (I-1706 mended). Its other steps, `3s` and `4l`, were seen right that day.

AC and AA were played on 31 December (`pc-2026-12-31-tester-2-acaa`): T-0902 T-0923 closed, T-2209 before (outside the plan).

AD and Z were played on 31 December (`pc-2026-12-31-tester-2-adz`): T-0783 T-0810 T-0956 T-0984 T-0985 T-0814 closed.

AE and AF were played on 31 December (`pc-2026-12-31-tester-2-ae`, `-af`): T-0543 T-0826 T-0988 T-0962 T-0971 closed.

AH: `5` step 4: at 40 health a cannibal killed him during the capture; no death counts there now, and a capture he was hit in is made again. The 100-health half was right on 31 December. `26`: `4s`, `4` (25 December) and `5` were right; `4u` flies the paused replay by the real W and mouse, then loads a state by a Full load over it; `5m` puts the real mouse on the last mark and on one with a count (three crafts, ×3) at four sizes. T-1216 and T-1617 close with them: name the earlier notes. The air under a count is measured to its line, not its letters, and is only 1 to 2 px at 1280x960: the picture settles a FAIL just under 1. A lone 1 in `5`'s "hits that took health" can be the game's own healing after a blow in the capture: play the step once more. The run's own bombs: on 31 December the second one was no recipe, cause not proved. Before each one there is room for it in the bag now, a failed craft leaves nothing behind, and its line says how many kinds lay on the mat before (0 is right), how many with the five (5), and how many bombs are in the bag of how many. The run is a few seconds longer now: a FAIL of `26` step 1 at the replay's end can be its seek to 24 s stopping short of it. Both are first plays: a step that stops with a line about itself is the script's fault.

AI: T-0735 also wants the cubes in the open list as bright as the closed row's: read a pixel of each in the picture. T-2193's own step 9 has nothing to look at any more. AJ: the effigy runs under a replay of 110 s, then until it burns out; `restores` is the suite's own bush.

After AI and AJ (`pc-2026-12-31-tester-2-ai`, `-aj`): T-0735 T-1216 T-0555 closed; T-1617 is seen whole and waits only for its evidence to be recorded; T-2010 waits for the boulder (I-1307). `38`'s 2b is right. Its `1t`: the held Take set the trap again and it fell 1.1 s later with him still there, so he goes as soon as its sticks are up, and the step judges by their height, not by the trap's flag. `33`'s last reading takes a destroyed effigy for a burnt out one.

AG was played on 31 December (`pc-2026-12-31-tester-2-ag`): T-1175 T-1624 T-2230 closed. T-1891 is left, mended since (I-1707): the script held Take 2.5 s where the game wants 3 or 4, so `1t` holds it 5.5 s; `2b` hits the shelter until it leans by more than 3 degrees. Both count the meshes in run and replay through the reset and the repair: none may be gone that the run had at that time. `38`'s 2l was right on 27 December (the task's evidence), so its line `step 2l not played` is no reason to leave T-1891 open. If the trap is still not set again, `1t`'s hand line says what the game told: the hold 1 s in (about 0.3 = it was taken), and any exception (`ResetTraps.RestoreSafe` threw a NullReference when called by the bridge on 24 December; the same after a real hold would be the game's own fault with a trap built by the script: then one built and set by hand).

X: rounds 46 to 48 were right on 28 December (`rounds-tester-2-2026-12-28.md`); these steps bring together what one task needs from several rounds. T-1253: `47` step 1 of that day is its other half. It was played on 31 December (`pc-2026-12-31-tester-1-run538`): T-1253 closed. T-0757 was closed by `48 --only 3r` in Y: a first, a faster and a slower run with Live delta, Next split and Last time placed on their own (their numbers, the delta's green and red, Next split gone with no time to compare with); how they look with no run is in X's notes. Its six FAIL lines were the script's: END is a split, and the input display's letters lay under the page; mended in `47` and `48`.

A tester alone, session 1 was played on 31 December in two sittings (`pc-2026-12-31-tester-2-menu1`, `-menu2`), no fault of the tool: T-2190 T-2192 T-0782 closed. T-0848 T-1002 T-0784 T-1026 T-0774 were seen right and stay open only because `tasks.py` takes no evidence by tester-2. T-1068's rest is in sitting 3a.

### On the main install

Every command of AG to AJ runs with `--main`. Before it: `game-copy.py off` in the tester's own worktree, uploads off, the bridge on, a Dev build; a new worktree's first start builds the bridge's program and seems to do nothing for two minutes. Each of these rounds brings its own config, spots and local website and puts denis's back at its end; the steps that lean on a setting or a key set it themselves. The slot is 1 of the test saves: the list must say ANONYMOUS. `49`'s 3 and `56`'s 1f hold UPDATES against NOT CHECKED here too. Pictures of Settings > GENERAL may show denis's runner name: leave those out of the repo.

G to L, never played in this form. Their hand lines now name the task that waits for them (T-1194 T-1281 T-1291 T-1670 T-1185 T-1344 T-0977: session 9), so the tasks above close by the script. What to look for beside its own words:
- G, H: T-2290 wants the meat in the watcher's own bag as before the replay. T-2253 the red under the open bag (frost and grey are only made without the bag; it stays open for the door-lock picture, session 9); T-1224 the crouch eye beside the dial.
- I: `28 --alone` moves the real mouse over the bag. One look more, no task waits for it (T-2250.md 6): your own menu opened while the runner has the bag, then the book open; say if their cards or cursor lie over it.
- J: T-1080 is the swing as far on in the replay as in the run; T-1184 clothes, armour, blood, mud and the wash.
- K: `3g` is also a part of T-1626, which stays open. L: T-1366 is the ring of a hold read from the file after a new start.

M and O were played on 31 December (`pc-2026-12-31-tester-2-opm`), P twice (`-p` the last): T-1443 T-2648 T-2670 T-1234 closed.

Q: no script hears. T-1296: 27 step 4's hand line (the watcher's own burning torch is silent in a replay, crackles once again after ESC). T-1196: 29 step 3's (steps, a swing, the book, each once at its moment; silent in the pause). T-2292: 34 step 1's crackle, run against replay. Beside it 31 step 1's "nothing is heard that was not in the run" (part of T-1226), and T-1360, closed but never listened to: after a replay the game's own sounds are back, none of the replay's goes on; wrong = a new task. A tester can read the sound's level and count its rises, as the gates of T-2814 did, but not tell one sound from another; so a person's ear, when denis has the time for ten minutes.

For later hand lines: `python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000` in the background, one start, then pieces of python in the running game (`play-hands.py do < piece.py`); `step("9_...", "2")` plays a round's own step (the round's file name without `.py`). A piece must not end near x 638 on the flat place: that is the finish box. It pictures the slot list and loads nothing until `play-hands.py ok`: the list must say ANONYMOUS, the path alone is not enough. If the start stops because the game reads an account's saves, close Steam (never while the other tester's game runs) and start again. Killing a cannibal: wait near him first, `EnemyHealth.Health 1`, `EnemyHealth.Hit 5`, 6 s, then `type DamageCorpse 80`.

`9 --only 2s`, the head on a stake, is T-2173's check and is not to be played before that mend; the place counts as a cave, so its pictures are black, the list decides. Not beside `9 --only 3` in one start.

T-2251 and T-2252 (round 35 step 6) failed or were not read four times by script, as no cannibal hit him in noclip: if one is near anyway, let it hit him by hand.

## The other 156

Sorted on 30 December. Every open task of the plan is in one session, once. A script goes first, so that the PC never waits for a list.

| What | Tasks |
|---|---|
| Sessions AG to AJ, G to L and Q above | 26 |
| Session S: scripts that exist | 1 |
| New scripts: round 56's T-0593 | 1 |
| Sessions 6 to 12: a tester's hand | 117 |
| Only denis, a gamepad, a second player, a real account, a long run, the moderators | 15 |
| Joins of releases, close with the rest | 16 |
| Nothing for a tester to do | 6 |

## Session S: scripts that exist

Their steps were right in parts on older builds, or one task needs two rounds' lines. Commands after `python scripts/play-round.py`, `--by <tester>` too. In any order; stop anywhere. A task closes when every line and picture of its commands is right.

| Commands | About | Closes |
|---|---|---|
| `37 --only 1` | every blueprint, run against replay (long) | T-1586 |

## New scripts

A first play: a step that stops with a line about itself is the script's fault, note it and go on.

| Commands | What it plays | Closes |
|---|---|---|
| `56 --only 1 4 2t`, `56 --alone --only 1k` | pages at other sizes; T-0593 closes only if 4K (`1k`) was played. `4` and `2t` go before session 7's lines for T-0922 and T-1053. The rest of round 56 is played | T-0593 |

## A tester alone: the order (31 December)

Of the 117 tasks for a hand, 78 need no one else at the PC, no luck and no ear; most closed for the time first. What each asks for stands in the tables of sessions 6 to 12 below. No scripts yet, nothing timed: stop after about ten minutes of game and hand the rest on.

| Order | What | By hand | Tasks |
|---|---|---|---|
| 0 | with the next release's smoke | Steam closed and the tool switched, the box, RESTART TO INSTALL: seen at every smoke, only to be written down | T-0606 T-0990 T-1750 |
| 1 | the menu by the mouse | DELETE's right end, a plain tip, a notice's key, the search box and what it can do, lists that open, no line outside its box | T-0848 T-1002 T-0784 T-1026 T-2190 T-2192 T-0774 T-0782 T-1068 |
| 2 | keys, fields, Edit HUD | keys rebound and used, ESC out of the zone editor and the freecam, Ctrl+A, the wheel, RENAME and RESET, Inputs, Values, BACK | T-0776 T-0817 T-1293 T-1005 T-0775 T-1138 T-0847 T-0912 T-0894 |
| 3 | the run file alone | the typed line's words, its marks without the bridge, a death that ends at the title, the log in a report's zip, the load row | T-1441 T-1442 T-1016 T-0644 T-2328 T-1710 T-2210 |
| 4 | replays, little to set up | a cave and a panel, noclip into the sea, the bag's size, a bomb run, an upgraded axe, own lights | T-1172 T-1181 T-1354 T-1368 T-1189 T-1183 T-1187 |
| 5 | own buildings in replays | gates, a stick in a blueprint, a building on water, a cross and a raft hit, foundation and dock repaired, the raft steered, the cards' size | T-1580 T-1582 T-1585 T-1588 T-1213 T-1589 T-2152 T-1214 T-2254 |
| 6 | the runner's screen and bag | a long run with a long prompt, the bag closed by a hut, the shake after a blast, bow and camcorder, a value in the pause menu | T-1282 T-2253 T-1185 T-1344 T-1670 |
| 7 | spots and loads | RESTART by a camp and on a rope, a new spot with ITEM, an old run, a run's summary against the log | T-1179 T-1355 T-1340 T-2329 T-0953 |
| 8 | plants, fires, pots | two mushrooms, the rabbit trap, the pickup that starts a run, a raft with its fire, cooked and burnt starts, a stew of two things | T-1223 T-2153 T-1369 T-1630 T-2296 T-1552 |
| 9 | throwables and marks | multi-thrower, flare gun, slingshot, plain names, the keys and the bottom-left lines | T-1190 T-1195 T-2310 T-1690 T-1603 |
| 10 | ONLINE on the local site | DELETE ONLINE, download, send, remove, the network off, the times | T-1101 T-2195 T-2197 T-0922 |
| 11 | the window and the game's Options (the PC alone) | Alt+Tab, minimise, Alt+Enter, a drag on a slider, other screen shapes, names above 1080p | T-0587 T-0789 T-1294 T-1619 T-1651 |
| 12 | WORLD | noclip by the keys, Go to, Fullbright, aim and hide, Game off | T-0451 T-1066 T-1072 T-1252 |

Sessions 2 to 12 are split into 17 sittings of 2 to 5 tasks, with their steps and what each picture must show: [`hand-sittings.md`](hand-sittings.md). A tester plays from there.

Session 0 was played on 31 December with v0.24.542's smoke (`pc-2026-12-31-tester-1-run542`): T-0606 T-1750 closed. T-0990 was right too and its evidence is recorded, but `tasks.py` takes no in-game evidence `--by tester-1`, so it is still open.

Left for later (39): what needs luck or skill (a log boost, a real cannibal's hit, a shark, a burning deer), a real cutscene or the endgame, ModAPI on the PC, an ear, or sessions G to L first: T-0244 T-0246 T-0268 T-0295 T-0308 T-0512 T-0752 T-0977 T-1053 T-1194 T-1210 T-1211 T-1212 T-1215 T-1218 T-1220 T-1226 T-1228 T-1233 T-1255 T-1258 T-1280 T-1281 T-1291 T-1358 T-1384 T-1387 T-1422 T-1424 T-1551 T-1598 T-1626 T-2198 T-2251 T-2252 T-2270 T-2297 T-2311 T-2331.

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
| a hang glider, any spot | flown steeply into the ground so that he staggers, RESTART within 0.65 s: walks normally at once and 1 s later. Three ways to force the crash by script failed | none: I-1656 (T-1063 itself is closed) |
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

### Session 9: Replays: what he holds, sees and hears (24)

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
| 28, 1 | a stash or tray opened in the bag, an item made, an upgraded weapon's card (bag, mat and cards are G's and I's: name their notes) | T-1194 T-1281 T-1291 |
| any spot | one run of over 20 s with bombs, a prompt held over 6 s and the bag: `.run.fpk` there, WATCH shows them all (T-1281.md 8; bombs and bag were seen on 28 December, T-1292's evidence, the long prompt never) | T-1282 |
| by a hut | 3 m from it with its door-lock picture in view, the bag opened and closed: in the replay the picture is there at once after it (T-2253.md 5) | T-2253 |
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
