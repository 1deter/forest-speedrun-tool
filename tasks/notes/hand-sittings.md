# Hand sessions 2 to 12, in sittings of 3 to 5 tasks

Written 31 December 2026 from the tasks' notes, their evidence and the rounds' own lists of what they leave. **2a and 2b were played
that day** (`pc-2026-12-31-tester-2-sitting2`: eight tasks pass, T-0775 in part) and are corrected from its notes; 3a, 3b, 4a and 4b were then read again
beside the code. The rest is as first written, and nothing but 2a and 2b was tried in a game: a line that fails is this page's fault. Note it, do the step by the mouse, go on.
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
   Items: flashlight 51, rock bags 282 and 214, axe 80, stick 57, rock 53, cloth 33, booze 37, sap 104, feather 42, meat 123, arrow 83, bow 79, molotov 71, bomb 29, dynamite 175, lighter 48.
5. "Same moment" = the replay paused and put to the run's clock: `side_by_side.film(...)` then `beside(...)` does both, as in round 27's `lights`.
   A page whose rows are asked for by number may answer with a type's name only (`settings._frame.S`): scroll by single notches and look at the picture.
   Real letter keys don't always reach the game (I opened no bag in 2b): the bag is `call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory`.
   `x.calm` and most rounds' steps switch God mode on and enemies off. Where health or a death counts: `r.cheats(GodMode=False, NoEnemies=False)` first.
   SURE? lapses after 3 s: its two clicks belong in one piece, with no picture between them. The Dev build's own rows (RECORDINGS, PERFORMANCE) are on the Developer tab.
