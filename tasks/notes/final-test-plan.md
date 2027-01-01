# The test plan for 1.0 (core of T-0227)

Made at a desk on 2026-12-24 from the PC list (`confirmation-sweep.md`, sections 1 to 10; v0.24.510's base). Nothing here was played while it was written: the times are estimates.
509 open tasks: 436 in 51 rounds, 13 by one run of the automatic suite, 11 for denis, a gamepad, a second player or a real long run, 33 not worth a game test, 16 joins of releases that close with the rest. On 28 December denis had 32 of those 33 closed with their reason (next-tester-sessions.md); T-1712 stays open.
Not counted: what is built or released outside that list, above all the gates of v0.24.508 to v0.24.510 (their own lists) and the site tasks named in the last round.

## How to work through it

- What is still open, sorted by who can play it, and the sittings: [hand-sittings.md](hand-sittings.md) (2027-01-01, 131 open). How testers work: [next-tester-sessions.md](next-tester-sessions.md).
- One round = one place or one kind of run, about half an hour of game. A tester takes two or three, writes its handover, and a fresh one goes on. A round that runs long stops after any numbered step.
- Rounds 1 to 14 first (official runs, timing, saves). In the replay rounds, record the run once and watch it for every step.
- A task closes only when its step was seen whole in this test, by the tester who saw it, with a shot or a log line. What the older evidence lacks is in `confirmation-sweep.md` section 9; what was seen before is in `confirmation-sweep-table.md`. A step that names a note or "check lines" means those lines word for word; "check lines" are in `bug-hunt-in-game.md`.
- A fault: file it, leave its task open, go on with the round.
- A round with a script is played by it, not by hand: `python scripts/play-round.py N --by <tester>`, then the same with `--alone` (docs/bridge.md *The rounds of the test plan*). A task a round shows only in part stays open, and the last lines say what is missing. There so far: 1 (local website and boards by the script), 2, 3, 4 (with T-1355's start state on a rope), 5 (its steps 3 to 5 and 7; 1, 2 and 6 passed on v0.24.510), 6, 7 (all of it `--alone`, about 25 minutes, the game started four times), and 8 to 14 (8 only what was still open; 11 to 13 start the game again many times, nothing to do meanwhile).
- Always: Dev build of the version to be released, test config with keys and tokens empty, one backup of the slot, uploads off or to the local site only, no second game while real keys or the mouse are used. "PC ALONE" = the other tester's game is closed. The Runs tab is there with the run file alone (`deploy.ps1 -NoPractice`), Practice and WATCH only with the practice file.

## The rounds at a glance

| Round | What | Closes |
|---|---|---|
| 1 | The run menus | 16 |
| 2 | A clean run from a new game | 16 |
| 3 | What the report and the site say of a run | 10 |
| 4 | Run spots, saves and deaths | 8 |
| 5 | When the clock starts | 12 |
| 6 | Timer and finish screen | 16 |
| 7 | What a long run costs | 10 |
| 8 | Loads that could end in the wrong place | 3 |
| 9 | What a restart puts back | 5 |
| 10 | Enemies and deaths over loads | 8 |
| 11 | Runs, paint and pins on a busy or full disk | 1 |
| 12 | Spot files that are busy or copied | 2 |
| 13 | Settings files and an old config | 4 |
| 14 | Cave doors | 5 |
| 15 | Practice page: lists and empty states | 15 |
| 16 | Practice page: one spot's TIMES and EDIT | 11 |
| 17 | Practice ONLINE | 11 |
| 18 | Views | 10 |
| 19 | In the world: zones, freecam, paint | 12 |
| 20 | The typed line: basics | 2 |
| 21 | The typed line: the menu's work | 4 |
| 22 | The typed line: the game's own commands | 1 |
| 23 | The typed line: spots and updates | 4 |
| 24 | Into a replay | 10 |
| 25 | Out of a replay | 13 |
| 26 | The replay bar and the views | 13 |
| 27 | The runner's body and hands | 11 |
| 28 | The runner's screen, bag and menus | 15 |
| 29 | Things used, thrown and heard | 8 |
| 30 | Plants and trees | 8 |
| 31 | Far from the watcher: what is there | 2 |
| 32 | Far from the watcher: what it costs | 2 |
| 33 | Fires and food | 4 |
| 34 | Burning plants and bodies | 4 |
| 35 | Fights | 14 |
| 36 | Building in a run | 11 |
| 37 | Every kind of building | 2 |
| 38 | Buildings hit and broken | 8 |
| 39 | Water, birds and rides | 6 |
| 40 | Caves, the lab and cutscenes in replays | 3 |
| 41 | The game's Options and the title | 17 |
| 42 | Updates and switching the tool | 8 |
| 43 | Beside ModAPI | 4 |
| 44 | Settings > GENERAL and the first start | 15 |
| 45 | Settings: keys, lists and the other pages | 16 |
| 46 | Features switched off, and notices | 7 |
| 47 | Edit HUD: the frame | 17 |
| 48 | Edit HUD: the elements | 15 |
| 49 | Screen sizes | 9 |
| 50 | The 100% list, inventory and book | 8 |
| 51 | The website, on the runs recorded above | site tasks only |

## Official runs, run file alone

### Round 1. The run menus

F2 > Runs from the title, in the window and fullscreen, then once at 1024x768; a category with several difficulties, a run board with 10 or more runs.
The run file alone, but T-1016's death with the command line open (step 4d of the script) needs the practice file: the run file opens the line only over the pause menu. Of T-2193.md, 8 needs the practice file's Dev build (the QA tab) and 9 has nothing to look at (no palette on Settings). T-1394: ADD KEY was seen on 24 December (round1.md); no 0:60.00 is read on the board, the ONLINE list has the unit test. T-2503 (v0.24.511) is played along.

1. **Category list by arrows, ENTER and mouse; open one, back, open another; after picking a plane spawn, ESC and Down, Down, ENTER**
   See: the list moves without a click, own best and rank stand in their columns, rows keep their left edge, tabs and icons are crisp. Closes T-0594 T-0593 T-0694 T-0696 T-1012.
2. **Open PLANE SPAWN, go down it, click outside on the left**
   See: the map names the lit spawn, the picked row is bold, the caret blinks, the click closes the list; the page title and PLAY as in the mock. Closes T-0605 T-1013 T-1015.
3. **On a page with a board: scroll, click three runs, COMPARE, a grey SRC row, change the difficulty (T-2193.md 1 to 10)**
   See: CHECK NOW whole above BACK, the board follows the difficulty, no stale message, VS PB follows your own best, no 0:60.00. Closes T-2193 T-0867 T-0738 T-1394.
4. **With another mod's flag up: PLAY, then RULES beside the warning box; click through the box and die once in the menu**
   See: the reason stands in the box, its edges are whole, no click reaches the page, the mouse stays where it was. Closes T-0740 T-1052 T-1016.
5. **`/ run any% hard yacht` and the rest of T-2194.md, step 6 with it**
   See: difficulty and spawn are taken, a wrong word is red and does nothing. Closes T-2194.

### Round 2. A clean run from a new game

One run of about 3 minutes, local site, the practice file put back for the last step.
The script ends its run by crafting a timed bomb, so steps 1 to 3 and the finish are one run. A save loaded in an open run ends it (run-mode.md), so step 3's load has a short run of its own, and T-1079-in-game.md 8 can't be played: the run is not recorded on. With the bridge on every run is NOT VALID: the code alone, without that line, is seen in the first official run without it.

1. **PLAY, move the mouse under the cover**
   See: one steady loading screen with the logo filling, no black, the camera at control as if the mouse had not moved. Closes T-0949 T-0947.
2. **First minute: look at the top left and the message list; pick up two listed items**
   See: FOREST OVERLAY in its fixed look, the line under it grey, no orange RUN MODE line, the 100% list ticks both. Closes T-0709 T-0600 T-0601 T-1358.
3. **Pause menu for 5 s, a quick slot, one craft, then load a save inside the run (T-1079-in-game.md 8)**
   See: over the load only title line, code and timer; the run ends there. Closes T-0779 T-1079.
4. **Restart key: a tap before 30 s, a tap after 30 s, then a held key**
   See: the first restarts, the second does nothing, the hold fills and restarts. Closes T-0516.
5. **Abort, look, press abort again, open Runs during the next run**
   See: F7 STARTS A NEW RUN between runs; the second press says the run is over; RESTART RUN has no ENTER cap. Closes T-0866 T-0647 T-1050.
6. **Finish; back at the title**
   See: HIDE's cap with a thin light edge, no RESTART on an official finish; the version stands beside BUILD ID. Closes T-1045 T-0602.
7. **Practice file in: WATCH that run, INPUTS and ACTIONS on (T-1690-in-game.md 3 and 4, T-1603.md 9)**
   See: keys, quick slots, the pause and the craft at their times, the game's bottom-left lines as in the run. Closes T-1690 T-1603.

### Round 3. What the report and the site say of a run

Local site; short runs that end with a crafted timed bomb. By hand: a real log boost at cave 6, a wall of several pieces and a floor of 100 logs (with T-2327-in-game.md 1).

1. **`newrun bathrobe Creative planecrashPos3`, Allow enemies on, then again with it off**
   See: Creative and Peaceful, no category mismatch, creativeenemies yes / no in the report, the page names the option and never says cheats were off when one was on. Closes T-0695 T-0708 T-0697.
2. **A run with a bomb boost, a log boost (cave 6), a tree cut; full report, All**
   See: both boosts are listed, tree lines are not. Closes T-0244 T-0268.
3. **A run in which a cannibal, then Virginia, cowman and a baby hit you, with a wall, a floor and a blueprint built (T-2329-in-game.md, T-2328-in-game.md)**
   See: each hit has its kind, marks on the page with their times, a box for each building; reading them costs under 1 ms. Closes T-0644 T-2329 T-2328.
4. **PLAY on a run spot whose save is not the official one, and on one the site does not have**
   See: plain words, no exception text. Closes T-0543.
5. **The start key on another key, a run aborted**
   See: the line under the code names the new key (the refusal of a practice key can't be seen: no official run while the practice file is loaded; the tip read right on 10 October). Closes T-0262.

### Round 4. Run spots, saves and deaths

Local site; the script hands out a run spot of the suite's own save (tests/e2e/states/normal.fosave). The practice file for the last two steps.

1. **PLAY on the run-spot category, finish, play it again**
   See: the save loads, the clock starts at the first move (the world does not wait: that is the practice file's), the site finds none of the category's rules broken. Closes T-0638.
2. **There, Reload save on death: die with Skip the title screen on, then off**
   See: the attempt ends as a reset, a new one starts at the preset, no slot is loaded. Closes T-0552 T-0554.
3. **The check lines of T-1380 (bug-hunt-in-game.md) and T-1392 (hunt 2) not ticked in the sweep**
   See: as each line says. Closes T-1380 T-1392.
4. **Settings > DEATHS beside its mock, each answer once, one real death with each, 1024x768**
   See: every answer does what it says, greyed rows are right. Closes T-0759.
5. **Drown once in a run, then abort**
   See: one death in the run's file and on its page. Closes T-1602.
6. **First move with the run file alone; with the practice file and if the way is short, a zipline, an elevator and a keypad door**
   See: the run file alone never stops the world; with the practice file it stands until the first move, then all of it goes. Closes T-1179.

## Run timing, practice file

### Round 5. When the clock starts

Two spots made for this: one with a start zone, one that starts on the first input; a cave spot and one in the air.

1. **RESTART on E and with several start keys held, a movement key held through the restart**
   See: the clock starts with the first move, never without one, never late. Closes T-1346 T-1340.
2. **Let the key go right at the auto-restart; a checkpoint restart; ESC with a key down (T-1389-in-game.md)**
   See: the wait stays until a new press. Closes T-1389.
3. **RESTART the spot in the air and one 10 m away, touch nothing (T-1355-in-game.md)**
   See: the picture is at the new place at once. Closes T-1355.
4. **Attackers near, lighter lit, axe out: restart with a load; then the option off**
   See: no hit in the wait, lighter and axe in the hands and in the picture. Closes T-1271 T-1418.
5. **Zones: walk in, jump in, brush with a shoulder; look at the frame time**
   See: each fires at the first touch, once. Closes T-1348.
6. **F2 by the real key during the wait at 1366x768, two notices up; F7 with F2 open**
   See: the notice is clear of the tabs; F7 closes the window and restarts. Closes T-1131 T-0986.
7. **EDIT: Clock row at 1024x768, a checkpoint's Kind, EDIT IN THE WORLD with the zone behind you**
   See: STARTS ON FIRST INPUT whole, only ITEM and EVENT, the view turns to the zone. Closes T-1359 T-1356 T-1421.

### Round 6. Timer and finish screen

One spot without checkpoints, one with five splits, one with 20 or more.

1. **The spot without checkpoints: first run, a better, a slower one, Delta off**
   See: the time stands once, no doubled rows, SAVED / LOST as coloured amounts. Closes T-1274 T-0994.
2. **Five splits: first, best, slower, abort; then the 20-split spot; beside the T-0712 timer mock**
   See: layout, heading, rules and lines as the mock, the list scrolls, only what changed is said. Closes T-0742 T-1273 T-1068.
3. **Run against your best: ahead, behind, off the path, through a cave and a split**
   See: the live delta moves with you, blank off the path. Closes T-0745.
4. **Decimals 0 to 3 (T-0922's step 3)**
   See: times and deltas follow the setting everywhere. Closes T-0922.
5. **Finish card up, ESC > OPTIONS; then Edit HUD > Finish screen: wheel, five columns and back**
   See: the card is not over the page; the sample scrolls, names stay whole, frame edges whole. Closes T-1270 T-1272 T-0861 T-0999.
6. **Windows of 1600x900, 1280x720 and 2560x1440**
   See: no rule vanishes, one even outline. Closes T-1290 T-0995.
7. **Free timer: start, split and undo by bound keys, PANEL at 0 %, a backdrop of 70 % kept after a restart**
   See: all three keys act, no box at 0 %, 70 % is kept. Closes T-0749 T-1073 T-0893.

### Round 7. What a long run costs

PC ALONE; one run of 3 minutes with bombs, a fight and the bag opened, sent to the local site.

1. **Finish it, allocation tracker off; again with it on**
   See: no hitch at the finish, the .run.fpk stands at once, two Finish memory lines and one Run memory line each time. Closes T-1234 T-1237 T-1238 T-1424.
2. **Log and site after the finish**
   See: "sent packed", no frame longer than without; the hitch rows match the log's own; the run is on the site. Closes T-1230 T-0953.
3. **WATCH it from TIMES and from ONLINE, pin it, delete another, restart the game**
   See: every bomb, enemy and bag is there; files read in N ms; the deleted one stays gone. Closes T-1292 T-1231 T-1232.
4. **Close the game, copy the kept log (T-1710.md)**
   See: whole, no small hitch every 2 s while it was written. Closes T-1710.

## Saves and loads, practice file

### Round 8. Loads that could end in the wrong place

Spots: Andromeda bridge, labskip, one in a cave, one 'with a load', one on the surface; T-1384's seven check lines are most of it.

1. **Andromeda with the blueprint out, then labskip**
   See: empty hands, no place / rotate icons. Closes T-0987.
2. **The check lines of T-1384, one after the other**
   See: right place, right difficulty, cannibals there. Closes T-1384.
3. **From inside the sinkhole restart a spot on the yacht (T-1593-in-game.md 7)**
   See: you stand on it. Closes T-1593.

### Round 9. What a restart puts back

The same spots, captured in one world in the order the check lines say.

1. **The check lines of T-1385 and T-1563: an older spot, then a newer one**
   See: items, panels, bushes and the sapling as each capture had them. Closes T-1385 T-1563.
2. **Break cave panels, restart; hurt a cannibal's limb, cut a zone plant, quick load**
   See: panels whole, limb and plant right, no stream of small hitches. Closes T-1090 T-1046.
3. **Restart out of a stagger, on a cliff climb and out of a glider crash**
   See: none carries on. Closes T-1063.

### Round 10. Enemies and deaths over loads

A surface save with a camp near.

1. **Restart twice 0.5 s and 0.9 s apart, five times**
   See: all enemies there, not four more each time. Closes T-1175 T-1177.
2. **Remove a building, Full load within 5 s; count the family log lines on the way**
   See: they walk where it stood; a few lines a minute at most. Closes T-1388 T-1277.
3. **Eight loads**
   See: each "ready to record" line over 20 ms names a memory clean-up. Closes T-2070.
4. **DEATHS: Restart the current spot; Reload IN PLACE; then die in the endgame with a surface save**
   See: the plan names the spot without "load of its start state"; the reason is on screen; one RELOADED WITH A LOAD. Closes T-1408 (T-0597 and T-0726 went with the old Deaths tab, T-0759). The endgame part needs a save made there: by hand (step 4e of the script says what).

### Round 11. Runs, paint and pins on a busy or full disk

Many game restarts, no play; only files made for this test.

1. **The check lines of T-1381 (144 fps free timer beside a stopwatch meanwhile)**
   See: as each line says. Closes T-1381.

### Round 12. Spot files that are busy or copied

Many game restarts, no play; only files made for this test.

1. **The check lines of T-1383 and T-1422**
   See: no spot, time or place lost, plain words on a failed save. Closes T-1383 T-1422.

### Round 13. Settings files and an old config

Three game restarts, no play.

1. **The check lines of T-1386**
   See: typed values, tab and HUD profile kept, no blocked key. Closes T-1386.
2. **[General] FreshSlate = 0 and own Speed texts in the config, start**
   See: NEW LOOK at the title for about 10 s, once; the texts unchanged. Closes T-0756 T-1053 T-0928.

### Round 14. Cave doors

PC ALONE for the last two steps; T-2330.md, T-2230.md, T-2090.md, T-1713.md.

1. **Captures and Save spot during a cave door's walk, T-2330.md 5 to 8**
   See: refused with a reason, nothing written, fine a moment later. Closes T-2330.
2. **Quick load, RESTART and WATCH in the walk, out by the real ESC**
   See: the walk ends first, you can move. Closes T-2230.
3. **Out of a cave, save the game on the surface**
   See: the save is whole, no second clean-up queued. Closes T-2090.
4. **Five entries on foot; three Continues with the collectibles tab on**
   See: one long frame an entry, not two; the log names any collectibles step over 10 ms. Closes T-1713 T-0839.

## Practice, practice file

### Round 15. Practice page: lists and empty states

An empty spot file first, then a list with long names; 1920x1080 and 1024x768.

1. **No spots, in a game and at the title**
   See: F6 NEW SPOT HERE whole and white, short grey line, no lone divider, as the mock. Closes T-0936 T-0989 T-0826 T-1410 T-0884 T-0898.
2. **F7 with nothing picked**
   See: 'Pick a spot first', the same in both places. Closes T-0822 T-0829.
3. **Timing unticked, restart a timed spot**
   See: it says why no clock runs. Closes T-0821.
4. **Import a .foseg, click it**
   Gone: the import page left the tool in 0963e76b4; T-0307 is closed as gone.
5. **Long names: list, title, EDIT, TIMES at both sizes**
   See: nothing runs over anything, dividers thin. Closes T-0985 T-0988 T-0942 T-0927 T-1049.

### Round 16. Practice page: one spot's TIMES and EDIT

A timed spot with checkpoints, one untimed, one with golds only.

1. **TIMES and EDIT beside the mock; scroll EDIT, pick another spot**
   See: two pages, the other opens at its top. Closes T-0762 T-0896 T-0825.
2. **Untick TIMED on each; hover the greyed TIMES**
   See: it asks when there is something to lose; the cause shows. Closes T-0828 T-0925.
3. **Golds only, nothing at all, CLEAR TIMES, DELETE, clicking the box's right edge**
   See: golds line, 'No times yet', all gone after, no click through. Closes T-0843 T-0844 T-0840 T-0848.
4. **Abort three runs, finish seven**
   See: '3 unfinished' folded, best and last five and pinned keep their recording. Closes T-1345 T-0915.

### Round 17. Practice ONLINE

Local site with spots of your own and of another runner, long names among them.

1. **Pick one, pick the next at once, pick a top time**
   See: the fetch line shows, DOWNLOAD does not move, the name is clear of the time, the online run can be watched by ENTER. Closes T-0878 T-0924 T-0944 T-1110.
2. **DOWNLOAD, then change it on the site**
   See: DUPLICATE is live, UPDATE runs by itself, no blank SPLIT head, no cut sample. Closes T-0833 T-0983.
3. **DELETE an own spot; DELETE the copy; delete someone else's**
   See: one confirm box; the result is said once; the greyed action says why. Closes T-1101 T-0728 (T-0827 is closed as gone: no REPLACE any more, T-1321).
4. **Online off**
   See: one sentence, once; Compare to offers no runners; on again they return. Closes T-0830 T-1407.

### Round 18. Views

F2 > Views in play, a spot with a recorded run.

1. **WORLD beside its mock: noclip, fullbright 0 / 100, Go to typed on Practice too**
   See: as the mock, never darker than off, you land there. Closes T-0763 T-0451.
2. **Collider filter: hide one, isolate one by aiming, a moving one; black boxes off in a cave and at the labs**
   See: only the named shape goes, all come back. Closes T-1066 T-1072.
3. **Empty bands and trigger samples in the preview**
   See: a grey reason, samples drawn. Closes T-0823 (T-0824 went with the new filter, T-1066).
4. **RUN LINES beside its mock: drag Width, Opacity, Next seconds; Live line on and off**
   See: the preview follows while dragging, hints speak of what you see. Closes T-0901 T-1001 T-1002.
5. **REPLAY page**
   See: no WATCH row. Closes T-0981.

### Round 19. In the world: zones, freecam, paint

A timed spot; run lines of a run with stairs, crouching, swimming and a rope.

1. **Zone editor: wheel, right click, Q / E, R, ESC**
   See: as its key row says, no pause menu, no HUD under it. Closes T-0523 T-0803 T-0809 T-0810.
2. **Freecam in play and at the title, left by ESC and from the window**
   See: no pause menu, the mouse is free. Closes T-0817 T-1293.
3. **Key rows at 1920x1080, 1440x1080, 1024x768 beside the T-0712 modes mock**
   See: one row, no box behind, as large as at 16:9. Closes T-0783 T-0902 T-0923.
4. **Rebind one key of each group, click a cap on PAINT**
   See: the mode and its row follow, KEYS opens at the row. Closes T-0776.
5. **PAINT with no dots, then a few**
   See: 'No dots', no CLEAR; then CLEAR. Closes T-1009.
6. **Run lines on that run**
   See: at the feet all the way. Closes T-1149.

### Round 20. The typed line: basics

T-1441.md, T-1442.md; real keys, no second game.

1. **T-1441.md 1 to 15, then 16 with the run file**
   See: as written. Closes T-1441.
2. **T-1442.md 1 to 12, one game restart in it**
   See: names and keys are kept. Closes T-1442.

### Round 21. The typed line: the menu's work

T-2192.md, T-2196.md, T-2190.md; the config's Mode line set first.

1. **T-2192.md 6, 7, 10 to 18**
   See: as written. Closes T-2192.
2. **T-2196.md 2, 7, 8**
   See: values, keys and HUD kept. Closes T-2196.
3. **T-2190.md 1 to 9**
   See: one menu whatever the old Mode line says. Closes T-2190.
4. **`/` search a setting, ENTER, `/` again, ESC**
   See: each opens and closes at once. Closes T-1026.

### Round 22. The typed line: the game's own commands

T-1443.md, about 110 commands: send them over the bridge in one script, look at the log and at a shot of each kind; a throwaway save.

1. **T-1443.md 8 to 15, step 9 command by command**
   See: each does what the game does or says why not, wiping ones ask twice. Closes T-1443.

### Round 23. The typed line: spots and updates

T-2195.md, T-2197.md, T-2198.md, T-2199.md; local site.

1. **T-2197.md 7 to 10**
   See: as written. Closes T-2197.
2. **T-2195.md 7, 8, 10**
   See: as written. Closes T-2195.
3. **T-2198.md 7, 8**
   See: as written. Closes T-2198.
4. **T-2199.md 6, 8 (9 needs the gamepad, on denis's list)**
   See: nothing behind the line moves. Closes T-2199.

## Replays, practice file

Rounds 24, 25 and 26 have scripts (tests/rounds, `python scripts/play-round.py 24`); they make their own runs. The steps with the real keys or mouse come with `--alone`, what is left for a hand is said on its line.

Rounds 27, 28 and 29 have them too: each films runs of its own at set moments, stands the replay at the same ones and lays the pictures in pairs (the run, then the replay). Only 28's `1m` needs `--alone`. 27's `3o` and 29's `1f` start the game again.

Rounds 30 to 40 are written the same way, for what no tester had passed by 2026-12-25; each file's first lines say what it leaves out. `--alone`: 32's `2`, 36's `5m`, 37's `3` and `4`. Play in one go: 31, 35 (`1` before `5`), 37 (`2` before `2b`). 40 wants the test save in the endgame's lab, with no death in it, and loads it again four times. Buildings are put up by the Dev build's BuildProbe and what is drawn round them is compared between run and replay (tests/rounds/buildings.py).

### Round 24. Into a replay

Saved runs: a cave run without a start state, a run spot, an endgame spot, an online run.

1. **WATCH from the main menu by click and by ENTER: a run spot, a spot without a start state**
   See: the game loads, then the replay plays; ESC works and the mouse is free. Closes T-0974 T-0978.
2. **ESC right after WATCH; a quick load during the cave's loading**
   See: cancelled, no pause menu, no half replay. Closes T-1143 T-1302.
3. **WATCH with a run going; the replay key with a run going and with no timed spot**
   See: the first keeps the run as unfinished; the key refuses with a notice. Closes T-1285 T-1027.
4. **WATCH an online Andromeda run from another spot**
   See: the timer shows that spot's splits. Closes T-1284.
5. **Views off, WATCH from TIMES and ONLINE**
   See: plays, or the click says why not. Closes T-1251.
6. **Restore a state while WATCH loads its start; WATCH from high in the air in noclip, ESC**
   See: no replay and you can move; you stand on the ground. Closes T-1412 T-1417.

### Round 25. Out of a replay

Before each WATCH note bag, hands, health, carried logs, worn suit.

1. **Hold a spear, one bomb, three logs lifted by hand, a warm suit and a rebreather on; WATCH a run whose start has none, ESC**
   See: all of it back, no log left on the shoulder. Closes T-1135 T-1141 T-1351 T-1550.
2. **With bag upgrades: WATCH, Go, save, load**
   See: still upgraded. Closes T-1354.
3. **Go to a spot without a start state during 'Loading the cave'; a restart whose .fosave is renamed**
   See: own bag, no keycard, the log line says so. Closes T-1357 T-1420.
4. **A savestate's Full load in the first second; bridge `Failed()`; change Compare while paused**
   See: ends cleanly, all back at once; still paused. Closes T-1172 T-1360 T-1368.
5. **During a replay: inventory key, pause menu, damage near an enemy, noclip after**
   See: no game action goes through, health unchanged. Closes T-1102 T-1100 T-1181.

### Round 26. The replay bar and the views

One run of 90 s with events, one old run without inputs; Edit HUD > Inputs > Show off.

1. **Play it, drag, wait for the bar to go, ESC in F2**
   See: events along the bar, bar hides, bottom-left lines keep their place, no status block, ESC closes F2 only. Closes T-0973 T-0903 T-1130 T-0819.
2. **INPUTS and ACTIONS on; then the old run**
   See: the runner's keys, drawn though Show is off; nothing for the old run. Closes T-0820 T-0971.
3. **Wheel out and in, V, FREE CAM and back, WATCH again, a cave with a walking runner**
   See: first person, third person, free; no jump at the border. Closes T-1188 T-1180.
4. **Pause, fly, Full load while paused; Edit HUD during a replay**
   See: the world stands, layout and outlines whole. Closes T-1216 T-0970.
5. **FREE CAM at 1920x1080, 1440x1080, 1280x960, 1024x768**
   See: labels over the key row, counts clear of the caps. Closes T-1617.
6. **Your own ESC menu over the runner's, OPTIONS > ghost tint list, blueprints near**
   See: your menu on top, nothing drawn over it, the hand on the right swatch. Closes T-2250 T-2030.

### Round 27. The runner's body and hands

A run that changes clothes and armour, washes, climbs, jumps, swings an upgraded axe, uses the lighter; watch it with a bare axe in another outfit.

1. **First person**
   See: hands and animations right, swings on the live player's beat, no hitch while recording. Closes T-0977 T-1080 T-1184.
2. **Third person beside FREE CAM**
   See: model, clothes, blood, mud, the upgrade on the runner's axe only, night as bright as the run's. Closes T-0979 T-1189 T-2875 (an upgrade put on in mid-run) T-1221.
3. **T-1626-in-game.md 5 to 7, 9 to 12**
   See: camera and figure where the body was. Closes T-1626.
4. **Lighter, torch, fire in third person; your own weapon burning before WATCH, your own torch lit**
   See: only the runner's lights and sounds. Closes T-1183 T-1187 T-1296.
5. **Views > REPLAY preview**
   See: hands and model whole, not cut at the edge. Closes T-0982.

### Round 28. The runner's screen, bag and menus

A run of 90 s: bag, book, map, pause menu with OPTIONS, a dive, cold, low health; field of view changed before WATCH.

1. **Bag: hover, mat, item card, an open and a close, meat of two ages in your own bag (T-1194.md, T-1281.md, T-1291.md, T-2290.md)**
   See: the runner's own bag and cards; afterwards your meat has as long left. Closes T-1194 T-1281 T-1282 T-1291 T-2290.
2. **Book pages, map in a cave, slow play over the opening and closing**
   See: right pages, in the hand the whole way, your own map back after ESC. Closes T-1193 T-1523 T-1225.
3. **Pause menu and OPTIONS (T-1670.md 1 to 6)**
   See: as in the run. Closes T-1670 T-1671.
4. **Dial, crouch eye, blood, frost, grey, under water, shake; the red edge under the open bag (T-2253.md)**
   See: as in the run; your own screen after ESC. Closes T-1219 T-1224 T-1185 T-2253.
5. **Field of view (T-1344.md)**
   See: the run's, then yours. Closes T-1344.

### Round 29. Things used, thrown and heard

A run with holds and a let-go hold, arrows, spears, molotovs, a flare, a multi-thrower with bombs, a tape, a drawing, a map piece, rain set by the bridge.

1. **Prompts, also from the file after a game restart**
   See: the ring fills, the let-go one falls back. Closes T-1192 T-1366.
2. **Throws and drops**
   See: each flies and lies as in the run, bombs from the multi-thrower burst. Closes T-1195 T-1190.
3. **Sound on: steps, book, own fire**
   See: the runner's, none doubled. Closes T-1196.
4. **ACTIONS and the local site's list (T-2310-in-game.md)**
   See: plain names, never the game's internal ones. Closes T-2310.
5. **What the runner looked at in the hand; clock, weather, wind**
   See: as in the run, your own back after ESC. Closes T-1218 T-1212.

### Round 30. Plants and trees

T-1210.md, T-2153.md 1 to 6; a run that cuts a fern, a sapling, a bush and a tree, takes a mushroom and jumps into a bush.

1. **Beside the run's own screenshots**
   See: trees, bushes, pickups change at their moment, cut pieces fly. Closes T-1210 T-1220 T-1228.
2. **Watched from 100 m off**
   See: the taken mushroom is gone. Closes T-1223.
3. **The standing in the bush and the jump back into it**
   See: it lies at once, a trap near does not fire. Closes T-2153 T-2295.
4. **A run that begins with a pickup, one with a restored chopped tree; a run of opened sections**
   See: both stand at the start, the world is the run's. Closes T-1369 T-0975.

### Round 31. Far from the watcher: what is there

T-1226.md, T-2291.md; runs of 300 m and 700 m.

1. **T-1226.md 1 to 7**
   See: the far things as beside the runner. Closes T-1226.
2. **T-2291.md 2 to 6**
   See: no plant lost by a save after ESC. Closes T-2291.

### Round 32. Far from the watcher: what it costs

T-2010.md, PC ALONE; a run of 1,600 m.

1. **T-2010.md 2 to 8**
   See: trees and plants there in the first frame, frame time within its gate. Closes T-2010.
2. **The WATCH start's longest frame, eight times**
   See: none of 300 ms without a named cause. Closes T-2154.

### Round 33. Fires and food

T-1588.md 21 to 32, T-2296.md; light the effigy of the last step first.

1. **A fire lit before the run, one lit in it, one broken**
   See: burns as long as in the run, flames, smoke and light go with it. Closes T-1630 T-1890.
2. **Food on a fire, RESTART (T-2296.md 5, 6, 8 to 12)**
   See: as long cooked as at the start state. Closes T-2296.
3. **Your own effigy, lit at the start of the round and looked at every few minutes**
   See: stands while a replay plays, burns on after. Closes T-2151.

### Round 34. Burning plants and bodies

T-2292.md, T-2311's steps; T-2292.md 10 needs the PC ALONE.

1. **Bushes, a sapling and a tree lit; pause, slow, jump; leave in the middle (T-2292.md 1 to 11)**
   See: as in the run, green again after ESC, cost within its limit. Closes T-2292.
2. **A burning cannibal and an animal, one that dies burning; pause and jump**
   See: flames and light of the right size, end when they did. Closes T-2270 T-2271 T-2311.

### Round 35. Fights

God mode off once; a male, a female and a pale cannibal, an armsy, Virginia, the boss, a deer.

1. **The fight, WATCH from the same place**
   See: all recorded without a tick set, right parts on each, clean ones clean, the bloody one bloody. Closes T-1176 T-1074 T-1075 T-1150 T-1352 T-1342.
2. **Panels the boss breaks; a freeze in which one turned**
   See: break at their moment, no copy runs ahead. Closes T-1278.
3. **80 s of the same fight**
   See: nothing drops out at 72 s. Closes T-1171.
4. **The animals near, one killed**
   See: shown with their moves, the body stays and shows skinned. Closes T-1151 T-1191.
5. **The live ones during it, one dying as WATCH begins**
   See: hidden and still, all back after. Closes T-1152 T-1413.
6. **A cannibal that hits you in noclip and in a replay; pause on the red edge; thirst high**
   See: no blood on you, the edge stands with the pause. Closes T-2251 T-2252.

### Round 36. Building in a run

A run that builds a hut, a gate with one and with two leaves, a door, racks, a garden, a stew; finished things and blueprints left over.

1. **Side by side with the run**
   See: built models, not boxes; nothing before it was built, no blueprint under a finished dock. Closes T-0972 T-0980 T-1581.
2. **Gates and doors opened, shut, hit, a victim in a trap gate**
   See: as in the run, outer logs too. Closes T-1580 T-1582 T-1585.
3. **Racks: bow, gun, armour on the mannequin, food, garden, stew; after loading the save from before**
   See: each hung or put in at its moment. Closes T-1552 T-1584 T-1587.
4. **Log counts, progress and prompts at two blueprints, slow play, FREE CAM**
   See: the counts of the run. Closes T-1520.
5. **An own house beside the run's hut, near and far**
   See: white house icon over each. Closes T-1551.

### Round 37. Every kind of building

T-1588.md; a base of 20 or more buildings, its frame time with the PC ALONE.

1. **The all-blueprints tool, run against replay**
   See: no kind differs more than before, the four unbuilt kinds tried again. Closes T-1586.
2. **T-1588.md 4, 8, 11, 14, 16, 22**
   See: as written. Closes T-1588.

### Round 38. Buildings hit and broken

T-1210.md part 4, T-1588.md 33 to 43; the same base.

1. **Hits on a wall, a cross and a raft by hand, a trap sprung and set again, damage, repair in the large base**
   See: hit logs lean, no heap, no log lost, third stick falls. Closes T-1589 T-1624 T-1213 T-2152.
2. **Break one, look 50 m off, load**
   See: drawn once, own mesh, no white boxes, wall there while it turns to its far look, back only with the load. Closes T-1891 T-2293 T-2294.
3. **House and flag cards (T-2254.md 5)**
   See: the size they had. Closes T-2254.

### Round 39. Water, birds and rides

Pond (722.8, 57.9, 401.9), shark water (1092, 37, 1400), a lake.

1. **30 s at each**
   See: fish and shark copies swim where they did. Closes T-1255.
2. **Birds and geese, twice in one launch; your own live ones near (T-2331's steps)**
   See: theirs shown, yours not drawn. Closes T-1258 T-2331.
3. **Sled, raft and glider**
   See: each moves with the runner, also on the water. Closes T-1214.
4. **Under water, WATCH for 60 s; a rain collector near, a run with rain (T-2150.md 5, 7)**
   See: breath full after, no water added. Closes T-1367 T-2150.

### Round 40. Caves, the lab and cutscenes in replays

T-1210.md parts 2 and 6, T-2297.md.

1. **A run with doors, the elevator, a crate and an endgame device**
   See: each moves at its moment. Closes T-1211.
2. **A cutscene and a sleep**
   See: people and props there. Closes T-1215.
3. **A run with a capture (T-2297.md 4, 6, 8, 9)**
   See: begins where it began, not in Cave 2. Closes T-2297.

## Menus and options

### Round 41. The game's Options and the title

Title, then pause menu; no save needed until the pause step.

1. **Every page beside the mock at 1080p**
   See: two words, one title, no game text under ours, whole words, lists open in place. Closes T-0780 T-0588 T-0879 T-0801 T-0699.
2. **WINDOW MODE all three, restart each; sliders on the bar, at its ends and typed; ESC in a number**
   See: kept, the end values reached, only the number is undone. Closes T-0587 T-0789 T-1294 T-1038.
3. **Language list with Ctrl+A; ghost tint list, typed letters, opacity above 0**
   See: selects all; both cubes a choice, as bright as the row, no filter. Closes T-0998 T-0997 T-1042 T-0735.
4. **Freecam at the title, click a slider's number; rebind the window key**
   See: typing starts; the hint names the new key. Closes T-1650 T-1018.
5. **Pause menu: OPTIONS, F2, F2 again, ESC, BACK, quickly**
   See: no list over the page, no live page left behind, the warning if BACK fails. Closes T-0744 T-0894 T-2875 (BACK without effect).

### Round 42. Updates and switching the tool

Local release address (DevUpdateBaseUrl), never GitHub's API; real Steam starts, tell the coordinator before.

1. **UPDATES beside its mock, notes, a check, no notes**
   See: grouped notes, columns in line. Closes T-0760 T-0811 T-0864.
2. **The check lines of T-1387 (slow and cut line)**
   See: never stuck at CHECKING, a slow one finishes. Closes T-1387.
3. **Switch tool with Steam closed, then open**
   See: the box as its mock, one game, no console window, the practice file checked again. Closes T-0606 T-0990 T-0907.
4. **RESTART TO INSTALL while Steam still counts the game (T-1750's list)**
   See: back in about 20 s with the runner's saves; each window visible. Closes T-1750.

### Round 43. Beside ModAPI

The game copy only, never the main install; files put back after.

1. **install.ps1 on a game with ModAPI, first start by ModAPI's own Start button; at the end of the round the files put back and a plain start**
   See: the overlay runs at once, no restart notice; the plain game starts. Closes T-1280 T-0246.
2. **UltimateCheatmenu open over the overlay; a second plug-in dropped in**
   See: both named at the title and in the run. Closes T-0295 T-0308.

### Round 44. Settings > GENERAL and the first start

A fresh config, then your own; both files.

1. **First start beside its mock, F2 again without an answer**
   See: box, ticks, page behind as the mock, the shade over the title. Closes T-0786 T-0812 T-0906 T-0904.
2. **GENERAL beside its mock, both files, 1920x1080 and 4:3**
   See: two columns split by a hairline (the run file too since #49; 4:3: one, so it scrolls), no Refresh row, no scroll bar at 1920x1080. Closes T-0748 T-0960 T-0963 T-0964 T-0911 T-0954 T-0984.
3. **Fresh config: DELETE and OPEN rows; an account on the local site; a refused token**
   See: only when there is something; plain reason. Closes T-0865 T-1343 T-1400.
4. **Held problem reports waiting**
   See: one notice, its key opens the row; Hold back stands under Runs. Closes T-0782.

### Round 45. Settings: keys, lists and the other pages

Both files, 1920x1080 and 1024x768.

1. **KEYS**
   See: labels whole, not over the caps or sliders, order as the mock, no PERFORMANCE and LOADS pages. Closes T-0808 T-1402 T-0807.
2. **KEY REMAPS: type interact, click, mouse; scroll; bind the wheel to Jump and scroll in play**
   See: Take is found, mouse actions listed, the bar moves, Space lights. Closes T-1007 T-1025 T-1006 T-1008.
3. **Ctrl+A in the name, a search and a filter; a hotkey's letter typed in a filter**
   See: selects all; no hotkey fires. Closes T-1005 T-0512.
4. **Every list opened, every page scrolled by the wheel**
   See: in place, eight rows, whole rows a step, bands stick. Closes T-0774 T-0775.
5. **DEATHS, GAME, PAINT, Views beside their mocks; Item caps + mod**
   See: as the mocks, each control saves; Modern axe, Modern bow, Modern bow flashlight. Closes T-0781 T-0955 T-0956 T-0875.
6. **`/` a declared setting; bridge `setting`**
   See: found, read and set. Closes T-0958.

### Round 46. Features switched off, and notices

Each of the overlay features off in turn.

1. **With each off: search, its keys, KEYS, Edit HUD, Views > REPLAY, KEY HINTS**
   See: nothing of it is offered or drawn, no key of it acts, blood and stagger as the game's. Closes T-1250 T-1252 T-1253.
2. **Fill the paint and the logs, turn sending off and on**
   See: one line each, right colour of the edge, the key opens the setting, lit for a second. Closes T-0761 T-0784 T-0905 T-0815.

### Round 47. Edit HUD: the frame

In a game, at the title and from the inventory; 1920x1080 and 1366x768.

1. **Beside its mock**
   See: title, list, hints, fonts, ESC cap, bottom key row, letters whole, percent signs. Closes T-0743 T-0773 T-0813 T-0814 T-0920 T-0895 T-1618 T-1653 T-0969.
2. **Open it by F2 over the pause menu, the title and the inventory; ESC each**
   See: game darkened, not blurred, nothing through it, ESC steps back once, the menu is there after. Closes T-0805 T-0818 T-0877 T-1000.
3. **Pages of an element that is off; profile name typed, saved, deleted; + Item CANCEL**
   See: no Show tick there, tunes anyway, acts on the first click, closes. Closes T-0837 T-1138 T-1404 T-0957.

### Round 48. Edit HUD: the elements

Same places.

1. **INPUTS at Size 50, 100, 200: add, default, x on each key, Action names**
   See: x clears the label, removes only its key, names readable, legend on top of nothing. Closes T-0835 T-0841 T-0847 T-0862 T-1401 T-0993.
2. **Timer and Finish pages beside the mock**
   See: only the offered columns, Live delta after Delta, the sample follows Decimals. Closes T-0849 T-0845 T-0836.
3. **VALUES: + mod, text size S M L, Speed 'm/s' after**
   See: Modern axe first, capitals, sizes change, no developer rows; heading and number as the T-0757 mock. Closes T-0863 T-0846 T-0912 T-0918 T-0806 T-0757.

### Round 49. Screen sizes

New install, then your own config; 1920x1080, 1366x768, 2560x1440, 1440x1080, 1024x768.

1. **New install at 1080p and 1440p**
   See: the title line only, same share of the screen (T-1651.md). Closes T-0739 T-1652.
2. **Drag and size pieces at 1440x1080, restart, back to 16:9**
   See: at their side and where you left them. Closes T-1619.
3. **Practice, Views, Settings, 100% at 1920x1080, measured against the mocks**
   See: each gap within 2 px. Closes T-0880 T-0881 T-0883 T-0900.
4. **World labels at 1440p; key caps zoomed**
   See: same size as at 1080p; no brighter corner. Closes T-1651 T-0962.

### Round 50. The 100% list, inventory and book

A save with drawings and tapes missing, a second with many done.

1. **100% tab beside its mock, ALL and MISSING**
   See: row and word sizes, groups repeat their band in a second column. Closes T-0752 T-0892 T-0899 T-0934.
2. **Held key, in play**
   See: no error in the log, no 'DRAWING ?', plain cave names. Closes T-0909 T-0910 T-1004.
3. **Survival book and inventory at your own frame rate**
   See: the cursor is smooth, no 60 cap. Closes T-0517.

## The site

### Round 51. The website, on the runs recorded above

Played 27 December on a local copy at v0.24.524: 14 of 17 closed, T-0096 dropped as replaced by the redesign (the coordinator's call, not denis's word); T-1353 and T-0037 are left (next-tester-sessions.md).

Local site with this test's runs, in a browser at 1920 and 390 px wide; closes none of the tasks counted here.

1. **Runs, a category's board, a spot, a run, the search, Back**
   See: T-1283, T-1289, T-1300, T-1303, T-1304, T-1311, T-1524, T-1573.
2. **A run's map in 3D: follow, a two hour run**
   See: T-1182, T-1235.
3. **COMPARE with two videos, pause each**
   See: T-1353, T-1480, T-0037.
4. **Sign-in question, a modded and a night-swap run, plane crash site on the map**
   See: T-1430, T-1597, T-0096, T-1391.

## The menu pages by script (rounds 15 to 23, 41, 44 to 50)

`python scripts/play-round.py 53 --by <tester>` (tests/rounds/53_menu_pages.py): KEYS, GENERAL, DEATHS, GAME and Views > WORLD, measured at 1920x1080 and 1024x768 (KEYS at 1366x768 too) and laid beside their mocks. Rounds 15 to 23 have scripts of their own number, their pages measured the same way; all but 15 have steps of their own with `--alone` (22: step 9, since two games share the registry). 17 and 23 play against a website of their own. 20 to 23 type their lines over the bridge; round 22 sends each of the game's commands once (what they answered is in its commands.txt), then starts the game again and puts its registry settings back. The run file's typed line is step 5r of round 1. A small text that is no key's name is noted in the log and fails nothing (coordinator, 2026-12-25). Where a page has changed since its round was written, the script follows the page: IMPORT is gone from Practice (T-0307), WORLD has no PREVIEW and its lists stand in the FILTER panel (T-0823, T-0824), there is no "only this shape" (T-1066).

Rounds 41 and 44 to 50 have theirs too, and round 1 has `5s` (GENERAL with the run file alone). Each: `python scripts/play-round.py N --by <tester>`, then with `--alone` (the real mouse and keys; 46, 47, 48, 49 and 50 need it for one to four steps). Round 41's step 2 goes full screen; round 49's step 1 gives the running game a new install's look and HUD size: a start with no config would know the live website and bring the kept runner back.

## The suite run (13)

`python scripts/play-round.py 52 --by <tester>` plays all of it with one command (tests/rounds/52_suite.py), its own local site included.

One tester runs `python scripts/e2e.py` with the practice file in, then `python scripts/e2e.py launch runmode` with the run file alone and the local site, and records each task below against its journey. The journeys' own task lists are empty for these, so `--evidence` does not do it. The dead-code tasks also need `python scripts/audit.py` to name none of their members: on 2026-12-24 it was clean for all but `RunModeModule.NewGame.cs`, where `DrawNewGameStart` is left (I-0570). `restores` can fail with "no bush within 6 m" on some states, which is T-0555, not these tasks.

The site's tests prove no open task here alone. They cover the site's half of T-0644, T-0697 and T-1230, so rounds 3 and 7 only look at the page once.

- launch, practice file in: T-0564 T-1044
- launch, run file alone (the start-up line names the Race profile and fewer patched methods): T-0471
- timed: T-0566 T-1023
- restores: T-0567
- tabs: T-0660 T-0731
- runmode, run file alone, local site: T-0565 T-0693 T-0732 T-0733 T-1416

## For denis, a gamepad, a second player or a real long run (11)

(1 January 2027: most of these a tester can play alone after all; who settles what now is in hand-sittings.md, sittings 29 and 30, *Read and close* and *Apart*.)

- Gamepad (T-0700.md; Options rows; the bar's arrows; also T-2199.md step 9): T-0700 T-0996 T-1970
- Their own look at the replay bar that hides itself: T-1601
- A real speedrun.com account: sign in, NAME row, one real send, SEND's colour: T-0750 T-1010 T-1613
- A second player: the first-move wait in co-op: T-1363
- A real shark's kill in a run (chance; only a command has been tried): T-1598
- A fight of over 10 minutes, watched to its end; best with denis's first long run: T-1233
- A run bundle over 4 MB to the live site; a real long run: T-0399

## Not worth a game test (33)

Close each with its reason, not as "seen in the game"; none waits for a tester.

- The name was decided anew since: the title line reads FOREST OVERLAY (T-0709, round 2): T-0603
- The panels mode, the old search and the first Edit HUD and Runs layouts are out of the tool (T-2190, T-0743, T-0594, T-0782): nothing left to look at: T-0579 T-0580 T-0581 T-0582 T-0583 T-0585 T-0586 T-0736 T-0767 T-0772 T-1406 T-1570
- Replaced: T-2210 decides where the wait is shortened, and has its own check: T-0793
- For our own Dev build only (live session), not in what runners get: T-0500 T-0885
- Only unit tests can show it, and they do on every build: T-0306 T-0621 T-0946 T-1051
- Measured: site 5 still starts with fewer plant slots than the plain game. denis, 17 and 19 December: exact counts are not critical, the x3 opening stays. A further run shows the same number: T-0790 T-0832 T-0838
- Passed in the game; what keeps it open is a small finding filed on its own (a comment, a rare case or a choice). Fix or leave the finding, then close: T-0746 T-0777 T-1178 T-1227 T-1321 T-1565 T-1583 T-1605 T-1622
- Off until the speedrun.com moderators decide: T-1712

## Joins of releases (16)

No steps of their own: each says that parts already on this list work together. Close them when all rounds have passed.

T-1349 T-1481 T-1521 T-1571 T-1594 T-1600 T-1607 T-1616 T-1771 T-1772 T-2092 T-2094 T-2095 T-2096 T-2099 T-2101
