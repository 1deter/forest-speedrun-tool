# The UI polish pass: every frame, one at a time

The v1 UI/UX design pass (decisions.md *The way back to v1*, step 4) as
the author set it on 2026-12-13: every UI frame of the **default
overlay** (the fullscreen menu and the HUD) is reviewed and polished one
at a time, to a high standard, before the next one starts. The search
mode and the panels mode are legacy designs (docs/legacy/). Tracker: T-0712.

The author's open design calls and everything cut to match the mocks,
for the review after 1.0: [`ui-review-list.md`](ui-review-list.md).

This file is the list of frames, what state each is in, and the order.
It is the one home for the order and each frame's status; the rules a
frame is judged by are `docs/ux.md`, the style is the fullscreen menu
(decisions.md *The fullscreen menu as built*, `docs/mocks/T-0622.html`).

## How one frame goes

1. **Look**: screenshots of the frame as it is today, every state
   (empty, full, long text, 1366x768 and 1080p), from the game tester.
2. **Critique**: `forest-ux` reviews the frame against `docs/ux.md`
   (in game on the PC, or from the shots and the code) and lists its
   findings; `forest-advisor` gives a second opinion where a real
   design choice comes up (rule 16).
3. **Review** with the author in a design thread, findings in hand:
   what stays, what goes, what changes. A mock (`docs/mocks/`) where
   the design changes; one clean design, no switches for rejected
   options. Wording is not asked.
4. **Build** it as a task (filed at this point, linked in the table):
   `forest-checker`, then `forest-tester` and `forest-ux` compare the
   game to the mock (ux.md *A mock and the game*).
5. **Mark it** here: status `done`, the mock, the task.

The bar for every frame (ux.md, memory of the author's reviews): each
fact once and short (check 23b); values readable at a glance (25, 30);
every action answers where it was clicked (11, 13); the fullscreen
menu's look - black, capitals for lists, no cards, square corners, flat
bars; nothing a runner does not need on the first view (1, 33).

Status words: `baseline` (okayed and built, the reference), `todo`,
`review` (with the author), `build`, `done`.

## The order

One system at a time, the run file's frames first (what every runner
sees), then the practice file's, then the site.

| # | System | Why here |
|---|---|---|
| 0 | The fullscreen menu frame and the run file's Runs tab | Already okayed and built: the reference for the rest, a short re-look only |
| 1 | The HUD in play | On screen the whole run; the author named it first ("too small today", I-0047) |
| 2 | Timer, splits and the results panel | The rest of what a runner reads during and after a run |
| 3 | Edit HUD | Sets up 1 and 2, so it follows their design (I-0031) |
| 4 | Settings | The largest run-file tab still in the old look |
| 5 | Inventory, 100%, Deaths, Updates | The run file's remaining tabs |
| 6 | Dialogs and notices | One-time questions, on-screen messages, the hold ring |
| 7 | The game's own screens | Pause entry, title line, option dropdowns: mostly built to okayed mocks |
| 8 | The practice file's tabs | Practice, Runs (practice), Map, Views |
| 9 | In-world modes | Zone editor, replay, freecam, paint: key lists and mouse-first controls |
| 10 | The site | Runner pages, then admin (T-0607) |

Out of the pass: the QA and Developer tabs, the type explorer and the
live session panel (Dev build only; the QA tab goes at the public
release, T-0241 / I-0055); the search and panels modes (legacy, docs/legacy/); the bot's messages (bot paused).

## The frames

"Old look" = the redesign released in v0.24.288 plus T-0593 slice 1
(the mock's palette, square corners, capital headers): cards, folds and
sentence text are still there. Files are under `src/` unless a path
says otherwise.

### 0. The fullscreen menu frame and the run file's Runs tab

| Frame | State | Tasks, mocks |
|---|---|---|
| 0.1 The frame: title row, tab row, BACK + ESC, footer line, scroll bars (`Modules/MainWindowModule.Menu`) | baseline. Built to the mock, reviewed in game at 1920x1080 and 1024x768 | T-0622, `docs/mocks/T-0622.html` rev 10 |
| 0.2 Runs: the category list (`Modules/RunsTabModule.Quick`) | baseline. Groups, RECORD / BY / PB / RUNS (MY BEST until T-0773), LAST PLAYED tag; T-0773: group headings are bands | T-0594, `docs/mocks/T-0594.html`; gamepad T-0700 |
| 0.3 Runs: the category page - crumb, name, RULES, PLAY, setup row, spawn map | baseline | T-0594, T-0605, `docs/mocks/T-0622-categories.html` |
| 0.4 Runs: the board and the picked run, Compare to, SRC rows | baseline; an empty board has its own mock | T-0545, T-0639 (`docs/mocks/T-0639.html`), `docs/mocks/empty-board.html`, `docs/mocks/T-0545-watch.html` (Watch: not built) |
| 0.5 Runs: the two switches on BACK's line, the Upload and Problem reports folds (`Modules/RunsTabModule`) | moved to Settings > GENERAL (built T-0748; the held-reports offer followed in T-0782: one notice, one SEND / DELETE row on GENERAL) | I-0065, I-0058 |

### 1. The HUD in play

| Frame | State | Tasks, mocks |
|---|---|---|
| 1.1 The title line, top left: FOREST OVERLAY + version (`Plugin.DrawTitleLine`) | Fixed look at the menu title's size since v0.24.465; not yet looked at beside the rest | T-0709, T-0602 |
| 1.2 The values column: Speed, Total speed, Velocity, Position, Passengers, Loads, Items, Logs, tracked items (Edit HUD > Values > +, 5.1), Spot, Practice messages, Update (`Data/HudLines`, `Core/HudBuilder`) | todo. Old look, small; text rough at low resolutions | T-0739, I-0047, T-0522, T-0293 (icons, after v1) |
| 1.3 The run values: Run timer, Delta, LRT, Next split, Last time (popped out of the splits panel) | todo, designed with 2.1 | T-0336 |
| 1.4 Always-on lines in the game's bottom-left messages: ON NOW flags, the practice marker, NOT VALID | build. Removed; PRACTICE in the title, NOT VALID in the code box | T-0739, T-0740, T-0601, T-0600, T-0438 |
| 1.5 The run code box | build. RUN n only while valid; NOT VALID and the newest reason under it (T-0740) | T-0600, T-0740 |
| 1.6 The input overlay: now one keyboard-shaped block of raw keys (T-0746); was key, mouse and wheel tiles (`Modules/InputOverlayModule`) | todo. Labels at three sizes, the long ones unreadable | I-0062, T-0302 |

**The author's direction for this system** (2026-12-13; decisions.md
*A lean HUD by default*; mock `docs/mocks/T-0712-hud.html`). Decided:
- By default the HUD is the title line; the rest of the screen is
  vanilla. No centre Speed, no status text under the title ("no timed
  segment selected"). More values are the runner's choice in Edit HUD.
- The orange lines in the game's bottom-left messages (1.4) go.
- With the practice file installed the title reads FOREST OVERLAY,
  the version, PRACTICE; practice shows no other warnings.
- The timer and splits show by themselves while a run is armed or
  running, drawn like the replay viewer's panel
  (`docs/mocks/T-0545-watch.html`).
- Why a run is not valid: a small third line inside the code box, the
  box no wider, for the rest of the run; every reason on the results
  panel. Where a category draws no code box, the NOT VALID lines are
  drawn alone.
- PLAY clicked with a cause already known (mods loaded) opens a
  warning box like RULES: BACK left, PLAY ANYWAY right. PLAY is never
  locked.
- A value a runner placed that has nothing to show yet is hidden until
  it has a value; a placed value's heading is optional.

Mock rev 3 is the design; built by T-0739 (the lean HUD) and T-0740
(the not-valid reason and the warning box). The timer and splits
panel's own look is system 2.

Measured on the 2026-12-13 shots (`tasks/notes/shots/2026-12-13-t0712-hud-*`
on branch claude/project-thread-rd5sbl): title capitals 14 px at 1080p
(10 px at 1366x768); the status text about 9 px (5-6 px), half of ux.md
check 25's 18 px. Critique by forest-ux and forest-advisor the same day.

### 2. Timer, splits and the results panel

| Frame | State | Tasks, mocks |
|---|---|---|
| 2.1 The splits panel: rows, timer, docked HUD rows (`Modules/RunTimerModule.Panel` / `.Body`) | built to mock rev 3c (T-0742), its in-game check next. Direction (author, 2026-12-13): the replay viewer's panel (`docs/mocks/T-0545-watch.html`); a transparent version is in `docs/mocks/T-0712-hud.html` rev 3a to compare; backdrop opacity, colours and columns are to be the runner's settings | T-0338, I-0054 |
| 2.2 After an abort or a finish: what stays on screen and when it clears | decided (stays until the next run starts; aborted: ABORTED in red, grey clock), built in T-0742 | I-0056, T-0742 |
| 2.3 The results panel after a finished run (`Modules/RunResultsModule`) | built to mock rev 3c (T-0742), its in-game check next | T-0526, I-0066, T-0742 |
| 2.4 The hold-to-restart ring at the screen centre (`Core/HoldRing`) | Built to an okayed mock; a re-look only | T-0516, `docs/mocks/T-0516.html` |
| 2.5 Run lines, ghost and checkpoint labels in the world (practice file) | todo, with 2.1's colours | T-0388, T-0400 |

**System 2 decided** (2026-12-13; mock `docs/mocks/T-0712-timer.html`
rev 3c, rev 2 critiqued by forest-ux; the runners' LiveSplit layouts the author
sent: `docs/mocks/T-0712/livesplit-*.png`). Decided by the author:
- The replay viewer's look; the lean default is the splits (time and
  delta against the comparison) and the clock. The category is the
  panel's title, VS PB under it (decided as VS YOUR PB; the words lost
  their your in T-0773).
