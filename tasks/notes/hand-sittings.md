# Hand sessions 2 to 12, in sittings of 3 to 5 tasks

Written 31 December 2026 from the tasks' notes, their evidence and the rounds' own lists of what they leave. **Nothing here was
played, and no line was tried in a game**: a line that fails is this page's fault. Note it, do the step by the mouse, go on.
What each task is about stands in its own note; here is only what is still owed. One sitting is one tester and one start.

## The same for every sitting

1. With every game closed: `scripts/keep-saves.py` into a new folder. Uploads, tokens and the local site are `play-hands.py`'s own work. Name the build by its commit.
2. `python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000 --alone` in the background (3a, 3b with `--run-file` too, 5a to 5c without `--alone`). It asks for a look at the slot list: ANONYMOUS, then `play-hands.py ok`.
3. First piece: the head of `pc-2026-12-31-tester-2-menu1/tools/2.py`, down to `r.window(*m.BIG)` (the helpers `G(module, field)`, `fr`, `find`, `clk(name, text)`, `K(scan code)`).
   They stay for the later pieces. Then add (films and WATCH need the practice file: not in 3a and 3b, but where a row says "both files"):
   ```python
   x=r.shared("replays"); B=r.shared("buildings"); E=r.shared("edit_hud"); add=r.shared("side_by_side").add; equip=r.shared("side_by_side").equip
   ```
4. In a piece: `m.typed(r,"open settings keys")` opens a page, `x.watch(r,"<spot>")` / `x.leave(r)` a replay, `b(add(29,2))` gives two timed bombs, `b(equip(80))`
   puts the axe in the hand, `step("38_hit_broken","2")` plays a round's own step, `r.said(mk)` is the log since `mk=r.mark()`.
   Scan codes: ESC 01, ENTER 1c, BACK 0e, CTRL 1d, A 1e, K 25, F2 3c, `/` 35, SPACE 39, W 11.
   Items: axe 80, stick 57, rock 53, cloth 33, booze 37, sap 104, feather 42, meat 123, arrow 83, bow 79, molotov 71, bomb 29, dynamite 175, lighter 48.
5. "Same moment" = the replay paused and put to the run's clock: `side_by_side.film(...)` then `beside(...)` does both, as in round 27's `lights`.
6. A task is done when every line of its row was seen. Seen under `--by tester-2`, `tasks.py` may refuse `confirmed`: record the evidence, leave it open, say so.
7. Stop after about ten minutes of game or when something needs working out: the rest goes to the next tester with one line why.

**Order.** 2a, 2b, 4a, 4b, 3a, 3b, 5a, then the others in their number's order. 3a and 3b start with `--run-file`. The real mouse and keys need the PC alone (`--alone`): all but 5a to 5c.

