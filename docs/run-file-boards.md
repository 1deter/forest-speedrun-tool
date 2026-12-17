# Leaderboards, replays and comparisons in the run file - the plan

T-0545 (author, 2026-12-03: "integrate leaderboards (UI) for tool runs,
with replays, comparisons (rendering multiple replays at once?) etc,
without cluttering the official version of the tool and making it very
sleek UX and UI wise"). A short plan: what exists, three options, a
recommendation. The author picks; then the picked option is built lean.

## Picked (author, 2026-12-11)

- **Option A, with watching replays in game** (more convenient, faster,
  finer controls than the site). The site's map also draws several runs
  at once in this build, and a single run alone.
- **No ghost, line or other drawing in official runs** - B is dropped.
- **The board, as mocked** (`docs/mocks/T-0545.html`, revision 2 after
  the author's notes the same day): references, not templates -
  speedrun.com (category tabs, a difficulty row, gold / silver / bronze),
  Momentum Mod and ksf.surf (a board per map, a few filters, a replay to
  watch); none copied, kept simple. The run file's whole Runs tab:
  - **A run strip on top**: category tabs and difficulty (one underline
    style with the filters, no filled boxes), Plane spawn and Compare to
    as boxed dropdowns, Start run as the page's one outlined button, the
    last run in one line with its page.
  - **Below, side by side from the same line**: the board (your rank and
    PB in its header; Top times / Recent / My runs; 50 loaded, scrolling;
    your row highlighted and pinned when scrolled away; vs you on every
    row) and the picked run (its time against your best, the rank it had
    **when it was set**, and where it gained or lost against **your**
    splits; Compare, Watch, Website ↗). YOU shows your own splits alone:
    split, segment, best segment.
  - **One short link per place**: "WEBSITE ↗" under the board (the
    category's board) and on the picked run (its page).
  - **The rest of the tab folded at the bottom**: recent attempts, the
    upload switches, problem reports, each with its state.
  - Data the site adds for it: the rank a run had when it was set (green
    runs, each runner's best before that date).
- **Open for the author:** where the in-game Watch lives (below).
- **Replays: 60 Hz and better visuals** - a follow-up with the author
  (below).

### Watch in game: the agreed split (author, 2026-12-11)

- **The replay viewer's core moves into the run file**: one viewer, not
  two - the practice file builds on it and keeps only its extras (free
  camera, trajectory, markers, value readouts). The core: first and
  third person, the replay bar (play / pause / seek / speed) with the
  runner's **inputs and actions** (a must), between runs only, in a
  loaded game. Official runs start through the game's new-game load, so
  nothing a replay touched carries into a run.
- **The input recorder moves into the run file** (Game/ActionRecorder
  only reads which actions are held: no patch, no injection), so every
  official run carries its inputs.
- **Each attempt's full `.run` is linked on the site** (T-0281's first
  step).
- **The site's replay becomes simpler** (inbox I-0012); its fidelity
  work is held (T-0281, T-0436: `site replay simpler`).
- **Native replays are a series after this task** (inbox I-0011: 60 Hz,
  smooth look, the game's own building models, the full body in third
  person).
- The game is at end of life (author): game updates are not a cost here.

**The Watch screen, as mocked** (`docs/mocks/T-0545-watch.html`,
revision 3 after the author's notes the same day): **first person
only**. Top right, **one LiveSplit-like panel**: your splits with their
time and the delta to your PB, following the playhead, a click seeks;
an **ACTIONS** switch (off by default) lists the run's actions under
each split, repeats merged ("Placed: pallet x37" - the creative route
places hundreds). With it off, **each action is a toast** bottom right:
fades in solid, stays ~2.5 s, fades out; several stack; the same action
again within 3 s counts up on its toast. Bottom left, **inputs laid out
like a keyboard**: each key in its real place, only the keys the run
used, labelled with the game action under **your** key for it, the
mouse on the right (attack, alt fire). The bar spread across its width:
clock left; -5 s, play / pause, +5 s and 0.25x - 4x in the middle; the
runner's speed (two decimals, plain) and a short key list right. Every
time at the runner's decimals (`[Splits] TimeDecimals`; deltas the
same while Edit HUD has one Decimals, T-0849; 0-3). Drop's default key is G (author).

### Revision 4 - the author's notes (2026-12-11), applied 2026-12-11

Watch:
- the mouse tile larger (it looks cramped);
- **keys not held drawn faint** (outline only, low opacity), held keys
  bright: the overlay reads lighter with every key still in its place -
  instead of a pressed-only mode and its toggle (author asked; keys
  appearing and vanishing lose their place and make a tap hard to see);
- a merged toast's time moves to the latest action in the group (today
  it keeps the first one's);
- **two switches on the bar, SPLITS and INPUTS**, each hiding its own
  side (the panel top right, the inputs bottom left), so a runner can
  free one side and keep the other - visible on the bar, not hidden
  keys (author's idea; two booleans, not creep);
- no comparison picker in the replay (author: clutter, not now);
- **frame step**: `,` / `.` one recorded frame back / forward, held =
  smooth repeat; the key list names them;
- **paused freezes the toasts** (today they still fade out);
- step size: no adjustable step (scroll-to-change is hidden, author
  agrees it may be creep) - Left / Right 5 s, Shift + Left / Right 1 s
  (the practice replay bar's keys already have a Shift step), frame
  step for anything finer;
- speed: keep km/h if the game's unit is confirmed as a metre (rule 7;
  follow whatever unit the HUD's speed line already uses), else the
  game's units per second.

Runs tab:
- **No runs yet**: one short line, no empty frame and padding;
- **difficulty as a dropdown** beside Plane spawn (consistent with it;
  shown only when the category has more than one), category tabs stay;
  the difficulties offered are the category's, from the game's own list
  (confirm which the game has - no "hard survival" unless it exists);
- **a suggested plane spawn**: the category carries the moderators'
  suggested spawn, preselected and marked "suggested" in the dropdown;
- **the Last run line goes** (My runs and the results panel cover it) -
  one website link fewer;
- the board's "TOP 50 OF 214" becomes the website link itself; the
  picked run keeps its own - two links, each where its thing is;
- **precision**: board and breakdown times at 3 decimals like
  speedrun.com's boards; deltas at the runner's setting (default 2,
  0-3) - recommended, the author to confirm;
- **no folds at the bottom**: Upload to the website and Problem reports
  become plain switches; Recent attempts goes (My runs lists finished
  runs; each run's verdict shows on the picked run; resets' receipts
  are on the website);
- **the board is not folded**: with the bottom folds gone the page has
  none, the run strip stays on top so starting a run is unaffected, and
  an empty board is one line (recommended; the author's call).
- Community sum of best / community golds: inbox (I-0013) - needs splits
  comparable across runners, so it waits on T-0536's split definition.

**Applied** (2026-12-11, both mocks at revision 4). Two facts settled
from the code, not asked: the speed is in **u/s**, as the HUD's speed
line already reads (`HudLines`); the game's difficulties are Peaceful,
Normal, Hard and Hard Survival (`TitleScreen.OnNewGame`, game-notes.md
*The flow*), so Hard Survival is real and a category offers its own
subset. Frame step is one recorded frame, 1/30 s
(`RunRecorder.SampleInterval`). No adjustable step was built.

**Next in this task:** done - see Revision 6 and *The build, in slices*.

### Revision 5 - the author's review of revision 4 (2026-12-11)

- **Precision agreed**: board and breakdown times at 3 decimals, deltas
  at the runner's delta decimals.
- **Dropdowns sized to their longest option** (applied): no wide empty
  boxes, and a box does not jump when the pick changes.
- **Your own run compares to the Compare to pick** (applied): YOU and My
  runs add a VS <pick> column (each segment's delta) and its bar, the
  total's delta, and the meta line names the pick; changing Compare to
  changes them. A board run's view still compares to your best.
- **No WEBSITE button on a picked run** (author, 2026-12-11, applied):
  the game shows all a picked run offers; the board's one link reaches
  the site.
- **The board's link reads "All 214 runs on the website"** (applied):
  "Top 50 of 214" read as a count of the rows shown; the board loads
  the top 50 (scroll), the link opens the full board. The mock's sample
  data now has 50 rows, YOU at #23 pinned.
- Idea, parked in the inbox (I-0014): a theoretical best replay -
  each gold segment's recording kept and played back to back; later the
  community's golds (I-0013).
- Watch: fine as it is; "getting a bit on the cluttered side" but
  nothing over the top - no more features there.

### Revision 6 - okayed (author, 2026-12-11)

- The board's website link moved to the right of the filters (it was
  squeezed between the list and the switches).
- The mocks' yellow narration ("Opens ... in your browser") was the
  mock's own, now a blue MOCK: line at the top. In the tool a message
  goes under the control that caused it (src/CLAUDE.md), so nothing
  floats over the board.
- Dropdowns: the build sizes each to its options, without the mock's
  spare padding (author: "you can just correct that in the actual
  build").
- **Both mocks okayed**: the build starts (decisions.md *Answers
  2026-12-11*).

## The build, in slices

Each slice builds, tests and is checked on its own; the mocks are the
spec, revisions 4-6 above the changes to it.

1. **Site: the category board.** `GET /api/categories/<id>/board.txt`
   (plain text, ETag / 304): the top 50 green runs with their split
   times, each run's rank when it was set, the total count, and the
   asking runner's own rank; draft categories in the Dev build only.
   The category carries the moderators' suggested plane spawn. The
   category board page the link opens. Plus a `src/Data` parser with
   tests.
2. **Run file: the Runs tab, as mocked.** The run strip (category tabs,
   difficulty and plane spawn dropdowns with the suggested spawn, Compare
   to, Start run), the board (Top times / Recent / My runs, your row
   pinned, the website link), the picked run (breakdown against your
   splits, Compare, Watch) and your own runs against the Compare to pick;
   the two switches; the Last run line and Recent attempts go. Times at
   3 decimals, deltas at the runner's setting. forest-ux reviews it in
   game.
3. **The attempt's `.run` linked on the site** (T-0281's first step):
   uploaded with the attempt, served for Watch.
4. **The Watch core into the run file**: the replay viewer's core (first
   person, the bar) and the input recorder (Game/ActionRecorder, read
   only) move into the run file, between runs only; the practice file
   builds its extras on it (rule 12 widened by this one viewer, agreed).
5. **The Watch screen, as mocked**: the splits panel with ACTIONS, the
   action toasts, the keyboard inputs, the bar (speeds, -5 / +5 s,
   Shift 1 s, frame step, SPLITS / INPUTS switches), toasts frozen when
   paused. forest-ux reviews it in game.
6. **Site: several runs on the map**, and a single run alone.

**Slice 1 built (2026-12-11):** `board.txt`, the JSON board, the
`/category/<id>` page, `spawn =` on categories with its /admin field,
`src/Data/CategoryBoard` - docs/website.md *A category's board*. Open:
how the Dev build sees **draft** boards (asked: the site never names a
draft today). The view filters read the mock: Recent = the runners'
bests newest first, My runs = your finished runs with their verdict.
Hard Survival folds into Hard (author, 2026-12-11): no board of its own.

### Replays: 60 Hz and visuals (to talk through with the author)

- **60 Hz**: `RunRecorder.SampleInterval` is 1/30 s for the position
  (`s|`) and look (`l|`) tracks. 60 Hz doubles those two tracks (a 137 s
  `.run` is 143 KB today, so roughly 250 KB; ~1 MB a 10 min run before
  compression); below 60 fps it records every frame. Replays play the
  look between samples, so smoothness also depends on the playback's
  interpolation, not only the rate - both are worth measuring.
- Visual ideas to weigh: the arms (T-0387's track) in first person, a
  smooth camera on fast turns, the player's body in chase view, the
  held item, the key overlay on screen, a trail fading behind the
  ghost, side-by-side split view of two runs.

## What exists today (2026-12-11)

| Piece | Run file | Practice file | Site |
|---|---|---|---|
| Timer, splits table, delta, results panel (golds, PB chance) | yes (RunTimerModule, RunResultsModule) | uses the run file's | - |
| Compare to your own best / last / average / best segments | the data and an unbound cycle key only (`CycleComparison`); **no picker on screen** | the Practice tab's EDIT *Compare to* row (PracticeRunModule) | - |
| Other runners' bests as a comparison | no | yes, per **spot** board (PracticeRunModule.Site, `board.txt`) | `/api/spots/<id>/<route>/board.txt` |
| Ghost in the world, run lines, replay markers | no | yes (Game/ReplayDraw) | - |
| Replay camera + replay bar, recordings | no | yes (practice-labelled, locked in run mode) | - |
| List of official runs per category | no (Runs tab lists your last attempts with links) | - | `/api/official` (finished attempts per **published** category), hidden until one is published |
| Watch an official run | - | - | attempt page: route on the map at 1 Hz (from the log's `step` lines), play / scrub / 1-8x; T-0281 (first person) is held |
| Several runs at once | - | - | `/compare`: two YouTube videos side by side |

What a run-mode attempt carries to the site: its log (a position a
second, split lines, events, the final timer). The full 30 Hz `.run`
(look, arms, smooth path) is recorded by the run file but not yet linked
to the attempt (run-mode.md *Not yet*; T-0281's answer: link it).

## The constraints

- **The run file holds no practice tool** (rule 12) and trusts nothing
  that can change the game for the runner. The replay camera flies the
  game's camera through a second FreeCam and holds the player: it stays
  in the practice file.
- **Official boards list green only** (decisions.md *Refactor and race
  build*); held-back runs (T-0292) stay off them.
- **Nothing is published yet**: every category is a draft, so any board
  in the game is empty until the moderators publish one.
- **A comparison never changes during a run** (the Site comparison's
  existing rule): the board is read when the Runs tab opens, never while
  the clock runs.
- **Official runs split by the runner's own splits** (T-0536): another
  runner's run is compared against *your* split points, not theirs.
  Until T-0536 lands, only the final time and the splits both runs share
  by name compare.
- One menu, little at once (docs/ux.md A, G 32: two clicks or fewer from
  the window for the common actions).

## The four things wanted

1. **Board** - a category's top runs, where you stand, your PB.
2. **Compare** - pick a run on the board and race it: its times drive
   the splits table and the delta, like *Compare to* does today.
3. **Watch** - see how a run went (route, where it saved time).
4. **Several at once** - more than one run drawn together.

## Option A - board and compare in game, watching on the site (lean)

- **Run file, the comparison row (new):** the run file has no *Compare
  to* picker today (only the practice file draws one), so A adds one
  row to the Runs tab: *Compare to* with the current comparison named
  (Best, Last, Average, Best segments, or a board run: "Compared to:
  <runner> <time>"), as a dropdown, not < > arrows (docs/ux.md 23a). The
  cycle key walks the board runs too.
- **Run file, the board fold:** one fold, **Board**, below START RUN
  and the findings (the start and the last result stay on top), **closed
  by default**, its header carrying your rank and PB ("Board · #14 ·
  12:31"). Open: the top 10 green runs (rank, runner, time; the date on
  hover, so long Steam names fit) and your own row pinned at the bottom
  if you are not in the top 10, then a *More on the website* link (the
  site's category board). A click on a row selects it and shows its two
  buttons on the row itself: **Compare** (it becomes the comparison for
  the next attempt) and **Watch** (opens the attempt page in the
  browser).
- **Practice file:** its *Compare to another runner* fold reads the same
  board, so there is one way to pick another runner, not two; it can
  later draw board runs as ghosts (its ghost code is there already).
- **Site:** a category board endpoint, `GET /api/categories/<id>/board.txt`
  - plain text like the spot board, ETag / 304: the top 10 green runs
  with their split times (from the log's `split` lines), plus the
  asking runner's own rank; a category board page on the site (the
  *More on the website* link). Several at once lives on the site: the
  attempt page's map draws up to 4 runs' routes together on one clock
  (the route data is already there); WATCH from the game opens it with
  your PB beside the watched run, and the viewer ticks board runs to
  add or remove (up to 4).
- **Clicks** from the open window on another tab: see the board 2 (Runs,
  open the fold; your rank is 1, in its header), compare 4 (Runs, open,
  row, Compare; 3 if the fold stays open between visits), watch the
  same. Another category: + the category
  dropdown.
- **Performance:** one small text fetch when the Runs tab opens (at most
  every 2 min, as categories are); text built in Tick, nothing per frame;
  no world drawing.
- **Cost:** small to medium. The comparison row is the larger part; then
  a fold, a Data parser (tested), a site endpoint, a board page and the
  map's multi-route draw. No rule question.

### Option A's states

| State | What the runner sees |
|---|---|
| No category picked | no Board fold |
| Category not published (every category today) | no Board fold; the Dev build shows draft boards to test with |
| Loading (first fetch) | the fold header says "Board · loading" |
| Uploads off (`Site.SendRuns` no) | the board is fetched without your rank (no runner id sent); your row reads "Your rank shows once runs are sent" |
| Network refresh off | the last board kept on disk, its age, and *Check now* (as categories have) |
| The site did not answer | "Board not loaded - the site did not answer" with the last board under it, if any |
| No runs yet on a published category | "No runs yet" |
| No PB of yours | no pinned row |
| Your run is held back (T-0292) | not on the board; your row says "held back" |
| Practice file loaded | official runs are off there, so the run file's Board is not drawn; the practice Runs tab's own runner comparison reads the same board |
| A compared run from another category | the comparison falls back to Best when the category changes, with a notice |

## Option B - A, plus the comparison's ghost in the world during a run

- Everything in A, and the run file draws the **compared run's ghost**
  (the marker or figure that the practice file draws today) during an
  official run: you see where the run you race is.
- **Moves to the run file:** the ghost's drawing (Game/ReplayDraw's ghost
  part, the figure), read-only - nothing moves the camera or the player.
- **Data:** the ghost needs the 30 Hz path - the `.run` linked to the
  attempt (T-0281's first step) and served by the site; the 1 Hz log
  path alone is too coarse to race against.
- **Open question for the moderators**, not ours: is a ghost on screen
  allowed during a ranked run? (LiveSplit comparisons are; an in-world
  ghost shows the route.) Until they say yes it ships switched off for
  official runs, or category by category (a category setting, like the
  others the moderators set). A ghost the category forbids shows greyed
  "locked" with the reason, as other locked settings do.
- **Cost:** medium. Moving the ghost across the file line, the `.run`
  link (plugin upload + site), a category setting, more run-file code to
  keep lean.

## Option C - B, plus an in-game theatre

- Everything in B, and watching in game: a run on the board opens in the
  replay camera, several at once (up to 4 ghosts on one clock, your PB
  among them), with the replay bar.
- **Where it lives:** the replay camera can not go into the run file, so
  the theatre is the **practice file's**: its own Runs tab gets *Watch in
  game* beside *Watch* (the site). The run file's Watch always opens the
  site; it never changes meaning with which file is loaded.
- **Cost:** large. Several ghosts in the replay camera, fetching several
  `.run` files, the T-0524 minimal pass on the replay UI first.

## Recommendation: A now, B's data in the same build, B's ghost when the moderators answer, C's theatre after the UI design pass

- **A** gives runners the board and a race against any run with no rule
  question and very little in the run file. Watching on the site uses
  what is there and works for viewers without the game.
- In the same build, **link the attempt's `.run`** (T-0281's first step).
  It is cheap, and the smooth route, a future ghost and first person on
  the site all need it. Its upload state shows on the attempt's row in
  the Runs tab's recent attempts, as the log's does.
- **B's ghost** waits for the moderators' answer. The author would put the
  question to them.
- **C** waits for the UI design pass (decisions.md *The way back to v1*,
  step 4) and T-0524's replay UI pass; it is practice-file work.
- Built now, the board is empty until a category is published. To build
  and test it before then, the board reads **draft** categories too in
  the Dev build only.

## What the author picks

1. A, B or C (recommended: A, with the `.run` link).
2. The Board fold closed by default below the start (recommended; the
   reviewer's point: the start and the last result stay one click), or
   open by default.
3. Several at once on the site's map (A's multi-route), or leave it for
   later.
4. The ghost question for B: put it to the moderators now, or later.

## Proposed words (runner-facing; reviewed at the milestone)

Capitals, like every label of the redesign (T-0482): BOARD ("BOARD ·
YOU #14 · 27:41.3") · rank, runner, time · You (your pinned row) ·
Compare / Watch (a selected row's buttons) · "Compared to: <runner>
<time>" on the *Compare to* row · More on the website · "No runs yet" ·
"Board · loading" · "Board not loaded - the site did not answer" ·
no during-a-run state (author, 2026-12-11: runners do not use the
menus mid-run; nothing extra is built for it - a pick made then simply
takes effect from the next attempt, as the timer already does).

## Review

forest-ux, 2026-12-11 (plan only, no game): the run file had no *Compare
to* picker (A now adds one), the fold's place and default (now closed,
below the start), the missing states (now the table), click counts
(recounted from another tab), a two-step row reveal (buttons on the
selected row), wide rows (date on hover), no way past the top 10 (*More
on the website*), all-caps buttons (sentence case), WATCH changing
meaning with the practice file (it now always opens the site).