- Customising follows LiveSplit with less to learn: each summary line
  (previous segment, sum of best, best possible time, attempts) is its
  own setting, as are the columns, the decimals, the backdrop's opacity
  and the colours. "People like to customize their timers."
- With the backdrop at zero the current split keeps a background.
- After an abort the panel stays until the next run starts.
- The results panel as in the mock: the category alone as its heading,
  no delta beside the time (the END row has it), best possible time and
  attempts under the splits, and a way to open the run on the website.

- An aborted panel is not dimmed: ABORTED in red and a grey, stopped
  clock.
- Two transparent layouts a runner picks: the panel with no backdrop
  (since 2026-12-22 the Backdrop slider at 0, not a layout, T-1073),
  and the compact right-aligned list (its own Backdrop slider, 0 until
  moved, T-1073; its band ends at the split's
  name; "a lot nicer than the transparent LiveSplit" for the outline).
- The results panel is customised like the timer: every column and line
  is its own setting, and it names what its deltas compare against
  (the author read SEGMENT TIME as cumulative and could not tell the
  comparison).
- The results panel's default is lean: split time and delta, best
  possible time and attempts; the rest are ticks. Its header (category,
  comparison) sits apart from the time and its tag. A key hides and
  shows it again ("I suppose that's okay").
- The live delta (I-0083, if it is built) sits in the current split's
  delta cell ("the most sensible place to put it"); a runner may place
  it freely as a HUD value instead.
- A runner chooses how many splits the timer shows at a time, so a long
  list does not grow it.
- The timer's columns can have headings: an option, off by default.
- The author's later answers are in decisions.md *The timer is lean by
  default* (splits shown, headings, arrows held to scroll, hide / show).

Left to the build (rule 5, wording and keys are not asked per change):
the default keys for VIEW ON THE WEBSITE and hide / show (the mock's
F3 / F4 were placeholders), and what the game
binds to the arrows. Build: T-0742 (built 2026-12-13): F3 hides / shows
and F4 opens the website, both free in the game's maps and ours; the game
binds no arrow key (docs/game-notes.md *The default bindings*), so Up /
Down scroll. The live delta is its own task, T-0745 (built 2026-12-13:
in the current split's delta cell, setting `LiveDelta`, and the HUD's
Delta value; docs/areas/plugin-concepts.md *The live delta*).

### 3. Edit HUD

| Frame | State | Tasks, mocks |
|---|---|---|
| 3.1 The mode itself: dragging values and panels, corner snaps, the key list (`Core/HudWidgets`) | build. The picked element in a dashed accent frame sized from any edge or corner, the others with no frame (mock rev 3b: no resize square); SAMPLE numbers when it has nothing to show | T-0743, `docs/mocks/T-0712-edithud.html` rev 1b; I-0031, T-0581, T-0586 |
| 3.2 The side list: Timer, Finish screen, Values, Inputs (`Core/HudWidgets.Pages`) | build. A narrow list at the left, to the right while the picked element is under it; at the mock's pitch at 1080p (T-0890: 400 wide at x 40, y 70, rows 40 / 34 px, foot pinned, T-0895), Values lists the mock's values only (I-0268 / T-0918 / T-0920: the dev lines and the values the mock does not list are cut, `HudLines.DevLinesListed` / `ValuesCutToMock`; the Timer page's 100% LINES block `HundredTimerLines.CutToMock`; the Inputs colour name; held review T-0919), the title's box is the mock's 29 px h1 line and the Values rows 16 px text, the Values tip sits over the rows above | T-0743, T-0890, T-0895, T-0918, T-0920 |
| 3.3 Profiles (`Core/HudWidgets.Profiles`) | build. The profile row opens in place into the other profiles; NEW / DUPLICATE / RENAME / RESET / DELETE apart under it as bare capitals (T-0774) | T-0743, T-0774 |
| 3.4 Panel options: splits options, results options, input tiles | build: the Timer and Finish screen pages, a value's page (T-0743); the Inputs page with raw keys is T-0746 (today's tiles editor until then) | T-0743, T-0746; I-0066, I-0062, T-0356 |

The author's direction for system 3 (2026-12-13, an idea to mock, not
decided): the settings of a HUD element live in Edit HUD. Picking an
element there (the timer, the results panel, a value) opens its options
at the left while the element itself is live where it is placed, so a
runner tunes it with instant feedback. Size and row count are set here
too, since the cursor is free.

Mock: `docs/mocks/T-0712-edithud.html` rev 1b (2026-12-13, critiqued by
forest-ux). **Accepted by the author as the design to build** (decisions.md
*Edit HUD is a list beside the live element*), to be tuned once he has
used it: a narrow list at the left (Timer, Finish screen, Values,
Inputs, each with its tick; the profile row; Done), the game not
darkened; a row opens that element's options, one flat page, one row per
option; an element with nothing to show is drawn with sample numbers and
says SAMPLE; a ticked value lands in the column (T-0018) and has its own
page (place, text before / after); what is under the timer's clock is
one list ordered by dragging; a layout hides the options it does not
use; the picked element sizes from any edge or corner of its dashed frame
(rev 3b). Build: T-0743 (after T-0742).

3.4, the input overlay's page (mock rev 3a). **Accepted by the author**
(2026-12-13: "I like this approach"; rev 2 critiqued by forest-ux, rev 3
by the author directly; in T-0743). His reference: the look and the
configurator of github.com/girlglock/input-overlay
(`docs/mocks/T-0712/input-ref-*.png`). Decided: the true inputs (keys),
not the game's action words ("a little bit difficult to process"), in
the replay viewer's style - one block shaped like the keyboard, faint
keys bright while held; the mouse buttons are square tiles the keys'
size, stacked (M1, M3, M2) flush against the keys, no dead space; ADD
KEY is one press and the key lands where it sits on a keyboard; the
block moves and sizes as one piece; rows for size, opacity, pressed
colour, action names inside the keys (off by default), mouse buttons,
only while pressed; a key picked on screen shows Remove; Default keys.
Dropped from the page, the author not objecting: lighting by game
action (T-0361, T-0409), per-tile placing, the mouse-movement box.
After v1 (I-0084): an OBS source; mouse movement.

### 4. Settings (`Modules/SettingsModule`, one page of folds)

