# Mock audit, 2026-12-17: the accepted T-0712 mocks against the game

**Build audited: PR 56's head, 905b73e9 (branch origin/claude/project-thread-pn3ykv, the closing UI review build), Dev build v0.24.472, deployed by hand. NOT the release (v0.24.468): the release would only re-list what PR 56 fixes.**
Game at 1920x1080, Slot 1 loaded, practice + run files, Dev build (adds QA and DEVELOPER tabs: not counted as differences). Uploads were off (`SendRuns = false`, unchanged). e2e smoke on that build: 2/2 pass.

How the frames were made: the mocks were rendered headless (LibreWolf, one shot per frame button, 1920x1080 stage; the built-in browser pane needed an approval nobody gave). Each cited shot is in `tasks/notes/shots/mock-audit/`: `<frame>.jpg` = mock on top, game below (magenta line between); `<frame>-game.jpg` and `<frame>-mock.jpg` alone; `game-*.jpg` = game shots with no mock (the frame has none). Severity per docs/ux.md (4 blocks / loses work, 3 gets it wrong often, 2 slows or confuses, 1 cosmetic, 0 none). Game frames driven with real SendInput; no game state changed except: a spot restart (F7) on the website spot "andromeda bridge", one "New spot" created and removed again (config restored), the Inputs tick toggled twice.

Reading it: the biggest finding is structural. **The Practice and Runs tabs are still the old layout** (T-0712-practice.html, 20 frames, is not built in this build); Views is the old single page; Edit HUD has the right content but a different frame. Settings, Deaths, Game, Paint, 100%, Updates frame, the first-open box, freecam and the notice strip are close.

## First open (T-0712-first-open.html)

### 00 FIRST OPEN, 01 EVERYTHING (shots: first-open-00-box, first-open-01-everything)
1. Mock: the Practice page is drawn dimmed behind the box (LOCAL / ONLINE, "Find or create", F6 NEW SPOT HERE). Game: pure black behind, nothing drawn. Sev 2 (check 31: the runner cannot see what the tool is until after the box).
2. Mock: box 760 wide, 1 px grey edge, near-black fill. Game: box ~918 wide, no edge, flat #131313 grey, more padding. Sev 1.
3. Mock tabs follow the ticks (PRACTICE, SETTINGS, UPDATES; none ticked). Game after A: PRACTICE RUNS 100% VIEWS SETTINGS ... RUNS exists in the game and not in the mock (see Practice). Sev 2.
4. Game: the row under the mouse turns yellow (Paint); the mock has no hover. Sev 0.
5. Game: no ESC BACK key at the bottom while the box is up (mock draws it behind). Sev 1.