| Sitting | About | Tasks |
|---|---|---|
| 2a | keys, ESC, the freecam at the title | T-0776 T-0817 T-1293 T-1005 |
| 2b | the wheel, Edit HUD, BACK | T-0775 T-1138 T-0847 T-0912 T-0894 |
| 3a | the run file alone: Runs, a death, the typed line | T-1068 T-1016 T-1441 T-1442 |
| 3b | the run file alone: marks, buildings, the log | T-0644 T-2328 T-1710 T-2210 |
| 4a | replays: what he carries | T-1354 T-1189 T-1183 T-1187 |
| 4b | replays: a cave, the sea, a bomb | T-1172 T-1181 T-1368 |
| 5a | repairs, the raft, the cards (round 38's own steps) | T-2152 T-1214 T-2254 T-1589 |
| 5b | gates, a blueprint, fires and traps | T-1580 T-1582 T-1585 T-1213 |
| 5c | a load in a run, on the water | T-1891 T-1588 |
| 6 | the runner's screen and bag | T-1282 T-2253 T-1185 T-1344 T-1670 |
| 7 | spots and loads | T-1179 T-1355 T-1340 T-2329 T-0953 |
| 8a | plants, a raft's fire | T-1223 T-2153 T-1369 T-1630 |
| 8b | food and pots | T-2296 T-1552 |
| 9 | throwables, marks | T-1190 T-1195 T-2310 T-1690 T-1603 |
| 10 | ONLINE on the local site | T-1101 T-2195 T-2197 T-0922 |
| 11 | the window, the game's Options, other shapes | T-0587 T-0789 T-1294 T-1619 T-1651 |
| 12 | WORLD, Game off | T-0451 T-1066 T-1072 T-1252 |

T-0774 has nothing left: the LiveSplit file's two lists are made in the code and drawn nowhere since the LiveSplit import went from the pages (T-0762).
All its other lists were seen on 31 December.

## 2a: keys, ESC, the freecam at the title

Set-up: `w19=P.load_file(e2e.ROOT/"tests"/"rounds"/"19_in_the_world.py","r19h"); w19.ready(r); r.window(1920,1080)`. `w19.press(r,"K")` presses a real key.

| Task | Do | Each picture must show |
|---|---|---|
| T-0776 | 1. `m.typed(r,"open settings keys")`, scrolled past each band. 2. `step("19_in_the_world","4")`, then `"4r"`: one key of each group on another key, pressed in its mode. | 1. the bands ZONE EDITOR, REPLAY, FLY and PAINT, each with its keys. 2. the mode's key row shows the new key, and the key does its work. The cap that opens KEYS at its row was seen on 31 December. |
| T-0817 | 1. Zone editor opened from F2 > Practice > EDIT, real ESC. 2. ESC (pause menu) > OVERLAY > the same, real ESC. 3. `w19.fly(r)`, real ESC. After each: `w19.menu(r)`, `static:UnityEngine.Time timeScale`, `x.free(r)`. | the game in play, no pause menu; it reads `closed`, 1, more than 0.3 m walked |
| T-1293 | 1. In play: `step("19_in_the_world","2")` (it restarts the game: look at the list, `ok`, `more`). 2. At the title: Views > WORLD > Freecam by a click, F2, W held for 1 s, real ESC, click SINGLE PLAYER. 3. The same with the freecam's own key (on and off). 4. The same, left by the row's tick. 5. Load the save, freecam on, quit to the title with it on. | after each way: the pointer where the mouse was moved to, and SINGLE PLAYER's page open; back with its BACK |
| T-1005 | In Practice's search and in Settings > KEY REMAPS' filter: click it, type `rope` (not N or M first: I-1609), CTRL+A, picture, BACK, picture, a third picture 0.5 s later. | all four letters lit; then the field empty; the caret there in one of the last two pictures and not in the other |

## 2b: the wheel, Edit HUD, BACK

Set-up: `r.window(1920,1080)`, a save loaded. `E.to(r,"values")` opens a page of Edit HUD, `E.click(r,frame,"WORD")` clicks a word of `m.take(r,name)`.

| Task | Do | Each picture must show |
|---|---|---|
| T-0775 | Three lists: Updates' changelog (`open updates`), Practice > LOCAL with more spots than fit (`step("15_practice_lists","1")` leaves none, so put 40 in one group with `e2e.segments`), the 100% tab at 1024x768 with the runner's own long list. On each: a picture, one notch down (`r.real("wheel",0.2,1,-120,0.15)`), a picture, ten notches, a picture, to the end, a picture. | one notch moves whole rows; no half row at the top or bottom; the group's band stays at the top; a flat bar 8 px wide at the right; nothing moved sideways |
| T-1138 | NEW, DUPLICATE and DELETE are round 47's `3p` and were right. Left: 1. a NEW profile, RENAME with one click, type `rig`, ENTER. 2. move the timer 50 px, RESET with one click (SURE? counts as its question). 3. DELETE the new one, the old profile back. | 1. the name being typed after the first click, then the new name at the foot. 2. SURE? after the first click, after the second the timer where it was. 3. the first profile's name at the foot |
| T-0847 | `E.to(r,"inputs")`, Size 50, 100, 200. At each: a picture at 100 % crop; a click on the x of a key in the block's middle and of one at its edge; then drag the block's right edge by 40 px. DEFAULT KEYS after each size. | at every size no x lies on a letter; the clicked key is gone, the others stay; the block grew, no key went |
| T-0912 | `E.to(r,"values")`: click `+  Item`, type `rope`, ENTER; open the new item's page; ESC. Then the bag open (I), F2 > EDIT HUD, ESC twice. | the row reads `+ Item`; the results in capitals; ENTER put ROPE on the list; its page has `Text before` in dim capitals, REMOVE alone on its row, the foot ESC DONE; at the end the bag as before |
| T-0894 | Title and pause menu alike: ESC, OPTIONS, GRAPHICS, a click on BACK; again with a real ESC; OPTIONS once more, ESC. Then F2 > EDIT HUD. | the pause list after each BACK and ESC; behind Edit HUD the game alone, no line of Options. The log: no warning that BACK had no effect |

## 3a: the run file alone: Runs, a death, the typed line

Set-up: `play-hands.py` with `--run-file`: the run file alone, at the title, on round 1's local site (new, not played yet; `menu2/tools/q1.py` to `q3.py` are pieces for that place). A save is loaded by `e2e.load_slot(r.context(), e2e.SLOT)`, never by the mouse. `w=P.load_file(e2e.ROOT/"tests"/"rounds"/"01_run_menus.py","r1h")`.

| Task | Do | Each picture must show |
|---|---|---|
| T-1068 | 1. `w.open_runs(r); w.page(r,"zz-any")`, pick another runner's run, COMPARE, PLAY; in the run open Runs from the pause menu, at 1920x1080 and 1024x768. 2. A click on the board's SPEEDRUN.COM link: opens a browser, so only if the PC may; else leave it. 3. A long reason: `scripts/fake-src.py`, the address and the made-up key as in `menu2/tools/p1.py`, a run sent to the stand-in, then `/ctl/status?id=last&status=rejected&reason=<120 letters>`; open that run. Key empty, address back. | 1. the comparison's line and the run's names inside their frames. 2. the board of that category. 3. REJECTED and the whole reason inside the panel, or cut with "..." and nothing over the next row |
| T-1016 | Settings > DEATHS, On death = Reload save, axe in the hand, the typed line open, the pointer at the top left; health set to 0 by the bridge. Then a death in a cave after a first one, so that the title comes; close the line there. T-1016.md 1 to 3. | the pointer stays at its corner; no swing after the load; at the title it moves and SINGLE PLAYER opens. Log: `Cursor: the mouse is the game menu's again.` |
| T-1441 | 1. Settings > KEYS: the typed line on another key; restart; press it, press `/`. 2. `open edit hud` typed without quotes. 3. Only if the PC has a layout with AltGr: a letter made with it. 4. `goto`, `watch`, `noclip`. | 1. the line opens on the new key only, its row says so. 2. Edit HUD open. 3. the letter in the line, nothing run. 4. nothing found |
| T-1442 | 1. `bind k "open updates"`; in a list's filter (Runs > Difficulty) type K. 2. In a run K; the pause menu, K. 3. A practice line bound before (`bind j "noclip"` in `commands.txt`), J here; after the sitting, with both files, J again. 4. `help`, `alias u "open updates"`, `u`. | 1. K in the filter, no page. 2. COMMAND NOT RUN, pause first; over the pause menu Updates. 3. a line that says why; with both files noclip on. 4. the help's list; Updates |

## 3b: the run file alone: marks, buildings, the log

Set-up as 3a, sending to the round's local site only (`run_report.sending(r)`). One run serves the first two tasks. Creative builds need the save's own cheats: say so in the note.

| Task | Do | What must be there |
|---|---|---|
| T-0644 | In a timed run: walk into a cave and out, take a pickup, finish. Keep the log. The same once without the Dev build (the Release file), as the owed step is a run without the bridge. | `mark\|` lines for the cave's entry, its exit and the pickup, each with that frame's timer; `marks.txt` of the attempt on the local site with the same names |
| T-2328 | T-2328-in-game.md 1: in that run a blueprint left, a small shelter finished, a wall of several pieces with one finished, a floor of 100 logs, a dock if the water is near. Then 4 and 5 with both files. | one `Replay: <kind> placed / built at` line each; `reading them took X ms` with X under 1; the site's map: a box for each, turned right, `Dock` not `STAIRS`; WATCH: each goes up once; the ghost's wall and floor are logs, no plain boxes |
| T-1710 | E: an attempt open, standing still, `set static:ForestOverlay.Game.FrameTimer SpikeMs 7`, `call static:ForestOverlay.Game.FrameTimer Spikes`, `wait 40`, `Spikes` again; two rounds. F (both files): the same in the 20 s after a practice restart. The log: open `config/ForestOverlay/logs/LogOutput-<time>.log` in an editor during play; a problem report kept, not sent: its zip lists the log. | no series of frames of 7 ms or more at a steady 1 s or 2 s; the file opens; the zip holds it. Don't open the zip's other files and copy nothing of it |
| T-2210 | T-0816.md PC list 4 a, a second start with the run file alone: PERFORMANCE; then with both files the row at the window's smallest and largest size it is made for (1024x768, 2560x1440). | no row `Load times as in official runs`, no second `the saved 'on' of ... is dropped` line; with both files the row whole, its tip too |

## 4a: replays: what he carries

Set-up: `x.calm(r); x.run_of(r,"hand4-plain",state=False)` for a run with bare hands. Then `r.shared("side_by_side")` for films.

| Task | Do | What must be there |
|---|---|---|
| T-1354 | 1. The script with a bonus of 7 rocks was right (round 25 step 2). By a real pouch: craft a rock pouch, `b(add(53,60))`, read `GetMaxAmountOf 53` and `AmountOf 53 false`. WATCH a spot whose start (made before the pouch) has none, ESC, read. 2. The reverse: a watcher without it, a start with it. 3. Save, load, read. | the two numbers the same before and after, each time; log: no `(refused)` |
| T-1189 | 1. A run with an axe with feathers, teeth or glass on it (made on the mat), a swing. WATCH it with a bare axe in the own hand: first person, third person. 2. A run with the bare axe, watched with the upgraded one. | the runner's axe as in the run's picture, never the watcher's; after ESC the own axe with its own things |
| T-1183 | `step("27_body_hands","4")` first (lighter, burning axe, flashlight). By hand: a run that lights the lighter, walks into deep water and out. WATCH once with the own lighter away, once lit. | the step's own lines; the replay's flame goes out at the water, as in the run, both times |
| T-1187 | In a dark cave (`tp -186.83 53.45 1011.40`, Cave 2 behind its door) on a spot without a start state: an own lit lighter, then an own burning axe, then an own timed bomb in the hand. WATCH from the recordings' list, PLAYER and FREE CAM, a picture; ESC. | the replay as dark as the run's picture, no light of the watcher's; after ESC the own thing in the hand and as bright as before |

## 4b: replays: a cave, the sea, a bomb

| Task | Do | What must be there |
|---|---|---|
| T-1172 | A run with a start state outside that walks into a cave and breaks a wooden panel there (`round 9 step 2` knows two places). 1. WATCH to the end, ESC, look at the panel. 2. WATCH, in the middle a Quick load, then a checkpoint, then a savestate; ESC each time. | 1. broken in the replay at its moment, whole after ESC. 2. log `Replay camera: off - a state is restored`, no `cave switch` after it; the runner stands at the state's place, ESC doesn't move him |
| T-1181 | Health 40 (`Stats.Health` and `Stats.HealthTarget`), noclip 20 s among cannibals (`run_report.spawn`), then `tp 690 44 -320` (round 38's sea) and swum down for 10 s; then WATCH any run, ESC. Read both numbers before, during and after each. | 40 and 40 each time; log `Deaths: no damage` |
| T-1368 | A paused comparison replay under Compare to was right (round 25 step 4c). Left: a run with three timed bombs and one dynamite set off 10 m away (`29_used_heard`'s step 2 throws one); WATCH. | every blast at its moment, as many as in the run; the start of the WATCH without a stop of a second |

## 5a: repairs, the raft, the cards

These are round 38's own steps, no note says that they were ever played. Each line and picture decides; a stop about itself is the script's fault.

| Task | Do | What must be there |
|---|---|---|
| T-2152 | `step("38_hit_broken","2")`: foundation, dock, cabin hurt and repaired. | the step's lines; in the pictures none of the logs is gone at the repair |
| T-1214, T-2152's raft | `step("38_hit_broken","3")`: a raft built, rowed, hit, repaired. T-1210.md 6 besides: Quick load with the raft moved 20 m. If the oar didn't move it, row it by hand: E at the oar, a side key and the left button held. | one raft, under the runner while he rows; no heap after the hit (a raft that was rowed is shown unhit, on purpose: T-1589); log `rafts and sleds: 2 put back` (1 without a sled). Sled and glider were round 39's |
| T-2254 | `step("38_hit_broken","4")`, 1080 and 1440 lines. | the count over a blueprint, the log holder's card and the keys at 2 m and 5 m as large in the replay as in the run |
| T-1589 | `step("38_hit_broken","1")`: a real axe on a cross and a wall. The raft's hit is step 3 above. | the hit log leans at its moment in the replay; nothing goes to a heap |

## 5b: gates, a blueprint, fires and traps

`B.clean(r)` first, plots from round 36 (`PLOTS`). `B.must(r,"WallDefensiveGate",x,z,back=9)` puts one up, `B.look_at(x,z)` stands before it.

| Task | Do | What must be there |
|---|---|---|
| T-1580, T-1585 | `step("36_building_run","2")` turns an old and a new gate of one leaf. By hand in a run: a gate with two leaves, one from before the run and one built in it, a second gate right beside, each opened and shut; then with a spike trap a cannibal walked in (`run_report.spawn`). A blueprint placed in the run gets one stick. WATCH, pause at each. | every log turns with its leaf, the outer ones too; the neighbour stands still; the spikes at their moment; the stick has the colour of a stick, not black |
| T-1582 | T-1210.md 17 c: a gate and a rack from before the run, turned and filled in it and left so. WATCH; jump back to 0; ESC. | shut and empty from the first second, then as in the run; after 0 shut again; after ESC as he left them |
| T-1213 | T-1210.md 4 and 5: before the run a fire, a noose, a deadfall, a log holder, a hut; in it the fire lit, the traps sprung, two logs taken, the hut hit twice and blown up; a blueprint filled log by log, a finished wall hit. Round 33's `1` and 38's `1t` and `2l` were right for fire, trap and hut: play what they lack (noose, holder, wall log by log). | each change at its moment; each log solid when it went in; ESC: all as before the WATCH |

## 5c: a load in a run, on the water

| Task | Do | What must be there |
|---|---|---|
| T-1891 | 1. T-1588.md 33, the rest: a building broken in the run, then the save loaded **through the title screen**, if the run is still open afterwards; if the tool ends it there, write that down with its log line, that is the answer. Once with that building alone, once with two that stay. 2. T-1588.md 34: a raft and a log sled, each moved 10 m and then broken in the run (`B.smash`). WATCH, `B.never_missing` as round 38's `2l` does it. | 1. nothing of it stands between break and load, all of it within 0.3 s of the load; the two others never missing. 2. each whole until its break, no log both in it and flying |
| T-1588 | 4: a building on the water (dock or houseboat) walked past at full pace, `FrameTimer Spikes` with and without the building recorder. 22: `step("33_fires_food","1p")`. 14: `call static:ForestOverlay.Game.BuildProbe Sizes <run file> <text file>` on the largest run here. | 4. no more long frames than without. 22. the fire burns, breaks, is gone, no whole fire among the flying logs. 14. the table, copied into the note |

## 6: the runner's screen and bag

| Task | Do | What must be there |
|---|---|---|
| T-1282, T-1185 | One run of 40 s: two timed bombs, the second 6 m away; a prompt held for over 6 s (a long hold: keep E on a snack holder, or cut one short and hold again); the bag open 5 s; saved. WATCH, both views. | the file ends in `.run.fpk`; both blasts, the prompt with its ring all the time, the bag; the picture shakes after the near blast in first person as the run's did, in FREE CAM not |
| T-2253 | In a run 3 m from a hut, its door-lock picture in view, the bag opened and closed. 6 is by chance (a cutscene, a sleep), 7 optional. | the replay's picture has the lock at once after the bag |
| T-1344 | T-1344.md 1 to 9: book 3 s, bow aimed, camcorder up, bag; WATCH at the same moments; then the own setting at 75; ESC with the book open. | bow, hands and book as large as in the run; after ESC `Camera.main.fieldOfView` and `PlayerPreferences.Fov` as before |
| T-1670 | In a run ESC > OPTIONS, a slider dragged by the mouse, a page changed, back. A new start of the game, WATCH as the first thing. T-1670.md 6 to 9. | the runner's page and the slider moving; no HUD of the watcher's; own values unchanged; log: every `Replay cards:` and `Replay pause menu:` line copied |

## 7: spots and loads

| Task | Do | What must be there |
|---|---|---|
| T-1179 | A spot 15 m from a camp with a start state. RESTART, a picture, `wait 15`, a picture, W. | the two pictures the same: cannibals at their place, none standing that slept; log `the world waits with you`; the first key starts all |
| T-1355 | `step("04_saves_deaths","7r")` (a rope). Finish a spot, Practice > ONLINE, RESTART by a click; RESTART again in the wait; RESTART from play. | the first picture after each: the spot's start, no finish card, one hand on the rope |
| T-1340 | F6 makes a spot, TIMED ticked by the mouse; a checkpoint ITEM = stick; run: W starts it, pick a stick up with E, then equip one. A zone put in the editor as the end. An old spot with a start zone. | the clock from the first key; the split at the E, none at the equip; the end at the zone; the old spot starts at its zone |
| T-2329 | 8: WATCH a run whose `e|` line of a hit names no kind (made before 24 December); none in the copy: leave it. 6: two hits at one moment without armour, `Stats.Health` every frame. | `HIT BY AN ENEMY`; it falls twice for two marks |
| T-0953 | A timed run with a cave entry and one death restart, sent to the local site. | the summary's rows and loads against the run's `Load timing` and `Spikes` lines: the same frames, the same lengths |

## 8a: plants, a raft's fire

| Task | Do | What must be there |
|---|---|---|
| T-1223 | A place with two mushrooms (a forest floor; round 30's meadow has none). In a run take both, a stick and a pot. WATCH from 17 m, 60 m and beside. | each there until its moment, gone after it, from every distance; there again after ESC |
| T-2153 | T-2153.md 4 to 6: WATCH from 100 m into a bush he stands in; end the replay there and walk in; a rabbit trap set beside the way. | the bush lies as in the run, stands upright after ESC; the own trap doesn't fall |
| T-1369 | A spot that starts with an ITEM (a stick lying there); take it, finish, WATCH. A tree chopped before the run, seen from 5 m. | the stick is gone from the replay's first moment; the notch as in the run |
| T-1630 | `step("33_fires_food","1g")` for the head effigy and the skull lamp. By hand: a raft with a fire on it, lit, broken with `B.smash` in the run. | the step's lines; the raft's fire and light go in the frame the raft breaks |

## 8b: food and pots

| Task | Do | What must be there |
|---|---|---|
| T-2296 | T-2296.md 5, 6, 8 to 12 in its order; round 33's `2`, `2c`, `2r`, `2w` play parts of 6, 9, 11 and 12 first. | the numbers the note names, written down; no warning in the log |
| T-1552 | T-1552.md A, then B2 with a stew of two things in its pot, run and replay, first person. | the `Replay cards:` lines copied; the pot's card with both things, as in the run |

## 9: throwables, marks

| Task | Do | What must be there |
|---|---|---|
| T-1190, T-1195 | One run: a multi-thrower (`RockThrower`) shot with a bomb, a rock and a molotov; the flare gun and the slingshot fired; then T-1195.md 3, 5, 7, 8. | `MTP_` in the `o\|` lines; bomb lit, its blast at its moment; flare and stone fly as in the run; after ESC `find ForestOverlay_Prop` finds nothing; T-1195.md 8's cost |
| T-2310 | T-2310-in-game.md 2 (food, a building), 3 and 5 on the local site. | plain names on the bar and in the site's list; whatever reads like code copied with its `e\|` line |
| T-1690 | T-1690-in-game.md 4. | each mark once; after a restart from a checkpoint no death mark |
| T-1603 | T-1603.md 9: a run of 60 s with two lines up at the bottom left, one without. | `item cards` in the frame's share; the two files' sizes |

## 10: ONLINE on the local site

`w17=P.load_file(e2e.ROOT/"tests"/"rounds"/"17_practice_online.py","r17h"); w17.ready(r)` as in `menu2/tools/p3.py`.

| Task | Do | What must be there |
|---|---|---|
| T-1101 | An own spot, DELETE ONLINE by a real click, BACK in its box, again, the box's yes. | the box names the spot; after BACK it is still online; after yes it is LOCAL only |
| T-2195 | 7: `bind f6 removespot <spot>`, F6. 8: the round's site stopped (`r.site`), `downloadspot ` typed. 10: DOWNLOAD, REMOVE and the On the site tick by the mouse. | 7. runs from the command line only. 8. could not read the website. 10. each with its box and its line |
| T-2197 | T-2197.md 4 on a full run, 7 to 10. | as the note says, by the word |
| T-0922 | Two runs under 0.05 s apart; Edit HUD > Timer > Decimals 1, then 3; ONLINE's list and TOP TIMES. | the same time written alike in both places at each setting |

## 11: the window, the game's Options, other shapes (the PC alone)

| Task | Do | What must be there |
|---|---|---|
| T-0587 | Options > DISPLAY > BORDERLESS; Alt+Tab and back; minimise and back; Alt+Enter; a restart. `python scripts/window-size.py back` only when the game has closed. | the picture whole after each; the row still says BORDERLESS |
| T-0789, T-1294 | FIELD OF VIEW: press on the line and drag on without letting go; type a number; the same on GAMEPLAY's volume, at the title and in the pause menu. The arrow keys are known (T-1039). | the thumb under the pointer all the way; yellow only while pointed at; the typed number taken |
| T-1619 | T-1617.md 6 to 9, for a single value and a profile of another shape (the pieces were round 49's). | each keeps its middle or side, nothing cut; log `positions and sizes converted` |
| T-1651 | T-1651.md 3 at 2560x1440: a run line with markers, one more run compared, a replay. | each name just above its dot, as large against it as at 1080 |

## 12: WORLD, Game off

| Task | Do | What must be there |
|---|---|---|
| T-0451 | Views > WORLD: noclip by its key, W, SPACE; Go to typed `428 79 -4`, GO; Fullbright's slider dragged; Go to on the Practice tab (qa 23). | flown; there, same view; the cave brighter with the slider; the tab's own Go to |
| T-1066, T-1072 | Freecam at the Labskip spot, Filter: aim at a lab box, MOUSE 1, then a creepy's shape; TAB, a row typed and clicked. Shadow quality higher with the black boxes hidden. A run whose category forbids the freecam. | that box alone gone, the rock stays; moving shapes coming back is known; no light change; the freecam refused with its reason |
| T-1252 | T-1250.md 5: god mode, no blood and no stagger on, Game unticked; a cannibal's hit, a fall of 6 m. A comparison run's markers with Views off, on. | the hit hurts, bleeds and staggers; no tick for them; markers gone, then back |