| Frame | State | Tasks, mocks |
|---|---|---|
| 4.1 Keys, with the hold-to-restart numbers | built T-0748 | T-0262, T-0589 (remaps, on hold) |
| 4.2 Game controls (`Modules/GameControlsModule`) | its own page, old rows until T-0589 (KEY REMAPS) | T-0343 |
| 4.3 HUD: the HUD-wide options and the value list | gone from Settings (T-0748); what is left goes to T-0743 | T-0253 |
| 4.4 Theme | gone: no themes in 1.0 (T-0748) | T-0593 |
| 4.5 Network, the runner name | GENERAL, built T-0748; HOLD BACK MY RUNS (T-0292) is a row under MY RUNS while it is on, not in mock rev 5a, for forest-ux to look at; PERFORMANCE > USE 4 PROCESSOR CORES (T-0797, the runner's opt-in core limit, author 2026-12-17) under UPDATES, not in the mock either | |
| 4.6 Performance, Loads and savestates, Paint (practice file's folds) | pages (T-0748); contents: mock rev 3 with the author (rev 3, 2026-12-16, after forest-ux's first critique: GAME gains a PLAYER group with God mode, No blood, No stagger - they had no page once Deaths moved - and a WORLD group; logs are a tick and a number; the restore row reads *Killed enemies after a restore: RESPAWN / STAY DEAD*, what the setting does; the cap picker greys an item already in the list and the new row arrives with its number picked; PAINT names its three keys, counts dots, names the spot, draws CLEAR's box and the no-spot state) (`docs/mocks/T-0712-practice-settings.html`; author 2026-12-14: GAME and the item cap picker are fine, **no PERFORMANCE page in either tool** (decisions.md *No Performance page*), the diagnostics go to the Dev build, PAINT gets its eight colours - drawn in rev 2 with size, UNDO / CLEAR and a preview). Rev 1 text, PERFORMANCE now void: the practice file adds three Settings pages. GAME (fast building, logs in the inventory with its cap, enemies after a restore, item caps as a list with a typed item picker; the old Inventory tab's rows), PERFORMANCE (a master tick, the fixes by area with a count that turns yellow when one is off, the picked area's fixes at the right), PAINT (dot size, clear this spot / all, asking first). Proposed: the diagnostics (game profiler, frame test, allocation tracker, memory census) move to the Dev build's Developer tab | |

Mock: `docs/mocks/T-0712-settings.html` rev 5a (2026-12-13; rev 1a
critiqued by forest-ux, revs 2 to 5a are the author's reviews applied).
The folds become a row of pages under the tab row (KEYS, KEY REMAPS,
GENERAL; the practice file adds PERFORMANCE, LOADS, PAINT - not drawn,
4.6); no HUD page.

The author's review of rev 1b (2026-12-13), applied in rev 2:
- No extra word beside a key ("it's just a given bind"): no HOLD tag.
- He likes a reset per changed key, was unsure of its place: now a small
  mark in its own slot at the row's end. Still his to confirm.
- "Hold keys" was ambiguous: the group is HOLD TO RESTART OR ABORT, its
  two numbers a slider with a field, not buttons (buttons limit the
  runner and clutter), no unit mark.
- The open-a-tab keys are a subheading, OVERLAY TABS, not a row that
  opens.
- The free timer gets Undo split (start / stop is the pause). Built in
  T-0749 (author, 2026-12-13: build it): in untimed play SHOW / HIDE
  steps it (start, stop, hide); its keys are unbound.
- Game controls: a raw remap, key to key, never a key to a game action,
  and a key has one target (Q cannot act as E and R). This is T-0589;
  the page is KEY REMAPS. The add step is drawn two ways (in the row;
  a small box) for him to pick; not gold with yellow text.
- The runner name comes from the speedrun.com sign-in; typed only when
  not signed in; runs hang on the runner's id so a rename follows.
- He likes the square ticks.
- **Runs merge into practice in the practice file** (his direction, "not
  sure exactly how it will work yet"): a run spot loads as the official
  run would (same spawn), still with checkpoints and zones free; no
  proper distinction between practice and runs there, so restarting a
  run is restarting the spot, and the settings shrink. The mock shows
  only the keys as one group. The merge itself is not designed.

His second review (2026-12-13), applied in rev 3 - "try and reduce the
amount of text on the screen and convey it through the design":
- A row waiting for a key turns yellow; no box, no "press a key"; Esc
  leaves. Two rows that clash turn red, no tag. He likes the reset
  arrows.
- A remap is removed with an x and added with a +; "acts as" is an
  arrow; the add step is the in-place row.
- No box nested in a row: the name, the hold numbers, SIGN IN and OPEN
  are plain text at the right that is clicked (the name fills from the
  right as it is typed).

His third review (2026-12-13), applied in rev 4:
- Search stays (a runner who cannot find a feature searches for it).
- Everything that sends something online is in one place, GENERAL: the
  Runs tab's send switches, problem reports and what else was there move
  here (frame 0.5), beside the update checks, "so it's clear".
- A new install is walked through those options once, in one box, a
  tick for each, all off by default ("disabled by default is best
  practice"; he named GDPR and is unsure how the data side works).
  Checked in the code: SendRuns, SendRunAttempts, SendProblems and
  PostPbsToDiscord already default to off and are asked once (T-0457),
  as two yes / no questions; CheckAtStartup and RefreshAutomatically
  default to on and only fetch. The tool collects no usage data.
- KEY REMAPS: no heading (implicit); the + is a row with a line under
  it; every input can be remapped (keys, mouse buttons, the wheel).
- More feedback on other frames to come.

His fourth review (2026-12-13), applied in rev 5, which he will give a
final look ("then we'll consider it done"):
- One switch for runs and attempts (I-0065 decided: option a; two
  "just makes things more complicated, but no real benefit").
- A key to show / hide the timer, acting on the timer of the context:
  with a spot or run loaded, the automatic timer; otherwise the free
  timer. One key, not two.
- Delete my runs: a box asks, and a phrase is typed before the button
  works (grey until then). Wording left to us (rule 5). Open, not ours
  to settle: what deleting a run on the site means for a run already
  verified on speedrun.com (his thought: fine once verified, while the
  video stands) - a question for the moderators.
- "Check online at startup" is ambiguous: it reads "Check for updates at
  startup".
- The first-start box offers three ticks - my runs, problem reports,
  the update check - once, and one short line on where the rest is.
- Keys rebinding, key remaps, adding a remap, not signed in, with the
  practice file: no further comments.

**Accepted** (author, 2026-12-13, after rev 5: "I think it's mostly
done"; touches later from runners' feedback). Rev 5a adds what he asked
last: a box names its keys, ESC beside BACK and ENTER beside its action.
Build: T-0748. Left as drawn, not objected to: the update check ticked
in the first-start box (it is on today and only fetches). Usage data: he
wants it (I-0002 and its follow-up idea); not collected yet, so no tick.

What the HUD fold holds that neither this mock nor the Edit HUD mock
places yet (for T-0743 to place, or the author to drop): Sizes follow
the screen; trend colours with their hex field and presets; the "always
shown" locked lines; the notes on why a ticked value is blank; the
"Game input: ..." status line (show only when abnormal).

Decided (author, 2026-12-13): themes are dropped for now and revisited
after 1.0, once the UI work is done; no theme row, the plain look only
(I-0117).

### 5. The run file's other tabs

| Frame | State | Tasks, mocks |
|---|---|---|
| 5.1 Inventory (`Modules/InventoryModule`) | **Built in T-0752 stage 3: the run file has no Inventory tab; tracked items are Edit HUD values (`Data/ItemSearch`, `Data/ItemValues`, `Core/HudWidgets.Items`); the practice file keeps a tools-only tab (`InventoryToolsModule`).** Mock rev 3 with the author (`docs/mocks/T-0712-lists.html`). **The tab goes** (author, 2026-12-13: it only existed to put an item's count on the HUD; the game's inventory shows what is held). An item is a value in Edit HUD: VALUES has a + row, typing finds any item held or not, it shows 0 at none, with a *Hide at 0* tick per item | I-0033 |
| 5.2 100% (`Modules/CollectiblesModule`) | **Built in T-0752: stage 1 the tab, list and end check (`Data/HundredLayout`, blocks in `collectibles/100-percent.txt`); stage 2 the held-key list (Settings, Keys row `Show what is missing (hold)`, no key until set; `HundredLayout.BuildPeek`: a group nothing is found in is one line, opens at its first find, complete ones and blocks gone, no empty column), the pick-up notice (`Data/PickupNotice`, `PickupGate`: quiet 5 s after a load or restore), the rolling number (`Data/RollingNumber`, `Core/RollDraw`) and the 100% lines under the clock (`Data/HundredTimerLines`; the Edit HUD Timer 100% LINES chooser is cut to the mock since T-0920, the saved lines still draw; the old HUD totals became the total line). One notice, the name changes, no stacking.** Mock rev 6 with the author (same file); adds a NATURE GUIDE block (the game's pages: plant life, animals). The nature guide and the passenger manifest are both required and counted (decisions.md *100% is speedrun.com's category rules*); PASSENGERS is a block of its own, a grid of the 43 seats. Layout (author, 2026-12-13, rev 10): one block per column, in the same place in ALL, MISSING and the held-key list (a block too tall for the screen takes two columns; Passengers and To Do List share the last), so a runner looks in the same spot every time. **Accepted for this iteration** (author: "I think this is really good"). For the build: the 100% end check must add the nature guide and the passenger manifest. Rev 6 also: three pick-up notice variants (total before / after; own group before / after; a +1 line under the clock) (author, 2026-12-13: keep a brief notice on screen, not only the line under the clock; several in a row stack, newest at the bottom, each fading after about 3 s, four lines at most), the held-key list's rule (author, 2026-12-13): a group nothing was found in is one line (name, number), it opens into its missing items at its first find, and is gone when complete; the panel is as wide as its lines need; the pick-up notice (author, 2026-12-13, rev 8): one line, the item's name, a green +N that counts up while pick-ups follow each other, and the total rolling to its new number like a counter (old digit down, new from above; several in a row roll through); no arrow, no `/ total`; headings in every list are higher contrast than items (block heading larger with a white rule, group heading a white band), missing items grey in every view, item search by letters in order with the matched letters yellow, *Text after* on an item and lines under the clock for any block or group (ticked in Edit HUD, Timer; a finished one green); tab order RUNS, DEATHS, 100%, SETTINGS, UPDATES (author, 2026-12-13: by usefulness, configuration at the right): exactly the ruling's list plus the To Do List (no nature guide or passenger manifest sections; decisions.md *100% lives by the community ruling*), on one screen in the ruling's four blocks (UNIQUES, STORY ITEMS, INVENTORY STORY ITEMS, TO DO LIST) with smaller groups inside and counts on both; found solid, missing grey (author, rev 4: a collection list), ALL / MISSING; the passengers (43 seats) are the To Do List's task with their own count and a seat grid; a combined thing is one group with its count (the Flintlock Pistol with its 8 parts is 9); in a run a held key (a Keys row) shows what is missing at the left, cursor never unlocked, and a pick-up shows its name and the new total; the total is a line under the clock (Edit HUD). Forest-ux review of rev 2 (2026-12-13) applied. For the build: keep a state line when the to-do list was not read, scroll for custom `.txt` groups, same group order in menu and peek | I-0033 |
| 5.3 Deaths (`DeathReloadModule`) | mock rev 3 with the author (`docs/mocks/T-0712-deaths.html`). **The tab goes; Deaths is a page of Settings** (author, 2026-12-13: Settings is where you set how the game behaves; pages KEYS, KEY REMAPS, DEATHS, GENERAL, with the practice pages between DEATHS and GENERAL; tabs are RUNS, 100%, SETTINGS, UPDATES). **Accepted, rev 5** (author, 2026-12-14): settings rows with the answer at the right - run file *On death: game's own / restart* and *Cave capture: keep / skip*; practice file *On death: game's own / reload save / restart spot / revive at spot*, *Cave capture*, *Boss fight: keep / reload*, *Reload: in place / with a load*; a row that does not apply to the picked answer greys out; no rule above the first row. Built T-0759 (its in-game check next): the practice toggles (no blood, no stagger, god mode) sit under a PRACTICE heading on DEATHS until the GAME page (4.6) is built; QuickLoadSkipMenu stays config-only. History - rev 4 (author found rev 3 confusing): no category lock on it (author: a client choice, it changes nothing a category rules on, so a category cannot set or forbid it - the `reload` lock / force goes), no NEXT DEATH / LAST DEATH lines; two simpler takes per file drawn for him to pick (A: one pick of plain rows; B: settings rows with the answer at the right). Superseded rev 3: Run file: a tick *Restart the attempt* and under it *Skip the cave capture* (the first death; the author found *first death* unclear for runners). Practice file, as rev 2: one question, ON DEATH, answered by picking a row (run file: the game's own death / restart the attempt, with *First death too*; practice file adds reload the save with its options, restart the spot, revive at the spot); NEXT DEATH is one line saying what happens now, with a grey reason only when it is not what the picked row says (first death, a category's rule, no spot, permadeath, multiplayer, no slot, boss fight, no start state); LAST DEATH one grey line (what it did, or the error); Hooks to the Developer tab; a category that sets or forbids it greys the other row. Forest-ux review 2026-12-13 applied. Open for the hands-on: text sizes under 18 px | T-0597 |
| 5.4 Updates (`UpdateModule`) | **Built in T-0760 (v0.24.470).** Mock rev 5 with the author (2026-12-14: "I like the design"; the one action sits on the version line, at its right (author, 2026-12-14: its own line looked awkward), a reason goes under that line in grey; the Tool row sits close under it between two rules, a vertical rule parts the two sides, a long changelog scrolls a whole row per wheel step with the 8 px flat bar (T-0775), *Your run ends* only while a run or timer is going). **Accepted, rev 4** (author, 2026-12-14): the check is an action like the others, a key cap and *CHECK FOR UPDATES* in white; the title's yellow PRACTICE is the size of FOREST OVERLAY. Build: T-0760 (`docs/mocks/T-0712-updates.html`): left, the version as the headline with one grey state tag (UP TO DATE, AVAILABLE, DOWNLOADING, DOWNLOADED, WAITING, NOT CHECKED; NOT INSTALLED in red with its reason) and the one action in yellow (ENTER UPDATE / RESTART TO INSTALL / TRY AGAIN; CHECK as text), then a *Tool: run / practice* row; right, what the update brings or what the installed version changed, lines with a grey New / Changed / Fixed tag; switching the tool asks once in a box (ESC BACK, ENTER RESTART; *Your run ends* in red in a run). Forest-ux review 2026-12-14 applied. For the build: every checker and switch state keeps a place (publishing retry, hash mismatch, installer missing = the by-hand steps where the action is, practice file needs a download or did not load = the PRACTICE answer dim with its reason, switch errors), long notes scroll, no notes = nothing drawn | I-0050 |

### 6. Dialogs and notices

| Frame | State | Tasks, mocks |
|---|---|---|
| 6.1 The one-time send question and the problem-report question (`Modules/RunUploadModule`, `Modules/ProblemReportModule`) | todo. The send question is a compact dialog in the menu's style | T-0498, T-0457, T-0549, I-0065 |
| 6.2 On-screen notices (`Core/Notice`) | **accepted** (author, 2026-12-14: "the design is really good"; they must stay longer, more so with more text: decisions.md *A notice stays long enough to read*); build task T-0761; mock rev 2 (`docs/mocks/T-0712-notices.html`): one line at the top centre on a dark strip, up to three parts in a fixed order: what happened in white capitals, the reason or what to do in grey, a key cap + word when a key goes straight there. A wide left edge says the kind: none = it happened, red = it did not (and the words say NOT), yellow = something waits. No running-out bar, it fades; up to three stack, newest lowest; the same notice again replaces itself; a plain one leaves first when a fourth arrives. A click in a menu answers beside the control, never with a notice (copy link, a category click in a run). For the build (forest-ux, 2026-12-14): a reason table for every *Run not started* cause that keeps what to do; the cap shows the bound key and F2 opens on the named tab while the notice shows; a max width with a wrap for dynamic text (the game's own failure text stays); the pinned hold-to-restart line keeps a slot; a plain sentence stays allowed for texts with no short form (live code, Dev build lines); practice-file notices are rewritten with system 8; check the title screen and a HUD panel placed top centre in game | T-0513 |
| 6.3 The update notice and the practice-file version notice | in the 6.2 mock: *V0.24.470 AVAILABLE [F2] UPDATES* and *PRACTICE FILE DOWNLOADED, restart the game to use it* (yellow, no cap: a restart is not a key) | |
| 6.4 Run start errors | in the 6.2 mock: red *RUN NOT STARTED* + the cause or the next step in grey | T-0543 |
| 6.5 Send a finished run to speedrun.com: the finish panel's key, the send box, the picked run's states on the Runs tab, Settings > GENERAL's SPEEDRUN.COM band | **accepted** (author, 2026-12-19; forest-ux's critique applied in rev 1a; decisions.md *The send's design*); built (T-1010, its PR), the finish key F8 (the mock's F6 is the practice file's Save spot), its in-game match by the PC tester | T-1010, `docs/mocks/T-1010.html` rev 2 |
| 6.6 After a send: EDIT on a waiting run (Runs tab), the sent box with DEL and SEND AGAIN, the verified / rejected notices | **accepted for now** (author, 2026-12-23: "seem fine too - i'll work deeper through everything again later once it's built"); in-game match by the PC tester; the mock's moderator part (T-1035) waits for the speedrun.com admin | T-1033, T-1037, T-1034, `docs/mocks/T-1033.html` rev 2 |

### 7. The game's own screens

| Frame | State | Tasks, mocks |
|---|---|---|
| 7.1 The pause menu's OVERLAY entry (`Game/PauseMenuEntry`) | Built, reviewed in game | T-0482 |
| 7.2 The title screen: the version line beside BUILD ID; F2 opens the menu (an entry in the title list: later) | Built | T-0604 |
| 7.3 The game's Options rows as dropdowns, borderless windowed (`Game/OptionMenus`) | Rebuilt to rev 6 (boxless, the one list form, the title top left); the slider rows too (T-0996, without the yellow fill since T-0789) | T-0588, T-0780 (`docs/mocks/T-0588.html` rev 6), T-0698 (question), T-0700 (gamepad), T-0587 |
| 7.4 Our dropdown with a filter line (`Core/Dropdown`) | Built to the mock; the chevron is a texture | T-0512, `docs/mocks/T-0512.html` |

### 8. The practice file's tabs

| Frame | State | Tasks, mocks |
|---|---|---|
| 8.1 Practice: the spot list, the start strip (`Modules/PracticeModule`) | **accepted** (author, 2026-12-14: "This is good"; the Compare to list is searchable for spots with many runners), mock rev 9, build task T-0762, covers 8.1-8.4. Rev 8 (functionality agreed 2026-12-14; rev 8: TIMED as the frame's heading, dots near the edge, # and runner grouped left on the online board; the kept features drawn: Compare to, Auto-restart, Checkpoint states and restart from a checkpoint, CLEAR TIMES; tables by the column spacing rule); critiqued by forest-ux at rev 5 (2026-12-14). Rev 5-6: the frame rule runs up to the rule under the name and ALL / KEPT sits at the pages' level, day bands reach left of the rows, a full run has no tag and keeps DUPLICATE / DELETE, *Find or create* and no F6 on the menu line, the right frame's row is *Clock: starts on first input*, DELTA is against the best before the attempt, a picked attempt is a band not a recolour, DELETE asks first. **Open with the author, from the critique - today's features with no place yet:** auto-restart when a run finishes, checkpoint states (capture at checkpoints, resume from one), the compare-to choice (best / last / average / best segments, another runner, LiveSplit), clear times / delete an attempt, upload of runs, recording on / off, run lines and replay views. **For the build:** one focus model for ENTER / P / arrows / TAB / typing and the ESC ladder; every bottom-line action is a button too and shows the bound key; ONLINE's loading / offline / empty / already-downloaded states and download feedback; what the LOCAL and ONLINE list times are (own best vs top time; a full run's practice best is never official); editable fields must look editable; long names; 1366 and 4:3; migration of spots with a place, a start zone, Full load or Keep loaded; a shared spot's delete rule; row heights against the other mocks. Rev 4 (2026-12-14: rules between spots, DELTA heading, even columns, ALL / KEPT over the attempts with pinned first, checkpoints moved with the arrow keys or a drag, ITEM and EVENT checkpoints picked from a typed list, *Replace the start?*, F6 hidden while ENTER makes the spot, TAB completes a group; decisions.md *The practice tool, decided so far*; new screens: a picked attempt, many attempts, many spots, a full run's EDIT, adding a checkpoint, replacing the start, a new spot by typing and its group). Rev 2 notes: (2026-12-14 feedback applied: one F6 prompt on the empty screen; MINE / ONLINE over the list for the shared spots and their top times; sharing is one tick, file export / import dropped as left-over; one Start = a saved state, no separate place, and proposed: no start zone, the clock starts on the first input, GO merges into RESTART; indented rules under Timed; DUPLICATE / DELETE with the action at the top right; two equal frames with a rule between; attempts scroll, a mark on those whose recording is kept; pages TIMES / EDIT only. Rev 1 text follows) (`docs/mocks/T-0712-practice.html`, covers 8.1-8.4; not yet critiqued by forest-ux, the direction first): one PRACTICE tab, spots by group at the left with each timed spot's best, a category's full run as a spot on top (runs merge into practice), the picked spot at the right with GO / RESTART and its pages TIMES / EDIT / RECORDINGS / SHARE; the practice Runs tab goes; tabs PRACTICE, MAP, VIEWS, 100%, SETTINGS, UPDATES. Was: old look; Go buttons | T-0511, T-0510, T-0593 |
| 8.2 Practice: the spot editor - a timed segment's zones, Run row, Save game here | todo | T-0519, T-0469 |
| 8.3 Practice: Share (`Modules/CommunityModule`) | todo. Two buttons that do nothing without saying why | I-0063, I-0064 |
| 8.4 Runs (practice): attempts, checkpoints, sources, run options, graph, recordings, replay (`Modules/PracticeRunModule`) | todo. Seven folds; a "Run mode: off" line that says nothing | I-0049, T-0583, T-0388 |
| 8.5 Map (`Modules/MapModule`) | **dropped from the pass** (author, 2026-12-14: "kind of redundant, especially given the practice menu ... maybe later"); the MAP tab leaves the practice file's tab row for 1.0. A rev 2 mock of it is in git history (`docs/mocks/T-0712-views.html` at 6debd3af) | T-0255 |
| 8.6 Views (`Modules/DebugViewModule`) | **accepted** (author, 2026-12-14: "the concept is good for now", the preview is a sample scene with the drawing code; isolating single shapes is an inbox idea for later), build task T-0763, mock rev 4 (`docs/mocks/T-0712-views.html`; author, 2026-12-14: every page gets a live PREVIEW frame, as Edit HUD shows its changes live - a sample scene drawn with the real drawing code that follows each change at once; the ghost FIGURE is to be the player's model one to one; the replay cameras stay as options). Three pages. WORLD (freecam with its bound key and state, colliders, triggers, wireframe, behind scenery, draw distance, skip bigger than, the largest drawn with HIDE and the hidden names). RUN LINES, moved from the practice Runs tab (a master tick, width, opacity, behind scenery; this run: live line, keep after finish / fail; compared run: colour with the speed gradient, next seconds only, ghost, checkpoints and what a label shows; more lines: best, last, best segments, a runner). REPLAY (camera, ghost look, opacity, buildings, events). For the build: the trajectory preview stays a Dev build view; checkpoint label stats and items need a filtered list; say why nothing is drawn (hidden count, over budget); dependent rows grey when their switch is off | |
| 8.7 Inventory's practice rows (logs, item caps, fast build), Settings' practice folds (4.6) | in the 4.6 mock (the GAME page) | |
| 8.8 First open: a bare-bones default and a pick of features | mock rev 1 with the author (`docs/mocks/T-0712-first-open.html`, 2026-12-16), a proposal on the author's 2026-11-30 answers: one box in the form of the run tool's first-start box; Spots always, then a tick each for Timing, Views, Paint, Game changes, Online, all off; A takes everything; a feature that is off has no tab, page, keys or HUD piece; the same ticks as a FEATURES group on Settings > GENERAL; the title screen says to load a game. Proposed, not decided: the pick takes the place of a Basic / Advanced switch | T-0510, T-0309, I-0002 |

### 9. In-world modes

| Frame | State | Tasks, mocks |
|---|---|---|
| 9.1 The zone editor (`Modules/ZoneEditorModule`) | Built to the mock in T-0783 (frames z0, z2, zD, zn: scroll turns (R / Shift + R the keyboard turn, T-0523), right click undoes, Backspace removes, zone switch idea D; not yet checked in game); before it: the zone switch box, Tab / Shift + Tab and the blockless legend and replay bar built (T-0778), every key bindable (T-0776). Mock rev 1 with the author for all of system 9 (`docs/mocks/T-0712-modes.html`, 2026-12-16): one form for a mode that takes the view - the mode and its subject top centre in the notice strip's form, the keys bottom right (cap + word, mouse first), ESC and the word that leaves bottom left, a label at the crosshair for what the next click does; a refusal is a red-edge notice | T-0523 |
| 9.2 The replay bar and replay camera (`Modules/PracticeRunModule.ReplayBar`) | in the 9.1 mock: timeline with checkpoint marks, time, speed, the view names; keys above the bar; the free view adds its fly keys. Built in T-0783 (rp, ra, rc, rf, rn; not yet checked in game) | T-0524, I-0011 |
| 9.3 Freecam, the collision and debug views | in the 9.1 mock (freecam), built in T-0783; the views themselves are VIEWS (8.6) | |
| 9.4 Paint (`Modules/PaintModule`) | in the 9.1 mock: not a mode, the crosshair takes the paint colour while the key is held; a refused action is a notice (built in T-0783: the dot, PAINT FULL). Was: a refusal that vanished, a click with no result | T-0513 |

### 10. The site (forest.deter.cloud)

After the plugin (decisions.md *The tool first*). Pages: the map and
spot list (`index.html`, `app.js`, `map.js`), the 3D world, a category's
board (`category.js`), the attempt page (`attempt.js`), compare
(`compare.js`), admin (`admin.js`).

| Frame | State | Tasks, mocks |
|---|---|---|
| 10.0 The whole site: audit, then a mock per page (author, 2026-12-19) | audit done (`tasks/notes/site-ui-audit-2026-12-19.md`); the frame, RUNS and the board accepted (author, 2026-12-19); PRACTICE and the spot page drawn | T-0961, `docs/mocks/T-0961-site.html` |
| 10.1 Category board | Built to the same mock as the game's board | T-0639, T-0223 |
| 10.2 Attempt page and its replay | todo; the replay shows too many values | I-0012, T-0436, T-0479 |
| 10.3 Map and spot list | todo; a Community spots group nothing fills | I-0029, T-0061, T-0082 |
| 10.4 Compare | todo | T-0037 |
| 10.5 Admin: categories set by configuration | todo, held `ui design pass` | T-0607, T-0484 |

## Tasks waiting for their frame

Held `ui design pass` (`tasks.py list --held "ui design pass"`): T-0510
(8.8), T-0511 (8.1), T-0513 (6.2, 9.4), T-0524 (9.2), T-0593 (every tab
body: slice 1 shipped, the rest is this pass), T-0309 (8.8), T-0607
(10.5). T-0548 waits for the run flow and this pass. A frame gets its
own task when its review starts, not before (the open-work limit,
workflow.md *The inbox*); an inbox item named above is promoted or
dropped at its frame.

## Log

- 2026-12-13 - written (T-0712). Nothing reviewed yet; next: 0, a short
  re-look, then 1.1.
- 2026-12-13 - system 1 in review: the author's direction recorded
  above its table, options put to him.
- 2026-12-13 - system 1: practice title, default without Speed, timer
  by itself decided; mock rev 1 for the not-valid reason.
- 2026-12-13 - system 1: mock rev 2 - the reason as a third line in
  the code box and the warning box on PLAY decided; empty values open.
- 2026-12-13 - system 1: mock rev 3, design decided; build tasks filed.
- 2026-12-13 - system 2 in review: timer mock rev 1b put to the author;
  rev 2 after his answers and the LiveSplit layouts.

## The double take (author, 2026-12-14; forest-ux x2, 2026-12-16)

Two forest-ux reads of every mock against the source, for a lost feature or a bad choice. Fixed at once: the practice Settings mock (rev 3, row 4.6) and the MAP tab that the practice mock still drew. The rest, by who settles it.

**For the author (a feature that exists today and has no place and no decision):**

- Run tool: Hold back (T-0292) has no row on GENERAL or the first-start box; the held problem reports offer (send / delete / keep); the timer's extra columns and lines (LRT, segment delta, possible time save, current pace, personal best line); the HUD title line has no tick of its own.
- Practice tool: free recordings (record anything, no spot; the rec key and its list); the zone display ALL / NEXT ONLY / OFF (a home on Views > WORLD is proposed); a spot's Cave row is dropped: saving the start reads the cave the player stands in (`PracticeModule` sets `s.Cave = Ctx.Bridge.CurrentCaveId()` on capture, looked up 2026-12-16), so SAVE HERE covers it; the speed graph; a spot's Notes; the replay bar's values chooser; the typed filter of Views > WORLD (show only, layer, path); sphere and polygon zones (the world editor builds boxes only).
- 100% at 4:3 or with a long custom list: one block per column cannot row-snap downwards. Scroll per block, or one page that moves sideways.

**For the build and the closing pass (no decision needed):**

- A notice and the run code box share the top centre in a run: the notice strip sits under the box (T-0761; drawn, notices mock screen IN A RUN, 2026-12-16).
- "your" / "mine" predates its rule in the older mocks (VS YOUR PB, MY BEST, MY RUNS, Delete my runs, "Your run ends", the YOU row): swept out of the T-0712 mocks 2026-12-16 (VS PB, Runs, Personal bests, "Delete the runs from the website?" with the phrase *delete runs*, "The run ends"); the Runs tab's shipped words were MY BEST, MY AVERAGE, MY RUNS and YOU until T-0773, which made them PB, Best / Last / Average / Best segments (VS BEST), the runner's name (OWN RUNS without one) and the runner's name on the own board row (LOCAL without one).
- One confirm box for every removal (DELETE, CLEAR TIMES, paint CLEAR, off the site, reset keys, held reports), saying what goes; its shade covers the bottom line too.
- States still to draw: upload and sign-in (queue, refused, offline, bad token, after DELETE), 100% not loaded / no save, RESTART with no start or a busy restore, no game loaded on PRACTICE, "On the site" with its reason when it cannot be ticked, F4 view-on-website outcomes, the timer armed.
- Edit HUD > Values lists the real values (HudLines: next split, last time and the mock's own; total speed, velocity, passengers, loads, items carried, logs, current spot, practice messages and load-removed time are cut to the mock, T-0920, `HudLines.ValuesCutToMock`), one name for the live delta, and no invented ones.
- One comparison name and a VS line for every comparison; one column order for delta and time; one action style, one choose-one control, one picker, one numeric input, one key cap size, one case and row height per page kind; best-segment gold apart from the accent yellow; a greyed (unavailable) row apart from an unpicked answer.
- Rows the mocks show that act on nothing today: KEYS > TIMER (the free timer is not registered) and Search.
- Stale mocks refreshed 2026-12-16: the tab rows (run tool RUNS, 100%, SETTINGS, UPDATES; practice tool PRACTICE, VIEWS, 100%, SETTINGS, UPDATES) and the Settings pages (no PERFORMANCE or LOADS) in the hud, settings and deaths mocks; the held-reports notice points at SETTINGS.
- Scrolling: no frame yet draws the Runs bar (8 px, track .06, thumb .40) against its real viewport. Bands and headings must be a whole number of rows or the snap lands mid-band; a band's 10 px left reach must sit inside the clip; columns need fixed x under a sticky heading row; a row draws only its top line; the picked row stays in view when a picker opens; KEY REMAPS and + Checkpoint keep their add row in view; the held-key list cannot scroll (no cursor) and needs "+N more"; the YOU row rule of the Runs tab on the ONLINE board.
- Rows 8.8 and 9 must cover: PRACTICE at the title screen (no game loaded), which features start on, a timed spot within two clicks; and for each in-world mode its entry and refusal, its key list bottom right, its status line, and that leaving puts everything back.
- Dropped with the practice redesign, recorded here: spawn coordinates with Here / Go (SAVE HERE and RESTART), the AUTOSPLIT list (LiveSplit cut), Upload saved runs, Open folder, Quick / Full load and Keep loaded (open), the run category's forced / locked cap rows (no official run with the practice file).

## The closing review, first read (2026-12-16; forest-advisor as fresh eyes + the pass's own read)

Proposals for the author, none decided. The report he reviews is the project's doc *UI pass: closing review*.

- **One system for the menu** (the newest pages are the reference: practice Settings, Views): sentence-case labels with capitals for values and actions; white 22 px headings; 44 px rows (36 px in lists: spots, keys, 100%); the tick at the row's right end; a choose-one as underlined words up to four, a typed pick list beyond; a number as a hairline slider with a boxed number; an action as bare capitals at the row's end, key cap + word on the bottom line; a key cap holds the key only; sub-tabs at y 176, body at y 250; 640 px columns. Type scale 12 / 15 / 19 / 22-24 / 40 / 56; one yellow (227,195,0), one green (60,200,90), one red (235,80,60), three neutrals (white, 201, 125).
- **What breaks it most:** the Settings mock (capitals, small grey headings, 38 px rows, boxed buttons, yellow-fill slider) - alternative drawn, since made the Settings mock itself (`docs/mocks/T-0712-settings.html`); Edit HUD's filled chips and filled DONE; Views > REPLAY's Camera dropdown (the replay bar draws the same four as words); CANCEL at the bottom right in pickers while BACK sits at the left.
- **HUD:** the timer panel's light backdrop loses the splits over sky; the run's state has three homes (under the code, under the category, at the time) - one slot under the category; two finish panels (hud RUN OVER, timer) - one; best-time gold is a second yellow, keep it on purpose for "best" only.
- **In-world modes:** the key list as one bottom-left row (modes mock rev 2), so the game's own HUD stays clear.
- **100% lists:** the missing list is the dimmest page though it is the one read mid-run - missing items white there.
- **Side by side for the author** (he asked for current beside alternative before deciding, 2026-12-16): `docs/mocks/T-0712-compare.html`. His first note on the Settings alternative: white headings get lost among white labels, so the page shows three heading forms (white, grey capitals, band).
- **Decided by the author, 2026-12-16, from the side-by-side page** (`docs/mocks/T-0712-compare.html`): a heading on every menu page is a **band** (white capitals on #262626, as the Practice groups), full width, with no rule between the band and its first row; a heading that has a tick carries the tick in the band (Views LINES, ITEM CAPS), which also ends the odd spacing he saw there; Settings KEYS / KEY REMAPS / GENERAL take the alternative (sentence case, 640 px columns, bare-capital actions) - now the Settings mock itself; the timer panel's backdrop is 86% by default (the slider still tunes it); one finish panel, the timer mock's - the HUD mock's RUN OVER box is gone; missing items are white on the MISSING view and the held-key list; in-world modes keep their keys as one bottom row; a mode's top strip names only what nothing else shows (replay: runner and spot, no time; zone editor: the zone, then the spot).
- **Shown to him, open:** the not valid reasons inside the finish panel under a red NOT VALID (his thought was a key for a quick report; drawn inline so it cannot be missed - timer mock screen FINISHED: NOT VALID); the replay key row above or under the bar (modes mock, both drawn); Edit HUD's chips as underlined words and DONE as ESC + DONE; Views REPLAY's camera as words.
- **Round 3 (author, 2026-12-16), applied to the mocks:** the small fixes are agreed (ESC always bottom left, CANCEL taking BACK's place in a picker; a key cap holds only the key; equal row heights in Practice EDIT); Edit HUD takes the menu's language - a choice as underlined words, ESC at the left as DONE at the root and BACK inside a nested page, the profile at the right; Views REPLAY's camera is four words; the replay key row stays **above** the bar (the bar fits the bottom edge better); zone editor keys all white, BACKSPACE removes a zone (a key of its own: undo takes back a click, remove deletes a finished zone); the preview box is as wide as its band; the Settings left column's bands were clipped by the page edge (fixed).
- **Round 3, shown and open:** a heading's tick switched off greys what it governs in place (proposed over hiding: the layout does not jump) - Views screen RUN LINES: OFF; the finish panel's not valid reasons with rules between them, and past three reasons "4 MORE" with F4 for the full report (timer screens FINISHED: NOT VALID, NOT VALID: MANY REASONS); a warmer best-time gold. Withdrawn: "the run state in one place" - NOT VALID belongs in the code box (always on screen in a run), ABORTED in the timer panel (the code box is gone by then).
- **Round 4 (author, 2026-12-16), applied to the mocks:** a heading's tick off greys what it governs in place; the finish panel keeps "4 MORE" without a second F4 (the panel's own F4 VIEW ON THE WEBSITE covers it) and gets a SPLIT heading over the split names; the best-time gold stays as it is; **no run number in the code box or the timer panel header** (the attempts count on the finish panel is the one count; NOT VALID and its reason still sit under the code); Edit HUD's ESC cap and its word share one centre line; the Deaths page takes the shared 44 px rows, 20 px text and 640 px column (it has no headings, so no bands).
- **Open after round 4:** the zone editor's keys are fixed in code (`ZoneEditorModule` reads eight keys directly, none in the key map), so they cannot be rebound today - the author asked for this to be addressed or decided; proposed: put them in SETTINGS KEYS under their own heading in the practice tool, the editor's key row reading the bound keys.
- **Round 5 (author, 2026-12-16):** agreed - round 4 as shown; the 100% list at 4:3 scrolls per block, never sideways; block scrolling on every frame that scrolls; the run code stays top centre; **every key the tool reads can be rebound** ("otherwise you get this fixed stiffness"). The attempts count must still be showable in the HUD: Edit HUD has it as a timer line, a finish line and now a value. The keep-or-cut list, the first-open draft and the in-world modes draft wait until the review rounds are done.
- **Round 5, drawn and open:** SETTINGS KEYS gets ZONE EDITOR, REPLAY and FLY groups (a mode owns its keys while open, so one key can serve two modes; ESC is the one fixed key), and with them KEYS scrolls - the first frame drawn with block scrolling: 36 px rows, a band is one row (8 px gap + 28 px band) and sticks at the top of its column, an 8 px bar at the frame's right (screens KEYS: SCROLLED, PRACTICE FILE: SCROLLED; the mock scrolls with the wheel). Values lose their box (author: boxes inside a boxed UI look strange; click the value, a caret appears) - item caps, Edit HUD text, slider numbers. Deaths *On death* with four choices: a list (proposed) or shorter words (screens AS A LIST, SHORTER WORDS); the rule proposed: underlined words while they fit half the row, else a list. Zone editor TAB / SHIFT + TAB: the strip opens into the row of zones, slides one step and closes on the new zone (modes screen ZONE EDITOR: NEXT ZONE, animated).
- **Next pass:** the timer during a load, a long split name, Practice with no spots; block scrolling on the other frames that scroll.
- **Round 6 (author, 2026-12-16):** agreed - the mode keys and the block scrolling on KEYS; values without a box ("really minimizes the UI"); *On death* is a list, and the list rule with it: as wide as its longest word, the pick not repeated in it; the game's own behaviour reads **DEFAULT**, not GAME'S OWN. New ask: **a key can be bound with a held key** (SHIFT, CTRL, ALT, or any other key held first) - drawn on KEYS: REBINDING; not in the code today (no modifier support in `src/Core`), a build task. Zone switch: no fading edges (nothing else in the UI fades at an edge); redrawn as A, the zones stacked in a box with the lit row sliding (the author's idea), and B, one row in the top strip with the underline sliding; open between the two. TAB flies the camera to a zone that is already drawn (the author: that gives the switch its purpose).
- **Round 7 (author, 2026-12-16):** agreed - keys with a held key; the zone switch is the stacked box, five rows at most (more zones keep their order and the box moves with the pick), the key row shows TAB and SHIFT + TAB, and the camera jumps to an existing zone **facing it from outside**, not inside it. Open: **one list form for every dropdown** - the boxed list reads as janky beside the boxless values (author). Drawn: A, the row opens into its choices in place (the Practice picker with its box taken off: same column, indented, 36 px rows, lit row a faint band, typed letters yellow, a caret line first past six choices, the pick not repeated); B, the choices over the rows below on a plain fill. A is applied in the mocks to Deaths *On death*, Practice *Compare to* and the checkpoint item, item caps, and the Edit HUD profile list (no gold fill). Still boxed in built code: the Runs category dropdown and the game option menus (T-0512, T-0588) - they follow whichever form is picked.
- **Round 7, frames nobody had drawn:** the timer on a loading screen in a run (timer screen IN A RUN: LOADING SCREEN) - proposed: the code and the timer stay, the rest hides; this narrows decisions.md *The HUD hides on the title screen* (T-0604: the HUD hides over loading screens) and needs the author's yes. A long split name is cut with an ellipsis, numbers keep their columns (A LONG SPLIT NAME, and FINISHED). Practice's one empty state is screen NOTHING YET.
- **Round 8 (author, 2026-12-16):** agreed - **one list form: the row opens in place, no box** (rows below move down; fine for a temporary list); the zone box; the long name cut with an ellipsis; the empty Practice state; **the timer and the run code stay on a loading screen in a run** (narrows T-0604's "the HUD hides over loading screens"); PRACTICE in the HUD title is yellow as in the menu. Lists, drawn after a second opinion (forest-advisor): typing happens **on the row's value** - a list past six choices shows the pick in grey with the caret after it, the first letter replaces it, ESC restores it (the W3C combobox pattern: Escape closes without changing the input); a short list has no caret; choices sit flush left with the labels (the author's lean; the advisor preferred right-aligned under the value); a choice already made or already in the list is not offered; a row being added (item cap, checkpoint) is itself the typing line. This replaces "the typed text under the pick" of decisions.md *Filter dropdowns*. Edit HUD's profile list holds profiles only; NEW, DUPLICATE, RENAME, RESET, DELETE sit apart as bare capitals. The zone box marks more zones above or below with a small grey mark on its first or last row. The open list's label is the menu's one yellow (227,195,0) in every mock; no second gold. Proposed, open: on the title screen nothing shows unless a run is still active (then the code and the timer, as on a loading screen); the title screen keeps only the version line at the bottom right (T-0604), no watermark top left.
- **Round 9 (author, 2026-12-16):** agreed - the title screen shows nothing unless a run is still active; round 8's lists, profile row and yellow PRACTICE. Changed on his word: **the caret is on every list, short ones too** (one behaviour, fewer cases; clicking still works); choices stay flush left; **the title stays on a loading screen** (nothing else names the tool there); the zone box's "more" mark is a chevron the size of a row, centred over the first or last row. **The game's own settings** (T-0588, built): the tool's title sits top left where the overlay menu has it, and its lists take the same logic - typing on the value on every list, so the separate filter line goes; the game's dark box stays (author, 2026-12-13); `docs/mocks/T-0588.html` is revision 4. A build task once the review closes.
- **Round 10 (author, 2026-12-16):** agreed - the title on loading screens; the caret on every list. **The game's own settings lose the dark box** (this replaces his 2026-12-13 "the game's dark box, kept"): they are to be identical to the tool's lists and rows - the value at the row's right, the list in place under its row, two choices as two words with the picked one underlined, sliders as the hairline with a number (`docs/mocks/T-0588.html` revision 5). Drawn after a second opinion (forest-advisor), open: **no arrow marks a list** - typed values and lists already answer a click the same way, so the mark separated nothing (fallback drawn: one thin chevron after the value, Deaths screen FALLBACK); the zone box's chevrons move off the names into a slim strip above and below the rows, shown only where more zones lie.
- **Round 11 (author, 2026-12-16):** agreed - the game settings as drawn in T-0588 revision 5 ("good work on that"); **a value that opens a list carries one thin chevron**, always visible, never hover-only ("it should be visible on a skim"; this overrules the no-mark draw of round 10) - applied to Deaths, Practice *Compare to*, the Edit HUD profile and the game settings; the zone box's chevrons live in the slim strips. **An open list scrolls like every other frame**: eight rows at most, one row per wheel step, the flat bar at its right (drawn in T-0588; the rule holds for every in-place list, such as the event and item lists). Open: the zone chevron's width, wide or narrow (modes screens MANY ZONES: WIDE / NARROW).
- **Round 12 (author, 2026-12-16), the review rounds close:** round 11 agreed ("everything looks good"); the zone chevron is the narrow one (it matches the list chevron; the author left the width to the mock). The game's own settings, T-0588 revision 6: **every slider shows its number, typeable like any value** (the brightness sliders and mouse sensitivity gave no reading; the author left the form to the tool) - the build shows the game's stored value, to be confirmed from IL (rule 7); values and chevrons sit 8 px off the row's right edge. Next: the keep-or-cut list, the first-open draft, the in-world modes draft, then one last pass over every frame.
- **Parked items page (2026-12-16):** `docs/mocks/T-0712-parked.html` holds a for / against / redundant table of the 11 keep-or-cut features with a suggestion each (keep: Hold back, zone display, timer extras bar the possible time save column; slim: the held reports offer to one notice; cut: a tick for the HUD title, free recordings, the replay values chooser; later: speed graph, Notes; move: the typed filter to the Developer tab; read only: sphere and polygon zones) and the drafts of the first open and the in-world modes. Suggestions only, the author decides.
- **Last pass over every frame (2026-12-16):** all 127 screens of the T-0712 mocks read in one sitting against the agreed look. Brought in line: the Edit HUD panel in the 100% mock (underlined words, ESC DONE, the typing row, a faint lit row), the input overlay page's ADD KEY / DEFAULT KEYS / REMOVE and the not-valid box's PLAY ANYWAY (bare capitals, ENTER cap), the HUD mock's timer heading (category above VS PB, as the timer mock), the PAINT page's key values (plain, as on KEYS), the spot list (no half row at the bottom), one version number in every mock. Left for the author: the paint keys show on both Settings > PAINT and KEYS > PAINT (one fact twice). Build tasks filed: T-0773 the shared look, T-0774 the list form, T-0775 block scrolling, T-0776 mode keys on KEYS, T-0777 held-key binds, T-0778 zone switch, T-0779 HUD in loads / title / code box / long names, T-0780 game settings rev 6, T-0781 practice Settings GAME and PAINT.
- **Keep or cut, decided (author, 2026-12-16):** the suggestions of the parked items page stand. Keep: Hold back as one tick on Settings > GENERAL, the zone display row on Views > WORLD, the timer extras as off-by-default Edit HUD entries (the possible time save column goes, the line stays). Slim: the held problem reports offer is one notice with SEND and DELETE. Cut: a tick for the HUD title, free recordings, the replay bar's values chooser. Later: the speed graph, a spot's Notes. Move: the typed filter of Views > WORLD to the Developer tab. Read only: sphere and polygon zones. The author's note on the filter: the real pain is that a runner cannot tell which collider on screen is which without the game's names; a way to name what is on screen (labels were floated, may get messy) is something to design after 1.0, not decided. The first-open and in-world modes drafts stay filed; the author reviews them later. **Plain ticks at the right (author, 2026-12-16):** in Edit HUD too, a row that is only a tick has its label at the left and the tick at the right, like every Settings row; a row that also opens its own page (Values, the element list) or carries a reorder handle keeps the tick at the left with the arrow or handle at the right. Part of T-0773. **Keys are bound in one place (author, 2026-12-16):** a key is rebound only on Settings > KEYS. Any other page that names a key (the PAINT page, Freecam on Views > WORLD, the footers) shows it as a key cap, a reference that follows the bind; clicking the cap opens KEYS at that row. A boxed cap means reference, a plain value on KEYS means editable. Part of T-0776. **In-world modes carry no background blocks (author, 2026-12-16):** the key row at the bottom is dark-filled key caps with the action words bare, white with a thin (1px) black outline; the replay bar has no background, its timeline keeps a thin edge and its greys are a step lighter; the whole bottom sits closer to the screen edge (28px). Drawn in `T-0712-modes.html`. The mode title at top centre and the FIRST CORNER label lose their blocks too (author, 2026-12-16). Then decided (author, 2026-12-16): notices keep their block; the run code keeps its block (video bitrate would blur bare text); the zone list loses its block, with a dark fill on the picked checkpoint and outlined chevrons. Part of T-0778 and the in-world modes build. Modes feedback (author, 2026-12-16): the FOREST OVERLAY title stays top left in every mode; the keys of a key row are evenly spaced, no group gaps; freecam shows FREECAM alone at top centre and leaves on ESC like every mode (its own key leaves it too). T-0783.
- **Drafts feedback, second round** (author, 2026-12-16; forest-ux read both drafts). First open: 100% is its own tick; the box is headed Features; descriptions are sentence case; A offers NOTHING once every row is ticked; the tabs behind follow the ticks; Settings > GENERAL is drawn with the same rows (as first ticked, nothing, everything). Modes: the mode title sits on the tool title's line; the zone editor is only offered on a timed spot, so the 'no zones yet' frame is gone; a replay shows the timer as set up in Edit HUD; SPEED sits centred under the timeline; the timeline sits lower to clear the stat ring and its marks sit at the split times. Open with the author (forest-ux, choices): facts shown twice in a replay (time, spot name) and the timer's block in a block-free mode; CHECKPOINT n in both the title and the zone list; PLACE / SET; key cap text size; 'Game changes' against the GAME sub-tab. Part of T-0783.
- **Drafts feedback, third round** (author, 2026-12-16; forest-ux consulted on the open ideas). Decided: a notice that warns about something an overlay setting limits carries a key that opens the menu on that setting's page, and the row is lit for about a second, then settles (mock: practice-settings `jump`; T-0784); the zone editor's click reads PLACE for all three clicks; the tick and its sub-tab are both Game; the group on Settings > GENERAL and the first-open box are headed Overlay features; the box sits over the real empty Practice page (no NOTHING YET words); in a replay the timer block keeps only its rows (no heading, no big clock: the replay's own title and bar carry those) and stays a block as the runner's own HUD piece. Drawn, waiting for the author: key caps one size up (12 to 14, W A S D Q E as one FLY item); the replay's RIGHT CLICK cursor toggle, T / I / A keys for timer, inputs and actions (a hidden one is grey), action marks under the timeline with the last one beside the time, V on the view words; four zone switcher ideas (A the title drops into the list, B next zones under a fixed title, C neighbours beside the title, D = C plus a mark per zone; forest-ux picks D with the yellow underline). Feature descriptions stay sentence case (prose, as the grey text of a notice). Part of T-0783.
- **Drafts feedback, fourth round** (author, 2026-12-16). Decided: the zone switcher is idea D (the zone before and after beside the title, one mark per zone under it, the picked one yellow, the start mark green and the end mark red); the replay keeps the design and logic of the watch mock (`docs/mocks/T-0545-watch.html` rev 4: SPLITS / INPUTS / ACTIONS on the bar, back / forward 5 s, the playback speeds, SPACE, arrows 5 s, SHIFT 1 s, comma / period one frame, inputs in keyboard shape, actions as fading lines or listed under each split), drawn in the block-free look - the T / I / A keys and the cursor toggle of round 3 are dropped (the cursor is free in a replay; in the free view RIGHT CLICK locks it to look); the replay timer has no heading and no big clock but keeps its column headers and the extras set up in Edit HUD; action marks on the timeline merge repeats into one mark with a count. Key caps: the larger size is fine if the row fits with W A S D and Q E apart - it does (gap 24). Part of T-0783.
- **Drafts feedback, fifth round** (author, 2026-12-16), replacing the fourth round's replay bar. The replay is keyboard first: no back / pause / forward buttons and no speed list on the bar; A / D move 5 s, SHIFT 1 s, comma / period one frame, W / S change the playback speed (shown centred); RIGHT CLICK frees and locks the cursor; the runner's speed is not on the bar (the HUD's own speed value shows if set up). SPLITS / INPUTS / ACTIONS sit with the view words in the same form, each with its key; the action just passed shows beside the clock, not as a pop-up. The input overlay in a replay is the accepted one of 3.4 (true keys, action names off by default, mouse tiles M1 / M3 / M2 in a column flush against the keys). The replay timer keeps VS BEST at the top left of its header row with DELTA and TIME, and the Edit HUD extras. Open: the free view flies on W A S D, so time and speed are drawn on the arrows there. Part of T-0783.
- **Drafts feedback, sixth round** (author, 2026-12-16): the replay's time and speed keys are the arrows in every view (consistency; W A S D stay the free view's fly keys). The replay bar is liked as drawn. Drawn: ACTIONS on (actions under their split in the timer) with action names on and five mouse buttons (M4, M5 start a second column). The replay's timer columns and input overlay follow the runner's Edit HUD setup. Part of T-0783.
- **Replay drafts accepted** (author, 2026-12-16: "replay looks fine"; VS BEST stays at the left of the timer's header row; ACTIONS in the timer stays as the fuller breakdown). In a replay the input overlay draws only the keys and mouse buttons the recorded run pressed (as the watch mock), in the look set up in Edit HUD (size, opacity, pressed colour, action names). Part of T-0783.
- **Input overlay, pressed colour** (author, 2026-12-16): the pressed colour has its own opacity, apart from the overlay's Opacity row (the colour's picker carries it). For T-0743. The author's feedback on the first-open and in-world modes drafts is done.
- **Final forest-ux read of the drafts** (2026-12-16, 21 frames). Fixed in the mocks: the title-screen frame's grey F6 cap, the first-open box rows at 44 px, the lean Practice frame starting at the page's line, the hover label centred over its mark and clear of the key row. Left with the author (choices): action names in input tiles are about 9 px; the replay timeline clears the stat ring by 5 px; CTRL SLOW shows in freecam only; a heading of its own for the spot's paint row; CURSOR grey while locked. Not faults: the dark patch behind the title is in the mock's background picture; the title's x is the HUD's decided place.
- **The final read's choices, decided** (author, 2026-12-16): action names in input tiles are 10 px and brighter (T-0743); the spot's paint row on Settings > PAINT sits under its own MARKS heading (T-0781); the replay timeline stays where it is; CTRL SLOW stays in freecam only; CURSOR stays grey while locked.
- **Key hints can be hidden** (author, 2026-12-16; forest-ux consulted): Settings > GENERAL gains the heading KEY HINTS with one tick per mode (Zone editor, Replay, Freecam; on by default). A tick off hides every key drawn in that mode, the caps on the replay bar included. With hints off nothing stays, ESC DONE included (author: "if the runner chooses it, they already know what they are doing"; mock modes `rn`). The hide key (F5, `ui.toggleAll`) is to hide a mode's pieces too - the replay bar, timer, inputs, mode title - and leave what it leaves in play (the title line); to be confirmed in the build. Part of T-0783.
- **Changed after the drafts** (2026-12-30, T-2660): a replay's timer has its big clock again; the bar that carried the time hides itself since T-1601 (decisions.md *The replay bar steps aside while the run plays*). Mock frames rp to rf still draw it without.
- **For the builders: the final state of the drafts** (2026-12-16). The feedback rounds above are history; where they differ, the later round and the mock win. Build from the mock frames: `docs/mocks/T-0712-modes.html` (z0, z2 zone editor; zD zone switch; rp replay; ra actions on, action names, five mouse buttons; rc cursor free; rf free view; rn, zn key hints off; fc freecam; pt, pf paint) for T-0783 and T-0778 (the zone switch is frame zD, not the stacked box of T-0778's title); `docs/mocks/T-0712-first-open.html` (first, all, empty, lean, title, general*) for the first open and Settings > GENERAL (OVERLAY FEATURES, KEY HINTS); `docs/mocks/T-0712-practice-settings.html` frame jump for T-0784 and the MARKS heading (T-0781); `docs/mocks/T-0712-edithud.html` for the input overlay (T-0743). Frames no longer on a mock's button bar are superseded.
- **Frames nobody drew:** (not the hold-to-restart ring: that is built to its okayed mock, row 2.4, T-0516) the timer during a load, a long split name, one empty state for PRACTICE (two exist).
- **Open question:** whether the run code may live in the timer panel's header (notices then keep one height); it stays top centre if video verification needs it there.

## The closing pass (author, 2026-12-13)

Also for the closing pass (author, 2026-12-14): every frame that scrolls uses the block scrolling of the Runs tab (decisions.md *Scroll bars*: a flat square block on a faint track, rows snap, the wheel moves one row; headings stick) and is checked for the conflicts the Runs menu had - the rules and spacing lines must line up at any scroll position. Frames that scroll: the 100% lists, the changelog, the spot list, the attempts, the Compare to and item pickers, the Views lists, key lists in Settings.

Once every frame has its mock, one pass over all of them together for a single look: the same type sizes, spacing, colours for the same meaning (yellow = picked or changed, green = ahead or complete, red = behind or clash, grey = missing or off), the same controls for the same job (tick, slider + number, +, x, key cap), the same words. Each difference found is fixed in the mock and the build task before the frames ship. With it, the designer's own take on each frame: what it would change and why, for the author to weigh.