6. A task is done when every line of its row was seen. Then record it `--by tester-2` and set it `confirmed` (a second copy's results count: author, 2027-01-01); a row seen in part stays open, its evidence says what is left.
7. Stop after about ten minutes of game or when something needs working out: the rest goes to the next tester with one line why.

**Order.** 2a, 2b, 4a and 4b are played. 4c, 3a, 3b, 5a, then the others in their number's order. 3a and 3b start with `--run-file`. The real mouse and keys need the PC alone (`--alone`): all but 5a to 5c.

| Sitting | About | Tasks |
|---|---|---|
| 2a | keys, ESC, the freecam at the title | T-0776 T-0817 T-1293 T-1005 |
| 2b | the wheel, Edit HUD, BACK | T-0775 T-1138 T-0847 T-0912 T-0894 |
| 3a | the run file alone: Runs, a death, the typed line | T-1068 T-1016 T-1441 T-1442 |
| 3b | the run file alone: marks, buildings, the log | T-0644 T-2328 T-1710 T-2210 |
| 4a | replays: what he carries | T-1354 T-1189 T-1183 T-1187 |
| 4b | replays: a cave, the sea, a bomb | T-1172 T-1181 T-1368 |
| 4c | what 4a left: bags over a save, the lights' step, a recording | T-1354 T-1183 T-1187 T-0775 |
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

T-0774 has left: the cave's list (an event checkpoint or start on a cave) and one pick by DOWN and Enter in any list. The LiveSplit file's two lists are made in the code and drawn nowhere since the LiveSplit import went from the pages (T-0762).
All its other lists were seen on 31 December.

## 2a: keys, ESC, the freecam at the title

Set-up: `w19=P.load_file(e2e.ROOT/"tests"/"rounds"/"19_in_the_world.py","r19h"); w19.ready(r); r.window(1920,1080)`. `w19.press(r,"K")` presses a real key.

| Task | Do | Each picture must show |
|---|---|---|
| T-0776 | 1. `m.typed(r,"open settings keys")`, then single notches of the wheel, a picture at each (seven show all). 2. `step("19_in_the_world","4")`, then `"4r"`: one key of each group on another key, pressed in its mode. | 1. the bands ZONE EDITOR, REPLAY, FLY and PAINT, each with its keys. 2. the mode's key row shows the new key, and the key does its work. |
| T-0817 | 1. Zone editor opened from F2 > Practice > EDIT (the spot's page) > EDIT IN THE WORLD at its foot, real ESC. 2. ESC (pause menu) > OVERLAY > the same, real ESC. 3. `w19.fly(r)`, real ESC. After each: `w19.menu(r)`, `static:UnityEngine.Time timeScale`, `x.free(r)`. | the game in play, no pause menu; it reads `closed`, 1, more than 0.3 m walked |
| T-1293 | 1. In play: `step("19_in_the_world","2")` (it restarts the game: look at the list, `ok`, `more`). 2. At the title: Views > WORLD > Freecam by a click, F2, W held for 1 s, real ESC, click SINGLE PLAYER. 3. The same with the freecam's own key (on and off). 4. The same, left by the row's tick. 5. Load the save, freecam on, quit to the title with it on. | after each way: the pointer where the mouse was moved to, and SINGLE PLAYER's page open; back with its BACK |
| T-1005 | In Practice's search (click it) and in Settings > KEY REMAPS (it shows only a `+`: a click on that row opens the list, its filter ready): type `rope` (not N or M first: I-1609), CTRL+A, picture, BACK, picture, a third picture 0.5 s later. | all four letters lit; then the field empty; the caret there in one of the last two pictures and not in the other |

## 2b: the wheel, Edit HUD, BACK

Set-up: `r.window(1920,1080)`, a save loaded. `E.to(r,"values")` opens a page of Edit HUD, `E.click(r,frame,"WORD")` clicks a word of `m.take(r,name)`.

| Task | Do | Each picture must show |
|---|---|---|
| T-0775 (T-2852) | Seen in 4a's sitting: notches 0 to 3 and the end right, mid-list a last row without its heading. **Left, from the build that has I-1717:** the 100% tab at 1024x768 with the shipped list and a made-up one of 45 groups of 14. Single notches through the middle, a picture at each of ten in a row, then one at the end. | no row at a column's top without its group's heading, no heading at the top with no row under it; no half row. A column may stand one heading lower for a notch: that is the mend. Bare ground up to a row high under a heading is by design |
| T-1138 | NEW, DUPLICATE and DELETE are round 47's `3p` and were right. Left: 1. a NEW profile (its naming opens at once: ENTER), RENAME with one click, CTRL+A (it keeps the old name), type `rig`, ENTER. 2. move the timer 50 px, RESET with one click (SURE? counts as its question). 3. DELETE the new one, the old profile back. | 1. the name being typed after the first click, then the new name at the foot. 2. SURE? after the first click, after the second the timer where it was. 3. the first profile's name at the foot |
| T-0847 (T-2852) | Played, right at every size; SURE? stands level (31 December). It asks only when the keys are not the default ones: take a key off first. | nothing left |
| T-0912 | `E.to(r,"values")`: click `+  Item`, type `rope`, ENTER; open the new item's page; ESC. Then the bag open (by the call above), F2 > EDIT HUD, ESC twice. | the row reads `+ Item`; the results in capitals; ENTER put ROPE on the list; its page has `Text before` in dim capitals, REMOVE alone on its row, the foot ESC BACK, and ESC goes back to the list, whose foot is ESC DONE; at the end the bag as before |
| T-0894 | In the pause menu (at the title ESC on Options does nothing, the task leaves that page as it is; its BACK works): ESC, OPTIONS, GRAPHICS, a click on BACK; again with a real ESC; OPTIONS once more, ESC. Then F2 > EDIT HUD. | the pause list after each BACK and ESC; behind Edit HUD the game alone, no line of Options. The log: no warning that BACK had no effect |

## 3a: the run file alone: Runs, a death, the typed line

Set-up: `play-hands.py` with `--run-file`: the run file alone, at the title, on round 1's local site (new, not played yet; `menu2/tools/q1.py` to `q3.py` are pieces for that place). A save is loaded by `e2e.load_slot(r.context(), e2e.SLOT)`, never by the mouse. `w=P.load_file(e2e.ROOT/"tests"/"rounds"/"01_run_menus.py","r1h")`.

| Task | Do | Each picture must show |
|---|---|---|
| T-1068 | **All played, right (1 January, `pc-2027-01-01-tester-2-545d/run.md`). A run over the bridge is NOT VALID and offers no SEND: use `srcbox` (`pc-2027-01-01-tester-2-545c/run.md`).** 1. `w.open_runs(r); w.page(r,"zz-any")`; `w.click_run` on another runner's row, COMPARE (as `q3.py` clicks it), PLAY, a first move. In the run the window opens over the pause menu only: `w.open_runs(r)` does both. 1920x1080 and 1024x768. 2. A click on SPEEDRUN.COM over the board opens the PC's browser on a made-up category: only if the PC may, else leave it. 3. A long reason (T-1033-pc.md 11 and 13): `run_report.sending(r)`, an own run of `zz-any` finished (the only one with a `src` line; it ends at a cave's entry) and sent from its finish or its page. This site's MINE is always empty, so the reason comes under NO RUN TO SHOW (T-1033-pc.md 15); under a picked run it can't be shown here, say so. `fake-src.py --source cat1test/val1test`, the address and the made-up key as in `menu2/tools/p1.py`. SEND TO SPEEDRUN.COM, then `/ctl/status?id=last&status=rejected&reason=<120 letters>`, and wait for the notice; F2 on it. Key empty, sending off and address back at the end. | 1. the comparison's line and the run's names inside their frames. 2. a page of speedrun.com. 3. `... was rejected:` and the whole reason inside the page, or cut with "...", nothing over it |
| T-1016 | `e2e.load_slot(...)`, `r.cheats(GodMode=False)`, axe in the hand. Settings > DEATHS: with the run file alone On death is DEFAULT or RESTART; take RESTART (it loads the save again). The typed line open, the pointer at the top left, `b("call player PlayerStats.Hit 500 true Physical")`. Then On death = DEFAULT. **After a first death he hangs on a rope in the cave and a hit does nothing until he has cut himself free (lighter, axe), which needs the line shut.** So one death is enough: `set player PlayerStats.DeadTimes 1`, then the hit: that death ends at the title, the line open the whole way and closed there. After RESTART the hand is empty: for the swing hold a real left click outside the line, axe in hand. T-1016.md 1. **Played, right (1 January).** | the pointer stays at its corner, no swing after the load; at the title it moves and SINGLE PLAYER opens. Log: `Cursor: the mouse is the game menu's again.` only if the game's own lock was still on there |
| T-1441 | **Played, right (1 January).** 1. Settings > KEYS, the row `Command line`: click, a free key; press it, press `/`; start the game anew, both again; the row's reset mark. 2. `open edit hud` typed, no quotes. 3. Only if the PC has a layout with AltGr: a letter made with it. 4. `goto`, `watch`, `noclip`. | 1. the line opens on the new key only, its row says so, after the start too. 2. Edit HUD open. 3. the letter in the line, nothing run. 4. nothing found |
| T-1442 | **Played, right (1 January).** The line takes words without quotes, and only free keys: `bind ` lists them; take a letter from that list, here X. 1. `bind x open settings`; Runs, a category, a click on Plane spawn, the letter pressed. 2. In a run X; ESC, then X over the pause menu. 3. A practice line can't be typed here: with the game closed add `bind Y noclip` (Y another free key) to `config/ForestOverlay/commands.txt` beside the first; Y in play; later, with both files, Y again. 4. `help`; `alias kit open settings`, `kit`. Unbind and unalias at the end. | 1. the letter in the filter, no page. 2. COMMAND NOT RUN, pause first; over the pause menu Settings. 3. a notice that says why; the line still in the file; with both files noclip on. 4. the help's list; Settings |

## 3b: the run file alone: marks, buildings, the log

Set-up as 3a, then `r.shared("run_report").sending(r)`: runs go to the round's local site only. One run serves the first two tasks. Creative builds need the save's own cheats: say so in the note.

| Task | Do | What must be there |
|---|---|---|
| T-0644 | **With the bridge: right (1 January, `pc-2027-01-01-tester-2-545d/run.md`; a stick has no mark). Left: the run without the bridge, then `marks.txt`.** A run with an attempt open: through Cave 5's door and out (round 40's `walks_in` has the way), a stick taken with E, the finish. Once with the Dev build; the owed one is without the bridge, with the Release file: it can't be driven by pieces, so by real keys alone, and the log is read after it. | `mark\|` lines for the cave's entry, its exit and the pickup, each with that frame's timer; on the local site the attempt's `marks.txt` (`run_report.marks` reads the same) has the same names |
| T-2328 | **1 to 3 right, 4 and 5 in part (1 January, `pc-2027-01-01-tester-2-545d/run.md`). Left: a gate finished in an official run, its WATCH; that run as the comparison.** T-2328-in-game.md 1: in that run a blueprint left, a small shelter finished, a wall of several pieces with one finished, a floor of 100 logs, a dock if the water is near. Then 4 and 5 with both files. | one `Replay: <kind> placed / built at` line each; `reading them took X ms` with X under 1; the site's map: a box for each, turned right, `Dock` not `STAIRS`; WATCH: each goes up once; the ghost's wall and floor are logs, no plain boxes |
| T-1710 | **All played, right (1 January).** E: an attempt open, standing still, `set static:ForestOverlay.Game.FrameTimer SpikeMs 7`, `call static:ForestOverlay.Game.FrameTimer Spikes`, `wait 40`, `Spikes` again; two rounds; an attempt open means after PLAY and a first move, no cannibal near. F (both files, so in another sitting's start): the same with `wait 20` right after a practice restart. `SpikeMs 25` at the end. The log: open `config/ForestOverlay/logs/LogOutput-<time>.log` in an editor during play; a problem report kept, not sent: its zip lists the log. | no series of frames of 7 ms or more at a steady 1 s or 2 s; the file opens; the zip holds it. Don't open the zip's other files and copy nothing of it |
| T-2210 | **All played, right (1 January).** The row `Load times as in official runs` is in Settings > GENERAL, band PERFORMANCE, with both files only. T-0816.md PC list 4 a, a second start with the run file alone: that page, the log from the start. Then with both files the row and its tip at 1024x768 and 2560x1440. | run file alone: no such row, no `the saved 'on' of ... is dropped` line at the second start; both files: the row whole, its tip too |

## 4a: replays: what he carries

Set-up: `x.calm(r); x.run_of(r,"hand4-plain")` makes a spot with a start state and one run; with `state=False` it has none, and WATCH puts nothing back. `craft=r.shared("02_clean_run").craft`; `craft(r,(80,33))` lays the items on the mat and makes the thing; it stops with a line when the mat takes no recipe. Recipes: `knowledge/cards/crafting-recipes.md`.

| Task | Do | What must be there |
|---|---|---|
| T-1354 | WATCH was right both ways (31 December: 10 / 10 and 5 / 5 rocks, most / held). **Left:** save, load, read. Slot 5's save owns both rock bags already, so the mat takes no recipe: take them away by `call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem 282 1 true false` and the same with 214 (the rocks stay: take those above 5 away too), give them back by `b(add(282))`, `b(add(214))`. With both bags `b(add(53,60))`, read `Inventory.GetMaxAmountOf 53` and `Inventory.AmountOf 53 false`; save, load that save, read. The same once without them. | the two numbers the same before the save and after the load, each time |
| T-2875 | Three steps left of closed checks. T-1189: a run in which a feather goes on the axe half way (the way in the next row), WATCH with a bare axe. T-2860: a pot thrown down within 1.5 m of a fire, captured, RESTART three times. T-0894: the Options' BACK made to do nothing, one click on it. | the feather from its moment on; the pot lying there each time; the warning in the log and the pause menu closed |
| T-1189 | Played, right both ways (31 December). For another time: `craft(r,(80,104,42))` puts no feather on, and neither does round 27's `sharpen`; with the bag open it works (`craft` in `pc-2026-12-25-gate514-c/tools/lab.py`). | nothing left |
| T-1183 | By hand played, right: the flame goes out under water and is back on land, own lighter away and lit. **Left:** the round's own step, in 4c. | see 4c |
| T-1187 | Played in Cave 2, two faults: an own burning axe (I-1718) and an own timed bomb (I-1719) light the replay; the lighter is right. **Left:** the recordings, in 4c; axe and bomb again from a build that says it mends them. | see 4c |

## 4b: replays: a cave, the sea, a bomb

| Task | Do | What must be there |
|---|---|---|
| T-1172 | A spot outside Cave 5 with a start state; in its run through the door (round 40's `walks_in`), then `type BreakWoodSimple 60`. A panel there: `call #<id> BreakWoodSimple.CutDown`. None: round 9's panels, in another cave, so over the surface: `tp 448 76 110 0`, `wait 2`, `tp -1297.13 -180.76 1225.08 122`, `wait 5` in the same run. 1. WATCH to the end, ESC, then go there and count them again. 2. WATCH, in the middle a Quick load; the same with a checkpoint and a savestate; a real ESC after each. Loads in the middle were right on 22 December: one of each is enough. For the checkpoint `restart` the watched spot first. **Played 31 December: 1 and the Quick load and checkpoint of 2 right; left: the savestate over a cave moment, once I-1327 is mended.** | 1. broken in the replay at its moment, as many as before the run after ESC. 2. log `Replay camera: off - a state is restored`, no `cave switch` after it; the runner stands at the state's place, ESC doesn't move him |
| T-1181 | `r.cheats(GodMode=False, NoEnemies=False)` (God mode itself writes 100). **Played, right (31 December).** For another time: `tp` ends noclip, so go there first, noclip, God mode off, then `Stats.Health` and `Stats.HealthTarget` to 40, 20 s among cannibals (`r.shared("run_report").spawn(r, <kind>)`, the kinds are in round 3's `hits`), then `tp 690 44 -320` (round 38's sea) and swum down for 10 s; then WATCH any run, ESC. Read both numbers before, during and after each. | 40 and 40 each time; log `Deaths: no damage` |
| T-1368 | A paused comparison replay under Compare to was right (round 25 step 4c). **Played, right (31 December):** a run with three timed bombs thrown (`29_used_heard`'s `throw_bomb`; God mode on), 10 m off; WATCH, a picture in the frame after each blast's moment. | every blast at its moment, as many as in the run; the start of the WATCH without a stop of a second |

## 4c: what 4a left

About 15 minutes. After a film that stopped half way use a new spot's name: WATCH plays the spot's best run. `r.undo` takes bridge lines, no function.

| Task | Do | What must be there |
|---|---|---|
| T-1354 | The row in 4a: bag sizes over a save and a load. | as there |
| T-1183 | `step("27_body_hands","4")`: lighter, burning axe, flashlight, then the watcher's own fire. It starts the game anew before the last part (the mat takes axe and cloth once a start): look at the slot list, `ok`, `more`. If it stops at the flashlight, write down `get static:TheForest.Utils.LocalPlayer Inventory.LeftHand._itemId` and the same with `RightHand`, and a picture of the hands. After a flashlight the Lighter key takes the flashlight: `b(equip(48))` first. | the step's own lines; its own burning axe is likely to light the replay (I-1718): then that is the known fault, say so |
| T-1187 | In Cave 2 (`tp -186.83 53.45 1011.40`), Fullbright off, nothing in the hand: Developer tab > RECORDINGS: RECORD, 10 s with the lighter lit for a part of it, DONE. Then the own lighter lit (`alight`), WATCH from its row, PLAYER and FREE CAM, a picture each, ESC. | as dark as the place was, light only while the runner's lighter burns; after ESC the own lighter still lit |
| T-0775 | The row in 2b, if this build has I-1717's mend. | as there |

## 5a: repairs, the raft, the cards

These are round 38's own steps, no note says that they were ever played. Each line and picture decides; a stop about itself is the script's fault.

| Task | Do | What must be there |
|---|---|---|
| T-2152 | `step("38_hit_broken","2")`: foundation, dock, cabin hurt and repaired. | the step's lines; in the pictures none of the logs is gone at the repair |
| T-1214, T-2152's raft | `step("38_hit_broken","3")`: a raft built, rowed, hit, repaired. T-1210.md 6 besides: Quick load with the raft moved 20 m. If the oar didn't move it, row it by hand: E at the oar, a side key and the left button held. | one raft, under the runner while he rows; no heap after the hit (a raft that was rowed is shown unhit, on purpose: T-1589); log `rafts and sleds: 2 put back` (1 without a sled). Sled and glider were round 39's |
| T-2254 | `step("38_hit_broken","4")`, 1080 and 1440 lines. | the count over a blueprint, the log holder's card and the keys at 2 m and 5 m as large in the replay as in the run |
| T-1589 | `step("38_hit_broken","1")`: a real axe on a cross and a wall. The raft's hit is step 3 above. | the hit log leans at its moment in the replay; nothing goes to a heap |

## 5b: gates, a blueprint, fires and traps

Played to its end on 1 January 2027: `pc-2027-01-01-tester-2-5c/run.md` and `pc-2027-01-01-tester-2-5bc/run.md`.

`B.clean(r)` first, plots from round 36 (`PLOTS`). `B.must(r,"WallDefensiveGate",x,z,back=9)` puts one up, `B.look_at(x,z)` stands before it.

| Task | Do | What must be there |
|---|---|---|
| T-1580, T-1585 | `step("36_building_run","2")` turns an old and a new gate of one leaf. By hand in a run: a gate with two leaves, one from before the run and one built in it, a second gate right beside, each opened and shut; then with a spike trap a cannibal walked in (`run_report.spawn`). A blueprint placed in the run gets one stick. WATCH, pause at each. | every log turns with its leaf, the outer ones too; the neighbour stands still; the spikes at their moment; the stick has the colour of a stick, not black |
| T-1582 | T-1210.md 17 c: a gate and a rack from before the run, turned and filled in it and left so. WATCH; jump back to 0; ESC. | shut and empty from the first second, then as in the run; after 0 shut again; after ESC as he left them |
| T-1213 | T-1210.md 4 and 5: before the run a fire, a noose, a deadfall, a log holder, a hut; in it the fire lit, the traps sprung, two logs taken, the hut hit twice and blown up; a blueprint filled log by log, a finished wall hit. Round 33's `1` and 38's `1t` and `2l` were right for fire, trap and hut: play what they lack (noose, holder, wall log by log). | each change at its moment; each log solid when it went in; ESC: all as before the WATCH |

## 5c: a load in a run, on the water

Played to its end on 1 January 2027: `pc-2027-01-01-tester-2-5c/run.md`.

| Task | Do | What must be there |
|---|---|---|
| T-1891 | 1. T-1588.md 33, the rest: a building broken in the run, then the save loaded **through the title screen**, if the run is still open afterwards; if the tool ends it there, write that down with its log line, that is the answer. Once with that building alone, once with two that stay. 2. T-1588.md 34: a raft and a log sled, each moved 10 m and then broken in the run (`B.smash`). WATCH, `B.never_missing` as round 38's `2l` does it. | 1. nothing of it stands between break and load, all of it within 0.3 s of the load; the two others never missing. 2. each whole until its break, no log both in it and flying |
| T-1588 | 4: a building on the water (dock or houseboat) walked past at full pace, `FrameTimer Spikes` with and without the building recorder. 22: `step("33_fires_food","1p")`. 14: `call static:ForestOverlay.Game.BuildProbe Sizes <run file> <text file>` on the largest run here. | 4. no more long frames than without. 22. the fire burns, breaks, is gone, no whole fire among the flying logs. 14. the table, copied into the note |

## 6: the runner's screen and bag

Played on 1 January 2027: `pc-2027-01-01-tester-2-6/run.md`. Left: T-1344.md 9 (a run from before 22 December; none in copy 2).

| Task | Do | What must be there |
|---|---|---|
| T-1282, T-1185 | One run of 40 s: two timed bombs, the second 6 m away; a prompt held for over 6 s (a long hold: keep E on a snack holder, or cut one short and hold again); the bag open 5 s; saved. WATCH, both views. | the file ends in `.run.fpk`; both blasts, the prompt with its ring all the time, the bag; the picture shakes after the near blast in first person as the run's did, in FREE CAM not |
| T-2253 | In a run 3 m from a hut, its door-lock picture in view, the bag opened and closed. The lock shows on a built wall with a door (`WallDoorBuilt`), 2 m from it on the side of the bar, not on a hut. 6 is by chance (a cutscene, a sleep), 7 optional. | the replay's picture has the lock at once after the bag |
| T-1344 | T-1344.md 1 to 9: book 3 s, bow aimed, camcorder up, bag; WATCH at the same moments; then the own setting at 75; ESC with the book open. | bow, hands and book as large as in the run; after ESC `Camera.main.fieldOfView` and `PlayerPreferences.Fov` as before |
| T-1670 | In a run ESC > OPTIONS, a slider dragged by the mouse, a page changed, back. A new start of the game, WATCH as the first thing. T-1670.md 6 to 9. The game's BACK keeps the dragged value as the author's own: put it back on the page before BACK. | the runner's page and the slider moving; no HUD of the watcher's; own values unchanged; log: every `Replay cards:` and `Replay pause menu:` line copied |

## 7: spots and loads

Played on 1 January 2027: `pc-2027-01-01-tester-2-7/run.md`. Left: T-2329 6, T-0953, a sleeper in T-1179, RESTART by a click on ONLINE in T-1355.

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
| T-1223 | **Done 1 January** (`pc-2027-01-01-tester-2-s8d`). Both liberty caps seen by the free camera, a pot seen before. Left open only because `tasks.py` wants a checker's evidence. | - |
| T-2153 | **3 to 6 and 8 seen 1 January.** Owed: how far the branches spread, once it is mended. | the bush lies as in the run |
| T-1369 | **Done 1 January.** A spot that starts with an ITEM (a stick lying there); take it, finish, WATCH. A tree chopped before the run, seen from 5 m. | the stick is gone from the replay's first moment; the notch as in the run |
| T-1630 | **Done 1 January.** `step("33_fires_food","1g")` for the head effigy and the skull lamp. By hand: a raft with a fire on it, lit, broken with `B.smash` in the run. | the step's lines; the raft's fire and light go when the run's do (about 1.05 s after the break, not in its frame) |

## 8b: food and pots

| Task | Do | What must be there |
|---|---|---|
| T-2296 | **1 January: 6, 8, 10 to 12 seen, 5 and 9 as `pc-2027-01-01-tester-2-s8d/run.md` says.** Round 33's pictures of `2` and `2w` don't show the fire (he looks level, it lies at his feet): `S.tilt(40)` from 2.6 m, or the free camera. | the numbers the note names; no warning in the log |
| T-1552 | **Done 1 January.** A pot of water: item 142 in the hand, `RightHand.ActiveBonus CleanWater`, 3 m off with the view 58 degrees down, `press Craft 5`; the same again puts a thing in, `press Rotate 5` changes which. | - |

## 9: throwables, marks

Played on 1 January 2027 but for T-1195.md 8, a molotov by hand (3 and 5), T-1603.md 9 and an attempt's timeline (T-2310 step 3): `pc-2027-01-01-tester-2-s9/run.md`. Its `tools/07.py` shoots the thrower; the rock, the molotov and the slingshot's stone fail (I-1736, I-1737).

| Task | Do | What must be there |
|---|---|---|
| T-1190, T-1195 | One run: a multi-thrower (`RockThrower`) shot with a bomb, a rock and a molotov; the flare gun and the slingshot fired; then T-1195.md 3, 5, 7, 8. | `MTP_` in the `o\|` lines; bomb lit, its blast at its moment; flare and stone fly as in the run; after ESC `find ForestOverlay_Prop` finds nothing; T-1195.md 8's cost |
| T-2310 | T-2310-in-game.md 2 (food, a building), 3 and 5 on the local site. | plain names on the bar and in the site's list; whatever reads like code copied with its `e\|` line |
| T-1690 | T-1690-in-game.md 4. | each mark once; after a restart from a checkpoint no death mark |
| T-1603 | T-1603.md 9: a run of 60 s with two lines up at the bottom left, one without. | `item cards` in the frame's share; the two files' sizes |

## 10: ONLINE on the local site

Played in part 1 January 2027 (`pc-2027-01-01-tester-3-s10`: what is left stands there). `w17=P.load_file(e2e.ROOT/"tests"/"rounds"/"17_practice_online.py","r17h"); w17.ready(r)` as in `menu2/tools/p3.py`. The hands borrow round 35's site: for this sitting start them with `ROUND = 17` in `scripts/play-hands.py`, not committed.

| Task | Do | What must be there |
|---|---|---|
| T-1101 | An own spot, DELETE ONLINE by a real click, BACK in its box, again, the box's yes. | the box asks "Take it off the website?" (the spot's name is on the page behind it, not in the box); after BACK it is still online; after yes it is LOCAL only |
| T-2195 | 7: `bind f1 removespot <spot>`, F1 (F6 has Save spot here: `bind` refuses it). 8: `r.site.down=True` and a list never read (`_webLoaded` false, `WebSpots.Clear`, `WebInvalidate`), `downloadspot ` typed: a list read before stays. 10: DOWNLOAD and the On the site tick by the mouse (REMOVE is not on the page: `PracticeMock.ShowOnlineExtras`; `removespot` does it). | 7. runs from the command line only. 8. could not read the website. 10. each with its box and its line |
| T-2197 | T-2197.md 4 on a full run, 7 to 10. | as the note says, by the word |
| T-0922 | Two runs under 0.05 s apart; Edit HUD > Timer > Decimals 1, then 3; ONLINE's list and TOP TIMES. | the same time written alike in both places at each setting |

## 11: the window, the game's Options, other shapes (the PC alone)

Played in part on 1 January 2027 (`pc-2027-01-01-tester-2-s11`): round 49 steps 4 and 2 and round 41 step 2p play most of it by themselves. What is left stands in the last column of its notes. In T-0587's row: Alt+Enter turns borderless off on purpose (the log says so), so "the row still says BORDERLESS" holds only for the other lines; after it the row is wrong.

| Task | Do | What must be there |
|---|---|---|
| T-0587 | **Done 1 January** (`pc-2027-01-01-tester-2-s13`, a build with T-2873). | - |
| T-0789 | **Step 4 done 1 January** (`pc-2027-01-01-tester-2-s14`). Open only for the arrow keys, known (T-1039). | - |
| T-1619 | **Done 1 January** (`pc-2027-01-01-tester-2-s14`). Popping the timer out of the panel is not offered any more. | - |
| T-1651 | One more run's line is right (1 January, `s14`: `_extraCfg` `last`). **Left:** a replay with several markers at one spot, at 2560x1440. Taking a tool in hand leaves no marker: pick up, eat or craft things at one place, in a spot's best run (`x.watch` plays the best). | each name just above its dot, as large against it as at 1080 |

## 12: WORLD, Game off

Played 2027-01-01 (`pc-2027-01-01-tester-2-s15`): T-0451 and T-1252 pass; T-1066 and T-1072 have only the freecam in a real run left, which the practice file doesn't allow.

| Task | Do | What must be there |
|---|---|---|
| T-0451 | Views > WORLD: noclip by its key, W, E up, Q down; Go to typed `428 79 -4` (on the surface), GO; Fullbright's slider dragged in a cave; Go to on the Practice tab (qa 23). | flown; there, same view; the cave brighter with the slider; the tab's own Go to |
| T-1066, T-1072 | Freecam at the Labskip spot, Filter: aim at a lab box, MOUSE 1, then a creepy's shape; TAB, a row typed and clicked. Shadow quality higher with the black boxes hidden. A run whose category forbids the freecam. | that box alone gone, the rock stays; moving shapes coming back is known; no light change; the freecam refused with its reason |
| T-1252 | T-1250.md 5: god mode, no blood and no stagger on, Game unticked; a cannibal's hit, a fall of 26 m (the game hurts nobody below a landing speed of 28). A comparison run's markers with Views off, on. | the hit hurts, bleeds and staggers; no tick for them; markers gone, then back |