### 02 AFTER THE BOX, 03 SPOTS ONLY, 04 AT THE TITLE SCREEN: not reached as frames
02 is the Practice page: see Practice below (2 frames' worth of differences, all structural). 03 and 04 (all features off; title screen with the save key grey) were not driven for lack of turns; they need Settings > GENERAL unticked and a return to the title.

### 05-07 Settings GENERAL (shots: first-open-07-general-allticked, settings-04-general-scrolled)
OVERLAY FEATURES (6 ticks) and KEY HINTS (3 ticks) match the mock rows, order and band headings. Differences: 1. Game page is one scrolling page that also carries RUNNER, SENDS TO THE WEBSITE and UPDATES under them (mock: the first-open mock shows only the two groups; the settings mock shows the others on a page without them; fine, the union). 2. Row text/size and spacing match. 3. Game Runner > Name has no grey SPEEDRUN.COM tag (mock 04). Sev 1. 4. Game adds a grey two-line paragraph under Problem reports ("Problem reports are off. 9 problem reports are held ..."): a state line, not in the mock. Sev 1 (check 23b). 5. Two extra pages in the page row, PERFORMANCE and LOADS (below). Count: 5 (+ 2 on the page row).

## Settings (T-0712-settings.html, practice file; shots: settings-00-keys, settings-09-keys-scrolled, settings-10-keys-practicefile, settings-02-keyremaps, settings-03-remaps-adding)

### 00 / 10 KEYS (practice file)
1. Page row has PERFORMANCE and LOADS; the mock (and its header, author 2026-12-14) has no PERFORMANCE page, and no LOADS. Game PERFORMANCE (game-settings-performance): ~25 ticks with long internal labels ("Overlay: no GUI layout pass without a window", "Caves: don't draw the ground ..."), no groups, 15 of them on by default; LOADS (game-settings-loads): 3 ticks. Sev 3 (author said these leave the runner's tool; they are a wall of mechanism text, check 23, 23b). The mock says a fix has no switch once confirmed; Dev switches belong on Developer.
2. Key list differs from the mock: game first group PRACTICE AND RUNS starts with Freecam, Save spot here, Restart, Manual split / finish, Abort run, Next comparison, Hide / show the finish screen, "Finish screen: view the run on the website", two extra rows "Finish screen: scroll up / down (hold to keep scrolling)", Restart from checkpoint, Replay camera (11 rows, long labels). Mock: Restart, Restart from checkpoint, Save spot here, Abort, Manual split / finish, Next comparison, Hide / show the results, View the run on the website, Freecam (9 rows, short labels). Words: "results" vs "finish screen" (check 16). Sev 1.
3. Zone editor keys read LEFT MOUSE / SHIFT + R / R for the grid; mock CLICK / SCROLL UP / SCROLL DOWN (and the modes mock says scroll turns the grid, TAB = next). The in-world key row says CLICK PLACE and SCROLL TURN, the page says SHIFT+R / R: page and mode disagree. Sev 2.
4. Replay keys: game Back 1 s = SHIFT + LEFT, Back 5 s = LEFT, Forward 1 s / 5 s likewise; mock page says Back 1 s = LEFT (the modes mock says LEFT = 5 s, so the mock disagrees with itself). Sev 0 (mock typo).
5. KEYS page scrolled to the end (shot settings-09 game half): the OTHER group draws labels over the key caps: "Hold to click the live steps panel (frees the mouse, holds the player still)" overprints its LEFT ALT cap, and the last row "Type a reply to deter ..." has no cap at all. Sev 3 for a Dev/live-session row a runner never sees; sev 2 if shipped. (Checks 24.)
6. OVERLAY TABS: game lists 7 "Open ... tab" rows all unbound (Updates, Settings, 100%, Views, Practice, Runs, Developer); mock keeps the group but the notes say the six rows fold to one. Sev 1.
7. A key you changed: mock = key yellow plus a small reset mark at the row end. Game: no reset mark seen on any row (none changed in this install, hover turns the whole row yellow). Not verified; check with a changed key. Sev 1.
8. Scrollbar and page row positions match. Count: 8 (1 = sev 3).

### 02 KEY REMAPS and 03 REMAPS: ADDING
1. Empty state: a lone "+" row; matches the mock's last row (mock shows two sample rows). Sev 0.
2. Adding: mock = the + row becomes "Q -> ..." in yellow, press the key, then the key it acts as (any input incl. mouse and wheel). Game = a typing line with a list of the game's own action names (MENUTOGGLE, ESC, BACK, RIGHT (HORIZONTAL +), ...) to pick, then a press. Different flow and the list shows internal names (review I-0152 already noted). Sev 2.
Count: 2.

### 04 GENERAL, 05 NOT SIGNED IN, 06/07 DELETE, 08 FIRST START: GENERAL seen (above); NOT SIGNED IN (needs a signed-out install), DELETE box and FIRST START (run-file first-start box) not driven.

## Deaths (T-0712-deaths.html; shots: deaths-02-practice-default)
Practice file, closed and open list (A, in place) match: page row, four rows, answer at the right, thin chevron, list opens in place, grey value + caret while typing. Differences: 1. Game value reads DEFAULT with the three sub-rows greyed (mock sample reads RELOAD SAVE, rows live): a state difference, not a design one. 2. Content starts at x=97, mock at x=106 (9 px). Sev 0. 3. Mock frames 04 (list B over rows) and 05 (spot answer picked) not reached; run-file frames 00, 01 not reachable with the practice file loaded. Count: 2 (both sev 0). **Passes.**

## Practice settings (T-0712-practice-settings.html; shots: practice-settings-00-game, practice-settings-03-paint)
GAME: bands PLAYER / WORLD / ITEM CAPS, rows, ticks, the RESPAWN / STAY DEAD choice all match. Differences: 1. ITEM CAPS band carries a grey tick and a grey "+ Item" with no list (state: off). Sev 0. 2. "Logs in the inventory" shows 5 greyed beside the tick, mock a live 10. Sev 0. Frames 01, 02 (adding a cap, the new cap typed) not driven. Count: 2 (sev 0).
PAINT: IN THE WORLD / BRUSH / MARKS and the PREVIEW frame match. Differences: 1. "Size, cm 10" in the game vs "Size 0.10" in the mock. Sev 1 (the game's unit is clearer; mock is stale). 2. Preview trapezoid edges are stepped (rotated quads), mock smooth, and the preview shows one stroke, mock two. Sev 1 (docs/ux.md says edges at small size). 3. Mock has a vertical divider between the list and the preview; game none. Sev 0. 4. "HOLD" tags: smaller and closer to the label in game. Sev 0. Frames 04-06 (CLEAR asks, from a notice, no spot) not driven. Count: 4 (all sev 0-1).

## Updates (T-0712-updates.html; shot: updates-09-practice-uptodate)
Frame 09 PRACTICE FILE / 00 UP TO DATE (installed state): 1. The right column ("what this version changed": CHANGED / FIXED tags + lines) is empty in the game, with no sentence saying why (installed v0.24.472 has no notes loaded). Sev 2 (check 13). 2. Left column starts at x=81, the title and tabs at x=96 (mock aligns at 96): the whole tab is 15 px left of the frame. Sev 1. 3. Version heading is smaller (about 30 vs 34 px) and the action text CHECK FOR UPDATES smaller. Sev 1. 4. Divider at x=790 vs 800. Sev 0. Frames 01-08 (an update, downloading, downloaded, failed, could not check, long changelog, switching) need an update or network states: not reached. Count: 4.

## Views (T-0712-views.html; shots: views-00-world, game-views-world)
1. **No page row** (WORLD / RUN LINES / REPLAY). The game has one page. Sev 3 (RUN LINES and REPLAY pages: where do their options live? the old Runs tab folds RUN OPTIONS / GHOST AND REPLAY, see Runs).
2. **No PREVIEW frame** (a third column with a drawn cube / trigger sample). Sev 2.
3. Content starts at x=81 (mock 106); the page is 25 px left of the title and no column dividers (mock: thin vertical lines between the three columns). Sev 1.
4. LARGEST DRAWN and HIDDEN bands are empty when Colliders / Triggers are off, with no line saying why; the only reason is a hover tooltip "Colliders and triggers off: nothing drawn." in the default grey Unity tooltip (Arial on grey). Sev 2 (checks 8, 13). Mock has populated sample rows with HIDE and a small "x" list.
5. Triggers swatch is yellow (mock orange); Freecam key cap says KEYPAD * (mock NUM *). Sev 1.
6. Units: mock shows "60 m", "30 m"; game "30", "40". Row heights: mock 44 px, game 44 px. Sev 1.
7. "Behind scenery" HIDDEN / SHOWN and "Zones ALL / NEXT ONLY / OFF" (extra row, not in the mock). Sev 1.
Frames 01-03 (RUN LINES, LINES OFF, REPLAY pages) do not exist in the game. Count: 7 + 3 missing frames.

## 100% (T-0712-lists.html; shot: lists-00-100pct)
Six blocks, counts, groups, found solid / missing grey, passengers seat grid, TO DO LIST: all built and close. Differences: 1. ALL / MISSING switch about 25% larger than the mock. Sev 1. 2. FOUND counter lighter and larger. Sev 0. 3. Block order: game UNIQUES, STORY ITEMS, INVENTORY STORY ITEMS, NATURE GUIDE, PASSENGERS + TO DO LIST (matches). 4. Group bands: game uses the same dark band, counts right-aligned; match. Not driven: 01 MISSING, 02-05 held key and pick-up notice, 06-08 Edit HUD values + item typing (VALUES page exists but no "+" row with typing was seen: the game's Values page ends with a bare "+" at the bottom of a long list). Count: 2 (sev 0-1).

## Edit HUD (T-0712-edithud.html; shots: edithud-00-list, -01-timer, -03-finish, -04-values, -07-inputs, -11-profile, game-edithud-inputs-off)
Common to every frame:
1. **The game is darkened and blurred** behind Edit HUD (about 85% black); the mock's whole point: "the game is not darkened, so every element is seen as it will look in play". The HUD samples are dim and unreadable at the same time. Sev 3.
2. The list is a bordered box with a 1 px edge and its own scrollbar, mock a plain translucent panel (no edge). Sev 1.
3. Key legend: game draws four rows of bordered words inside the panel under the list ("Drag move / Drag edge size / Drag grip move the column / Right-click back to the column / Alt no snapping"); mock one row of capitals along the bottom of the screen. Sev 2.
4. Heading style: game uses the grey filled bands of Settings (LAYOUT, COLUMNS, UNDER THE CLOCK); mock plain small grey capitals, no band. Sev 1.
5. A "SAMPLE" tag top right of each sample (timer, finish screen) in game; the mock tags only the finish sample, in its corner of the dashed frame. Sev 0.
6. Sliders: game thin line with a white notch and a bare number; mock yellow-filled track, square knob, % sign (Backdrop 62 vs 62%). Sev 1.
7. The sample clock reads "0.00" in dim outlined text; mock "7:02.18" big white. Sev 1.

### 00 EDIT HUD (list): 4 rows, tick, PANEL tag, chevrons, PROFILE Default, ESC DONE all as mock. Extra: the Values row carries a count (7). Sev 0.
### 01 TIMER PICKED: game page is far longer than the mock: a SHOW tick (mock none), LAYOUT with Clock IN THE TIMER / ON ITS OWN, Clock coloured ahead / behind, TWO decimals rows (Time, Delta) where the mock has one "Decimals", Live delta under LAYOUT (mock: a column), Backdrop; COLUMNS 7 rows (adds Segment delta, Best segment, Load-removed split time); UNDER THE CLOCK with grips; the mock page has a COLOURS group (Ahead / Behind / Best segment): not seen in the game's first screen. Panel scrolls (mock fits). Sev 2 (check 23: >7 peers). Count 6 (+ the common 7).
### 03 FINISH SCREEN: extra SHOW tick, PB chance / Golds rows, sample shows only SPLIT TIME (the Delta column is ticked and not drawn in the sample), best possible time reads 10:52.310 (3 decimals) vs 10:52.31. Sev 2 for the missing Delta column. Count 4.
### 04 VALUES: game list is 17 values in 5 bands (OVERLAY: Update check; MOVEMENT: Speed, Total speed, Velocity, Position, Passengers found, Loads, Player hold warning; INVENTORY AND 100%; TOOLS: Freecam, Trajectory preview, Bomb boost preview, Dump status; PRACTICE; RUNS; ...) and 7 ticked by default (Player hold warning, Logs, Freecam, Trajectory preview, Bomb boost preview, Dump status, Run timer). Mock: 8 plain rows (Speed, Live delta, Position, Game time, Run timer, Frame rate, 100% totals, Attempts), two ticked, no bands. Dev-only values (Trajectory, Bomb boost, Dump status, Update check) are in the runner's list. THE COLUMN: Corner shows neither choice lit; Text size is "- Auto +" (mock S / M / L). A default grey Unity tooltip appears over rows. Sev 3 (check 1, 23, 33). Count 5.
### 07 INPUTS: Show tick row (mock none); ADD KEY / DEFAULT KEYS are bordered boxes (mock bare capitals); a "Click a key on screen to pick it." line (mock none); default keys differ (game: W A S D, SHIFT, CTRL, SPACE, M1 M2 M3; mock Q W E / A S D / SHIFT C / SPACE + M1 M3 M2); Opacity 100 (mock 80); no preview while Show is off (mock: tiles shown, faint). Sev 2. Count 5.
### 11 PROFILE OPEN: matches (NEW DUPLICATE RENAME RESET DELETE bare caps, DELETE greyed). Sev 0.
### Not driven: 02 TIMER 3 changes, 05 value typing, 06 one value, 08 action names, 09 a key picked, 10 adding a key.

## HUD (T-0712-hud.html; no separate pair: see timer-00-inrun)
00 DEFAULT / 01 PRACTICE FILE: title "FOREST OVERLAY V0.24.472 PRACTICE" in the practice file: matches 01 (PRACTICE yellow). Difference: v0.24.472 small grey; PRACTICE yellow at the same size. Sev 0.
02 IN A RUN: game shows the splits panel by itself on restarting a timed spot (name, CHECKPOINT rows, clock). 1. Split names are drawn with a 1 px outline halo with colour fringes (mock: flat text; its "to come" rows are flat grey). Sev 1. 2. Panel backdrop at 62% over a bright sky leaves low contrast; mock panel darker. Sev 2. 3. No "VS PB" under the name (the spot has no comparison): state. 4. Code box: not shown in this practice attempt (a practice spot has no code box); the mock's frame is the run file. 5. The clock did not start on the first move (my W press) and stayed 0.00. Not checked as a bug. Frames 03-08 (transparent, not valid, play with a problem, placed values) not driven: need a run file run / a Race profile. Count: 3.

## Timer and finish (T-0712-timer.html; shot: timer-00-inrun)
00 IN A RUN seen (above). 01-17 (loading screen, long split names, live delta, summary lines, timer only, layouts, ABORTED, many splits, the finish panel states) not reachable without a finished run; the finish panel is seen only as the Edit HUD sample (edithud-03-finish). Not reached.

## Notices (T-0712-notices.html; shot: notices-01-happened-sentence)
01 IT HAPPENED: the strip draws (top centre, one row). Differences: 1. A legacy sentence notice (what the bridge's `notice` and old call sites send) is drawn as sentence-case text on a mid-grey strip; the mock's form is white capitals + grey detail on a near-black strip. Which call sites still send a sentence was not enumerated. Sev 2 (consistency, check 16/17). 2. Strip colour: grey (#333-ish) vs near-black. Sev 1. 02-06 (NOT done red edge, waits yellow edge with key cap, stack of three, in a run under the code box, rewritten run-file texts) not triggered: no bridge call reaches a typed notice; they need their events (a refused run start, an update). Not reached.

## Modes (T-0712-modes.html; shots: modes-00-zone-first-corner, modes-09-freecam)
09 FREECAM: title FREECAM top centre, key row bottom-left (ESC DONE, WASD FLY, QE DOWN/UP, SHIFT FAST, CTRL SLOW) match. Differences: 1. The HUD is not hidden: the PRACTICE tag stays on the title and the timer panel stays drawn (mock: "the HUD hides while a mode is on", title without PRACTICE). Sev 2. 2. Key caps are outline-only on the dark; mock dark filled caps. Sev 1. 3. Key row at 12 px at 1280 scale vs mock 14 px at 1920; fine. Count 2.
00 ZONE EDITOR FIRST CORNER: 1. **The game's pause menu (CONTINUE / OPTIONS / OVERLAY / EXIT) stays on screen over the editor** when "Edit zones in the world" is chosen from the menu opened with F2. Sev 3 (check 44; mock draws the world only). Needs a check on the release path before it is called a regression. 2. Strip reads "START New spot" at about 10 px; mock "CHECKPOINT 2 Rope skip" at 20 px, white capitals + grey. Sev 2 (check 25). 3. Timer panel and PRACTICE tag still drawn. Sev 2. 4. The game's key row spans the full width at one size; mock is the same row, larger. Sev 1. 5. Label FIRST CORNER at the crosshair: matches. Count 4.
Not driven: 01 HEIGHT, 02 NEXT ZONE (TAB slide), 03-08 replay (every replay frame: needs a kept recording, none on this install), 05 zone keys hidden, 10-11 paint (a held key; PAINT FULL notice).

## Practice (T-0712-practice.html; shots: practice-00-timedspot, practice-07-edit; 20 frames, the game has one old layout)
Game: PRACTICE tab = the old module: a start strip (F7 RESTART + a grey button "Let deter see this game"), NEW / DUPLICATE / DELETE / IMPORT, a "Find" field, group bands (WEBSITE, SEGMENTS) with TIMED / GO per row, and for the picked row a raw form: sentences, a text dump of zones and checkpoints, text fields (Name, Notes, Spawn), default grey IMGUI buttons (Here, Go, Capture here, Restart (Quick), Export, Open folder, Open on the website, Delete from the website, Edit zones in the world), Quick load / Full load, a Timed segment tick, a "Share" block. All 20 mock frames differ; the differences are one set:
1. Frame: mock = LOCAL / ONLINE toggle over a "Find or create" field, groups FULL RUNS / CAVES / SURFACE / ENDGAME with best times, spots and a category's full run in one list. Game: Find field + 4 action buttons, groups by source, a GO button per row. Sev 3.
2. Right: mock = spot name large, CLEAR TIMES, tabs TIMES / EDIT; TIMES = split table (BEST / LAST / DELTA) beside an attempts list (ALL / KEPT, days TODAY / YESTERDAY, best yellow, a ring = kept recording, a dot = pinned). Game: none of it; attempts are in the Runs tab, "No attempts yet for this segment." Sev 4 (the task 'last result' needs two tabs; check 6, 32).
3. Bottom line: mock ESC BACK left, F7 RESTART right (a button too). Game: F7 RESTART at the top left, ESC BACK at the bottom. Sev 1.
4. "Let deter see this game" grey Arial button above the list: not in the mock; its meaning is not told. Sev 2 (check 14, 16).
5. Look: default Unity buttons, bordered text fields, raw text dumps ("timed: start zone 1259.96 46.60 ...") vs bare capital actions and underlined choices. Sev 3 (check 10, 17).
6. EDIT form: mock = Name, Group, Start (one Start, SAVE HERE), Compare to (typing list), checkpoint rows with +; game = Name, Group, Notes, Spawn (coordinates), Cave, Start state with Quick load / Full load, Share block, Timed segment tick and "Edit zones in the world". Coordinates and raw numbers in the first view (check 23a). Sev 3.
7. The mock's frames 01-06, 08-19 (attempt picked, kept recordings, many attempts, many spots, a full run, compare to, checkpoints add / item / event / moving, replacing the start, new spot by typing, its group, ONLINE, nothing yet) have no game counterpart: NEW makes a "New spot" row at once, no typing flow; ONLINE is a group "WEBSITE" in the same list; "nothing yet" is the old paragraph "Select an entry on the left, or press New. Every entry is somewhere you can teleport to. Tick 'Timed segment' ...". Sev 3 as a set.
Count: 7 groups of differences (many items each).

## Runs tab in the practice file (no mock: the mock removes it; shot: game-runs-tab-practicefile)
Game has a RUNS tab with Restart / Split / Abort buttons, Compare to, a category label, "Send run mode attempts to the website" tick, a status sentence ("'e2e restart' is a spot, not a timed segment"), "Game events: 10/10 hooks, none fired yet" and folds ATTEMPTS, RUN OPTIONS, SPEED GRAPH, RECORDINGS, GHOST AND REPLAY in default IMGUI style, with a Unity tooltip box left drawn. The mock's practice file has no Runs tab: runs merged into Practice, run lines and replay options into VIEWS. Sev 3 (tab with no mock, check 5, 19, 23b).

## Frames the mock has that the game lacks
Practice: attempts list, TIMES table, KEPT, CLEAR TIMES, full-run spots, ONLINE list, typing creation, checkpoint editing (frames 01-06, 08-19). Views: RUN LINES, REPLAY pages and the PREVIEW frame. Settings: Edit HUD "Colours" group not seen; first-open lean / title frames not driven. Updates: all states except up to date not reachable. Edit HUD: colours group, value typing, one value, action names, a key picked, add key. Notices: the NOT and WAITS kinds and the stack not triggered. Modes: replay (all frames), paint not driven. Timer: 17 frames, finished panel, not reachable.

## Game frames with no mock
Settings PERFORMANCE and LOADS pages; Runs tab (practice file); QA and DEVELOPER tabs (Dev build only); Views "Zones" row and "Behind scenery"; Practice start strip and "Let deter see this game"; the default Unity tooltip style; the Edit HUD in-panel legend; the "SAMPLE" tags.

## Not reachable / not done (reason)
Updates states, run-file-only frames (needs deploying the run file), signed-out Settings, DELETE box, first-start box (run file), replay (no kept recording), finish panel and ABORTED (needs a finished or aborted run: no run was played to avoid an upload), notices of kinds NOT and WAITS (need their event), paint (needs a spot with paint), first-open lean and title frames (turns ran out), T-0712-compare.html and T-0712-parked.html (image galleries: parked = superseded drafts of first-open and modes; compare = key hints before / now: the KEY HINTS ticks exist on Settings > GENERAL; the replay-bar and zone-editor hint-off frames were not driven).

## Differences per frame (counts)
first-open 00-01: 5; first-open 05-07 / Settings GENERAL: 5; Settings KEYS: 8; KEY REMAPS 2; Deaths 2 (sev 0); practice-settings GAME 2 / PAINT 4 (sev 0-1); Updates 4; Views 7 + 3 missing pages; 100%: 2; Edit HUD common 7, list 1, timer 6, finish 4, values 5, inputs 5, profile 0; HUD 3; Notices 2; Modes freecam 2, zone editor 4; Practice 7 groups; Runs tab 1 (extra tab).

## Top gaps (worst first)
1. Practice tab not built to the mock: no LOCAL/ONLINE, no TIMES / EDIT, no attempts list (sev 4).
2. Runs tab still exists in the practice file with old folds (sev 3).
3. Edit HUD darkens and blurs the game (sev 3).
4. Edit HUD > Values: 17 values incl. dev tools, dev ticks on (sev 3).
5. Views: no page row, no preview, run lines / replay options not on Views (sev 3).
6. Settings PERFORMANCE / LOADS pages the author removed (sev 3).
7. Zone editor leaves the game's pause menu on screen (sev 3, verify).
8. Practice editor uses coordinates, default buttons and raw text dumps (sev 3).
9. KEYS page OTHER group labels overprint caps / missing cap (sev 2-3).
10. Modes do not hide the HUD (timer panel, PRACTICE tag) (sev 2); Updates right column empty (sev 2); legacy sentence notices (sev 2).

## Suggested task groupings (for the cloud build thread)
A. Practice tab to the mock (list, TIMES / EDIT, attempts, EDIT form, ONLINE, nothing-yet), with its 20 frames; merge the Runs tab into it.
B. Remove the practice file's Runs tab: Run lines and replay options to Views pages; keep nothing of the folds.
C. Views: page row, PREVIEW, empty-state sentences, units, colours.
D. Edit HUD frame: no darkening, plain panel, bottom key row, plain headings, sliders with fill, Show ticks only where the mock has them; Values page cut to the mock's list (dev values to Developer), Timer / Finish page rows to the mock, Inputs rows, finish sample shows Delta.
E. Settings clean-up: PERFORMANCE / LOADS out, OTHER group row overprint, key row order and words, Name tag, remap adding flow.
F. Updates: left column alignment, installed-version notes or a sentence saying none.
G. Modes: hide the HUD while a mode is on; the pause menu must close when the zone editor starts; the strip size; key cap fill.
H. First open: draw the Practice page behind the box; box edge and size.
I. Tooltips: the Unity default tooltip style replaced by the plugin's (Views, Values, Runs); reasons moved onto the page.
J. Frames to drive in a follow-up audit once built or with data: first-open lean / title, Updates states, notices NOT / WAITS, replay, paint, finish panel, ABORTED, run-file-only frames.

## Round 2 (PR 61 build cff017f7): timer and replay

Build: PR 61's Dev pair (v0.24.472, cff017f7) deployed in the game, 1920x1080, Slot 1, practice + run files. Uploads off (`uploads` = runs off, attempts off, never changed). Slot 1 and the BepInEx config folder were backed up first and put back at the end (config diff clean but for the bridge pictures; Slot1 from `Slot1.deter-backup-r2`); the game is closed. Test attempts: three finished runs of the website spot "andromeda bridge" (checkpoints reached with `tp`, so their times are teleport times), now deleted with the config restore. Shots `tasks/notes/shots/mock-audit/r2-*` (`<frame>.jpg` = mock on top, game below; `-mock` / `-game` alone). The mock frames were rendered headless as in round 1; the modes mock has no hash, so a copy with a one-line `show(location.hash)` was rendered (not committed).

Seen on the way (not this group, for the next round): the first-open box now draws the dimmed Practice page behind it (T-0812 fixed; r2-first-open-box-game); the Practice page has LOCAL / ONLINE and F7 RESTART but its list was empty with a spot selected; **Views now has the WORLD / RUN LINES / REPLAY page row and a PREVIEW** (round 1 said no: r2-views-replay-page-game), so round 1's "Views: no page row, no preview" no longer applies on this build. Replay's PREVIEW draws empty for its first frame (a blank grey-headed frame), then fills.

### Timer (T-0712-timer.html)

How a finish was reached: Practice file, timed spot (3 checkpoints + end), F7 on a picked spot, `tp` through the zones. First run has no comparison; runs 2 and 3 do.

**00 IN A RUN** (r2-timer-00-inrun, -zoom, r2-timer-00-inrun-vspb) and **04 LIVE DELTA IN THE PANEL** (r2-timer-04-live-in-panel): seen. The game draws name, rows CHECKPOINT 1-3 / END, the current row on a yellow band, done rows with delta and split time, to-come rows with the comparison's time faded, the clock under them, "VS PB" under the name once a comparison exists. Same structure as the mock. The delta of the current row shows live in the row (mock 04's idea: built). Differences:
1. ATTEMPTS "360 (0 finished)" line under the clock by default; the mock says no summary lines by default. Sev 1.
2. Delta cells have a dark tinted chip behind them; mock plain coloured text. Sev 1.
3. Name and rows have a 1 px outline with colour fringes (round 1 sev 1, unchanged); on a bright forest the 62% grey backdrop leaves the thin rows readable but mid-grey, mock backdrop darker. Sev 1 (round 1 said 2: legible here; the red-on-yellow contrast is T-0753).
4. Clock "32.59" bold with halo vs mock "7:02.18" regular. Sev 0-1.
5. Title is the spot name; the mock shows the category (Any%) - a spot has none. Sev 0.
Count 5 (sev 0-1).

**12 FINISHED: PERSONAL BEST** (r2-timer-12-finish-pb): reached. "VS PREVIOUS PB", the time, PERSONAL BEST tag in yellow, SPLIT TIME / DELTA columns, BEST POSSIBLE TIME, ATTEMPTS, F3 HIDE: all as the mock. Delta for a segment gold is gold also when negative over a minute ("-1:16.440", the colon is thin in the font: read at zoom, not a bug). Differences: 1. All times to three decimals ("14.945", "1:33.571", delta "-18.030"); the mock splits show one decimal and the big clock two. Sev 1. 2. Panel sits in the upper third, 576 px wide; the mock's is vertically centred at 640 px. Sev 1. 3. No SPLIT column header (the mock has SPLIT / SPLIT TIME / DELTA). Sev 0. 4. No F4 VIEW ON THE WEBSITE (a practice spot has no uploaded run): state, fine. Count 4 (sev 0-1).

**13 first run, no comparison** (r2-timer-13-finish-first, -zoom): the same panel without "VS ..." line and without the DELTA column (state): reads clean, and the tag is already PERSONAL BEST. Differences as 12. F3 hides it and shows the live panel stopped at the finish time with ATTEMPTS; F3 again brings it back. With the panel hidden no word says how to bring it back (the mock note says its keys are placeholders). Sev 1.

**14 FINISHED: SLOWER** (r2-timer-14-finish-slower): reached, matches: no tag, red deltas, "VS PB". A segment that is a gold shows its positive cumulative delta gold ("+2.412" on END): by design (best segment), but it reads as "ahead" to a runner who reads colour only. Sev 1 (check 8). Differences 1-3 as 12.

Finish panel with the cursor free (r2-timer-finish-in-pausemenu-game): pressing ESC at the end of a replay opened the game's pause menu and the results panel is drawn on top of it with two bare buttons RESTART and HIDE (the mock has keys only). Sev 1 (not in the mock; the replay had already ended, so which of the two ESC actions opened the menu is not known).

**Not reached (14 frames), why:** 01 loading screen in a run (a practice restart is not an armed run; needs the run file), 02 / 03 long split name (needs a checkpoint renamed; the spot is a read-only website spot, a new spot was not made for lack of turns), 05 live delta placed, 06 two summary lines, 07 timer only, 08 transparent panel, 09 compact list (all are Edit HUD settings: each needs a drive through the Edit HUD timer page and the config is restored afterwards), 10 ABORTED (the abort key was not found in the turns left; the Runs tab Abort button needs a running attempt), 11 many splits (needs a 23-split category), 15 / 16 NOT VALID (run file run), 17 many splits finished, 18 customised finished (Edit HUD). Round 1's Edit HUD notes still say which of these settings exist (Layout IN THE TIMER / ON ITS OWN, Backdrop, columns, UNDER THE CLOCK).

### Replay (T-0712-modes.html: rp, rc, rf; rn, ra only in part)

How it was reached: Views > REPLAY > WATCH (Comparison run), then the window closed. An attempt cannot be replayed from the Runs tab attempts list (rows are plain text, no click); Recordings holds only what the Record button made ("No recordings yet.") - the mock's attempts list with a ring for a kept recording has no counterpart (Practice mock group, sev 4 in round 1).

**rp REPLAY** (r2-modes-rp): key row ESC DONE, SPACE PAUSE, left/right 5 S, SHIFT + left/right 1 S, comma period FRAME, up/down SPEED, RIGHT CLICK CURSOR is the mock's row word for word; the bar (clock "x / duration", SPEED 1x in the centre, 1 SPLITS 2 INPUTS 3 ACTIONS, V CHASE FIRST PERSON TOP FREE with the lit one underlined or white) matches; the title strip "DETER andromeda bridge" matches; the timer panel keeps VS PB with DELTA and SPLIT TIME headers and no big clock; an ended replay shows SPACE -> PLAY and the full split list. Differences:
1. **Status lines**: "Speed 0.0 m/s Health 100 Stamina 100 ... Slots: 1 Axe ... Keys: none" in three rows bottom-left, over the game's quest line and the key row, with the ghost's wireframe running through them; not in the mock; lean HUD says none. Sev 2 -> **T-0819**.
2. **INPUTS lit, nothing drawn** (Edit HUD > Inputs > Show is off here; the 2 key toggles the word and nothing appears): the mock has the keyboard tiles with the pressed ones lit. Sev 2 -> **T-0820** (the run had no keys: teleports; the lit tiles with real keys were not checked).
3. Clock "00:09.170 / 00:17.131" (zero-padded, three decimals) vs mock "0:42.10 / 1:31.86". Sev 1.
4. The panel: ATTEMPTS line, delta chips, "CHECKPOINT 1" rows, no "Personal best" row under END (mock adds one). Sev 1.
5. The wireframe zone rings and the recorded figure are drawn large in chase view at the start; the mock has no wireframes. Sev 0-1 (Views zones NEXT ONLY, a setting).
6. Title keeps PRACTICE and the panel stays in a replay: as the mock's rp (title stays, panel stays). Matches; T-0810 (modes hide the HUD) is consistent with it. Sev 0.
Count 6 (2 at sev 2).

**rc CURSOR** (r2-modes-rc): right click turns the word CURSOR from grey to white, as the mock. Not checked: the clickable timeline / row hover (the OS cursor is not in the screenshot). Sev 0.

**rf FREE VIEW** (r2-modes-rf): V three times: FREE underlined; the key row gains W A S D FLY, Q E DOWN / UP, SHIFT FAST, as the mock. Matches (the status lines of rp.1 are there too).

**rn KEYS HIDDEN, ra ACTIONS ON:** not driven. rn needs the KEY HINTS tick on Settings > General (turn limit); ra: ACTIONS can be lit (3) but this recording has no actions (teleports), so the action list under the split and the line beside the clock could not be seen. Not reached.

### Not reached in this group (summary)
Timer 01-03, 05-11, 15-18 (above); modes rn, ra (content), the replay's input tiles with real keys, a kept-recording ring; the F4 website key (no uploaded run).

### Findings of round 1 now fixed or changed on this build (where passed)
- First-open box: the Practice page is drawn behind it (T-0812). Fixed in that part (box size and edge: box ~918 wide in this shot too: not re-measured).
- Views page row, PREVIEW, REPLAY page: present (T-0763 built).
- Practice page: LOCAL / ONLINE exists now; list empty with a picked spot; the editor form below is still the old raw layout (not re-audited here).
- Modes HUD hide (T-0810): replay keeps title and panel as its mock shows; freecam / zone editor not re-checked here.

### Findings filed this round
T-0819 (replay status lines, sev 2), T-0820 (INPUTS lit, nothing drawn, sev 2), T-0821 (Timing off: a timed spot gives no sign, sev 2), T-0822 (F7 with no spot picked is silent, sev 2). Sev 1 and below are in the lists above, not filed.
