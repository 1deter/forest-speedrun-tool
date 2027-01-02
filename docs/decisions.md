# Decisions

The author's decisions in one place: what, who, when, and the why where it
was given. A decision made with the author is written here in the same
session, with "(author, date)". Area docs and the router link here instead
of repeating them. Decisions kept elsewhere on purpose: run mode's phases
and rules in [`docs/run-mode.md`](run-mode.md) (the knowledge bot reads that
file), the working rules (handoff, subagents, switching sessions, docs) in
[`docs/areas/workflow.md`](areas/workflow.md), and the harness's in
[`docs/harness.md`](harness.md) *Decisions*.

## Project direction

### Current phase: explore the capability envelope

**Legality enforcement is explicitly not the priority.** The speedrun.com
moderators have not been asked; the plan is to hand them a working tool so they
can judge concretely. Do not gate, disable or refuse a feature because it
*might* be ruled illegal.

Keep the honest **labelling** though — `IsPracticeOnly`, the sticky HUD marker,
the info-only/state-altering split. It costs nothing and makes that
conversation concrete. Once there is a ruling, circle back and enforce it.

Flower/plant coordinate display is **out of scope by the author's own call**.

### What v1.0 is (author, 2026-10-10)

v1.0 = four groups, in this order (agreed from the roadmap of open tasks):
1. **The redesign released** - T-0025 (QA, merge `ui-redesign`, release)
   with T-0018..T-0024, T-0226, T-0253, T-0256..T-0258, T-0270..T-0272
   and the Settings follow-ups T-0254, T-0255, T-0259..T-0264.
2. **The cloud branches merged** (done, v0.24.272) - T-0265 + T-0218, T-0217, T-0244,
   T-0232, T-0223 (each after forest-checker).
3. **Plugin correctness and stability** - hangs / crashes (T-0284, T-0246,
   T-0056, T-0276, T-0058), savestate gaps (T-0029, T-0065, T-0067,
   T-0269, T-0273), performance (T-0202, T-0072, T-0274, T-0275,
   T-0277..T-0280).
4. **Before going public** - T-0084 (site security audit), T-0241 (QA tab
   out), T-0227 (final exhaustive test), T-0047 (run mode by hand with the
   author), T-0292 (hold back: a run kept off the public lists and
   Discord until the runner releases it - needed before a category is
   published, when the listing starts); the moderators publishing the
   categories is outside our hands.

**Also before v1** (author, 2026-10-19): the unheld P4 polish in the pool
(input overlay / Edit HUD, run-line and checkpoint wording, savestate edge
cases) - "p4 polish is before v1" - and custom fonts (T-0339: installed
PC fonts, HUD and F2 window chosen apart), input rebinds (T-0343: in the
overlay's Settings, any action to any input, allowed in run mode with no
flag - "an alternative to macro software"), the gameplay recorder (T-0344,
T-0436), the inventory / book frame-rate cheat (T-0437, flagged) and the
always-on lines above the game's messages (T-0438). Dropped: per-spot
settings rules (T-0153 - a practice spot should not limit practice; run
spots already have run mode's per-category rules).

**The way back to v1 (author, 2026-12-09):** v1 drifted while the
refactor (*Refactor and race build*) ran and its finds were held
`after the refactor`. The order now: (1) finish the refactor; (2) a
confirmation sweep - every released task checked in game and confirmed
(72 released, unconfirmed on 2026-12-09); (3) back to the groups above,
deciding which `after the refactor` tasks belong before v1; (4) **a UI/UX
design pass before group 4** - the author sits down to mock up designs,
critique them and make the tool more interactive and intuitive for
runners, across the overlay, HUD, site, admin and bot messages (one
system at a time, designed and polished before it is built). Work for
it is held `ui design pass` (e.g. the admin category rework, T-0607).
How to work (author, same day): slower, one system at a time until it is
really polished, design before implementation - not a long list of ideas
built at once.
Done means built for quality, not only confirmed (author, same day, on
T-0608): progress is work confirmed in game *and* built with quality in
mind - the cause fixed rather than a quick patch that merely passes, the
code left cleaner than found; a shortcut is put to the author, never
taken quietly.
**The UI pass is a frame-by-frame polish of the default overlay**
(author, 2026-12-13): step 4 is done as a review of every single UI
frame of the one default overlay (the fullscreen menu and the HUD), one
at a time, each polished to a high standard before the next - "focus on
getting one thing done at a really nice detail and high quality, and
then we can build off that". The frames, their state and the order:
[`docs/ui-pass.md`](ui-pass.md) (tracker T-0712). **The search mode and
the panels mode (the mod-menu style windows) are legacy designs** since
2026-12-24 (*One UI, the search menu on top*; notes: docs/legacy/); until
then they waited for after 1.0 (T-0713).
**The testing goal** (author, same day, for the exhaustive test T-0227
and all QA before 1.0): everything sound and bulletproof - reliable
systems that never change gameplay for the worse against vanilla; the
tool only adds performance patches and a better speedrunning experience.
**Dismissed until testing says otherwise** (author, same day): T-0058
(Tom's native crashes - Tom no longer runs the game, so no feedback
will come) and T-0029 (Quick load physics parity - maks thought it was
probably placebo) are closed as wontfix; either is reopened only if the
exhaustive testing turns something up.
**Releases by milestone** (author, same day, T-0610; built 2026-12-12 -
docs/areas/release.md *Milestones*): work is confirmed on Dev builds of main;
a release is cut at a milestone (the first: the refactor done) as 0.25,
0.26 ... 1.0, with one changelog grouped for runners (New / Changed /
Fixed); a patch release only for a fix runners need before the next
milestone. The loop counts confirmed work as progress (T-0608) and new
ideas go to an inbox with a limit on open work (T-0609).

**After v1:** the bot and knowledge work (paused), T-0046 (maintainability,
a lighter repo), T-0291 (a light build without the practice tools), T-0293
(icons for the HUD flags, author 2026-10-11), T-0298 (the overlay built
into the game's own menus / status, an experiment, author 2026-10-11),
the P4 idea list (TAS, route optimiser, 1v1, the exact
3D world, research cards).

Group 4, after-v1 and paused bot tasks carry a hold (`v1 group 4`,
`after v1`, `bot paused`) that `tasks.py next` skips; `tasks.py lift`
when the scope starts (T-0314; docs/areas/workflow.md *Not now*).

### The tool first (author, 2026-10-08)

"Focus development on the tool rather than anything external to it, as i want
to get the tool done ASAP." `tasks.py next` takes plugin, release and research
tasks before site, bot and knowledge ones, whatever their priority
(`FOCUS_AREAS` in `scripts/tasks.py`). The author still picks external work
when they want it. **Compounding work first** (author, 2026-10-09): "work
that will compound and provide value to lesser tasks should be prioritised
first" - `next` takes harness tasks ahead of the tool (`FIRST_AREAS`).

### Conventions

- **Data, not code.** Locations, segments and the 100% checklist are text files
  so they can be shared, diffed and edited by non-programmers. Anything
  admin-decided or community-contributed belongs in a file.
- **Everything must be editable in the GUI.** The text formats exist for
  sharing, not as the interface. A data-driven feature without an editor is
  not finished.
- **Segment ids are hidden, random keys** (author, 2026-09-26: runners
  never need them; v0.24.74): `s-` + 12 hex digits, made on New /
  Duplicate / F6, never shown (no Id field; logs and files keep them).
  The id groups an entry's attempts; the **route fingerprint** (zones +
  start state hash) decides which of them compare - a new start state
  retires old times and lines. The same id means the same original (an
  import, a community pack); a Duplicate is a fork with its own times.
  Old entries keep their old ids (`spot.my.new-spot-3`, shared by many
  runners' first spots) - give one a fresh id before publishing it.
- **Leaderboards are comparative, not competitive** — lines and ghosts, no
  verified ranking, so client-submitted times need no anti-cheat story.
- **The in-game timer aims to replace LiveSplit**, not sit beside it.

## Working with the author

- **Wording is not asked per change** (author, 2026-12-09: "i don't
  really care about wording too much please stop asking me about it for
  every single change. i'll give general wording feedback on deeper
  reviews at milestones"): new runner-facing text is the maker's choice,
  plain and in line with docs/ux.md and `knowledge/glossary.md`; the
  checker and forest-ux do not block or park on wording, they may note it.
  Intent, design and scope are still asked (router rule 5). Repeated
  2026-12-11, wider: nothing waits for the author's wording before it
  goes out - tasks, inbox promotion, checks, releases; the author gives
  feedback once it has shipped.
- **UI is designed in mocks first** (author, 2026-12-11, T-0545: "I
  really like this UI development process instead of just you building
  it live and then me giving feedback ... we should stick to this
  whenever it comes to designing and creating a UI"): every new UI or
  redesign starts as an HTML mock in `docs/mocks/` (sample data, notes
  badges, states to switch); the author reviews it in rounds, each
  round's notes go to the task's plan doc, and the build starts only
  once the author okays the mock. Small fixes to an existing screen
  need no mock.
- **Filing has a cost** (author, 2026-12-09 / 11, T-0609): ideas found
  while working go to an inbox, not the task list; an area with 40 open
  tasks takes no new one without a reason. Main promotes inbox items with
  the author present, or alone at session start when the item is a fault
  in shipped behaviour or a gap in a written v1.0 scope item, has proof,
  and needs no design or scope choice. A proven fault is never held back
  by the cap ("you just wouldn't file a fix for a crash if the cap is
  present? seems counterintuitive"). Mechanics: workflow.md *The inbox*.
- **Functionality first, polish after** (author, 2026-12-09: "let's start
  by building functionality first, then we can make everything pretty"):
  across the plugin, the replay system, the site and the bot, new work
  builds what a feature does before its look; visual polish follows in
  its own pass.
- **The author runs medium effort**; say when a task needs high (memory
  `effort-level-switching`) - with the author present, pause the turn for
  the switch instead of a one-liner they can miss (author, 2026-10-07). The bridge makes fixes fast: reproduce live
  before and after a fix, and prefer a live read over an IL theory
  (gotcha 25).
- **Game data is disposable** (author, 2026-09-25: "i'm the tool dev
  after all"): closing or killing the game with unsaved progress, and
  deleting anything in the author's game or save slots, is fine while
  building or testing. Courtesy (author: "quality of life"): back up a
  slot before a test changes it (`SlotN.deter-backup`) and put it back,
  sizes checked. Testers' saves in Downloads are theirs to keep.
- **Hand deploys are fine** (author, 2026-10-10: "copying by hand is
  always fine"): `deploy.ps1` into the author's install (a branch build to
  test in game) needs no ask. Replaces the 2026-09-22 rule that the
  install updates only through the release path.
- **No guessing** (author, 2026-10-06): minimise guesses to ideally
  zero. If something is not obvious from the context and instructions -
  intent, a design choice, a runner-facing word, scope - **ask**; facts
  the code / docs / logs / bridge can settle are looked up, not asked.
  Unattended work parks the task with the question written out
  (docs/harness.md *Ground rule*); new features are built with the
  author present, and questions are welcome (they can spark ideas).
- **A full UI / UX overview comes once most features are shipped**
  (author, 2026-10-17, T-0405): until then forest-ux findings on a new
  feature get small fixes; layout rethinks (deeper levels, where a
  control lives) wait for that overview.

- **Subagent models, effort and turn caps** (author, 2026-10-07, T-0113):
  forest-checker runs Sonnet on high effort (the only independent
  review); `maxTurns` caps at about 2-3x the longest measured run.
  The per-agent list: docs/areas/workflow.md *Subagents*.

- **Faster loop rounds: all three speed-ups** (author, 2026-11-30, "All
  three", from the main session's measurement: CI ~1.5 min, pre-push 1-2
  min, rounds 15-40 min, 82 of 294 first reviews were revise - docs,
  verify evidence and missing tests make up most of the faults):
  (1) a maker self-check before the checker (`tasks.py precheck`, run by
  the `built` gate) - the checker still reviews every behaviour change
  (rule 10); (2) the pre-push steps that share no build output run side
  by side; (3) a second loop lane: two workers each with WIP = 1 (L7 holds
  per worker), the second in its own worktree, releases still one at a
  time and one game, so the game and the release are taken in turn.
  Where lane 2 runs (author, 2026-11-30, "just do what's best", T-0508):
  its driving session in the main checkout, which holds the task file and
  the release; its makers in their own worktrees, as every maker's.

- **The QA to-do list holds only what testers still have to do**
  (author, 2026-10-07, T-0007): rendered from the task file (`tasks.py
  qa-todo`: `needs: tester` tasks with a `qa` line), no Done / Later /
  Decided sections ("it clogs the channel"). Testers get only what a
  session cannot do or easily do over the bridge; the rest is a `needs:
  bridge` task for automated checks. Each item says what to do and what
  to expect - past lists asked for things impossible in game, were vague
  about the expected result, or re-asked what a session had already
  confirmed.

## People and saves

- **A GPU driver fault during a bridge test** (author, 2026-10-16,
  T-0382): the tester stops driving and closes the game; windowed
  resolution round trips stay allowed until the live repro (T-0394);
  the author checks the GPU driver.

- **Saves:** every slot is the author's own; Steam Cloud is off. maks's
  saves: Megan in `C:\Users\deter\Downloads\Slot4`, lab / invisible
  section / red elevator in `C:\Users\deter\Downloads\slot5` (starts
  ~840 m from the red elevator; no gold keycard needed - a game bug).
  Swap only with the game closed or at the title screen: rename the
  author's slot to `SlotN.deter-backup`, copy maks's in, afterwards
  delete it and rename the backup back.
  The author does not mind what testers do with the slots (author,
  2026-12-22: "i don't care too much about the saves. use them as you
  will"): one backup of the saves folder per session is enough.
- **QA team** (author, 2026-09-25): ~3 runners (maks among them) test
  features and what the author cannot easily do. Lists go to the team,
  kept light (volunteers; never what the author or the bridge
  confirmed), as a dated `qa/*.txt` (the QA tab shows the newest) plus
  its `docs/tests/` file, **saved verbatim with what each item checks**;
  sent in a plain-text code block numbered `1)` (memory
  `tester-lists-plain-text`). Answers come numbered against the list, per
  tester. First general list:
  [`docs/tests/2026-09-25-qa-v0.24.43.md`](tests/2026-09-25-qa-v0.24.43.md)
  (sxczurass answered 1-5; posted in #general as the QA tab's text on
  2026-09-26, message `1553230858498998286`, so the to-do list can link it). maks's older list
  [`docs/tests/2026-09-24-maks-v0.24.34.md`](tests/2026-09-24-maks-v0.24.34.md)
  numbers 1-6 swing / smash cut, 7 nature guide dump, 8 perf (the QA list
  repeats them as 1-5, 15, 19). Delete a file once its answers are dealt
  with. Never let runners run bridge scripts.

## Plugin

- **A practice restart holds the clock and the player until the first
  input** (author, 2026-11-28, T-0497; narrowed 2026-12-09, T-0570): after
  a practice restart of a timed segment whose clock is running (a
  checkpoint restore) or starts on the first input (the segment's start is
  the `first-input` event, alone or in a list) the run clock stands and the
  player is held in place - not moving at all, also in the air (T-0568) -
  until the runner's first gameplay input, so segmented runs get accurate
  times. A restart to a segment whose clock starts any other way (a start
  zone you walk into, an item, a hotkey, another event) does not hold and
  shows no notice. The game's pause menu opened while held gets the mouse;
  the hold is as it was when it closes (T-0569). The input list is the first-input
  event's (T-0282: any Rewired action but camera look and Esc, plus the
  Horizontal / Vertical axes). On by default, no setting. While held a
  toast says "Waiting for your first move" and the status line says
  "restarted - the clock and you wait for your first move". Never in run
  mode; a Go does not hold. The hold always ends: a death, leaving the
  segment, no input reader, or a cursor on screen for over 2 s with no
  window or pause menu open (the reader would be blind).

- **Zone editor mode** (author, 2026-11-28, T-0492): timed segments' zones
  are made in an editor mode of their own, opened from the Practice tab
  (like Momentum Mod's zone editor), instead of ticking positions in the
  Practice UI, which gets cleaner for it. A box is **three clicks**: two
  ground corners set width and length, the third sets the height. **Grid
  snapping, sizes cycled** by a key (off and a few sizes); how it meets
  the terrain is for a runner's test to settle. Zone colours stay start
  green, checkpoints amber, end red (`Game/ZonePreview`). Zone placement
  from freecam comes with it. Before it: shape buttons keep a zone's place
  and new triggers are boxes (T-0486).
- **Built around LiveSplit** (author, 2026-10-14, T-0336 / T-0338): most
  users are speedrunners who know LiveSplit, so the run timer sits
  **inside the splits panel by default** and can be popped out. The
  splits panel is reworked to feel as close to LiveSplit as possible
  (component order does not matter); info readouts (ASL var viewer etc.)
  can be appended to it or placed on their own.
- **One number, one value; no filler text** (author, 2026-10-14, T-0336):
  a value like the timer carries nothing appended - the delta to the
  comparison is its own value - and text that bloats the screen rather
  than informs goes.
- **Death behaviour defaults to the vanilla game** (author, 2026-10-14,
  T-0316): the Deaths tab's default is whatever the game does on death;
  any other behaviour is an opt-in the runner picks.
- **Developer tab and settings that never contradict** (author, 2026-10-08,
  T-0226): developer-only = the bridge, memory census, benchmarks and the
  experimental features runners would not risk a run on - they live in the
  last tab, *Developer*. The behaviour-preserving performance patches are
  *not* developer-only (Settings > Performance; superseded 2026-12-14 by *No Performance page*). Settings is a tab of folds,
  "clear and easy to navigate". The QA tab stays while the tool is in
  development and **goes at the public release**. Two options that
  contradict can never both be on: one control per setting, a choice of
  one (radio), or picking one disables the other (the Deaths tab's
  *Reload save on death* toggle went for this). The Info box and the
  legacy `locations/*.txt` import stay.
- **Settings' long lists are grouped; developer keys live in the
  Developer tab** (author, 2026-10-09, T-0263 answer (c)): Settings > Keys
  and Settings > HUD's values sit under short headings (the values' headings went with the accepted Edit HUD mock: plain rows, T-0806), and the
  developer-only keys (dumps, type explorer, TAS, QA) are rebound in the
  Developer tab's *Keys* fold, not in the runner's list. Groups by hotkey
  id in `Data/KeyGroups` (an unknown id shows under *Other*, never
  hidden), the values' in `Data/HudLines`. Heading words proposed by the
  builder (tasks/notes/T-0263.md), the author to OK.
- **A quick load during the game's own death cleans it up in place**
  (author, 2026-10-09, T-0248): F7 / a restart / a Go while the death
  plays (the fall, the drag-away, the capture's hanging, the dead cam)
  stops it and undoes its leftovers by hand, keeping the fast restore -
  not a Full load instead; only a death the cleanup cannot end falls
  back to a Full load (a savestate / spot restore; the Deaths tab's slot
  reload in place and Go have no file to load and only log it). The death count a load gives (0) applies to every
  restore in place.
- **Spot edits are saved locally at once; the website only gets what is
  uploaded** (author, 2026-10-10, T-0217 - maks lost a rename, category
  moves and a timed spot's end to a restart): every Practice editor edit
  is written to the runner's own spot file by itself; upload / sharing
  sends only what the runner explicitly sends, so a shared spot is never a
  half-edit. The editor has no Save or Reload button (author, 2026-10-10:
  the file always matches the editor); a write waits 1 s after the last
  edit, at most 5 s while a value is dragged. *(The website half changed
  2026-12-22: a spot already shared follows its maker's finished edits,
  see "Online spots update by themselves"; one never shared still stays
  here.)*
- **Deleting a spot here never deletes it online** (author, 2026-10-09,
  T-0265): the local Delete and *Delete from the website* are separate;
  the owner can add their spot back from the site, edit it and upload
  the changes over it.
- **Look: yellow on black** (author, 2026-10-09): the plugin's window and
  HUD follow the original game's art style - The Forest's yellow on black,
  the same palette as the site (*Site: Look*: the loading screen's yellow
  `rgb(229, 197, 1)` on black). This replaces the redesign draft's
  blue-grey panels and its green accent (`docs/ui-redesign.md`); T-0258
  moves the branch over.
- **Preset themes, the runner picks** (author, 2026-10-11, T-0258): the
  window's colours are preset themes in Settings -> Theme, all kept - the
  site's colours, pure black, warm near-black, translucent black, the
  first redesign's blue-grey and Catppuccin Mocha / Macchiato / Frappé
  (`Data/UiPalette`). Warm near-black is the default - the author's favourite ("a bias
  towards the soft-mocha style themes"). Customisable colours: after
  v1.0, if this theming stays. **Since T-0593** (the 2026-12-09 *Overlay
  look* answer): the default is the mockup's look, "Plain (the mockup)" -
  square corners, translucent black, white text, capital section headers.
  A config still on warm (the old default) moves to it once, every other
  pick stays (author, 2026-12-12, T-0593).
- **HUD profiles** (author, 2026-10-11, T-0019; Momentum Mod style): a
  profile is the whole HUD - which values show, the column's place,
  Compact, Text size, placed values and their text, the splits + results
  panels (everything Edit HUD sets for them: on / off, place, width,
  rows, columns, lines, decimals, background) - one file each in
  `config/ForestOverlay/hud/` so it can be shared. Switched only from the
  picker in Edit HUD (New / Duplicate / Rename / Delete); the layout a
  runner had becomes `Default` on the first launch.
  The upgrade to the new timer and HUD starts every runner on a fresh
  slate once, **key binds included** (author, 2026-12-13, I-0091: "Yeah,
  I meant keybinds too. It just sort of pushes them to play around with
  the new interface"; this widens the first reading, HUD and timer look
  only): the profile settings and layout, the overlay's hotkeys and the
  extra game bindings go back to their defaults; online choices, the
  runner's name and id and the runs stay; the old profiles are kept in
  `hud-before-fresh-slate` (T-0756, `Data/FreshSlate`).
  Next split (placed or in the column) is the comparison's time at the next split; where
  the comparison has no time there it is hidden, no n / total and no dash,
  and comes back by itself once there is a time (author, 2026-12-14,
  I-0128: "Maybe it's better if it just doesn't show deltas (hides them)
  on a comparison that doesn't have times"; T-0757). The live delta's
  dash off the path (T-0758) is another case and stays.
- **The Map tab is a minor view, kept for now** (author, 2026-10-11, T-0332):
  it mostly repeats the Practice tab as a picture, so it stays without
  growing: no comparison line or ghost on it (redundant; only 100% might
  use one, and whether 100% keeps the map is the admins' call), no 'Only
  cave spots' (a 2D map cannot show caves; no cave view planned). Its look
  follows the UI (mockup A 'slate': UI navy water, grey-blue shaded land,
  thin tan coast); the colours are the builder's call, zone colours used
  by nothing else.
- **Easy to learn, little at once** (author, 2026-10-09, after T-0240):
  the goal is a tool that looks good and is easy to learn without
  flooding a new runner. Less on screen, fewer things to click, is faster
  to learn. Rules on top of the 2026-09-23 / 10-05 ones (one button one
  job, name + toggle with the description on hover, no clipped text):
  - **Settings stay functionally separate.** A setting that serves two
    features is split into one per feature (or a copy of the control
    under each); controls that serve the whole HUD sit together as
    general HUD options. A child setting is not hidden while it still
    does something elsewhere - hidden-but-active settings confuse.
  - **Pictures over instructions**: instructional text a runner must read,
    match up and apply (the Map tab's lines) becomes a legend or a visual
    on the thing itself.
  - **Automatic unless it can lose work**: lists refresh by themselves
    (local ones on change or when the tab opens; site / community ones
    when the tab opens, rate-limited); settings already save on change.
    Anything that creates, overwrites or deletes keeps an explicit button,
    with a confirm or undo when it destroys - nothing saves by accident.
    The author may revise once it is built.
  - **Advanced as a per-tab toggle** (author, 2026-10-09): a tab shows the
    common options; its advanced toggle switches to a fuller version of the
    same menu that is designed and organised in its own right - never the
    old cluttered layout brought back.
  - **One journey, one place**: starting a timed segment today takes the
    Practice tab (spot, then the savestate list on its right), then the
    Runs tab (practice mode on, Restart to arm) - the author's example of
    what to fix. On-screen panels resize and move by dragging, not +/-
    buttons (the splits panel), as modern apps do.
    **Decided (author, 2026-10-10, T-0256; options in
    `tasks/notes/T-0256.md`):** a pinned start strip on top of the
    Practice tab for the selected spot (Restart, a copy of the Practice
    mode toggle, the run state); a runner's Restart on a timed segment
    turns practice mode on and says so; the label stays `Restart` (no new
    "Start"); F7 and the Runs tab's Restart follow the spot selected in
    the list. Follow-ups (author, 2026-10-10): Go on a list row selects
    it too (T-0271); the strip says only what helps - why Restart is
    greyed or refused, nothing beyond the name for a plain spot (T-0272:
    "if it has nothing useful to display, then don't show it").
  - **Overlays are set up where they are shown** (author, 2026-10-10,
    T-0257): a component whose purpose is to be on screen while running
    (the splits panel, the results panel) is switched on and set up in
    Edit HUD mode, moved and resized there by dragging, and not drawn
    again inside a tab ("you cannot have it up while you are running";
    the redesign removes useless clutter from the UI). Goal: easy like
    LiveSplit, and out of the way once configured. A panel a newcomer may
    not know (the results panel) says on screen what it is, so it is not
    left off out of doubt. The runner name goes to the Runs tab's *Upload
    to the website*; the PB / golds "when set" line tops *Attempts*
    (provisional - forest-ux reviews it in game).
  - **The results panel has its own decimals, 3 by default** (author,
    2026-10-14, T-0337: an 11.197 PB read "0.02 slower" against 11.22 at
    2): `[Splits] ResultsDecimals`, set under Results panel in Edit HUD;
    the splits panel's Time / Delta decimals stay its own (default 2).
    The big time and the load-removed one keep 2 at least (T-0859: a
    whole-second final time reads as a tie). A finished run on screen is
    written again when the option changes (T-2521).
  - **A timer delta that rounds to zero has no sign but keeps its colour**
    (threads' choice, 2026-12-24, T-2521; the author's grey `0.00` of T-0922 is
    the Practice page's): timer, finish screen, line marks. Green `0.00` is a
    real gain too small for the decimals, gold still means the best segment;
    level to the millisecond is uncoloured. The live delta (in its split's
    cell, or placed) is rounded to 0.1 first, so its `0.0` is uncoloured. More decimals than the option
    says were not used: the column would change format row by row.
  - **The HUD is a column of values** (author, 2026-10-10, T-0018): every
    ticked value shows; by default in one column at the top left in the
    pre-overhaul box's order, title first (on by default), no backing,
    closing up when a value is not showing. A value is dragged out of the
    column in Edit HUD to sit anywhere and dropped back on it (or
    right-click / *To column*) to return. Values only, no labels - the
    runner adds their own text before / after each value (a line holding
    several labelled values, the 100% totals, keeps its labels). The
    *Info box* option and the *own* toggle are gone.
  - **Flags, not headings** (author, 2026-10-10, T-0018): what changes the
    game is a list of short orange names (`god mode`, `fast save loads`,
    `half-rate shadows`...), no "ON NOW" heading; a used practice tool is
    its short orange name (`test bridge`, `teleport`), no "PRACTICE" word,
    no count, nothing while clean ("it's already obvious the settings are
    on the screen as flags"). Icons later (their own task). This narrows
    the honest labelling above: the flags stay sticky and always drawn.
  - A UX reviewer agent (`forest-ux`, T-0252) checks every redesign task
    and every feature that adds much UI; the author's rules are a floor,
    not the whole list - it brings in established UX guidance.
- **Performance switches need no sign-off** (author, 2026-10-08; the
  admins agree): a switch that helps and is tested not to change any game
  mechanic or logic runners rely on for fair, consistent timing ships on
  by default. Off-limits only if the same run would come out faster with
  the tool. Load-time cuts are always fine (they make the game more
  consistent for everyone). Looks (e.g. how particles draw) are not a
  mechanic.
- **Runner spots keep their start state on the site** (author,
  2026-10-08, T-0194): whether a spot uses one is the creator's choice.
  **Only the spot's owner** gives a route its state (author, 2026-10-08:
  a new state = a new route, so the owner updates it by uploading again;
  admins keep only the site moderation - deleting a spot drops its
  states; no separate "delete a state" for admins).
- **Naming** (author, v0.24.27, UI only - config keys and log lines
  unchanged): **Quick load** = restore in place, **Full load** = with a
  scene load; the death option is **Reload save on death**. Plan: polish
  Quick load to parity, keep Full load as the escape hatch. **Quick load
  is the preferred, default restore** (author, 2026-09-26): a runner's
  report about "savestates" means Quick load unless it says otherwise.
  **Checkpoint dots** = the comparison line's dots / labels row in Run
  options; **Checkpoint states** = the restart-from-here saves (author,
  2026-10-16, T-0402: one word for one thing in the Runs tab).
- **Decided:** a Quick load gives back the capture, not what a Full load
  does where the save is silent (author, 2026-09-25: "if a bush is cut
  and it was saved that way, then the savestate should respect that";
  gotcha 35). Greebles likewise, restore-only - normal play untouched
  (author, 2026-09-25). **Mirror essentially everything** (author,
  2026-10-18, T-0411 / T-0066): a restore removes anything made after
  the capture and keeps gone what was taken before it; Full load (which
  can still replace pickups) is the fallback, Quick load the gold
  standard once its gaps are ironed out. In Creative with "Allow enemies" off (or
  Peaceful), respect the game's state - no enemies spawned (2026-09-24).
  Runners never see segment ids (2026-09-26, *Conventions*). Community
  entries show under one "Community" category for now - sub-categories
  maybe later; the packs keep their own category (2026-09-26). Box yaw
  yes, tilt no ("probably more of a gimmick", 2026-09-26). The website
  (forest.deter.cloud) will be built by Claude and reads `.foseg` files
  ("do whatever's easiest", 2026-09-25).
- **Performance patches (author, 2026-09-26):** behaviour-preserving
  ones ship on by default; anything that changes the game (timing a
  runner can feel, what can happen during a load) may still ship, but
  **off by default under a clearly labelled "Experimental /
  gameplay-altering" section** of the Performance patches, and only when
  it genuinely improves performance or playability. "True to the game"
  is the default; the label is the rule when it is not. The author
  prefers **direct patches** over tuning settings (a settings sweep
  only "if it's light on usage").
- **Splits and comparisons** (author, 2026-09-27): a LiveSplit-style splits
  table on screen (movable, F5 hides) + in the Runs tab; every LiveSplit
  column, each toggleable; one comparison setting (the Runs tab's Compare
  to, + best segments) drives table, delta, ghost and lines. Attempts get
  their split times saved and a runner identity: **the Steam name by
  default** (editable; new users would never set one), keyed on a stable
  id so a rename does not split one runner in two. Other runners' attempts
  (`.foseg`, community, later the website) are comparisons only, never in
  your PB / golds; only the same route compares.
  The id is a **hash of the Steam id** (a plain one links to the Steam
  profile from public files); non-Steam copies get a random id.
  **Superseded (T-0478, author 2026-11-17, *Refactor and race build*):**
  a random id per install; the site moves an existing runner's rows once. Community
  spots: **approved by the author for now**, runner-managed and hands-off
  later. Run uploads: off until the website is live, **automatic** after
  (author, 2026-09-27). Spots stay curated in the repo; runs go to the site.
- **Teleports and the endgame** (author, 2026-10-03): Go / tp behave
  like the game's own developer-console teleport - if the console does not
  load the endgame there, neither do we (a Go into the lab from a save
  without it loaded still falls through; that is the console's behaviour).
  Exceptions only for what would bug / break (ending a ride or rope in
  flight, the areas left behind); **never restore elevators or other
  savestate state on a plain teleport** - "it sort of bleeds savestate
  functionality into a teleport". A ride under way is stopped on Go / tp
  (ElevatorKeeper.StopRides), nothing is put back. The console's `goto
  <target>` fires the endgame box's crossing within 150 m of it (sets the
  endgame flag, never loads the lab without the door) - our Go keeps / sets
  the flag in the vault entrance, the same in effect (game-notes *Speedrun
  tech*).
- **Dropped:** the stats-only start state (author, 2026-09-25:
  "over-engineering what we currently have with quick and full load
  savestates") - do not propose it again.
- **Keep loaded** (author, 2026-10-08 / 10-10, T-0212): a spot can load
  its start state once and then restart cheaply (teleport + the player and
  the endgame movers put back) - a general option, not lab-skip specific;
  a toggle on the Start state row named *Keep loaded* (a toggle is "kind
  of annoying, but it works"). The state must reload by itself when the
  world no longer matches: **any scene load or unload** since the restore
  (chosen over "the areas line differs"), and a death or another load.
- **A run starts on the first input** (author, 2026-10-10, T-0282): any
  input but the pause menu (Esc) and the camera starts it - the inventory,
  the book, sprint alone all count ("any other input means intent"); the
  velocity start `moving` goes (it existed only because the LiveSplit
  autosplitter cannot read input). Stored `moving` starts become
  `first-input` and their old times **retire** through the route
  fingerprint (the start moved).
- **Unity's own errors go into every session log and report zip, and a
  crashed session's log is kept beside its crash folder** (author,
  2026-10-10, T-0276: "yes" to both): `Unity:` lines (errors, asserts,
  exceptions, rate-limited) + `logs/unity.log`; at the next launch a Unity
  crash folder gets `ForestOverlay-LogOutput.log` + `ForestOverlay-unity.log`.
- **Paint, like KSF paint** (author, 2026-10-10, T-0219): freehand lines
  where the crosshair hits, **hold** keys (an F-key is "uncomfortable"):
  paint Mouse 4, erase Mouse 5 (near the crosshair), undo X (last stroke;
  Z was asked for but is the game's RestKey), Clear all in Settings ->
  Paint; not append-only. Saved **per spot**; with no spot selected kept
  for the session only. **Practice mode only** ("too much if it's allowed
  in runs"). Colour = 8 swatches + a size, in Settings. A small crosshair
  while a paint key is held (author's idea).
- **A Quick load keeps the game's forced GC** (author, 2026-10-10,
  T-0280: "whatever has the least visible impact for runners while
  playing"): the `GC.Collect()` at the end of `LevelLoader.Load` hides
  inside the restore's hitch; skipping it moved a collection into play
  4 s later (tasks/notes/T-0202.md). Do not propose skipping it again
  unless per-restore garbage drops far below the collector's trigger.
- **Picture-only perf cuts can ship on** (author, 2026-10-10 / 10-11,
  T-0277): "visual-only changes are fine as long as performance improves;
  it must be ONLY visual (no collision / AI / mechanics change)". The
  surface world off in caves ships as a `[Performance]` switch **on by
  default**, though from a cave mouth the outside ground and distant trees
  are missing (chosen over off-by-default and over a distance-to-mouth
  test). Not in the endgame (Claude's narrowing: the lab's exits and
  endings show the outside). **Stays on in run mode** (author, 2026-10-11:
  not Experimental, so run mode does not suspend it).
  **Superseded for this switch** (author, 2026-11-23, T-0485): off by
  default ("Default it off"), new key `CaveSurfaceHide`, the old
  `CaveSurfaceOff` dropped without carrying its value over. An Any% out of
  bounds route leaves the player in cave state with the surface in view,
  and the ground vanished for a runner; chosen over a terrain-height test
  and over suspending it in run mode only.
- **A setting does exactly what it says; else each thing gets its own
  toggle** (author, 2026-10-11, T-0326: "update on startup should do just
  that - everything should have an individual toggle if it isn't clearly
  communicated"). `Community.UpdateOnStartup` off = nothing fetched at
  startup.
- **Always-on HUD lines look like the game's own messages** (author,
  2026-10-11, T-0325; *replaced* 2026-12-13 by *A lean HUD by default*
  below, built in T-0739 - the lines are gone): ON NOW, the practice marker and the run code move
  toward the game's bottom-left pickup-message style, reusing the game's
  code, rather than orange overlay text. Feedback adds no clutter (T-0321:
  a short result line, not a panel); text sizes follow docs/ux.md check 25
  (T-0324). Details (author, 2026-10-15): where the game hides its grid
  (inventory open, its HUD off, cutscenes / sleep) the lines fall back to
  overlay text in the same spot, so a recording always shows them; ours
  sit at the top of the stack, the game's passing messages under them
  (author, 2026-10-19, T-0438; was lowest); no "ON
  NOW" title line, but higher contrast than the game's plain yellow so
  they are clearly visible - if that turns out a gimmick or still hard to
  see, something else; the input overlay's default moves out of the
  bottom-left corner (it covered the game's own messages) - to bottom
  centre, and a saved layout still exactly the old default moves once
  (anything a runner placed stays). "Run code" = run mode's line in the
  marker; the anti-splice code box stays big and centred (video
  readability). An icon makes them distinct from the game's messages
  (author's ask; builder's pick: the game's "cog" on ON NOW flags,
  "Rewind" on the marker).
- **A lean HUD by default; the bottom-left lines are sunset** (author,
  2026-12-13, the UI polish pass, docs/ui-pass.md system 1). Functional
  minimalism: by default the HUD is the FOREST OVERLAY title line top
  left and everything else is vanilla; more values are the runner's
  choice in Edit HUD. The orange / yellow lines in the game's
  bottom-left message list (ON NOW flags, the practice marker, run
  mode's NOT VALID line) go: "it just adds more to the screen, but it
  doesn't really serve that great of a purpose" - they began as a flag
  on the session, and the run report and the NOT VALID mark at the top
  now carry that. The small multi-line status text under the title goes
  too. This replaces *Always-on HUD lines look like the game's own
  messages* above (built: T-0739, T-0740). Still open with the author (ui-pass.md): how a
  runner is told why a run is not valid, and what a practice session
  shows in their place (rule 12 keeps a label).
  Answers the same day (mock `docs/mocks/T-0712-hud.html`):
  - **Practice says PRACTICE in the title, and nothing else.** Whenever
    the practice file is installed the title line reads FOREST OVERLAY,
    the version, then PRACTICE (so the version is still read; the run
    file's title has no annotation - it is the main tool); the practice
    tool shows no practice warnings (no ON NOW
    flags, no marker lines). The run file holds no feature that could
    cheat a run, so it needs no such flags by design; the Dev build's
    test bridge is an edge case no runner meets. This is rule 12's
    label from here on. Naming a switch that is on (god mode on a
    survival spot) is not needed; a spot forcing settings from its
    start state's conditions is an idea, not a decision (inbox).
  - **The centre Speed value leaves the default** ("a bad habit of mine
    from Momentum Mod"); it stays in Edit HUD.
  - **The timer and its splits show by themselves** while a run is
    armed or running.
  - **Why a run is not valid: a third line in the code box** (mock rev
    1's option B, "probably the cleanest solution"): the reason in a
    few words under RUN n - NOT VALID, the box no wider, for the rest
    of the run, so a runner reads it whenever there is downtime. A line
    at the moment risked a distracting false alarm and a Forest run has
    no pause to re-read it. The results panel lists every reason.
  - **PLAY with a problem opens a warning box** (the author's idea):
    the Runs page stays as it is; clicking PLAY while something would
    invalidate the run opens a box like RULES - the run will not be
    valid, the reason - with BACK at the left and PLAY ANYWAY at the
    right, as the menu has them. **PLAY is never locked** ("we don't
    want to lock runners out"; a false alarm must not stop a runner
    playing). A run wrongly marked not valid is for an admin to review
    and approve on the site, and such cases are what the checks learn
    from - his meaning of "continuous learning based on runs" (T-0548;
    how is not designed, inbox).
  - **A placed value with nothing to show is hidden** until it has a
    value (no dash), and a placed value can be the number alone, its
    heading optional: the splits panel often shows the same anyway.
  - **The timer and splits look like the replay viewer's panel**
    (`docs/mocks/T-0545-watch.html`), which the author finds a lot
    nicer than today's.
  - **The timer is lean by default and customised like LiveSplit, with
    less to learn** (author, 2026-12-13, mock
    `docs/mocks/T-0712-timer.html`): the default is the splits with
    times and deltas against the comparison, and the clock; the
    category is the title with the comparison under it. Every summary
    line is its own setting, as are columns, decimals, backdrop opacity
    and colours ("people like to customize their timers to their
    preferences"); runners trend to transparent timers, so that is a
    supported look, the current split keeping a background. After an
    abort the panel stays until the next run starts. The results panel
    keeps best possible time and attempts, shows each fact once (no
    delta beside the time, no run number beside the attempts count) and
    offers the run's page on the website. A whole run of one split (a
    spot with no checkpoints) has no splits table and no best possible
    time, each only repeating the big time; its delta is a DELTA line over
    attempts, not beside PERSONAL BEST (author, 2026-12-22, mock
    T-1274-one-split.html B, T-1274).
    Later the same day (mock rev 3c): an aborted panel is not dimmed
    (ABORTED in red, a grey stopped clock); two transparent layouts a
    runner picks, the panel with no backdrop and a compact right-aligned
    list; the runner sets how many splits show at a time (the rows
    follow the current split, the last split pinned), and column
    headings are an option. The results panel is customised the same
    way, names what its deltas compare against, defaults to split time
    and delta, never fills the screen (it scrolls on the up / down
    arrows, held to keep scrolling: "a lot of people nowadays have
    TKLs") and can be hidden and shown again on a key. The cursor is not
    unlocked in play for any of it. A live delta (I-0083), if built,
    sits in the current split's delta cell, or is placed freely.
  - **Edit HUD is a list beside the live element** (author, 2026-12-13,
    mock `docs/mocks/T-0712-edithud.html` rev 1b: "nowhere near as much
    bloat as the current one"; kept "for now", more feedback once he has
    used it): a HUD element's settings live in Edit HUD; picking the
    element opens its options at the left while it is live where it is
    placed, "so runners can tweak and tune it visually with instant
    feedback". What sits under the timer's clock (summary lines, values
    placed in the timer) is one list the runner orders. The timer stays
    on screen while the finish screen is picked. "Timer" / "Splits
    panel" and "Finish screen" / "Results panel" are the same things;
    the name is not a concern. The resize handle (the author, later the
    same day, mock rev 3b): no yellow square; the picked element has a
    dashed accent frame and any edge or corner of it sizes it; elements
    not picked have no frame.
- **The input overlay shows the real keys** (author, 2026-12-13, mock
  `docs/mocks/T-0712-edithud.html` rev 3-3b, T-0746; his reference:
  github.com/girlglock/input-overlay): the keys as one keyboard-shaped
  block, faint until held (the replay viewer's style), not the game's
  action words ("difficult to process"); a new runner should read it at
  once and configuring should be neat (few rows; a key is added by
  pressing it). The mouse is square tiles the keys' size (M1, M3, M2)
  stacked flush beside the keys; the game's action in small text under a
  key is an option, off by default. Lighting by game action, per-tile
  placing and the mouse-movement box leave; an OBS source and mouse
  movement are ideas for after v1 (I-0084). This replaces the
  game-input default of T-0361.
  - **No themes in 1.0** (author, 2026-12-13, UI pass system 4): "we're
    going to drop themes for now and revisit them after 1.0 and once all
    the UI work is done". The plain look (T-0593) is the only one; the
    theme list leaves Settings. A config on another theme moves to plain.
  - **Settings is pages, and says it with the design, not with words**
    (author, 2026-12-13, mock `docs/mocks/T-0712-settings.html` rev 5a,
    four reviews): a waiting row turns yellow, clashing rows turn red,
    an x removes and a + adds, no box nested in a row, numbers as a
    slider with the number, no extra word beside a key ("runners having
    to read things for UI that could be described visually is a lot
    more taxing"). Key remaps are key to key, never a key to a game
    action, one target per key, any input (T-0589). Everything that
    sends something online is in Settings > General, one switch for
    runs and attempts, all off until ticked; a new install is asked
    once, in one box. Deleting your runs asks for a typed phrase. The
    name comes from the speedrun.com sign-in. In the practice file,
    runs merge into practice (direction only, not designed).
- **Edit HUD snapping** (author, 2026-10-11, T-0020): a dragged piece (a
  placed value, the column, the splits / results panels) snaps within ~8
  px to the screen's 25 / 50 / 75 % lines and to the other pieces' edges
  and centres, a thin guide line at the target while it holds; **Alt**
  held drags freely. The resize keeps its 0.25 steps.
- **Reset profile resets the whole profile** (author, 2026-10-11, T-0303:
  "Everything in the profile"; button renamed from Reset layout, T-0306): values, column, Compact, Text size,
  placed values and their text, the splits + results panels - the look
  of a New profile; asks Sure? first, as Delete.

## Run mode

- **Run mode and anti-cheat (author, 2026-10-02)**: the tool should be
  usable in real runs, with nothing asked of new runners but installing
  it and no extra work for verifiers. Runs start from **preset category
  saves** (community spots), not new games; run mode **locks** practice
  (Reload save on death stays); the title screen is a reset; anti-splice codes
  beside the timer; a receipt for every attempt (resets too) uploaded by
  default (~200 GB server, fine); reports public, never editable; offline
  runs amber; changed game code named by area in plain words; categories
  defined by the moderators on /admin, seeded from speedrun.com's rules.
  Nothing relies on secrecy (open source). Full list and phases:
  [`docs/run-mode.md`](run-mode.md).
- **Anti-cheat comes with the mod, in every build (author, 2026-10-10,
  answering bunt's concerns via maks)**: using the mod = anti-cheat, not
  using it = none, and that is visible on the run. A light build without
  the practice tools would still carry it (T-0291, after the main tool is
  stable). Whether runs must use the mod (light or full) so everyone is
  vetted equally, and how vanilla runs are verified, is the moderators'
  ruling, later.
- **Hold back (author, 2026-10-10)**: a runner can hold back their runs
  and their Discord PB posts - one clear option, easy to find, and it is
  plain when it is on (T-0292, v1.0 group 4).
- **ModAPI sessions are flagged, never refused** (author, 2026-10-10,
  T-0295): "you can flag sessions that detect modapi too" - both the
  sticky marker in game and a mark on attempts uploaded to the site. The
  word is `ModAPI` on the short in-game flag, `ModAPI Detected` where
  there is room (the run flag, the attempt page). Detection is the
  patcher's own (Assembly-CSharp references BaseModLib, `Game/ModApi`);
  UltimateCheatmenu's red tabs are its own UI, not ours.
- **Any other external code is flagged like ModAPI, never refused**
  (author, 2026-10-11, T-0308): "it should be marked for any external DLL
  or anything that is detected during practice" - another BepInEx plugin,
  a patcher other than ours, a DLL from outside Managed / BepInEx core, a
  Harmony patch owned by anyone else; no whitelist. Sticky for the
  session: the HUD's `Mods: A, B`, and `Mods Detected: A, B` on run mode
  attempts, uploaded runs and the site's tags.

## Site (forest.deter.cloud)

Built by Claude (author, 2026-09-25: "do whatever's easiest"); started
after *Next up* 10 (author, 2026-09-27: "get everything done and start
working on the site - i'm pretty excited to see what can be done").

### Decided with the author (2026-09-25 / 27)

- **Spots stay curated in the repo, runs go to the site.** Community
  spots (`community/*.foseg` + `index.txt`) are approved by the author for
  now; later runner-managed and hands-off. The site should be able to
  take a *spot submission* (a `.foseg`) for the author to approve, since
  runners will not open pull requests.
- **Run uploads:** off until the site is live, then **automatic** (author:
  "once the site is live i don't see a reason not to submit the runs
  automatically"). The plugin then fetches each runner's PB for the
  current spot as split comparisons (the plugin side: attempts from other
  runners kept apart from the runner's own, per-runner PB - not built yet;
  `SplitTable` takes any `float[]` comparison already).
- **Identity:** runners are keyed on `RunnerId`, shown by their newest
  `RunnerName`. The id is `r-` + 16 hex digits of SHA-256 over
  `forestoverlay-runner|steam:<steamid64>` (`Game/RunnerIdentity`) - a
  plain Steam id would link to the profile from public files. A rename
  must never split one runner in two: show the name from their newest run.
  Non-Steam copies carry a random `r-` id from the config. (Superseded:
  every copy's id is random since T-0478.)
- **Only the same route compares:** key runs on segment id + route
  fingerprint (`Segment.RouteFingerprint`). A spot edited after publishing
  gets a new fingerprint; old runs show under "older version", never mixed.
- The site can serve the community index as a second URL
  (`Community.Url` in the plugin config, `Modules/CommunityModule`).

### Decided at the start of the build (2026-09-27)

- **Hosting (author):** the author's Oracle free-tier VPS (aarch64, Ubuntu
  minimal), Cloudflare in front (SSL Full), Caddy in Docker (`~/website`,
  network `caddy-navidrome`) as for deter.cloud and music.deter.cloud.
- **Stack (Claude, author: "up to you"):** ASP.NET Core (.NET 10) + SQLite
  + plain HTML / JS, one process, in the stock `aspnet:10.0` container on
  Caddy's network (`reverse_proxy forest-site:8080`, no host port). The
  server **links the plugin's own pure files** (`AttemptFormat`,
  `SplitTable`, `SegmentFormat`, `SegmentBundle`, with the tests' Unity
  shim) - one parser and one splits maths for game and site.
- **Repo (author: `site/` is fine):** `site/` in this repo.
- **Deploys (author asked for automatic):** `.github/workflows/site.yml` -
  test, publish linux-arm64, tarball over SSH to `site/deploy/deploy.sh`
  (a forced command: the key can run nothing else), container restart,
  live check. One-time setup: `site/deploy/README.md`.
- **Uploads:** a token per install (`POST /api/register`, first
  registration owns the runner id; the author can reset a token). Rate
  limits per IP (`CF-Connecting-IP`) and token, 4 MB bodies (20 MB on `POST /api/runs` only, T-0399: a run
  bundle is up to 16 MB). A time under
  0.8 x the route's best (3+ runs) is flagged "under review".
- **First version (author agreed):** browse spots, upload / view runs per
  spot and route, per-runner best with splits, a 2D map with a scrub bar.
  3D terrain after.
- **Look (author):** minimalist, intuitive, The Forest's loading screen:
  its progress bar's yellow `rgb(229, 197, 1)` on black, `#222` backing,
  Montserrat (read from `HUD_Ngui/LoadCam` over the bridge). The logo's
  yellow is the same (229, 197, 0, from the author's cover art); its look
  is echoed with Anton (heavy condensed, uppercase) for the wordmark and
  titles - **not the logo image itself**, plus a "not affiliated with
  Endnight" footer (Claude's advice, 2026-09-27).

## Knowledge bot

Plan and design: [`docs/knowledge-bot.md`](knowledge-bot.md).

- **Paused until it has much more to draw on** (author, 2026-10-10): no
  polishing - the 👎 queue, answer fixes, cards, evals, skill `bot-review`
  - until the bot is trained on the Discord message history and a much
  larger body of Forest information; polishing answers over today's small
  knowledge base is wasted effort. Work toward that bigger data set only
  when the author asks.
- **Audience: the wider runner community**, not only the QA team -
  "understand complex mechanics exhaustively like bomb boosts, axe
  clips, and their deep technical reasoning and why they work and what
  an optimal version of this tech would look like". **Answers of the
  highest quality, so a runner ends with full understanding.**
- **Answer from proof, or say it is not known** (author, 2026-10-08): the
  bot either has the fact - backed by research or code that proves it -
  and answers, or it does not, says so, and the question goes to the
  research queue. No half-answers: "otherwise it's going to be spitting
  out half-answers and the learning process is going to take a lot
  longer". Inferring from the game's code is fine. Answers are clean,
  concise and informative, a short breakdown a runner can follow up on,
  not one mega-message.
  Not known: something "nearby" is shared only when it is relevant and
  benefits the question asked. A possible cause for something unexplained
  only from code, and only when it is certain the code is related to that
  context - otherwise none (author, 2026-10-08).
- **Tone follows the community** (author, 2026-10-08): once the bot learns
  from the Discord history, informal knowledge (inside jokes, memes about
  and in the community) is written and usable; when the context is right
  the bot is "memey", laid back and banters about community members.
  A banter-style question ("when will deter run the game?", queue #42)
  gets a banter-y answer built from what the bot has learned on the
  server about the person asking and the person asked about (author,
  2026-10-08; T-0238).
- **Follow-up questions about previous answers** (author): a runner
  replies to an answer and the bot carries on the conversation.
- **A regular bot** (author: "i would really just prefer a regular bot"):
  a gateway bot, not an interactions-only endpoint. **No public knowledge
  pages on forest.deter.cloud** - "people won't really be using the site
  all that much as the discord". Feedback lives on the bot's answers.
  No `/about` command.
- **Runtime on the Gemini API free tier** - operational cost ~0. The
  author's two Claude Pro plans (our sessions) build the knowledge base
  and the tools.
- **A new Discord application** for it (not the QA bot's).
- **The Gemini API key**: the author creates it (Google AI Studio) when
  the bot is built; store it as a User environment variable like the
  others, never printed.
- **Retrieval is local; the model only writes** (author asked "is there a
  better free model?", 2026-10-03; Claude's call, agreed): search runs on
  the VPS (SQLite FTS5 + the bge-small embedding model through ONNX) - free,
  private, no quota. The writer: **Gemini Flash first, Mistral's free
  "Experiment" tier as the fallback** (any OpenAI-compatible provider is a
  config line); the test questions decide the order with scores.
- **The game's code, decompiled to C#, is kept privately on the server
  and quoted freely in answers** (author: "i'm not distributing it, i'm
  simply describing its functionality ... you don't need to limit how
  much you quote"). It is never served as files or made downloadable.
- **A private copy of the game's Assembly-CSharp.dll on the server** is
  fine (author, 2026-10-03: "as long as it's not being served and just
  used as an informational lookup ... for educating speedrunners").
- **CI evals the bot on the live key, warn-only** (author, 2026-10-07,
  T-0011): a separate key would share the same per-project quota, so
  bot.yml runs a small subset on the live bot's free key after each
  deploy; a low score warns and never holds back a deploy.
- **A paid model is a later call** (author, 2026-10-07: "happy to put
  forward some money ... however first i want the knowledge to be more
  polished with research sessions"); cheap OpenAI-compatible models are
  the candidates. Planned bot reviews: T-0141; runners' reactions in the
  knowledge-testing channel feed them (T-0140).
- **The bot runs on DeepSeek, paid** (author, 2026-10-08, tired of the
  Gemini Flash limits): `deepseek:deepseek-chat@https://api.deepseek.com/v1`
  first in the VPS `.env`'s `FOREST_BOT_MODELS`, Gemini after as the
  fallback; the key is `DEEPSEEK_API_KEY` (VPS `.env` + a GitHub secret).
  **Don't drain it** (author: "make sure you don't spam the bot api"):
  the automatic subset eval after each push stays on free Gemini; the
  manual eval (bot.yml `eval-manual`) runs on DeepSeek only, and only the
  full set once per bot review or named ids once per task fix (a second
  run of the same ids needs a change in between) - never in a loop, never
  "to see if it is stable"; no local live-model runs (bot/CLAUDE.md).
- **Bot tab channels: a save with every box unticked = the bot answers
  in no channel** (author, 2026-10-07, T-0028: "Answer in no channel");
  DMs follow the DM toggle. Settings never saved on the site keep the
  `.env` channels (`FOREST_BOT_CHANNELS`).
- **The CI eval subset carries the answer-length check** (author,
  2026-10-07, T-0090: "Add to CI subset"): short-bomb-fps (with its
  "tell me more" follow-up) and one more short item join bot.yml's
  `EVAL_SUBSET`; still no local live model runs (bot/CLAUDE.md).
- **Bot review (T-0141): the full eval runs on CI by hand, the review is
  triggered by the session-start report** (author, 2026-10-07: "CI, manual
  trigger", "Session-start line"). A `workflow_dispatch` input on bot.yml
  runs the full set or a named list; local live-model runs stay off
  (bot/CLAUDE.md). The session-start report counts new 👎 / partial queue
  items and uses of the bot in knowledge-testing (`/ask` answers, mentions,
  replies to it - not runners chatting: author, 2026-10-08, three reviews
  flagged by chat) since the last review. **Sizes (author, 2026-10-09):**
  new feedback is a quick pass (queue + channel, file tasks, move the mark;
  no eval, no report) and never a `!` problem ahead of plugin work; the full
  eval + report only when knowledge/ or bot/ changed since the last eval and
  7 days passed, or when the author asks (five full reviews on 2026-10-08,
  each 20-60 min of eval wait). Runners
  mostly `/ask` in the speedrun server's general chat, which the bot cannot
  read (its admins have to grant the permission - author, 2026-10-08), so
  the answer log is the better signal (T-0220).
- **Scope: any Forest-related question** (author, 2026-10-07): "it can
  answer any forest-related question, whether it's tech, routing, or
  information about a specific runner" - everything around speedrunning
  the game, the community and its people included. The author will feed
  context from the Discord channels to fill out the community side.
- **Spots: their author's rules** (author, 2026-10-07, T-0152 / T-0153).
  A downloaded or community spot is **read-only** for everyone but its
  author; a runner can still add their own checkpoints on top, for their
  own sub-segment timings. The spot's author can **set settings per spot**
  that hold while it is run, forced off (e.g. debug colliders) or forced
  on: "it's their spot, their rules", so everyone runs it on the same
  playing field.

## Live connection (author, 2026-11-28, T-0490)

- **What it is:** a consenting runner lets deter's Claude session drive
  their game over the test bridge, relayed through forest.deter.cloud.
  Runners still never run scripts: the dev drives, with consent.
- **Practice module** (`IsPracticeOnly`): it marks the session as practice
  and run mode refuses it (a run starting ends it).
- **Consent and control:** a button (*Let deter see my game*) gives a
  6-character code; a banner with Stop is always visible while it is on.
  It ends on Stop, the game closing, or 30 min with no command.
- **Full bridge, guarded while remote:** every bridge command works, but
  the reflection keeps to the game and its engine (Data/LiveGuard: no
  mscorlib / System.*, no ForestOverlay types, no OpenURL / WWW /
  UnityWebRequest / ScreenCapture / AssetBundle.LoadFrom). The checker
  (T-0490) widened it: the receiver of every member use must be allowed
  too, the overlay's own objects are refused, and by name `Invoke*` /
  `StartCoroutine*` / `SendMessage*` / `BroadcastMessage`, legacy
  networking, the clipboard and UnityEngine's other file / network
  types (docs/bridge.md *Live sessions* has the list).
- **No runner token** on the live endpoints: a runner's upload
  registration may be broken; the session's own secret authenticates.
- The site contract, the guard's lists and the plugin's behaviour:
  [`docs/bridge.md`](bridge.md) *Live sessions*.

## Refactor and race build (author, 2026-11-17)

Decided after the independent review ([`REVIEW.md`](../REVIEW.md); its
Addendum has the reasoning). The work is tasks T-0456..T-0483, titled
"Refactor NN" in the order to do them.

- **What verification is for:** a runner can show that using the tool is
  not cheating (an external tool counts as modding under today's rules).
  The claim made to the moderators: a tool run is no easier to fake than
  an unmodded one and comes with more evidence. Never "the tool proves it".
- **Two files, one codebase.** `ForestOverlay.dll` is the run file: no
  teleport, savestate, TAS, input-injection or bridge code in it.
  `ForestOverlay.Practice.dll` is optional and holds the practice tools.
  ~~With it installed run mode locks it as today and the report says so;
  moderators may require it absent for records.~~ **Superseded (author,
  2026-12-08, T-0474): no official run while the practice file is
  loaded** - official runs only with the run file alone (the Race profile
  never loads the practice file). The two are separate tools on purpose:
  the run tool is ideally a one-time setup for just running the game
  (its own settings - the timer, splits, HUD and the like - stay freely
  configurable), the
  practice tool is for deeper practice and learning (like Minecraft
  speedrun practice maps: preset spots, IL practice, runners' uploaded
  spots), with no overlap in function. Runners switch between them with a
  game restart (an assembly cannot be unloaded). The practice tool shows
  no run start at all (author, hidden, not greyed). The website installer
  asks whether to add the practice tools (default no: the run tool alone);
  runners can get them from the overlay later (T-0562). Dev
  tooling is in neither release file.
  - **As built** (T-0474, forest-dev, 2026-12-08; the author's answers of
    that day: the practice file is a plain library the run file loads,
    the run report says only "not installed" / "installed, not loaded",
    the updater fetches the practice file, practice-only `src/Data` files
    leave the run file). Maker's choices, open to the author: the
    practice project lives in `practice/` (a second csproj in the root
    breaks a plain `dotnet build`); `PlayerRef.MoveTo` stays in the run
    file because `EndgameLoader`'s hold pins the player with it, and
    `Game/TransformPath` because the Dev run file's `ObjectProbe` uses it
    (gotcha 125); the shared data formats (`SavestateFile`,
    `RunCategory`, `ItemCaps`) stay; a category that forces logs in the
    inventory, item caps or fast building cannot apply them in the run
    file alone (those tools are the practice file's); the installer puts
    both files in without asking. The refused run start's wording is a
    placeholder (`RunModeModule.PackBlockedText`).
  - **The switch, as built** (T-0562, forest-dev, 2026-12-09; maker's
    choices, open to the author / forest-ux): it sits in the Updates tab
    ("Tool:" line, one button, an inline Restart now / Cancel confirm);
    the restart writes a temp `ForestOverlay-relaunch.cmd` (UTF-8, no
    BOM) and hands it to `explorer.exe` so it is not the game's child
    (T-0606: Steam ignores a launch while a child of the game lives, and
    the game's environment turns BepInEx off in a child; game-notes.md
    *Restarting the game from inside it*); it reopens itself minimized,
    clears the `DOORSTOP_*` variables, waits for the game's process to
    exit (up to 60 s) and for Steam to stop marking it running (up to
    15 s), starts it through `steam://rungameid/242760`, and starts the
    exe directly only if the game is not up 90 s later or Steam is not
    running 10 s after the ask; the game then quits. Since T-1750 it does
    not ask a Steam that still marks the closed game running after those
    15 s, starts nothing beside an old game still there after 60 s, and a
    start that fails says what to do; no exe start either while the game
    could not reach Steam (`ActiveProcess` `pid` 0), the same window opens
    (T-2645) (game-notes.md, same
    section; the thread's choices, no `steam_appid.txt` is ever written).
- **Community packs are sunset (author, 2026-12-08):** the repo-curated
  `community/*.foseg` packs and their download go; runners' uploaded
  spots (website spots, Share) and the official preset spots stay - the
  packs overlapped them and cost maintenance.
- **The stable channel is GitHub's "latest" release (author, 2026-12-08,
  T-0475):** CI publishes every tag as a pre-release; the author promotes
  one to latest by hand (`scripts/promote.py`), and the updater (and the
  site's installer, `releases/latest/download`) only ever take what was
  promoted. Testers can opt into the newest pre-release in Settings. Each
  release carries the SHA-256 of both DLLs (its notes and a
  `SHA256SUMS.txt` asset); the updater refuses a download whose hash
  differs or has none published. Wording (author, 2026-12-09): the switch
  is "Test versions"; a refused download reads "vX not installed: the
  download does not match the release" (hash details only in the log).
- **The tool replaces LiveSplit and the ASL.** The in-game timer is the
  timer of record; `.lss` files are only imported.
- **Ranked time stays real time**; load-removed time is an extra figure on
  tool runs (the moderators will not convert old times).
- **Performance patches stay on in runs** when they change nothing but
  waiting and hitches; each one kept needs its row in the moderators' page
  (T-0483). Patches 7, 13 and 14 are deleted.
- **Runs start from the centralised preset saves, through the game's own
  load** once T-0468 proves it; the savestate restore is practice only.
- **Quick load is frozen**: approximate, practice only, no new keeper
  without the author.
- **Reload save on death is allowed in runs** (it only saves menuing; a
  death reload is a reset in practice). Run mode follows Skip the title
  screen again since T-0531 (T-0464 + 45 more reloads proved the paths
  equal; the console's rain bonus is reset first). The revive is a
  practice tool. **Race profile (author, 2026-12-04, T-0554): Reset run on
  death** - the setting is for "you die, run is dead": the death ends the
  attempt (a reset) and the save reloads at once, the boss fight included;
  the tab holds only that toggle and "Reset on the second death instead of
  the first" (the capture), no "The game's own death" row. The Practice
  profile keeps its tab; its spot row became "Reload spot on death"
  (T-0558, see *Reload spot on death*, 2026-12-08).
- **A setting run mode ignores is not shown in run mode** (author,
  2026-11-30, on T-0463's "Skip the title screen" toggle): hide it, no
  note. Run-mode wording and UI questions wait until run mode is built
  out as its own part of the tool; T-0464 is what would let the skip
  help runners. **Refined (author, 2026-12-04, T-0554):** a setting the
  run's category locks or forces is shown greyed out ("locked") with the
  reason, so runners see why it is gone - "a hide is a good solution once
  that's shown" (when to hide after that is not decided yet; T-0558's
  notes). Race's *Reset run on death* is greyed with its one-line reason.
- **Extra game bindings are allowed in runs** as long as one input does
  not drive several actions (T-0462); no report line.
- **Official boards list green only**; amber by a moderator's hand.
- **Privacy:** no run or attempt is sent until the runner says yes once
  (the one-time id move goes out regardless, T-0651); reports are
  private until shared; Discord posts are the runner's choice, off by
  default; a runner id that cannot be traced to Steam, current data kept
  if the move is cheap.
- **Paint stays** (practice file).
- **The bot, the knowledge base and the map tooling move to their own
  repositories** (T-0481).
- **The window should look like the game's own menus** (the pause menu's
  plain list, its font), reached from one entry in the pause menu - after
  the refactor (T-0482). Not a themed skin.
  **The redesign's shape** (the window's size and the old window's end:
  *Answers 2026-12-11*, the window fits the screen) (author, 2026-12-09, on the mock
  `docs/mocks/T-0482.html`): three ways in, a runner's choice -
  modular panels, one window, and a **search menu** (a key such as `/`,
  fuzzy-find any setting or spot, Enter acts: "drop" finds and loads a
  spot called "c6 drop"); the search menu is part of this redesign. The
  pause-menu entry sits in the list, full size, under OPTIONS, worded
  FOREST OVERLAY for now (a nicer name for the tool maybe later; since
  T-0603, OVERLAY - *Answers 2026-12-09* "In game the tool is called
  Overlay"). F2
  stays as a shortcut. Esc goes back out one level, like the game's
  Options sub-screens; a focused text box takes the first Esc (leaves
  the box), the second acts as normal. Every label in capitals. Rows at
  the game's size 12, 14 if too small. The HUD: top-left / top-right as
  quick snaps plus free drag (speedrun.com's "do not cover up the HUD"
  rule leaves the top corners as the safe areas).
  **Reopening** (author, 2026-12-09): when the pause menu closes while
  the overlay is open (not backed out step by step), the next pause
  opens back in the overlay where the runner was, as the game does for
  OPTIONS - "the most intuitive for runners" (`Data/PauseBack.ReopenInOverlay`).
- **During the refactor the loop takes only "Refactor NN" tasks and files
  no feature tasks**; anything it finds goes in as a P4 held under
  `after the refactor`.
- **The Dev build** (T-0472; author, 2026-12-04, on the checker's three
  questions). The dev tooling is compiled into the `Dev` configuration
  only (`ForestOverlay.csproj` `DevSources`), and:
  - **The trajectory preview and TAS live in the Developer tab, Dev build
    only, until rebuilt** (author, 2026-12-04): a release has no Developer
    tab, no TAS controls or keys and no trajectory preview; they come back
    once those features are properly built out.
  - **PrefabList and SurfaceProbe ship**: restores, run starts and Paint
    need them (corrects REVIEW.md's cut table).
  - **A runner's log stays readable without back and forth**: a release
    keeps the `System:` line, the `Perf (30 s)` line (with its Frame lines)
    and the `Stall:` freeze dumps - PerfMonitor, StallWatch and what they
    read (FrameTimer, FrameTimeline) ship, their cost unchanged (that is
    REVIEW.md Top 10 item 9). Only the dev profilers stay out
    (AllocationTracker, GameProfiler, MemoryCensus, LoadTiming).
  - **Lines of a Dev-only feature are hidden in a release** (author,
    2026-12-04): the Flight and Boost HUD lines are not shown in a release
    until the trajectory preview returns or is removed (T-0557).

Module kinds (T-0465):

| Kind | Modules |
|---|---|
| Core | MainWindow, Update, Settings, RunInfo, Inventory (its item caps / logs / fast build move out in T-0470), Collectibles, RunUpload, RunMode, InputOverlay, GameControls, GameFixes (new, T-0458), RunTimer (new, T-0467), DeathReload (the Deaths tab and Reload save on death; split out in T-0554), DisplayMode (borderless windowed, display only, T-0587) |
| Practice | Practice, Savestate, PracticeRun (what is left after T-0467), Deaths (DeathModule: revive, god mode, no stagger, in place - the Deaths tab's practice half), Community, Tas (built in the Dev configuration only, 2026-12-04), Map, Paint, DebugView (freecam; its trajectory preview is drawn by the Developer tab, Dev build only) |
| Dev | Bridge, Dump, Explorer, Qa, LiveLink, Developer (with the trajectory preview and TAS, 2026-12-04), the dev profilers and census (AllocationTracker, GameProfiler, MemoryCensus, LoadTiming) - all in the Dev build only (T-0472); Bridge, Qa, LiveLink, Developer and Tas build into the practice file's Dev build, the rest into the Dev run file (T-0474). The self-measurement (PerfMonitor, StallWatch, FrameTimer) ships |

Added (author, 2026-12-01): Timer (the manual stopwatch) is Core for now -
it may go once timing is automatic, kept meanwhile for timing small things
(T-0525 weighs it; T-0473 no longer deletes it: the tool mimics LiveSplit
for runners, and a quick, messy manual timing is part of that); LiveLink is Dev; ZoneEditor is Practice; Deaths is
Practice until T-0470 splits it (revive, god mode, no stagger), whose
reload-on-death half then goes to Core (done in T-0554: DeathReloadModule) - the run file trusts nothing that
can change the game for the runner.

Run-only file, from T-0467's plan (author, 2026-12-01): the run mode and
upload sections that live on the Runs tab (PracticeRunModule) get their
home in the T-0482 redesign, not a page of RunTimerModule's; the results
panel (golds, deltas, PB chance) comes to Core too - "data is fun to look
at" - so a finished run in the run file shows more than the splits (T-0526).

Proposed wording for T-0457's one-time question (the author confirms or
edits it): "Send your timed runs and run attempts to forest.deter.cloud?
Other people can see your runner name, times and route. You can change
this in Settings." with **Yes, send them** / **No**.
**Confirmed** (author, 2026-11-24): the last sentence is "You can change
this in the Runs tab." (the switches live there), and the question
replaces the window's tabs until it is answered (not a banner). Keys
`Site.SendRuns` / `Site.SendRunAttempts` (off) and `Site.AskedToSend`;
the old `UploadRuns` / `SendAttempts` are dropped, not carried over; a
switch ticked by hand in the Runs tab counts as an answer.

## A tool that grows with the runner (author, 2026-11-30)

From a talk with a new runner (who uses savestates and the collision view
and nothing else, and found the Practice tab too much to learn). Tasks
T-0510..T-0515; the open questions are parked on them.

- **Bare-bones by default.** A new runner sees a minimal tool; features
  are switched on as they want them (a one-time feature setup, changeable
  later) and a Basic / Advanced split hides the rest. Missing out on a
  feature is accepted: a runner who wants more goes looking.
- **Click a button and it works.** Coordinates, raw numbers and sliders
  are not for the average runner: they go behind Advanced or are replaced
  by a direct action (zones: one Edit zones button into the zone editor,
  T-0492, instead of the Practice tab's zone controls).
- **No < > arrows to pick from a list**: a dropdown with a type-to-filter
  box (a search alone needs the runner to know what exists).
- **Every action shows what it did**, short, where it was clicked - no
  paragraphs on the page (the Paint case: a refusal toast that vanished,
  then a click with no visible result).
- **Practice mode goes** once the practice tools are their own file
  (T-0474): everything in that file is practice or fun (T-0514).
- **Answers (author, 2026-11-30):** the beginner default is spots with
  savestates only; Basic / Advanced is both global and per tab (runners
  take on one feature at a time); the setup is one-time with an easy out
  ("I already know what I'm doing" gives full access); a disabled feature
  loses its hotkeys and HUD pieces; usage-based feature suggestions are an
  experiment behind an on/off switch, never nagging (T-0510). A click on a
  spot loads it - opening the menu is guard enough (T-0511); hotkeys get a
  hold-to-reset guard deep into an attempt (T-0516). Pickers use fuzzy
  search (T-0512). Free wall placement is practice-file only (T-0515).
  Open: modular per-feature panels (Minecraft-client style) vs the one
  pause-menu-style window (T-0482's question).
- **The goal is functional, aesthetic minimalism** (author, 2026-11-30):
  applied throughout the project, not per task - every new or reworked
  surface is checked against it (docs/ux.md *The goal* and *K*). Feedback
  on everything the runner does. Mouse-first controls in modes (zone
  editor: scroll turns, right click undoes - replaces 2026-11-28's R /
  Backspace as the primary keys, T-0523); a mode's keys are a compact
  bottom-right key list naming every key (T-0521). The replay UI is next
  in line for the same pass (T-0524), then every cluttered surface (T-0309).
- **Claude tests in the author's game** (author, 2026-11-30): after a
  release, prove the change in game over the bridge (bridge-test skill /
  forest-tester) rather than leaving the first in-game check to the author.

## One-command install (author, 2026-12-01)

Runners skip "install BepInEx and run the game once" (mostly those who
never used a mod loader), so the install becomes one command. Task T-0529.

- **A one-liner from the site**: `irm https://forest.deter.cloud/install.ps1 | iex`
  pasted into PowerShell; the script is served by the site, so it ships
  with a site push, not a plugin release. No .bat.
- **BepInEx pinned to a tested 5.4.x** (5.4.23.5 x64, SHA-256 checked) by
  its `github.com/.../releases/download/` URL - no GitHub API (rule 4).
  Later: pick the newest 5.4.x through the API for future proofing.
- **One step, no launch**: BepInEx, `BepInEx\plugins\`, the latest
  `ForestOverlay.dll` (the `releases/latest/download/` URL); the runner
  starts the game as usual.
- **The whole README trimmed** (author: "too verbose"): the one-liner
  first, everything shorter.
- **No how-tos in the README** (author, 2026-12-01: "people probably
  aren't gonna read the docs ... they just want the most frictionless
  experience practicing"): the timed-segment walkthrough stays out; the
  tool itself has to teach it.
- **The README again, pictures later** (author, 2026-12-14, T-0764: "super
  concise and easy for new runners to pick up and follow ... screenshots
  ... rather than just pure text everywhere"): numbered install, where to
  open the tool, the tabs, the two tools, keys per tool. Still no how-tos.
  **No screenshots until the UI refactor is done** (author, 2026-12-16:
  "the UI is dated and is still a WIP"): the README ships as text, and
  the shots (T-0765, held) go in once the UI pass has finished.
- **No restart with ModAPI** (author, 2026-12-22, T-1280: "if it could
  somehow automate that, that would be great because that would cut out an
  extra step"): the installer places the update patcher, taken out of the
  `ForestOverlay.dll` it downloaded. How is the thread's choice, not the
  author's: no separate release asset, since these bytes always
  match the plugin and it works with the releases already out.

## Answers 2026-12-01

- **The manual stopwatch stays** (T-0525): for runners who want
  LiveSplit's functionality more fully.
- **Live steps panel wording approved as built** (T-0499): "it's a niche
  feature"; feedback once it is used.

## Answers 2026-12-02

- **Parity sampler (T-0533, author)**: the ~0.36 s frame at each heavy
  snapshot is fine - the sampler is a temporary test tool, never shipped.
  Cannibal AI state and greeble drawn kinds are critical and must be
  captured before the sampling campaign (round 1 left them as gaps).
- **Vanilla parity (author)**: run mode is 1:1 with vanilla, plus every
  load-time and overall improvement possible; practice mode has more
  tolerance but should be as close to vanilla as it can, 1:1 ideally.
- **Run starts through the game's own load** (T-0469): the cannibal
  families re-rolling per reset, as vanilla does, is fine for runs. The
  preset is held however is optimal for saves when the result is
  identical; otherwise the stable form that replicates vanilla exactly.
  Round 2 / 3 (2026-12-02 / 03): a spot is a run spot only once it has a
  Run category and the game's own save (never a capture - "close to
  vanilla" is what runs avoid); a category over a capture restarts as
  practice and the editor says what is missing. The save is made by the
  spot editor's *Save game here* beside the Run field ("save now, then
  use it": the game's own save into its current slot, that file taken
  unchanged). No teleport after a run start; the run-start status lines
  approved as written.
- **Runner-facing text names what the runner needs, never how it works**
  (author, 2026-12-03, on T-0469's wording - "AI verbosity"): no
  mechanism clauses ("the game's own load", "as at a shelter") in status
  lines, notes or hints; log lines and docs keep the detail.
- **Death reload in run mode goes back in game** (T-0531): the in-game
  path (`Resume`), after resetting the title-scene-only clears
  (`RainEffigy.RainAdd` and the rest) so it matches the menu path, and
  only once more enemy samples rule out the cannibal-count bias.
- **Run approval waits on a vanilla-parity proof** (T-0533): before run
  mode goes to the moderators, the whole game is shown 1:1 with vanilla
  from the run preset saves - a read-only sampler (no patches, never
  shipped) is the vanilla side; coverage is everything possible, not a
  fixed count. It gates approval only; T-0531 / T-0469 may still ship.
- **Performance for official runs** (T-0534): the game should run as
  smooth and quick as possible for runners - profile loads and play,
  then exhaust every option (multi-threading, larger engine-level
  patches welcome) as long as game state is untouched; each patch passes
  T-0533's parity check. One that fails it but still helps can go to
  the practice build only; one that changes how the game plays is never
  added, in either build (author: "we don't add it at all. simple").
- **Official runs use no zones** (T-0536, T-0489 answer): every category
  is one start rule (speedrun.com: the timer starts when the player takes
  control with intent to start the run - eating, picking up an item,
  starting a movement) and an end trigger, for accurate and consistent
  start / end; the runner picks their own splits in between. Comparisons:
  pull a previous runner's run from the site and compare it against the
  client's own splits, not the saved runner's splits. In practice the
  zone preview stays as it is (on by default, start green / checkpoint
  amber / end red).

## Answers 2026-12-03

- **Run spots are configured only in the run file** (author, T-0544 /
  T-0539, revised the same day): the practice tool lists official run
  spots load-only - load the run save through the game's own load and
  practise from there, never a run, no Run row, no Save game here. The
  official run version shows only the run UI and a few settings; its
  configuration (Save game here, submit) appears only after an admin
  signs in, and the site accepts the request before a spot is official.
  A capture-only spot is never an official run spot (T-0542).
- **Automatic problem reports** (author, T-0549): any problem the tool
  logs (crash, exception, failed restore / load, every ERROR line while
  the tool is early) uploads a report zip to the QA Discord through
  forest.deter.cloud (the site holds the webhook), only with consent: a
  second, separate question asked beside the send-runs one, off until
  answered. The same problem uploads at most 3 times per install; repeats
  after that are counted, not uploaded. Each report carries enough to
  diagnose it. T-0493 closed until it recurs. **Earlier problems**
  (author, 2026-12-04): a runner who turns reports on after a problem
  (they were off when it happened) is offered once to upload the
  problems they had before; a report that already uploaded is never
  offered again. How many (the author left it to main, data being
  scarce): up to 20 held reports from the last 30 days, at most 3 per
  problem, oldest dropped first.
  **Where the switch lives** (author, 2026-12-11, UX I-0003): its own
  *Problem reports* fold on the Runs tab, beside *Upload to the website*.
  **Bundles** (author, 2026-12-11, after the site's 5-an-hour cap held a
  report back an hour): reports go as bundles - the first problem opens
  one, it is sent 10 min later or at game close, whichever comes first;
  what is not sent (a crash, a close that cut the upload) goes at the
  next launch. One bundle = one zip (each problem's file + one shared
  copy of the logs) and one Discord post listing each problem with its
  count; the site's cap counts bundles.
  **Not reported** (author, 2026-12-27, T-2136): the game's own
  `[Steamworks.NET] SteamAPI_Init() failed`, logged when its exe starts and
  Steam can't be reached. Held reports of only that are dropped. Any other
  Steam error is still reported.
- **A death reload in a run ends the attempt** (author, T-0552): in a
  run started from a run spot, Reload save on death ends the attempt -
  reloading the save is starting the run from scratch, a new attempt.
  Built in v0.24.435 as the run spot's Restart; the Deaths tab's wording
  "Next death: restarts the run from '<spot>' (a new attempt)" approved
  (author, 2026-12-03).
- **Run start errors** (T-0543, author left it to main): one plain
  runner line each; the full detail goes to the log for diagnosis.
- **Standard categories may need no save** (author, T-0547): every
  current category is a difficulty + a plane spawn, so a run start can be
  the game's own new game at that difficulty with that spawn, if
  research proves the spawn can be pinned with nothing else changed.
  That would reverse run-mode.md's 2026-10-02 "runs start from preset
  saves" - updated once T-0547 holds. Saves stay for custom official
  runs (events, hunger games: T-0546's advanced mode, every change shown
  with the run; moderators seeing edits is fine) and for loading in
  practice.
- **Run start picks** (author, T-0547): the runner picks the category
  first (remembered; it limits the choices), then the difficulty if the
  category allows several, then the plane spawn - a free pick, no rule
  restricts it; the picker opens on the category's most-used spawn on the
  site for new runners, and the board shows each run's spawn. Control is
  instant: no cutscene, the state vanilla has after it. Detection checks
  a run against its category and never decides it alone (T-0548).

## Answers 2026-12-09

- **A standard run starts as the game's own new game** (author, T-0547
  option A, "for now"): every attempt is a new game at the category's
  difficulty with the picked plane spawn pinned by the game's own
  override (the skipped draw put back), the crash and wake-up
  fast-forwarded **hidden** behind the loading screen, sound muted (about
  5 s a reset). Vanilla-like beats an instant reload; the fast-forward is
  fine as long as it changes nothing else - the T-0533 sampler proves
  that. Generated saves (option B) are not built; the author would like
  to know how they compare with the admin-made premade saves runners use
  today. This holds "Standard categories may need no save" above.
- **The run clock starts on the first intentional input, not at
  control** (author, from the game's rules: the timer starts when the
  player takes control with intent to start the run - eating, picking up
  an item, starting to move). Looking around before that is free.
- **No default spawn** (author): the spawn stays the runner's free pick
  (*Run start picks* above, the picker opening on the category's
  most-used spawn). Spawns get human-friendly names a runner recognises
  (where they are), never the game's marker names (`planecrashPos14`).
- **Overlay look** (author, on the redesign review): the HTML mockup's
  style (docs/mocks/T-0482.html) is preferred - square corners, a plain
  background that blends with the game, no odd colours; the window's tab
  bodies move to it as a follow-up (T-0593). The search menu gets a
  compact key list under its bar, runner key names, a row type tag and a
  help listing every command in plain short lines, never a manual-page
  wall (T-0582). Runs tab: a category dropdown, no developer lines, a
  short category text (T-0583).
- **Starting a run, Momentum Mod style** (author, later): pick a
  category, open it for its board, extra info and replays, press Play,
  loaded in and primed for the start condition - the first input unless
  the category sets another (T-0594).
- **In game the tool is called "Overlay"** (author, T-0603): the window
  title, the pause entry, the title-screen version, notices, the HUD
  title and Settings say Overlay (OVERLAY in capitals); file names, log
  lines, the DLL, BepInEx's plugin name and the website keep
  ForestOverlay.
  *Superseded in part 2026-12-13 (author, T-0709): "Overlay" alone is
  ambiguous. What describes the tool says **Forest Overlay** (FOREST
  OVERLAY in capitals): the HUD's title line, the fullscreen menu's
  title, the title-screen version, the F2 key's name, notices that name
  the tool. A short entry among the game's own (the pause menu's, beside
  CONTINUE / OPTIONS) stays OVERLAY.*
- **The in-game version stays top left, larger** (author, 2026-12-12,
  T-0602): the HUD column's title line, styled as the fullscreen menu's
  title (OVERLAY white and larger than the values, the version smaller
  and grey); the title screen's stays bottom right beside BUILD ID
  (T-0604).
  2026-12-13 (author, T-0709): a fixed element, not themed - no palette,
  theme or HUD text size changes it; the menu title's own pixel size
  (15 / 13 window units); a clean solid stroke and a version that reads
  (Data/Watermark).

## Answers 2026-12-10

- **A death in a run restarts the attempt through the run's own start**
  (author, T-0616): the run file's setting becomes 'Automatically restart
  attempt on death'; in a standard category the restart is the game's own
  new game at the same difficulty and spawn (T-0617). The T-0533 parity
  proof adds the new-game path and drops the run-spot run case (run spots
  are practice-only). Restarting a spot on death stays in the practice
  file (the Deaths tab's Reload spot on death).
- **Time of day and frame rate** (author, T-0613): the time of day running
  0.08% slower at a higher frame rate does not matter as long as nothing
  else drifts - no frame cap is imposed.
- **The load crash waits for the pre-1.0 stability test** (author, T-0612):
  Unity's asset-GC crash at about 1-2.5% of first loads with the run file's
  switches on is filed for later, not chased now; the long unattended A/B
  (defaults vs all off, then halves; tasks/notes/T-0612.md) runs in the
  thorough test just before 1.0.
- **A death in a preset-save run restarts from that preset** (author, for
  now): a custom / event category that starts from a preset save restarts
  the attempt from the same preset on death. Open for change: the author
  has asked the speedrun admins what should happen to preset saves under
  the run tool and how restarts on death should work with them; revisit
  this and T-0598 when they answer.

## Answers 2026-12-11

- **Runners get the pre-1.0 tool once problem reports are robust**
  (author, 2026-12-11): the pre-releases are promoted to runners only
  when automatic problem reporting (T-0549) is as robust and reliable as
  it can be - enough to diagnose any issue that can happen on a runner's
  end. Then runner usage is the external test: aggregate usage data and
  errors to fix issues, find where the tool's UX can improve, and build
  on the feature setup (T-0510) so that by default the tool shows mainly
  the features runners use. Usage data is a new collection (what, and
  under which consent, is still open: inbox).
- **Practising run spawns in the practice tool: later** (author,
  2026-12-11, on T-0544): the practice spot editor lost its Run row; a
  way to practise a run's new-game start may come later, or may already
  be covered by custom splits and checkpoints (inbox).
- **Leaderboards in the run file** (author, 2026-12-11, T-0545 on
  docs/run-file-boards.md): option A - a category board in the Runs
  tab, pick any run to compare against (its times drive the splits and
  the delta) - **with watching replays in game** (more convenient,
  faster, finer replay controls than the site). Modelled on Momentum
  Mod's leaderboards and KSF's, adapted: category -> board with times
  and deltas, scrolling past the top 10 like speedrun.com, filters (top
  times, most recent ...), your own run highlighted or beside the list,
  and a breakdown of another run against *your* splits (where you gain
  or lose). The author wants a mock first. The site's map draws several
  runs at once in this build, and can show a single run alone.
  Replays: raise the sampling to 60 Hz (smoother, fine mouse movement)
  and look for where replay visuals can improve - a follow-up with the
  author.
- **The board and Watch mocks are okayed** (author, 2026-12-11,
  T-0545): `docs/mocks/T-0545.html` and `T-0545-watch.html` as of
  revision 6 (docs/run-file-boards.md) are what gets built. The build
  sizes each dropdown to its options without the mock's spare padding.
- **Draft category boards stay on the site** (author, 2026-12-11,
  T-0545 slice 1, option A): the live site never serves a draft board or
  definition (the 2026-10-11 audit rule stands); to test a board before
  publishing, the Dev build points at a local copy of the site where the
  category is published. No admin token in the game, no `?drafts=1`.
- **Hard Survival runs count on the Hard board** (author, 2026-12-11,
  T-0545): speedrun.com uses Peaceful / Normal / Hard ('hardmode') /
  Creative and nobody runs Hard Survival; a Hard category already
  accepts Hard Survival runs (`RunCategory`), so the boards follow the
  same rule - no separate Hard Survival board or dropdown entry. If it
  is ever run seriously, the moderators make it its own category.
- **The window fits the screen, every tab** (author, 2026-12-11, T-0545
  slice 2, option B over a Runs-tab-only widening): the window is sized
  to the screen for every tab, like the game's own menus, and the tabs
  are refactored and redesigned to the native style over time. The old
  draggable overlay window is phased out. Three modes stay - the native
  game-imitating window, the overlay of draggable sections (modular
  panels) and the search menu (the redesign's three ways in) - and are
  sunset later by how much runners use each (usage data: inbox).
  (Replaced 2026-12-24: *One UI, the search menu on top*.)
- **The one window is a fullscreen menu, before further development**
  (author, 2026-12-11, after the slice-2 review; T-0622): not a window
  almost the screen's size that cannot move, but a fullscreen menu like
  the game's settings menu - the game pauses (single player) behind an
  opaque backdrop, so no click reaches the game; opened by the hotkey and
  by a ForestOverlay button in the game's pause menu. The draggable
  sections and search modes stay for now. HTML mock of the frame first,
  then the build. T-0545's later slices wait for it.
- **The plane spawn opens on the category's suggested spawn** (the
  okayed T-0545 mock, 2026-12-11): it is preselected and marked
  SUGGESTED until the runner picks another; the runner's pick is kept.
  This refines *No default spawn* above (still the runner's free pick).
- **No ghost, line or other drawing in official runs** (author,
  2026-12-11): "we don't want this or any other visual drawings like
  lines in official runs for sure". Option B's ghost is dropped, not
  waiting on the moderators.
- **Replays are the game's, not the site's** (author, 2026-12-11,
  T-0545): the web replay will never feel native, so the replay viewer's
  core (first / third person, the bar with the runner's inputs and
  actions) moves into the run file - one viewer, the practice file adds
  its extras on top - and the input recorder with it, so every official
  run carries its inputs. The site keeps a simpler replay; its replay
  fidelity work is held. Native replays (60 Hz, smooth look, real
  building models, the full body) are a series after T-0545. The game is
  at end of life: game updates are not weighed as a cost.
- **Models on the Max plan** (author, 2026-12-11): Fable does the hardest
  thinking - `forest-researcher` on Fable, high, and the loop's hard tier
  for plugin / research routes to it (it plans, forest-dev on Sonnet
  builds); `forest-checker` moves from Sonnet to Opus, high; building,
  testing, QA and merging stay on Sonnet / Haiku. The unattended chain
  runs overnight (driver on Opus, medium), with an hourly watchdog that
  resumes it after a usage-limit stop. Re-measure with `agent-cost.py`
  after a week.
- **Fable as the advisor** (author, 2026-12-12): sessions consult
  `forest-advisor` (Fable, high, read-only) for design decisions, UX
  calls, architecture choices and reviews only - not for routine build /
  fix work, and never from the unattended loop or chain. It recommends;
  the author still decides (router rule 16).
- **The fullscreen menu as built** (author, 2026-12-11, T-0622 mock
  revisions 1-10; `docs/mocks/T-0622.html` rev 10 okayed, with THEM
  before the pick on a board run's splits). The frame:
  - Plain black backdrop, like the game's Options. A small title row:
    name + version at the left, EDIT HUD at the right in the same size,
    weight and baseline, both 72 units in from their edge.
  - No MODE picker: only the one window. The panels and search modes are
    legacy (author, 2026-12-24, *One UI, the search menu on top*).
  - Tabs at the game's tab size, stepping down when the row does not fit
    (the practice file); the row is centred on a fixed line so the space
    above and below stays even.
  - BACK bottom-left with its ESC key, no X. Esc after F2 goes back to
    the game. F2 at the title screen opens it and Esc closes it (an entry
    in the title screen's list: later).
  - EDIT HUD leaves for the HUD editor over the paused game and comes
    back (HUD simplification: inbox I-0031). The overlay HUD is hidden
    while the menu is open. In multiplayer the title row says the game
    is not paused.
  - Nothing is locked during a run: START RUN reads RESTART RUN and ends
    the run, WATCH ends it with no extra text; the board, settings and
    COMPARE do not end it (100% mid-run needs: inbox I-0033).
  - One left edge for everything; the UPLOAD / SEND PROBLEM REPORTS
    switches sit on BACK's line at the right. One size and weight for
    every action word.
  - Scroll bars: a flat square block on a faint track, no rounding, no
    arrows - IMGUI's rounded bars are replaced everywhere in the menu.
    Rows snap: the wheel moves one row.
  - Dropdowns: the box fits the longest choice; the open list is drawn
    over the box as one panel, the pick on top and the other choices
    under it, no seam; the pick is not listed again. An open list takes
    the first Esc.
- **The Runs tab in the fullscreen menu** (author, 2026-12-11, same
  mock; built inside T-0622, not a T-0545 follow-up - author 2026-12-12):
  - Run setup stays two rows (the one-line text-picker setup was
    rejected); the categories sit on START RUN's centre line at every
    size, with even gaps above and below.
  - Board header: BOARD, then TOP TIMES / RECENT / MY RUNS at BOARD's
    size; no "YOU #23 · time" beside BOARD. The website link sits under
    the board at the right, level with COMPARE / WATCH.
  - Both tables' heading rows share one line. The split list is as tall
    as the board's list, so TOTAL's bottom line meets the board's last
    line; many splits scroll inside the table, header / TOTAL / buttons
    fixed.
  - Row lines: one solid colour (#1f1f1f), one pixel, never doubled at
    any scroll position - every row draws only its top line, headings
    none, each list frame one bottom line, TOTAL only its bottom line.
  - YOU is one row in the board list, not a pinned copy: it sticks to
    the bottom edge while below the view, sits in place at its rank, and
    sticks to the top once scrolled past.
  - No bars in the comparison; the columns get the room. Every column
    left-aligned, headings included, with even-width digits. The VS
    column reads VS BEST / VS AVERAGE / VS BEST SEGMENTS; 4:3 drops the
    BEST SEGMENT column.
  - The picked run's header is one line (#rank NAME date); the big time
    and the vs-your-best line are dropped (TOTAL shows them).
  - Compare to drives a board run's comparison too; this replaces "a
    board run compares to your best" (T-0545 mock rev 5). On a board
    run's splits the columns are SPLIT | THEM | <pick> | SEGMENT, so your
    time sits beside the segment delta it makes.
  - Every delta is from the runner's side: + in red means you lose time
    (a board run's SEGMENT / TOTAL flipped; the board column is DELTA).
    Runner names in capitals.

## Answers 2026-12-12

- **No status lines on the Runs tab for now** (author, 2026-12-12): the
  full-width lines between the setup's line and the board (run mode on,
  a failed category check, Check now, a NOT OK finding) are not shown -
  "I don't think they are useful for runners"; failures stay in the log.
  Replaces "shows the site's category check only on a failure" below.
  What, if anything, runners need there (run mode's line, a first launch
  with no categories at all) is to be discussed later (inbox). With them
  gone the board / picked-run divider always meets the setup's line as a T.
- **The category row when the categories do not fit** (author,
  2026-12-12, inbox I-0041; side mock `docs/mocks/T-0622-categories.html`
  rev 3, option D - "the most future-proof"): START RUN stays on the
  categories' line (moving it to the dropdown row was tried in rev 4 and
  dropped: "doesn't really look too good"). The categories step down
  18 -> 16 -> 14 (the gap with them) to stay on one line beside START RUN,
  as the tabs do; if 14 is still too wide they go back to 18 and wrap onto
  more lines, START RUN on the first line's centre. No category's click
  area reaches START RUN; a name wider than the whole row is cut with
  "...". With speedrun.com's categories today: the 7 full-game ones fit at
  18 at 1920x1080 and wrap at 1024x768; all 10 wrap at both.
- **The HUD hides on the title screen** (author, 2026-12-12, T-0604): the
  HUD hides over loading screens, the new-game black cover and the whole
  title screen. Narrowed by the closing review (author, 2026-12-16,
  T-0779): while an attempt is open a loading screen keeps the title line, the run code
  and the timer, and the title screen the run code and the timer only;
  between attempts and outside a run nothing changes. Only the version line ("ForestOverlay vX.X.X") stays,
  moved beside the game's build number at the title screen's bottom
  right. Why: every UI frame (the HUD, too small today, and the HUD
  customiser) is to move to the fullscreen menu's style later (inbox
  I-0047), so the title stays clean meanwhile. Follow-up (author,
  2026-12-12): the line looks identical to the game's build number - the
  game's own label is copied with the overlay's text, so it is exactly
  BUILD ID's size at every window size (8.4 px at 1024x768; no larger
  floor).
- **Only new-game and run-spot categories run with the run file alone**
  (author, 2026-12-12, T-0574 option c): no by-hand start, Start / End
  run mode go; the practice file's practice-mode switch (F9) and its
  settings go in the same change.
- **Official runs without zones** (author, 2026-12-12, T-0536; notes
  s5b): splits are game events only; the run ends on speedrun.com's rule
  ("the E interact disappears", n/n in co-op), which is the end button's
  frame; a key held when control arrives starts the clock at control;
  every category gets its start and end in this task (standard,
  Bathrobe%, Shark%, co-op, 100% to the community's ruling); no LiveSplit
  import as a stand-in - a runner's own splits come with the split
  editor (mock after the fullscreen menu).
- **Reload spot on death** (author, 2026-12-08 / 2026-12-12, T-0558): in
  the Practice profile one row, "Reload spot on death", replaces "Restart
  the current spot (F7)" (the stored choice is kept). The current spot
  has a start state: it is restored, Quick / Full as the spot says. No
  start state or no current spot, a run spot included: the save reloads
  (author: somewhat redundant next to savestate reloads, chosen to avoid
  confusion; revisit if it feels wrong). A reload on death, spot or save,
  ends the practice run timer's current attempt (author 2026-12-12): there
  is no run mode run in the Practice profile to end, as the practice file
  blocks official runs. Race's Automatically restart attempt on death is
  its own, run mode's end.
- **The new-game start's frame cap: now** (author, 2026-12-12, T-0623):
  fixed before the new-game comparison with vanilla is sampled; the
  start-state hash changes (nothing is published). The comparison uses a
  draft new-game category on a local copy of the site.
- **Pre-releases between milestones** (author, 2026-12-12, T-0610): testers
  keep getting a pre-release (0.25.N) per finished task, loop rounds
  included; runners get a stable release with one grouped changelog at
  each milestone.
- **Hold to restart** (author, 2026-12-12, T-0516, `docs/mocks/T-0516.html`
  rev 1 okayed): past 30 s into an attempt, restart, abort and the run
  file's F7 fire only after a 0.5 s hold (both values are settings); a ring
  fills round the key at screen centre, red for abort; no hint on a tap.
  After an abort the timer and splits stay on screen (when they clear:
  inbox I-0056). Splits customization stays as it is (rows, decimals,
  columns, panel off).
- **Filter dropdowns** (author, 2026-12-12, T-0512, `docs/mocks/T-0512.html`
  rev 1): no filter line for 1-6 choices; letters match in order anywhere,
  only the shown words; the typed text under the pick; Esc closes even
  with letters typed; no unlisted event names; while typing, one flat
  list, best match first, each event's group in grey at the right (rev 2
  okayed). Event splits keep both the
  generic and the per-item events (inbox I-0054).
- **No game hotkeys while the window is open** (author, 2026-12-13, T-0512:
  typing T in a filter line restarted the checkpoint): with the overlay's
  window open only its own keys fire (open / close, search, a tab, hide
  the overlay); nothing that acts on the game or the run. While text goes
  into a box or a filter line (the live session's reply box too, window
  open or not), no key that types fires at all
  (`Data/HotkeyGate`). QA mark and dump also still fire: the maker's pick
  (they only write a note or a file), not the author's. Exception (author's
  QA 2026-12-19 #13, T-0986: "F7 restart doesn't close UI"): F7 restart
  spot fires with the window open and closes it to the game.
- **The Runs tab's divider and an empty board** (author, 2026-12-12,
  inbox I-0025; `docs/mocks/empty-board.html` rev 3 okayed): the
  vertical divider between the board and the picked run meets the
  horizontal line above it as a T, in every state. An empty board shows
  no column headings and no bottom line, only NO RUNS YET. level with the
  right side's line; the right side keeps its PICKED RUN heading and
  reads NO RUN TO SHOW. (no "pick a run" filler).
- **The Runs tab keeps only what the mock shows** (author, 2026-12-12,
  T-0622 review, I-0039 option C): the runner name moves to Settings (set
  once), so the board gets its row back; the grey "Website: on" line is
  dropped (the UPLOAD switch on BACK's line says it); the site's category
  check line ("1 category from the site (checked ..., no change)") shows
  only when the check fails.
- **The player is always held while the overlay is open** (author,
  2026-12-12, I-0040): the Settings switch "Hold player and block game
  input while open" is dropped entirely - holding the player and
  blocking game input while open is simply what the overlay does, in
  every mode. Author: no use case for it off.
- **Later** (author, 2026-12-12): category checks (T-0548) wait for the run
  file's core flow and the UI design pass; custom starts' seven choices
  (T-0546) wait until custom runs are next.
- **Custom starts** (author, 2026-12-12, T-0546; docs/save-editor.md
  *Questions*; still built only when custom runs are next): the model
  agreed (made in the running game, saved by the game, the tool records
  and shows); every row recommended in *Item by item* is allowed, body
  values and day / time set directly too (marked on the sheet) - but the
  author doubts many will use it, so the editor must not read as bloat:
  only for custom / event categories, kept small; looking up / down is
  left level; several start places: a nice idea, not needed first; the
  admin's save never goes into a real slot (their saves stay intact -
  the extra patch is not proved yet); the plane axe at a premade load is
  the game's own start behaviour, how runs have always worked - nothing
  to tell the moderators (2026-12-21: a new-game start gives it too,
  *Answers 2026-12-21* below). On the recommendation (author, same day): the
  item-cap patch moves into the run file, on only while the running
  category sets caps (it only restricts; a run with the practice file
  loaded is never official, so event runs could not use it otherwise).
  The editor lives in the practice file, not behind an admin mode in
  the run file: the run file never carries the add-item / set-value
  calls at all, so nothing in it can give items, whoever unlocks what
  (one exception since 2026-12-21: the plane axe at a new-game start,
  *Answers 2026-12-21* below) -
  the admin link-code sign-in (T-0598) still decides who may submit a
  start, the site checks that token either way. The run file only
  downloads a start, checks its hash, loads it and shows its sheet.
  Supersedes inbox I-0035's "in the run file's admin view"; I-0038 has
  its yes.
- **Category checks** (author, 2026-12-12, T-0548; still after the run
  flow and the UI design pass): a category's banned moves are data (a
  list of the detector's kinds, edited by admins), not text; the runner
  sees a flag at the run's end and on the site, never mid-run (a false
  flag would distract); "learning from past runs" means the checks adapt
  to false positives and negatives, not only a list of what accepted
  runs used.
- **Borderless windowed** (author, 2026-12-12, T-0587): applied live to
  the windowed game (what the Fullscreenizer app runners use today
  does), picked in the game's own Options as a display mode, in both
  the run file and the practice file.
- **Game menu < > settings become dropdowns** (author, 2026-12-12,
  T-0588): baked in, no toggle (a general QoL change; runners' views
  mixed); every one of the game's option menus, not one page; no click
  passes through an open dropdown to the menu below.
  Replaced by the closing review (author, 2026-12-16, built T-0780): no
  box; the overlay's rows, two choices as two words, the in-place list
  with typing on the value (`docs/mocks/T-0588.html` rev 6). Earlier:
  How they look and work (author, 2026-12-13, `docs/mocks/T-0588.html`
  rev 1 reviewed, rev 2 holds the answers): the game's own dark box and
  centred value are kept, a small caret where the right arrow was, the
  list over the box in the same look; a setting with two choices flips
  on one click, no list; Left / Right do nothing - Enter (A on a
  gamepad) opens the list, Up / Down move, Enter / A picks; the typed
  letters are shown yellow in every match ("a nice little UI touch" he
  liked in the tool's own dropdowns). The earlier rules apply: filter
  line past 6 choices, the first Esc closes the list.
  Review in game (author, 2026-12-13, T-0701): the chevrons look rough
  ("lines through them", seen throughout the UI) - one anti-aliased
  chevron everywhere; an on / off row is a button, so no chevron; keep
  the game's own rows - no white outline of ours, hover tints the value
  text only; the display row reads WINDOW MODE with FULLSCREEN /
  WINDOWED / BORDERLESS (display only, the game's items and indexes stay);
  T-0698 answered: GHOST BUILDING TINT and LANGUAGE become our dropdowns
  too (the tint list shows names until the colours are read from the
  game, never our box over its swatch); the tint's preview colour reads
  dim since our changes - investigated in T-0701.
- **Bot finder** (author, 2026-12-12, T-0591): it answers all of spots,
  categories, routes, runs / times and runners; built together with the
  other bot tasks when the bot work resumes; the KSF finder is studied
  then.
- **speedrun.com runs on the category boards** (author, 2026-12-12):
  the boards (site and the run file's in-game board) list speedrun.com's
  verified runs ranked in with the tool's runs, each marked and linked
  to its speedrun.com page, with no replay or split deltas. One row per
  runner, their best time; once a runner has a tool run as well, the
  tool run is preferred for the data and the speedrun.com link is kept.
  The site polls speedrun.com to stay current. Still open: what a final
  run submission looks like with the tool.
- **speedrun.com account link** (author, 2026-12-12): a runner links
  their speedrun.com account on the website (not a moderator, not a name
  match - a name can be anyone's or left blank). One row per runner on
  the boards comes from this link, and a linked runner's name is their
  speedrun.com name, so the runner name field goes for them. How the
  site proves the account is theirs is found from speedrun.com's API
  first (T-0639); it goes with the runner id rework (T-0478).
  **Identity** (author, 2026-12-12, on Claude's proposal): the random
  runner id (T-0478) stays the site's key for every runner; the link says
  "this id is speedrun.com user X" and a linked runner shows under that
  name, one row across installs; an unlinked one keeps the in-game name.
  **A reinstall is the same runner** (author, 2026-12-21, T-1059: a fresh
  install "forgot who I was"): id and token are also kept outside the game
  folder; ids already split are joined by an admin, and the author's three
  `deter` entries become one (his pick on a decision card).
- **Private attempts and secret runs** (author, 2026-12-12, T-0650 /
  T-0292): a finished attempt is public as before; a reset, closed or
  unfinished one is seen only by its runner (and admins). Secret runs
  are the hold back switch (T-0292, its design answered 2026-10-11):
  attempts still upload live for the evidence, stay off every list and
  Discord until the runner releases them, with their own dates.
- **Runner sign-in on the site** (author, 2026-12-12, T-0652; chosen over
  a key in the link and over no browser view): a runner opens their own
  private attempts in a browser signed in as them. Claude's pick of the
  how: the game's Settings > Network > *Sign in on the website* opens a
  one-time link (2 minutes), no password.
  **The link asks "Sign in as X?" first** (author, 2026-12-23: "Sign in as X
  is okay I guess, but people shouldn't be sharing the links in the first
  place"): a link somebody else sent signed its reader in as the sender with
  no question. Not asked when the browser is that runner's already.
  **Plus an optional speedrun.com key** (author, 2026-12-12, T-0653, after
  weighing that the key acts for the runner on speedrun.com's API and that
  speedrun.com has no OAuth): a game-signed-in browser links the account
  by pasting the key once; any browser then signs in with the key. The
  site checks it with speedrun.com once and never stores or logs it.
  Later idea: automatic speedrun.com submission from the game, the key
  kept in the runner's own settings (inbox).
  **The send's design** (author, 2026-12-19, project thread *Mock the
  speedrun.com send box*, `docs/mocks/T-1010.html` rev 2, T-1010; the
  after-a-run and Runs tab screens "look great", the Settings form picked
  on a decision card): the finish panel gains one key, SEND TO SRC, shown
  only for a valid official run of a speedrun.com category with the send
  on and a key saved; it opens a keyboard-only box (CTRL V pastes the
  video link, ENTER sends, ESC leaves) that lists category, difficulty,
  time and date and answers in place (AWAITING VERIFICATION, or NOT SENT
  with speedrun.com's reason). The same box opens later from the run
  picked on the Runs tab, where a sent run shows AWAITING VERIFICATION or
  REJECTED with the reason and SEND AGAIN. Settings > GENERAL gets a band
  SPEEDRUN.COM under SENDS TO THE WEBSITE: a Key row (GET KEY / PASTE,
  the key never drawn) and a *Finished runs* tick, grey until a key is
  saved. **Pasting the key also links the account** (option B, chosen
  over a key that only sends): the website step and RUNNER's SIGN IN row
  go; the x removes the key from the PC and the link stays. The key is
  never logged or put in a problem report. Built (T-1010, Claude's picks
  where the mock left a placeholder): the finish key is F8 (the mock's F6
  is the practice file's Save spot); the time goes as real time (*Ranked
  time stays real time*), on PC, with the category's subcategory value
  and no comment; a runner who sends nothing to the website yet is
  linked once its first send makes the account.
  **Changing a sent run** (T-1033, T-1037; mock `docs/mocks/T-1033.html`
  rev 2; author, 2026-12-20: "the cleanest solution is to delete the
  submission and re-upload it"; 2026-12-23: "speedrun.com follow-ups seem
  fine too - i'll work deeper through everything again later once it's
  built"): a run that waits for verification has EDIT on the Runs tab. It
  opens the sent box: DEL asks once and deletes the run from speedrun.com
  (it stays in the game), another link and ENTER deletes it and sends it
  again. A verified run is never touched from the game. **Only the video
  link can be edited, not the time** (the mock's own pick, not the
  author's word yet: category, difficulty, time and date are what the game
  recorded). Built (Claude's picks): what the new send needs is read before
  the old run is deleted, so most failures happen with nothing lost; the
  file says "deleted", with the new link, before the new send goes out; a
  rejected run speedrun.com will not delete is left there and the new one
  sent, as before. **Notices** (T-1034, same mock): with a key saved the
  game asks at its start how the waiting runs stand and says so on the
  title screen only, never in a run: RUN VERIFIED once, with the time
  speedrun.com lists; RUN REJECTED with the key to the run, at each start
  until the runner opened it: the notice's key, a click on the run, or its
  SEND AGAIN; a run the tab shows by itself (after Edit HUD, say) stays
  unseen. Several at once are one line with their number and
  names. Where the Runs tab cannot show the run (the practice file, uploads
  off, a run sent before the file kept its category) there is no key: the
  line gives the moderator's reason, once. The newest 20 waiting runs are
  asked about.
- **The id move goes out even with sending off** (author, 2026-12-12,
  I-0059): a runner who uploaded before T-0478 and has both sends off
  still makes the one rekey request (it carries only the new random id),
  so their old Steam-linked id leaves the site.
- **Unattended runs keep going** (author, 2026-12-12: "pump out as much
  work as it can while I'm away"): a round that parks a question for the
  author no longer counts toward the loop's or the chain's no-progress
  stop, and every lane skips work another session holds (its in-progress
  tasks that moved in the last day, their scope files, the game while
  someone else has it). R-0046 stopped the chain on two such clashes and
  a park.
- **Finish v1; quality of life stays in it** (author, 2026-12-12, on the
  open-list review tasks/notes/review-2026-12-12.md, applied as drafted):
  the goal is a finished tool to take to the moderators. Tasks done or
  replaced are dropped, duplicates merged, the UI ones wait for the UI
  design pass, long-term ideas wait until after v1. Quality of life for
  runners is not cut: the game menu dropdowns and the frame cap in the
  inventory and the survival book stay v1 work ("the end game tool for
  runners"). New tasks are checked against the open list before filing,
  so the list does not fill with duplicates.
- **A run-spot category's start** (T-0453, 2026-12-12; a reading of the
  decisions above by the design thread, *not* a new answer from the author
  - for the author's next review): the only start a `spot =` category's
  attempt counts from is the category's linked official run spot (a spot
  with a run category and the game's own save, set by a signed-in admin
  and accepted by the site; *Run starts through the game's own load*,
  *Run spots are configured only in the run file*). The site holds it as
  the category's `starthash` (that save's SHA-256), set by an admin until
  T-0598's accept step sets it. Runners' captures and copies on the site
  never count; a spot category with no `starthash` counts nothing.
- **Inventory frame cap lifted in both files, on by default; verified
  patches lose their switch** (author, 2026-12-12, T-0517): the lift of
  the inventory's 60 fps cap goes in the run file, so it is active with
  and without the practice file, on by default, with its moderators' row
  (T-0483). The general rule the author added: "once we verify patches
  have no affect on the speedrunner's game in terms of what they do we
  don't need to have them as toggle options, as there's no reason to
  have them off" - a patch proved not to change the runner's game ships
  with no switch; a switch is only for one not yet verified.
- **A run-spot category starts from the quick start's Play** (author,
  2026-12-12, T-0638): with the run file alone, Play on a category's page
  (T-0594) loads the category's official run save through the game's own
  load; no separate START RUN for run spots is built ahead of it.
- **An upgrade starts the HUD on a fresh slate** (author, 2026-12-13, inbox I-0091 from the timer build): on the first launch of the version with the new timer, every runner's HUD and timer settings are reset once to the new lean defaults, changed ones included ("I want them to experience the new interface"; few customised the old one). Key binds reset too (author, same day: it pushes runners to try the new interface). The online choices and the runner's data (runs, spots, personal bests) are kept.
- **No minimum size below 1080p** (author, 2026-12-13, I-0108): the timer and finish screen follow their size settings; no pixel floor.
- **A freely placed value is a small heading over a large number** (author, 2026-12-13, I-0109, "I trust your judgment"): as `docs/mocks/T-0712-hud.html` PLACED VALUES, the delta in its trend colour, Next split as a time; a run value newly ticked in Edit HUD lands at bottom centre.
- **Off the path the live delta shows a dash** (author, 2026-12-13, I-0094), not an empty cell.
- **A number that changes by steps rolls** (author, 2026-12-13, T-0712 system 5): any single value that sits still and then steps (a found count, passengers, a tracked item's count, attempts, deaths) changes like a counter, the old number sliding down and the new one coming from above; several steps in a row roll through. Never the timer's clock. First drawn for the 100% pick-up notice (`docs/mocks/T-0712-lists.html`).
- **A comparison with no time hides what needs one** (author, 2026-12-14, inbox I-0128): when the comparison has no time for it, Next split and the deltas are not drawn at all - no "3/7" fallback, no dash, and the runner never has to switch the value off and on ("maybe it's better if it just doesn't show deltas (hides them) on a comparison that doesn't have times"). They come back by themselves once the comparison has a time. The live delta's dash stays for the other case, off the path with a comparison that has times.
- **The UI never says "your" or "mine"** (author, 2026-12-14, T-0712 system 8: "a little bit AI coded ... it just comes off a little bit weird"): name the thing instead (LOCAL / ONLINE, the runner's name on a board row), in the plugin, the site and notices alike.
- **The practice tool, decided so far** (author, 2026-12-14, mock `docs/mocks/T-0712-practice.html` rev 3, still in review): one Start per spot = a saved state, no separate place, and Go merges into Restart; a timed spot starts on the first input by default, a start zone stays possible but lives in the world zone editor; sharing is one row, file export / import is dropped as left-over; LOCAL / ONLINE over the spot list; key actions on the bottom line (BACK and NEW SPOT left, the spot's action right); recordings kept for the best, the last five and pinned attempts; a copied full run cannot be uploaded but its checkpoints are free to change; SAVE HERE over an existing start asks first. Kept from today's practice Runs tab (author, same day, rev 7): auto-restart when a run finishes and Compare to (best, last, average, best segments, another runner) as EDIT rows, checkpoint states near the checkpoints. **LiveSplit integration is cut** ("we've essentially rebuilt LiveSplit's functionality"). No separate upload of runs (they follow *On the site*) and no recording switch (the kept rule bounds it). Run lines and replay looks are wanted; their home is open (a visuals page of the spot, or the VIEWS tab). Tables follow *One spacing rule for table columns*, amended for a frame with bands (author, rev 8: the full gap after the last column "looks too spaced out"): the last column ends at the bands' 10 px inset, and a small state mark (the recording dot) sits close to it, in line with the band's count, since it is no value. TIMED is the heading of its frame with its tick, owning the rows under it. Run lines and replay looks go to the VIEWS tab (author agreed). Open: one CLEAR TIMES per spot (proposed; no single-attempt delete); dropping the full reload from the spot (author leans yes if quick loads hold). **Decided (author, 2026-12-17, T-0840):** DELETE on a spot also removes its attempts (its whole saved folder, unless another spot keeps the same id), and CLEAR TIMES also resets its golds ("golds come from the saved times") and its unfinished runs. **Decided (author, 2026-12-17, T-0878):** an online top time is watched the way a local attempt is: a click picks its row on Practice > ONLINE, ENTER WATCH plays its run file from the website through the same watch action and replay bar (`WatchAttempt`), no new design; DOWNLOAD stays as the mock has it. **Coordinator's call (2026-12-18, T-0915; the author's review in `docs/ui-review-list.md`):** the run Compare to races now keeps its recording too, beside the best, the last five and pinned (AVERAGE's nearest attempt would otherwise lose its ghost and replay); every other attempt keeps its times only.
- **No Map tab in 1.0; Views previews live** (author, 2026-12-14, T-0712 system 8): the Map is "kind of redundant, especially given the practice menu ... maybe later down the line", so it leaves the practice file's tabs (PRACTICE, VIEWS, 100%, SETTINGS, UPDATES). Every VIEWS page shows a live preview of what its rows change, "similar to the HUD customizer", because a row's words alone do not say what it does. The replay ghost's figure is to be a one-to-one copy of the player's model.
- **No Performance page; a fix has no switch once it is proven** (author, 2026-12-14, T-0712 rows 4.6 / 8.7): "once we have them in, there's no real point of having them be on a toggle ... runners don't really touch them at all", in the run tool and the practice tool alike. A performance fix ships on, with no switch, only after it is tested and confirmed not to change the game for a runner; until then it is not on for runners (pass's reading: its switch lives in the Dev build). Known case: *Caves: don't draw the ground and distant trees above you* changed what an out-of-bounds trick shows (runner Addison) - it needs switching by the player's position, or stays off. The diagnostics (game profiler, frame test, allocation tracker, memory census) go to the Dev build's Developer tab. *Enemies after a restore* stays an option. Paint keeps its eight colours. Built in T-0807: no PERFORMANCE or LOADS page; their switches are folds on the Dev build's Developer tab, each fix keeping its current default until it is sorted into proven (on, no switch) or not (off for runners) - that sort is T-0816.
- **A notice stays long enough to read** (author, 2026-12-14, T-0712 system 6: "pretty much every time a toast would be on screen, I'd miss it ... even more so when there's more text"): a notice that happened stays 6 s, one that did not 9 s, one that waits for the runner 14 s, each plus 1 s for every four words of grey text; a notice a key repeats (Compare to) stays 4 s from the last press. The numbers are the pass's pick (author asked only for longer); tune them in game. Notices are one line with a kind edge (docs/ui-pass.md 6.2).
- **Notice text does not shrink below 85 % of the mock** (author, 2026-12-16, I-0164: "for the resolution text, let the UX agent decide ... as long as it's clear crispy and readable"; UX pick, docs/ux.md checks 24, 25): `NoticeView` draws at `s = max(0.85, Screen.height / 1080)`, not the 0.6 floor. At 1366 x 768 that is white 17 px, grey and sentence 15 px, key cap 12 px (a pure 0.71 gave 13 / 10); at 1080 and up nothing changes. A long grey part wraps at its max width instead of shrinking. Tune in game.
- **100% is speedrun.com's category rules** (author, 2026-12-13, T-0712 system 5; he read them on the category page, replacing the 2026-12-12 reading that the nature guide and the passenger manifest were not the rule): Normal or Hard mode; crashing the plane; all story items, all unique items, the flashlight and the cooking pot (both non-unique); the survival book's nature guide completed; the passenger manifest completed (43 seats); the To Do List completed ("pending bugginess, but required at this point"). The item list stays the one in `collectibles/100-percent.txt`.
- **100% lives by the community ruling, exactly** (author, 2026-12-12,
  T-0645 question 5; the full list as the author gave it:
  tasks/notes/T-0645.md): the To Do List plus the "100% Unique
  collection - With Good Ending" list. speedrun.com's extra lines (the
  nature guide, the passenger manifest) are not the rule. What follows
  for `collectibles/100-percent.txt`: Megan Crayons and the three keycard
  polaroids are not required (not in the ruling); the Timmy drawings
  required are pieces 1, 2, 3, 5, 6, 8, 9, 10. The author named the two
  unmapped lines: "x4 Schematic" is the four build pages (by name
  PageChurch / PageGlider / PageRollercoaster / PageTower, 308-311; ids
  to confirm, rule 7) and "Latin Paper" is the wiki's Latin Paper
  (theforest.fandom.com/wiki/Latin_Paper: Cave 1, crucifix + Latin notes
  + sinkhole sketch, also called Sinkhole Sketch) - the file's Sinkhole
  Sketch (154), which stays required under the ruling's name.
- **(Replaced 2026-12-13 by *100% needs both endings* below.) 100% ends when the last required thing is collected, all of it
  held** (author, 2026-12-12, T-0645 questions 7-8; "my assumption", to
  be changed if the community says otherwise): the clock stops the frame
  the ruling's list is complete - every required item in the inventory or
  held by the player at that moment, and the To Do List done. An item
  got rid of no longer counts ("wouldn't make sense if you got rid of an
  item and then it was considered collected"), so the 100% tab's
  once-held latch is not the rule for the run. No end panel is the end:
  the computer shutdown is a step in the run (the Artifact Ball and Key
  come after it). There is no finish with something missing.
- **VR% is in v1** (author, 2026-12-13, T-0645 question 9: "it wouldn't
  make sense to release V1 not supporting all categories"): the tool
  supports VR% with Any%'s start and end. First a research task proves
  what the tool does in the game's VR binary, without a headset if that
  can be done (the author's question; T-0691).
- **Bathrobe% and Shark% are run in Creative** (author, 2026-12-13,
  T-0645 question 10): Creative is the mode those categories are done in,
  so both allow it (the category's `creative` setting on); the other
  difficulties stay allowed ("I don't think anyone will use them").
  Default: a category line `difficulty default = creative` (T-0695; the
  mechanism is the maker's pick), seeded for both; the runner's remembered
  difficulty still wins.
- **Co-op official runs: each player's own clock, the longest counts**
  (author, 2026-12-13, T-0646 question 1): every player in the team runs
  the tool and is timed from their own first input; the team's time is
  the longest of the players' times (the first mover's), which is the
  rule's "time starts when the first player starts moving" with no
  network lateness and no reading of other players' positions. It
  follows for the end (question 3; main's reading, not asked): each
  plugin stamps the n/n its own screen shows.
- **An official co-op attempt starts from Play, which hosts the game's
  lobby** (author, 2026-12-13, T-0646 question 2): the host presses Play
  on a co-op category (T-0594) and the tool opens the game's own lobby at
  the category's difficulty; teammates join as usual and each player's
  tool arms when they get control. Whether a spawn pick applies in co-op
  is still to be looked up.
- **Co-op is built first and checked with two players in QA after**
  (author, 2026-12-13, T-0646 question 4): no second account is arranged
  before the build; the two-player behaviour (the label drawn, a
  client's count, Esc) is first seen when testers try it.
- **Co-op official runs are built before 1.0, co-op replays stay after it**
  (author, 2026-12-30, project chat: "sure, that's fine. coop is still an
  important part of running the game"). T-2806 (tool), T-2807 (site). My
  readings while building, the author can change them: the tool stops on
  the game's own HOST GAME screen; the opening is not skipped or sped up;
  the pinned plane spawn and the axe at control (T-1061, agreed for single
  player) apply to the whole team; only the host restarts.
- **Co-op replays wait until after 1.0** (author, 2026-12-23, project
  chat: "let's save it for after 1.0 then"): what a teammate without the
  tool could show, what to record and the two-game test are in
  [`co-op-replays.md`](co-op-replays.md).
- **The quick run start: the category list is its own page** (author,
  2026-12-13, T-0594, `docs/mocks/T-0594.html` rev 1 option C; rev 2
  holds it): the Runs tab opens a full-width category list - each
  group's name the heading of its own table, per category the record,
  who holds it, the runner's best and the number of runs - and a click
  opens the category's page (name, PLAY, setup dropdowns, board, picked
  run), with a way back to the list. No line under the category's name
  repeating the record / runs / best ("typical duplicate AI verbose
  text": the page already shows them). The rules stay plain sentences
  and do not name the difficulty (the DIFFICULTY box does; set on the
  website). The rules open from a RULES button beside PLAY, as a panel
  over the page with one rule a line (author's idea on rev 2: a one-line
  version was "more difficult to read than new lines" and had no room
  for a category with many rules); rev 3 shows it. The list's headings
  and rows start at the tabs' left edge; the board keeps the okayed
  menu's vertical divider (a T with the line above) and its two action
  lines (ALL n RUNS ON THE WEBSITE, COMPARE / WATCH) sit level whatever
  the number of splits. Revs 4-6 (same day): rule lines only between
  rules; even gaps from RUNS down to BOARD; every table's columns
  grouped - names leftmost, numbers together rightmost, tight and the
  same widths; rev 8 is the design to build (the two entries below add to it). This replaces the category row on top, so T-0690's
  shrink-then-wrap is no longer needed once this is built.
- **100% needs both endings and ends at the plane** (author, 2026-12-13,
  after asking the admin on the Discord; T-0645): a 100% run does both
  endings - the computer shutdown first (the Artifact Ball and Key come
  after it), then the game is beaten again for the good ending, the
  plane (saving Timmy). So the clock stops at the plane panel, by the
  standard rule (the E prompt disappears, `end-button-crash`), with the
  ruling's list held and the To Do List done. This replaces the entry
  above (an assumption made before the admin's answer); "everything
  held, a dropped item does not count" still stands. The plane panel
  confirmed with something missing or not held: the run finishes and is
  judged red "not 100%" with what was missing, off the 100% board
  (author, 2026-12-13, card).
  The route order is the author's reading of the admin's answer; that
  the plane panel can still be used after the shutdown is to be
  confirmed from the game (rule 7).
- **One spacing rule for table columns** (author, 2026-12-13, T-0594 mock
  rev 7; for every list of rows in the menu, not this page alone): "we
  don't have a set rule, which makes things look a bit odd and
  inconsistent" - a column of numbers or short facts is as wide as its
  longest text, heading included, plus one preset gap at its right; the
  last column gets the gap too, so nothing touches the right edge and
  every gap between columns is equal. Those columns are grouped
  rightmost, their text left-aligned; the name column is leftmost and
  takes the rest. Widths are measured, never tuned by hand.
- **The category list, additions** (author, 2026-12-13, T-0594, main's
  suggestions he okayed): a category that cannot be run yet (VR%, any
  whose start or end is not built) is grey on the list with a short
  reason and says so where PLAY would be; the runner's rank sits beside
  MY BEST; difficulty and plane spawn are remembered per category; the
  list and page work on a gamepad (Up / Down, A opens, A plays, B back).
  The last-played category carries a grey LAST PLAYED tag after its
  name (a yellow bar was tried: awkward, and hard to read as anything).
  Each category's rules are written out in full - no rule refers to
  another category's ("it creates this referencing loop which just
  causes useless time spent navigating UI"). `docs/mocks/T-0594.html`
  rev 8 is the okayed design.
- **A Dev build of the run file carries the bridge** (author, 2026-12-13,
  the e2e run-mode journey, T-0471 / T-0693): official runs are tested by
  a Dev-only build of the run file with the test bridge in it, driven
  with the run file alone; it is never what a runner downloads. This is
  the split that already exists (the bridge, probes and Developer tab
  are compiled only in the Dev configuration, T-0472; Release has none
  of them) - the bridge today sits in the practice file's Dev build and
  moves to, or is also built into, the run file's Dev build. His wider
  point stands as the rule: anything needed only for development lives
  in the Dev builds, never in a release.
- **speedrun.com rows on a board: the fastest verified time, tagged SRC**
  (author, 2026-12-13, T-0639, docs/mocks/T-0639.html rev 3). A board
  shows each runner's fastest verified time, true to speedrun.com's
  order; showing the tool run instead when it is slower is "not an
  option", and one row never mixes a speedrun.com time with another
  run's splits (it could deceive). The mark is a grey tag after the
  name, no SOURCE column (columns are for data a runner works with) and
  no arrow (it reads like the website link's). The tag's text SRC; a
  runner ranked by a speedrun.com time who also has a tool run gets a
  BEST WITH THE TOOL line and a SHOW TOOL RUN action that swaps the
  picked run to it ("the cleanest solution"); a tool run that is also
  on speedrun.com is a plain tool row with the link. Okayed at rev 3,
  which cut the text repeating the tag ("verified on speedrun.com", the
  sentence under the time): a fact is shown once and short (ux.md 23b). His frame: tool runs are meant to become the preferred
  way to run, so speedrun.com-only rows fade out over time.
- **Play starts Creative whether or not the story was finished** (author,
  2026-12-13, T-0695). The game's own menu hides Creative until the game
  was completed once; the tool does not follow that, or a new runner
  could not play Bathrobe% and Shark%.
- **A Creative run's report says whether enemies were on** (author,
  2026-12-13, T-0695). The game's "allow enemies in Creative" option
  (`PlayerPreferences.AllowEnemiesCreative`, off by default) is not
  forced and not refused; the report names its value. Enemies on is not
  the standard Creative run.
- **A harness task that changes a gate gets the checker** (author,
  2026-12-13, T-0715; changes harness.md *Decisions* 2, which left harness
  tasks to the machine gates). In project mode the hooks, lints, the task
  file's rules, the workflows, the agent briefs and the skills gate
  unattended work, and nothing reviewed a change to them. `tasks.py` turns
  `checker` on when a harness task's commits touch one (`GATE_PATHS`);
  other harness and docs tasks stay on the machine gates.
- **The monthly harness review is a read, not a switch-off** (author,
  2026-12-13, T-0716; changes harness.md 12d). With parallel threads the
  before / after of five tasks is noise. Each month: `tasks.py stats` for
  the month against the one before, cloud.md's *Every harness system*
  walked row by row, and one component named for removal with its reason;
  the author decides. The switch-off trial stays for a case the author
  wants measured.
- **A PC upkeep thread** (author, 2026-12-13: "fine as long as it doesn't
  interfere with anything the game tester does"). The PC work that needs
  no game (the full session report, deploy-watch's look, the QA Discord
  read, the weekly cleanup, the monthly review) has its own thread; it
  never touches the game, the game's files, the bridge or the tester's
  checkout (cloud.md *The PC upkeep thread and the tester*).

## Answers 2026-12-13 (project chat, written down by T-0720)

- **Restart from checkpoint's hold counts from the checkpoint** (author,
  2026-12-12, project chat: "it shouldn't be relative to the timer but
  the time after the checkpoint time"; built in T-0516,
  `Data/HoldGuard.SinceCheckpointMs`): the 30 s before a hold is needed
  is time played since the checkpoint's own time, not since the run's
  start.
- **No reviews by the author; checked work merges by itself, in
  batches** (author, 2026-12-13): a pull request that passed the checker
  (and the game tester where the task needs the game) is merged by the
  merge thread without the author, batched so the site redeploys and
  plugin releases go out in groups (docs/areas/cloud.md *Who does what*).
- **Tags need no approval** (author, 2026-12-13): a release tag is pushed
  from the PC whenever a batch has passed what a tag needs, every time.
- **The tester has the PC freely** (author, 2026-12-13): the PC stays on
  with remote access; the game tester may use it without asking, and may
  close a game that is already open.
- **The bottom-left message line goes, for a lean screen** (author,
  2026-12-13, a direction for the UI polish pass T-0712, not yet built):
  the overlay's orange / yellow lines in the game's bottom-left message
  style add to the screen for little; the default is lean - FOREST
  OVERLAY top left and the rest vanilla, extra values only through Edit
  HUD. What replaces its one real use (why a run is invalid: the run
  report and the NOT VALID line already say it) is designed in the pass
  with the author. The small multi-line status text under the title line
  ("no spot selected" ...) is to be reworked there too.
- **Boards follow speedrun.com's split** (author, 2026-12-13, T-0738:
  "make sure boards are split correctly based on selected category and
  difficulty", with speedrun.com's page as the example; then "Follow
  speedrun.com exactly" on the decision card). Where speedrun.com splits a
  category by difficulty (Peaceful / Normal / Hardmode / Creative), the
  site seeds one category per difficulty board (`Categories.Seeds`), each
  with its own board and speedrun.com rows. A category speedrun.com does
  not split (Any% Bombs, Bathrobe%, ...; seeded as any difficulty) has one
  board for every difficulty in game, as on speedrun.com, with its
  speedrun.com rows. A category with no speedrun.com source stays split
  by the picked difficulty (`RunsBoard.BoardDifficulty`).

- **A free timer, on the timer key** (author, 2026-12-13, T-0749: "we do
  build a free timer, obviously modeled against our existing timer. It's
  just manual"). Where a run or spot is timed, the show / hide key is that
  timer's (the splits panel); in untimed play the same key starts and
  stops a manual timer, for quick timings without building a spot. Built:
  hidden -> running from 0 -> stopped -> hidden on that key; start / stop,
  reset, split, undo split as their own keys, unbound by default (the old
  F8 / F9 / \\ clashed with practice keys); drawn at the splits panel's
  place in its look; a timed run or spot hides it.

- **Deaths is a Settings page; no category decides it** (author, 2026-12-13 /
  14, T-0712 system 5.3, built T-0759). The Deaths tab is gone; Settings has
  DEATHS (after KEY REMAPS): rows with the answer at the right, a row that
  does not apply to the picked answer grey. Reload on death is a client
  choice that changes nothing a category rules on, so no category can set
  or forbid it: the `reload` feature left RunCategory (a stored
  `feature reload` line is ignored). No Next death / Last death lines; the
  hooks state is on the Developer tab, a failed reload a notice.
- **The closing review of the UI pass** (author, 2026-12-16, T-0712; the
  full list is `docs/ui-pass.md` *The closing review*, build tasks
  T-0773..T-0783). It replaces parts of earlier entries: *Filter
  dropdowns* (the typed letters sit on the row's value with a caret, on
  every list however short; the list opens in place, no box, the pick
  is not offered); *Game menu < > settings become dropdowns* (the game's
  dark box goes: boxless rows, the overlay's list form, typed slider
  numbers, `docs/mocks/T-0588.html` rev 6); *The HUD hides on the title
  screen* (in a run the title, the run code and the timer stay over a
  loading screen; the title screen shows the code and timer only while a
  run is active). New: keys are rebound only on Settings > KEYS and every
  key the tool reads is listed there; a key bind may carry a held key;
  in-world modes carry no background blocks (notices and the run code
  keep theirs); the keep-or-cut answers for the 11 unplaced features.

## Answers 2026-12-17 (project chat; parity round 5 answers too)

- **Fewer cores for the game is a runner's own setting, off by default**
  (author, 2026-12-17, T-0797, on T-0534 row 11's +30-40% fps): "it
  should stay a setting runners turn on themselves, because i have high
  end hardware that may skew the results". Once opt-in data from other
  machines shows whether it helps there, it may be baked in with no
  setting (T-0800). It is the one runner's switch the *No Performance
  page* rule (2026-12-14) leaves: that rule is about proven fixes, and
  this one is proven on one machine only. The load-wait speed-up (T-0793) is not
  part of this answer: it stays behind the parity sampler (no field judged different, at n 3 only; on
  with the practice file only since T-2210, 2026-12-24).
- **The new-game start's world counts (T-0790 trees / greebles, T-0791
  the player's place, T-0792 cannibals at site 4)**: iron them out
  before 1.0, the version put to the moderators; the exact counts are
  not critical in themselves ("shouldn't really matter too much").
  (author, 2026-12-17)
- **The tool's +0.030 degree time-of-day lead at control (T-0623's
  residual)**: accepted as long as it touches no run tech - the author's
  understanding is that it only moves cannibal spawns and the time of
  day; what it touches is to be confirmed from IL. (author, 2026-12-17)
- **"Gameplay altering" means taking away from a run, and timing
  patches stay filed** (author, 2026-12-17, project chat, on T-0799's
  vault-door freeze): "keep the patch filed. i'll bring it up with the
  admin of the src since if it provides a smoother gameplay experience";
  ideally every stutter and hitch would go, though perfection is
  unrealistic. What the author rules out is a change that takes away from
  a run, e.g. the cave grass performance setting, which made the ground
  harder to see and altered the outside state, which hurt tech that uses
  out of bounds glitches. A smoothing change that only moves load timing
  (the async endgame load) is filed for the speedrun.com moderators
  (T-0868, `needs moderators`), not closed. The switch itself was on by
  default from v0.24.111 to v0.24.507; since T-2210 (2026-12-24) it is
  on only with the practice file, never in an official run, until they
  decide.
  Measured 2026-12-24 (Dev build of v0.24.506, two tries each in turn,
  seconds from *Take* to control; the run timer shows the same):

  | | The game's own load | Background load |
  |---|---|---|
  | New game, no save loaded since the start | 21.474, 21.548 | 17.050, 17.052 |
  | A save loaded once | 17.048, 17.043 | 17.044, 17.044 |

  So in a run from a new game it gives control back about 4.45 s earlier,
  after a save load it changes nothing. The cutscene lasts 17.05 s of game
  time in all eight; the freeze (4.55 to 4.83 s) counts as game time only
  with `Time.maximumDeltaTime` 9. The player was put at the door by `tp`; the
  Release files were not timed.
- **Load and hitch fixes stay on in the practice tool** (author, 2026-12-24,
  T-2210): "Keep the load and hitch patches in the practice tool so obviously
  practice runs benefit the most out of all findings". With the practice file
  (no official run is possible then) three fixes are on that the run file
  alone does not have: the vault door's background load (above), a save
  load's long wait at normal speed (T-0793, about 4 s a load) and
  `NavRemovalOwnArea` (in a run it may give enemies new paths sooner than
  the game). The Release build reads none of their keys. **One row for the
  game's own loads** (author: "perhaps you can make it optional in case people
  want to practice with the real load"): *Load times as in official runs*,
  Settings > PERFORMANCE, off, there only with the practice file; it switches
  the first two off (`[Performance] GameLoadTimes`, `Data/FixRule`).
  Left off in practice, each for a drawback there: `CaveEntrySkipSweep`
  (T-1712: 45 to 70 MB stay in memory at an entry until the next clean-up,
  and a Quick load into a cave skips it too; never measured over a long
  session), `TitlePrefabsWhileIdle` (T-0795: the same 1.8 s freeze moves to
  the idle title, wasted when a new game follows), `CaveSurfaceHide` (hides
  the outside from out of bounds). The runner's own rows stay as they are:
  processor cores, and *No freeze when closing the inventory* (T-1020: fewer
  frames a second while the inventory is open, about 230 against 370).
  Every switch's evidence: tasks/notes/T-0816.md.
- **The game's particle camera is back** (T-2211, 2026-12-24, by *No
  Performance page*'s rule, coordinator's call; the author has not reviewed
  it): `ParticlesInMainCamera` (T-0198, on since v0.24.365) saved about
  0.3 to 0.37 ms a frame, but blood got straight-edged dark patches and rain
  and smoke were fainter. Removed from both files; what it costs and why the
  haze can't be kept cheaply: tasks/notes/T-0816.md.
- **A cave entry's 0.4 s clean-up freeze: a Dev switch, off** (T-1712,
  2026-12-23): skipping it takes a freeze out of play whose length is the
  machine's. The author would like it gone in runs (2026-12-24), as long as
  the entry animation ends at the same real time: in a game that has run for
  long the freeze can outlast the animation and run into time the player can
  move. It stays off in runs until the moderators have decided; the numbers
  for them: tasks/notes/T-1712-control.md.
  Measured 2026-12-24 (v0.24.502 Dev, Cave 5 door, seconds from *Take* to
  control, median of 5; the run timer shows the same):

  | | The game's own | As shipped (T-1713, T-2090) | No clean-up (T-1712) |
  |---|---|---|---|
  | New game, no save loaded since the start | 6.100 | 6.069 | 6.036 |
  | A save loaded once | 6.032 | 6.034 | 6.035 |
  | Leaked, 9 full loads, freezes of about 1.5 s | 6.035 | 6.039 | 6.037 |

  Only the first row is a real difference. Worked out, not measured: in a
  leaked game control comes later from about 2.2 s a freeze with the game's
  own two, 4.4 s as shipped. No switch for official runs alone is built (the
  author: a hundredth per machine is no problem).
  The held map's fade without garbage (T-1711) ships on: it only makes no
  garbage, like the ocean's and the terrain's, and what is drawn is the
  same.
- **Hard Survival in the parity sampling**: not sampled - Hard Survival is
  not a category ("we don't do hard survival runs. just hard"); a stored
  Hard Survival pick starting a Hard game stays as is. (author, 2026-12-17)
- **Match the mock for now; what the mock lacks is cut, kept and filed**
  (author, 2026-12-17, T-0849): "match the mock for now, any features
  that don't align, file them for review later" - the new UI is to be
  modular, built for adding to, so once the foundations are solid
  "we can then review everything that was previously cut out and decide
  whether or not it's worth keeping and where to put it". A built feature
  the accepted mock has no row for is switched off in one place (Edit
  HUD's in `Data/TimerLayout`: the Clock row, Clock coloured, Delta
  decimals, the Segment delta / Best segment / load-removed columns, the
  finish Golds line), its code and stored setting kept, and filed as a
  *Review after 1.0* task (T-0850..T-0856, held "after 1.0"); a mock row
  the game lacks is filed the same way. This narrows the 2026-10-14
  note that the splits panel's Time / Delta decimals stay its own: one
  Decimals for now.

- **The T-0712 stage's metrics replace T-0622's for the fullscreen frame**
  (project thread, per the author's "1:1 with the mocks" bar, 2026-12-17;
  T-0880 / T-0881 / T-0883): the title, tab row, BACK, body bottom, each tab's
  body top and the 26 px gaps come from the T-0712 mocks (1920x1080 stage, 1.35
  px a unit), not the T-0622 mock rev 10 grid. A slider's track is the page's
  own mock width (120 px on Views / Paint, 200 px on Settings). The Options
  title and the Runs tab's category rows share the frame constants and moved
  with them.

## Answers 2026-12-18 (thread decision card)

- **F6 NEW SPOT HERE works with the menu open** (author, 2026-12-18, T-0940,
  decision card after the PC tester found the line inert on PR 73): in play,
  Practice LOCAL's F6 NEW SPOT HERE is an action, yellow like the other footer
  actions (white since 2026-12-23); F6 and a click make a spot where the runner stands. At the title it
  stays grey and does nothing. This replaces the T-0712 practice mock's note
  "F6 does the same in play, with the menu closed" for the Practice tab only;
  other tabs keep the HotkeyGate rule (no game key while the window is open).

## Answers 2026-12-19 (project chat, parity round 6)

- **The opening's x3 fast-forward stays** (author, 2026-12-19, T-0792 /
  T-0791, after the round 6 causes in tasks/notes/T-0533.md): the
  fast-forward plays the opening like vanilla at a third of the frame rate,
  which moves the sleeping families' sizes (2 or 3), the player's place at
  control (up to 3 cm) and the day clock; none of it matters to any
  speedrun category ("all kind of irrelevant for quick runs"). Kept as is,
  named as a note on the moderators' page; no 1x tail, no fast-forward
  removal.

## Answers 2026-12-19 (project thread: performance data, T-0953)

- **Consent** (author, 2026-12-19): performance data rides the existing
  send-runs yes, shown in the one-time first-start pop-up beside the send
  question (a "Performance data" tick, on as it is) and as a toggle in
  Settings > General, declared once through the registry
  (`Site.SendPerformance`, row id `SettingRows.Perf`, `AskBeside` Runs;
  the Settings row shows only while sending is on); no separate question.
  Turning it off strips the summary from what is queued too, at send time.
  A runner who answered the send question before the row existed never
  sees the box again (the registry cannot re-ask one row of an answered
  box), so for them alone the earlier one-time title-screen notice stays
  (`Site.ToldPerformance`; answering the box sets it), and a send waits
  for it. Wording: "stutters" everywhere a runner reads (ux review I-0285).
- **A hitch is relative to the machine** (author, 2026-12-19): a frame over
  2.5x the rolling ~2 s median and at least 4 ms above it, both adjustable
  (`Site.PerfHitchRatio`, `Site.PerfHitchMinMs`). A fixed 50 ms misses small
  stutters; at 300 fps a 12 ms frame is a visible stutter. Past the row cap
  the longest rows are kept.
- **One big hitch beats a stream of small ones** (author, 2026-12-19): if a
  stutter has to happen, it is better as one long hitch than as a continuous
  run of small ones - worse performance for longer is harder to play
  through. So the site groups hitch rows into bursts (rows carry run ms and
  length; no format change).

## Settings registry (author, 2026-12-19, project thread decision card)

- **A setting is declared once, before 1.0** (author, 2026-12-19; T-0954 to
  T-0958). Asked how far the code was from "feature additions easily being
  grouped visually and logically into their respective compartments ... a
  new switch ... easily implemented visually into the one-time pop-up + a
  settings toggle, without having to manually adjust a bunch of things
  separately", the answer was: features are modular (one class, one
  registration line), single settings are not (a consent switch took about
  eight hand edits in four files). Offered a narrow slice now and the rest
  after 1.0, the full registry after 1.0, or the full registry now, the
  author picked **the full registry now**, "ideal as well for
  maintainability and scalability".
- **One set of rules for every frame and its groups** (author, same day):
  "having a set ruling for all UI frames and their respective groupings ...
  would then (if configured correctly) avoid any UI conflicts and issues".
  So the registry is where a page's rules live, not each page's draw code:
  the groups and their order in one list (`SettingGroups` in
  `Data/SettingCatalog.cs`), a row's
  place by group then order (`Data/SettingCatalog`, tested), one band, one
  gap between groups and one row look per kind (`Core/SettingsRegistry`
  through `MenuRows.Kit`). A page that is moved onto it stops laying rows
  out by hand; T-0958's lint refuses a kit row drawn outside the registry
  in a moved page.
- **How it is built** (project thread, on the advisor's read, rule 16):
  - the module that owns a value declares its row in `Initialise`
    (`ctx.Settings.Tick / Choice / Slider / ActionWord`); a row the kit has
    no shape for is a `Part` its module draws at its place in the group, so
    every row has a declared place even when its drawing is its own;
  - config keys do not move: a declaration wraps the entry the module
    already binds;
  - a first-open box's rows are the settings flagged for it (`.Ask` with
    the module's own asked flag for the existing two, `AskBeside` for a row
    that rides with another's question, `AskOnce` for a new one: the
    registry keeps `[Asked] <id>`); a tick by hand still counts as the
    answer; the box is sized by the rows that show;
  - the Overlay features box stays as built (it overlays the page, applies
    at once, and is already driven by `FeatureSet`); it is not merged with
    the first-start box;
  - isolation as the host's: a row that throws is dropped and logged, a
    disabled module's rows go with it;
  - a moved page is pixel-for-pixel what it was (the accepted mocks still
    rule, *Match the mock for now*); each moved page is matched in game
    against its mock and against the release before it;
  - order: GENERAL and the first-start box (T-0954), then DEATHS / GAME /
    PAINT (T-0955), Views (T-0956), Edit HUD's option rows, the splits
    options and the Practice edit rows (T-0957), then the bridge command,
    search rows and the lint (T-0958). KEYS is already declared
    (`HotkeyMap.Add`).
  - a new row still needs its place in a mock (ux.md); the registry makes
    placing it one line, it does not decide where it goes.
- **A page fills its right-hand side before it scrolls** (author,
  2026-12-19, project chat, T-0960): "settings -> general on the practice
  tool seems to turn into a vertically scrolling list, where it could
  instead put some of the extra vertical rows in the right pane (the right
  side of the UI is unused in this frame)". No mock shows the practice
  file's whole GENERAL (T-0712-settings has the run file's column,
  T-0712-first-open the practice groups' column), so the rule is the
  registry's, one for every page: each group names its column
  (`SettingGroup.Column`, left unless it says right); a page draws two
  640 px columns side by side when it is wide enough for both and each has
  a row to show, else one column in the groups' order
  (`SettingCatalog.TwoColumns`, tested). Fixed per group, not flowed by
  height: a note appearing under a row never makes a group jump columns.
  GENERAL: OVERLAY FEATURES and KEY HINTS left, RUNNER / SENDS / UPDATES /
  PERFORMANCE right, so each column is its mock's; the run file has only
  the right-hand groups and stays one column. The split is one line per
  group in `SettingGroups` if the author wants it otherwise. GAME (its item
  caps grow) and KEY REMAPS are one mock column too: the same rule is
  theirs when T-0955 moves them, a design call parked there.
  **Superseded by the next entry (T-0964): the split is measured, not set.**
- **The columns split by themselves, by priority and height** (author,
  2026-12-19, registry thread, answering I-0288): "item caps as you
  recommend, but really the right hand/left hand split should be automatic
  based on elements, and they should just maybe have some sort of priority
  level depending on how relevant and used something would be? it should
  distribute left/right evenly so it reduces as much vertical space as
  possible since we want to reduce scrolling due to UX". A group's Order is
  its priority (most used first); a page wide enough for two columns with
  two or more groups puts the first k in the left column and the rest in
  the right, k where the taller column is shortest by each group's height
  from its last draw (`Data/ColumnSplit`, tested). The split is decided when
  the page opens and holds while the runner is on it (coordinator's call on
  the PC ux review, 2026-12-19: adding a 4th cap moved WORLD left and ITEM
  CAPS jumped ~190 px while typing); the next open splits afresh, and a
  group appearing or going decides it again. GAME now splits (ITEM CAPS right); the run file's GENERAL
  splits too (it was one column as its mock). PAINT keeps one column for
  its PREVIEW; KEY REMAPS is not a registry page yet.
- **Every split frame keeps its vertical line** (author, 2026-12-19,
  project chat, T-0963; answers I-0278): "we should retain the vertical
  line spacer for all frames where there's a split ... a nice minimal
  design choice that separates the two frames visually". One helper,
  `MenuRows.ColumnRule` (one device pixel, the row lines' grey, midway in
  the gap, the longer column's height): the registry draws it on every
  two-column page, Settings > KEYS has it too (its mock had none; the
  author's word is later), Views and the Practice panes already did.
- **No corner pixel of a box is drawn twice** (author, 2026-12-19, project
  chat with a screenshot of ESC BACK, T-0962): "the lines overlap in the
  corners creating unintentional dots ... clean this up for all the
  boxes". A see-through edge drawn as four full-length lines is twice as
  bright where they cross; `MenuRows.Frame` and the hand-drawn frames stop
  the side lines short of the top and bottom ones.
- **The new-game start's cover looks like the game's loading screen**
  (author, 2026-12-19, project thread, T-0949): "we should look like the
  game's loading screen so it's a clean interface" - not black / loading
  screen / black. The game's own loading screen object is never held up
  (its readers, game-notes); the cover is our own copy of it instead,
  drawn from the game's own logo texture and font, LOADING pulsing,
  from the click to control, with the logo sweeping in like the game's
  bar (author, 2026-12-19: "a sweep would be ideal - so it feels true
  to vanilla's UX ... a progress bar moving along accurately with a
  load": it follows the game's own load progress while it loads, and
  real time against the last start's lengths over the hop and the
  opening) (two rounds of a
  screen copy failed in game: the title's screen lives under 3 s and its
  logo follows the load, so a copy looked stuck). Esc is blocked under
  the cover: it opened the pause menu behind the loading screen and hung
  the start (vanilla's own loading screen has the same hole).
- **Mouse look is held under the new-game start's cover** (author's
  report, 2026-12-19, project thread, T-0947: mouse movement bled through
  it and turned the camera at control).
- **The author's QA of v0.24.482: three answers** (author, 2026-12-19, cards in
  the thread *Fix the user's QA findings*; cases in
  `docs/tests/2026-12-19-author-v0.24.482.md`):
  WATCH for a comparison run or any replay lives **only in the Practice tab**
  (the spot's TIMES / ONLINE rows); Views > REPLAY keeps only how a replay
  looks (T-0981). The run category window puts **ENTER PLAY bottom right**,
  mirroring ESC BACK bottom left, RULES beside the title in its font
  (T-1015). **speedrun.com submission from the game, opt-in, before 1.0**
  (T-1010; replaces the "later idea" under *Runner sign-in on the site*):
  the runner's speedrun.com key saved in the game, off by default, a
  finished run sent with its category, variables, time and date, the video
  link typed in the game (speedrun.com's API has no drafts).
  Same session: **the online lists refresh by themselves, no setting**
  (author's finding #9: "should work automatically as a baked in feature
  rather than a settings toggle"; T-0984): the *Refresh lists
  automatically* row of Settings > General goes, `Network.RefreshAutomatically`
  is always on.
  And **#49: a page puts its groups side by side whenever it is wide
  enough, before any scroll, the run file's GENERAL too** ("prioritise
  displaying frames side by side to fit horizontally, and to prevent
  having to vertically scroll"; replaces *A page fills its right-hand
  side*'s "the run file ... stays one column"; T-1011, built on T-0964's
  ColumnSplit once PR 88 is merged).

- **The switch-tool window's lines** (author, 2026-12-20, card on QA #38, T-0990): the lines he missed are the two around the Tool row on Updates (as the mock), not lines inside the switch box; the box stays as the mock.
- **The run page's field labels are bold** (author, 2026-12-20, card on QA #45, T-1013): the small label over an open list (PLANE SPAWN) takes the list's bold weight; the shared list rows keep theirs.
- **The game's Ghost building tint list** (author, 2026-12-20, card on QA #41, T-0997): its choices show the game's own tint pictures (not our drawn cubes, not names alone), and the list takes no typing; other lists keep their typing. Each choice shows both of the row's cubes, as the closed row does (author, 2026-12-20, card; T-1030).
- **The game's settings sliders in our style** (author, 2026-12-20, card on QA #40, T-0996): the brightness and contrast rows show the typed number and keep a small mark at the game's default.
- **Noclip, fullbright and Go to on Views > WORLD, before 1.0** (author, 2026-12-21, project thread decision card, T-0451; mock `docs/mocks/T-0451.html` rev 2, accepted as the design to build): the left column gets the bands MOVE (Freecam, Noclip with its own key, Go to = typed or pasted `x y z`, commas allowed, ENTER) and SHOW (the rows it had, Fullbright last as slider + tick, no key by default). Noclip flies the real player and is drawn in the world as freecam is; the flying speed is SCROLL in flight, shown in the key list, freecam too, no speed row. Freecam and Noclip end each other; leaving noclip lands without fall damage. Noclip and Go to end a timed attempt as Go does; practice file only. Typed coordinates are kept here on the author's word although *A tool that grows with the runner* (2026-11-30) moved them out of first views (forest-ux and forest-advisor named the clash; the author chose "Build all three as mocked"). T-0451's "after v1" hold is lifted.
- **Nothing can hurt the player in noclip** (the project's coordinator, 2026-12-22, T-0451), **and nothing heals them** (author, 2026-12-22, T-1181: *The replay's views*): the damage is skipped (`DeathModule.HoldUnharmed`), not the game's god mode, which fills health.
- **Noclip holds the player's air under water** (the project's coordinator, 2026-12-22, T-0451; not the author's word, easy to change: `Noclip.HoldsAir`): a flight through a lake would drown him after about 25 s.

## Answers 2026-12-21 (project chat, after the meeting with the speedrun.com admin)

- **A new-game start gives the plane axe at control** (author with the
  speedrun.com admin, 2026-12-21, T-1061): "we should give the player the
  plane axe off of spawn rather than them having to pick it up manually
  (replicate the functionality of the category saves in that regard),
  since so many runs for years have been doing it this way". Runs have
  always started from a category save, and the game's load gives a save
  the plane axe (`PlayerInventory.OnDeserialized`, game-notes *The load's
  item failsafes*; the "Normal Any%" save loads with it); the tool's
  new-game start (*A standard run starts as the game's own new game*)
  left the runner to take it in the plane. Now `NewGameStart` makes the
  load's own call at control (`AddItem(_defaultWeaponItemId, 1, true,
  false, null)`, only when not owned), in a run and in a practice spot's
  new-game start alike. The axe in the plane stays, as after a save load.
  **This is the one exception to "the run file never carries the
  add-item calls"** (*Custom starts* above, router rule 12): one fixed
  call with the game's own item id, nothing a runner or a category can
  steer. The start's hash changes with it (`RunPreset.NewGameMechanism`
  7): a start with the axe is not the start without it. The site still
  accepts mechanism 6 (the coordinator's ask, 2026-12-21: an honest run
  from a runner who has not updated is judged by the start it had), and
  says so on the run's page; whether those runs stop counting one day is
  the author's call. Replaces
  save-editor.md question 8's "nothing to build".
- **No line for what the screen already shows** (author, 2026-12-21, QA note 12, T-1068): text that appears only after a click or a confirm was "poorly formatted and honestly is sometimes completely redundant - sometimes clipping out of the UI frames ... ruining the minimalism of the UI because it's trying to explain itself all the time". A success whose result is on screen says nothing; a failure or refusal stays, short and wrapped in its frame; a confirm box's second line names only what else goes. The check: docs/ux.md 23c. Replaces the held-reports "one grey line says what went" (T-0782) and T-0321's reset line.

## Replays: enemies, animals, the boss and breakables (project thread, 2026-12-22, T-1074 / T-1075)

The author's question (2026-12-22): "curious as to how you will get replays
working with cannibals (and other animals/instances other than the player)
that are used in tech like glitchless to attack the player and break panels
for them, or the endgame boss. reckon you can handle those too if you aren't
already?" He was asleep when the plan was made: **every choice below is the
thread's, with its reason, and his to overturn.** Nothing here adds a screen
or a setting a runner sees.

**What the code said against the first plan** (read 2026-12-22):
- Nothing but the player is recorded today: `Data/RunRecorder` keeps the
  path, look, state, items, events, buildings and the player's animator.
  A kill or a hit taken is only an `e|` marker.
- `Data/EnemyRecord` and `Game/EnemyKeeper` are no base for this: they hold
  one pose per cannibal for a savestate and rebuild **live** families with
  AI. A replay needs the opposite, a figure with no AI. What carries over
  is the confirmed way in: `Scene.MutantControler.activeCannibals`,
  `mutantTypeSetup.health` -> `EnemyHealth.Health`.
- `Data/AnimTrack` is not tied to the player: layers, floats and a yaw by
  dead reckoning. It is used as it is, one per recorded actor.
- `Game/ArmsReplica`'s way of copying (instantiate under an inactive
  holder, strip every script before anything wakes) is the model for an
  enemy copy; its code is the player's and is not reused line for line.
- `Game/PanelKeeper` already copies a panel before the game breaks it and
  can put it back. The replay's break uses that; the recording needs only
  the moment of `BreakWoodSimple.CutDown`.
- **In the run file**: glitchless runs are official runs, made with it
  alone. Reading is not a practice tool (rule 12). The runner's own look and
  animation follow the same way since T-1079 (*The runner in an official run*).
- The site reads a run with the same `AttemptFormat.Parse` (a project
  reference to `src/Data`): an else-if chain on the line's first field, no
  error for an unknown one. So new line kinds cost old readers nothing,
  and the site ignores them until its replay wants them.

**What is recorded.**
- **Who:** cannibals and mutants (`activeCannibals`), babies
  (`activeBabies`) and the boss (`SceneTracker.EndgameBoss`): the first
  build reads these three. Animals follow once their list is confirmed on
  the PC.
- **Within what distance:** in at 60 m from the player, out at 75 m (so one
  standing at the edge is not started and stopped), the 16 nearest at
  most; the boss within 150 m, out at 200 (first: always, whatever the
  distance, but her object exists while the runner is on the surface -
  T-1171; a dodge carries her 28-55 m, game-notes *Megan's boss AI*). Why 60: the tech is at arm's length, a
  watcher wants the fight around the runner, and sight (up to 100 m) is
  not what a replay shows. Who is in is decided 5 times a second.
- **Per actor, as changes only** (the player's method; the thresholds
  below were the arms' and are looser since T-1171, see *File size*):
  - position with its velocity, keyed when the playback's own advance
    would be more than 5 cm off (30 Hz reading);
  - yaw with its rate, keyed at 0.5 degrees off;
  - every animator layer, read every frame, keyed on a state or crossfade
    change or 0.02 drift; the float parameters at 30 Hz, keyed at 0.003;
  - health when it changes (read every frame, kept on the 30 Hz tick),
    `dead` at 0, the animator's speed when it is not 1, `gone` when it
    leaves the distance, is switched off or destroyed (its last health
    goes over once more then, so a kill is a death).
  An attack is not its own record: it is the animator state the cannibal
  is in, and the hit on the player is already an `e|` marker.
- **How it looks:** the prefab's name, its scale, which of its renderers
  are shown, their materials and the blend shape weights, read once a
  renderer is on (a skinny, a pale or a leader is the same prefab dressed
  by messages); the boss's is read on and each change kept.
- **Breaks:** one line at `BreakWoodSimple.CutDown` (once per panel: it
  runs twice, game-notes *Cave wooden panels*): time, place, the panel's
  index in `CoopWoodPlanks.Planks`, and who was within 4 m (the nearest
  recorded actor, else the player, else unknown). "Doors": no breakable
  door is confirmed; which other breakables a run uses is a PC read, and
  each gets the same line with its own kind.

**The lines** (`Data/ActorTrack`, written by `AttemptFormat`; ids count
from 0 per run):

    xs|<shape>|<layers>|<float name>|...   an animator's shape, once per kind of animator
    x|<id>|<t>|<kind>|<shape>|<look>       an actor from t on
    xp|<id>|<t>|<x>|<y>|<z>|<vx>|<vy>|<vz> position from t on
    xk|<id>|<t>|<layer>|...                a layer, as ak
    xf|<id>|<t>|<i>=<v>:<r>|...            floats, as af
    xy|<id>|<t>|<yaw>|<rate>               yaw, as ay
    xe|<id>|<t>|<what>[|<value>]           hp / speed (x 1000) / dead / gone
    xl|<id>|<t>|<look>                     its look changed
    xfull|<t>                              the track's cap was reached
    w|<t>|<kind>|<x>|<y>|<z>|<index>|<by>  a breakable broke (kind: panel)

**Old and new files.** A file without these lines reads as before (no
actors). A file with them, read by any older plugin or by the site, loses
nothing else: the test takes a written file, removes the new lines and
gets the old writer's text byte for byte, and no new prefix is one the old
parser knows.

**The limits a live run sets.**
- **Frame cost:** at most 0.05 ms a frame on average with 16 actors, no
  frame above 0.3 ms from it, and no allocation on a frame where nobody
  appears. The player's 6 layers and 35 floats cost 2.4 us a read
  (game-notes *A copy of the player's body*), so 16 actors should be near
  0.04 ms; that is an estimate. Membership is a distance pass over one
  list 5 times a second. While more than 16 are followed (a flock of geese,
  T-2644) 0.1 ms on average and no frame above 0.5 ms; up to 16 the limits
  above stay (the coordinator's message to the merge thread, 2026-12-28 04:15 UTC;
  the author's to overturn). By the same estimate 9 to 16 followed can cost
  0.05 to 0.1 ms: read there, it is no fault by itself, the coordinator is asked
  (the merge thread's own, 2026-12-30). The reason: 0.035 ms was
  read with 6 followed, so about 0.006 ms an actor, and up to 8 more birds
  and geese are followed now. These limits are the actors' own: `ActorReader.Read`
  and `ActorSet.Add`. `RunRecorder.SampleActors` held only those when they were
  written and runs up to 14 other readers since; what those cost beside them, such as
  `SceneWatch`'s search for buildings, is I-1284's (the coordinator, 2027-01-02, from
  the PC's numbers and this text's history; the author's to overturn).
- **File size:** a run file is 300-380 KB a minute today and a bundle is
  capped at 16 MB. Estimate per moving actor: about 40 KB a minute
  (position 16, yaw 4, layers 4, floats 18 if a cannibal has about 10); a
  sleeping or standing one writes next to nothing. Three attackers (the
  game's `maxAttackers`) add about 120 KB for each minute the fight lasts.
  Hard cap: 40,000 keys a run (about 1.5 MB), of which the boss fight at
  the end is kept 10,000 that the forest cannot use up; then one `xfull`
  line and no more.
  **Measured and changed (T-1171, 2026-12-22, PR 119 at 765a07b4):** the
  estimate was far off. Six fighting cannibals wrote 415 keys a second
  (337 to 739 KB a minute, 1,129 with about ten) and the 30,000 keys were
  gone after 72 s; later enemy movement was missing from the run. Read
  from three recorded fights (tasks/notes/pc-2026-12-22-tester-1m/
  recordings on claude/project-thread-xpoczq): 56 % of the keys were
  floats, nearly all of them two angles in degrees (`TargetDir`,
  `playerAngle`) keyed on every tick at the arms' tolerance of 0.003,
  which is made for 0..1 blend weights. So an actor now has its own,
  looser tolerances than the player's arms (which fill the screen): a
  float 2 % of its own size (the largest value seen, at least 1), layers
  0.05 (was 0.02), yaw 2 degrees (was 0.5), position 12 cm (was 5; the
  playback now takes up a key's step evenly over the last quarter
  second before it instead of jumping, and only a step bigger than
  0.15 s of the faster key's speed, 36 cm at least and 3 m at most,
  stays a jump: see the PC result below). The cap was 120,000 keys (15,000 the
  boss's alone, 16,000 the animals' share) until T-1233 (*Saved runs are packed*). The three fights put through
  the recorder's own code again at these: 29,769 keys to 12,136 (72 s,
  six cannibals and a rabbit), 29,773 to 11,341, and 17,305 to 6,536
  (31.6 s, about ten); bytes 1,011 KB to 447 KB, 978 to 432, 610 to
  260. That is about 170 keys and 6 KB a second for six fighting
  cannibals, so the cap lasts about 10 minutes of that fight without a
  pause (8.5 with ten), and such a 10-minute run costs about 3.7 MB of
  enemy lines on top of 2.9 to 4.1 MB for the rest: 7 to 8 MB of the
  16 MB an upload could be then, sent as it was (no cap and no such limit
  since T-1233 / T-1234: *Saved runs are packed*). Not measured in game yet: the new numbers on a
  live fight, and how the looser copies look.
  **Their moves ran ahead until T-2640 (2026-12-28).** An actor's layer rate
  was multiplied by the animator's speed, which the state's length holds
  already (game-notes *What a replay must record*). In recorded files a boar
  at speed 1.5 truly moved at 0.67 of the written rate, cannibals at 0.8 to 0.9, birds at speed 1 at
  1.00. So a copy ran up to 0.05 of the move ahead, was set back by a key and ran ahead
  again. New runs only; not seen in game yet. A part of the key counts above were these keys.
  **A running copy hopped (PC at 1a02f6b7, 0.4 to 1.2 m, about once a
  second and on slow frames; two causes, both fixed, T-1171).** (1) The
  recorder reads the actors in Update, before the game moves anyone
  that frame, so what it reads is what the frame before showed, but it
  keyed it at this frame's time: on a 26 ms frame among 8 ms ones the
  place was a frame's travel behind and the key said 8 m/s for a
  cannibal running 13 (the tester's numbers fit exactly this and nothing
  else: with place and time in step no uneven frame can change a
  speed). Actors are now keyed at the frame before's time, and a key's
  speed is taken over two readings. (2) A key's advance stops after 1 s
  (`AnimTrack.MaxExtrapolate`), so a runner's copy stood still for a
  tick and then jumped a tick's travel, 43 cm at 13 m/s, too big for the
  36 cm easing: a moving actor now gets a new key just before the last
  one runs out. This one is as old as T-1074. With both, the three
  fights re-key to 12,370, 11,706 and 6,718 keys (2 to 3 % more than
  the figures above). Not seen in game yet. "Before the game moves
  anyone" is confirmed for awake cannibals only (game-notes.md): an
  actor the game moves in Update or FixedUpdate (an animal, a thrown or
  ragdolled body) would now be keyed a frame early instead, up to 36 cm
  at 8 m/s in the checker's simulation, so the PC looks at a running
  deer and a thrown cannibal on uneven frames before this is called
  done.
  **PC at 269c99c1 (tester-2):** cannibals PASS at a steady run, over
  26 ms frames too (within 0.12 m for 99 % of the looks; the creepy 0.17
  to 0.34 m). Three faults, fixed in the next head, not seen in game
  yet: (a) deer and rabbits hopped 0.35 to 0.54 m at an even run, so
  they are already in this frame's place when read: only a sample the
  reader marks `MovesAfter` is keyed a frame earlier now, which is a
  cannibal or the boss whose Animator is on (`ActorReader.
  MovedAfterTheRead`). A body with its Animator off (a ragdoll, a
  thrown one) is taken as moved by physics, before Update, and not
  shifted; that case was not seen on the PC (the probe's explosion
  threw nobody), it is the safe reading. (b) At a sudden change of
  speed, or a frame of 45 ms or more, the copy ran on at the old speed
  and made up 0.3 to 0.95 m in one frame, because a step over 36 cm
  counted as a jump. A step is now eased when it is no bigger than
  0.15 s of the faster of the two keys' speeds (capped at 20 m/s, so
  3 m at most); only a bigger one, an actor placed somewhere else, stays
  a jump. (c) The replay began 0.1 to 0.2 s in, ten of ten: making the
  copies is a long frame and the next frame reports its length. The
  replay's clock now stands still for those two frames.
  **PC at c8de7b84 (tester-2):** the first frame PASSES (0.000 for two
  frames), no cannibal jump in one fight (only a creepy and one female
  moved), animals better but still 0.8 to 1.03 m off at a 48 ms frame
  and 0.22 to 0.28 m with no slow frame: a deer's key held the place
  of the frame before, so an animal is read early too, on some frames.
  **So the guessing about who moves when ends (the coordinator's
  proposal): every actor is read at the end of the frame**
  (`RunRecorder.ActorsAtFrameEnd`, `ActorsNow` from a
  `WaitForEndOfFrame` loop in `RunTimerModule.Actors`), when the game
  has moved everyone, and keyed at that frame's own time.
  `MovesAfter` and the frame-early key are gone. The recorder's cost
  moves from Update to the frame's end, unchanged. The player's own
  track is still read in Update (not this task). Not seen in game yet.
  The read is now outside the module's timed Tick, so the module's
  perf figure no longer holds the recorder's cost. The PC's probe
  around the read itself gave a mean of 0.0093 ms with 8 enemies at
  269c99c1 and 0.0047 ms with 2 to 5 at 1a02f6b7 (tester-1, notes
  e6fabddfa on claude/project-thread-jf379b), against the 0.05 ms
  budget; to be read once more at the frame's end. A moving actor's key now comes 0.15 s before the last
  one's advance runs out, not 0.05: a slow frame near the second put
  the key after the stop, and a steady runner's copy ran up to 0.4 m
  ahead and stood (the checker's simulation with random 48 ms frames;
  about 9 % more keys on a straight run).
  **PC at 6124d84a: movement PASSES** (deer and rabbits no jump over
  0.2 m at 26 and 48 ms frames, 0.14 m at most, was 1.03; males' sudden
  stops 0.19 m at most; a thrown male matches; the boss moves right).
  Left for the release after (T-1178, playback only, old recordings
  profit): over a freeze of 160 ms or more while recording, the copy
  ran straight on for the whole gap and snapped back (the boss 0.8 to
  4.6 m, a female 0.81 m at 199 ms), because the step was bigger than
  0.15 s of its speed and so counted as a jump. Now a step is also
  eased when the second key comes within 0.5 s and lies where the actor
  could have got to at the first key's speed (up to 30 m/s) in that
  time, whichever way it turned; eased over the last quarter second as
  every other step, which is the whole gap (straight between the two
  keys) when they are up to 0.25 s apart, as at the one freeze whose key
  times were sent (the boss, 1.794 and 1.962 s; the female's key times
  are not known). With keys 0.25 to 0.5 s apart the copy keeps its
  recorded place until a quarter second before the second key (the
  thread's choice, 2026-12-22, narrower than the task first said; the
  coordinator was told): where in the gap the freeze was is not
  recorded, and in the checker's simulation a straight line over the
  whole gap put the copy up to 1.3 to 3.3 m off (13 to 21.9 m/s) at the
  last reading before the freeze. So when the key before a 168 ms
  freeze is 0.05 to 0.3 s old the copy is still about 0.5 to 1.2 m off
  for a moment when the actor stopped (simulated; 1.7 m at a 90 degree
  turn, 2.35 m at a turn right back, the copy behind then), without a
  jump in one frame. The coordinator confirmed the narrowing (11:49 UTC). The
  price: it can still run on up to that quarter second and slide back
  (no snap). Not covered: a steady runner whose last key is over 0.5 s
  old when the freeze comes still snaps; closing that needs the
  recorder to mark a long frame (a format change, not in this task;
  I-0384). One that stood, or a runner placed 5 m aside, still jumps. (A
  first draft measured from the run-on place and eased over the whole
  gap: the check found a turn of over 60 degrees still snapped, gaps
  over 0.5 s were opened, and the copy left its recorded place long
  before the freeze.)
  The boss is followed only within 150 m (out at 200): her object
  exists while the runner is on the surface, and a surface run followed
  her ("Not shown - boss:girl_base").
- **Both are measured on the PC before the recording is switched on.**
  Until then it sits behind `[Runs] RecordActors`, off, with no row in
  any menu (the author's "groundwork behind flags", 2026-12-16). On for
  everyone only after the measurement meets the two limits; a row to turn
  it off, if one is wanted, is a mock first.
  **On by default: the author's decision (2026-12-22 11:18 UTC, as the
  coordinator relayed it: "yes, i don't see why you'd want it to be off
  anyways?"), so no menu row to turn it off is planned.** It was first
  the coordinator's call the same morning, while the author slept.
  For: old runs can never get enemies, so every run recorded with it
  off is one whose replay stays empty; the read costs 0.005 to 0.009 ms
  a frame (budget 0.05). Against, accepted: in a fight the stored keys
  are 11 to 16 KB a second of memory (measured through the recorder's
  own code on the three fights; the PC saw 12 to 25 on top of the
  timer's 19; I-0377), and 0.37 MB a minute of fight with six
  cannibals in the file and the upload (0.5 with ten; the PC's long
  fight with 5 to 14 gave 0.62), with no cap to reach (T-1233). An
  upload as text over the limit still goes without its enemies',
  bodies', bombs' and sounds' lines
  (`ActorSet.StripActors`; the panel breaks stay, the saved run keeps
  everything, the log says so); a run packed while it was played has
  four times the room and keeps them (T-1234). An install whose config file already says `RecordActors =
  false` stays off: BepInEx writes the default into the file when the
  key is first bound, so a written `false` cannot be told from a
  runner's choice, and it is honoured. No release has shipped the key
  (PR 119 is its first), so only test installs have it; they set it by
  hand. Off, the log says so at start ("Replay actors: recording is
  off"). Still no menu row: one needs a mock.

- **After a freeze the key stands still** (the enemies thread, 2026-12-22,
  after T-1178's PC pass): 12 of 14 freezes in the recorded boss fight no
  longer jump; the one ending at 18.45 s jumped 0.89 m two frames AFTER
  it, because the boss turned back in the freeze and the key's speed is
  the travel over the freeze, an average the old way. The recorder now
  writes the first key after no reading for 0.15 s (`ActorTrack.LongGap`)
  with speed 0 and takes the next speed from readings after the freeze
  alone: the copy waits one tick and then goes the new way (a tick's
  travel off). A second late reading right after (two long frames in a
  row, a game under 7 fps) is keyed with the travel since the last
  reading, and the freeze's own key gets that speed too (left standing,
  the copy stood through the second gap and snapped 0.64 m at 4 m/s:
  the check's simulation, now a test). Chosen over a marker in the file (I-0384, a format
  change) because it needs none; new recordings only.

**Copies without AI, damage or sound** (T-1075; each step is proved on the
PC before the build, rule 7):
- The source is the pool's prefab (`PoolManager.Pools["enemies"]`,
  `["creatures"]` for animals), so a copy needs no live cannibal nearby;
  for the boss, the live `EndgameBoss` object of the watcher's own world.
- `Instantiate` under an inactive holder, then destroy everything but
  Transform, Animator, Renderer and MeshFilter: no PlayMaker FSM (no AI),
  no collider or weapon trigger (no damage, no push), no audio source or
  event script (no sound), no rigidbody. Only then is it switched on.
  Unlike the arms copy, lights and particle systems go too.
- Posed like the arms: `speed = 0`, per layer `Play(hash, layer, time)`,
  a crossfade replayed as one, the floats set, root motion off, the place
  and yaw from the track. The game's head-look and other bone tweaks done
  by script are missing on a copy; accepted.
- Dressed from the recorded look (renderers shown, scale).
- A dead one: the death state plays and it stays down until its `gone`.
  If the game swaps the body for a ragdoll object, the copy lies where
  the animation left it; a ragdoll is not recorded.
- **The watcher's own live enemies** would walk into the replay and at the
  held player. The plan is to keep them out for the length of the replay.
  As built they return with the next restart or quick load, not at the
  replay's end (*The playback as built* below; the end reloads nothing);
  how (the game's own no-enemies switch, or renderers and FSMs
  off) is a PC read. A live run is never touched: all of this is inside
  WATCH, a practice feature.

**How a break is replayed.** At the recorded time the replay finds the
panel by its place (`Data/PositionKey`, as `PanelKeeper`) and calls the
game's own `CutDown` with `PanelKeeper` armed, so the pieces fly and the
sound plays as they did for the runner, and the keeper holds a whole copy.
A seek back over the break and the replay's end put the copy back. Chosen
over hiding the panel (no pieces, no sound: it would not read as a break)
and over faking the pieces (the game's own are already right). The pieces'
push is random, so they do not land where the runner's did. A panel that
is not loaded in the watcher's world (T-0975: the replay has to switch the
caves on itself) is skipped with one log line.

**The order.** 1. A glitchless panel broken by a cannibal (cannibals +
panels). 2. Animals. 3. The boss, whose doubt is tested first on the PC:
she is three objects over the fight (the seated girl, the transformation,
the mutant) and her cutscene clips are swapped into the controller at run
time, so a copy may not hold the clips a recorded state names. **Runs
recorded before this have no enemies and cannot get them.** The site's
replay shows none of this until its own task.

**The PC's first answers (2026-12-22, steps 2, 4, 9; game-notes *A
cannibal as a replay sees it*) and what they changed:**
- The place is the root's, the yaw the animator object's: the recorder
  reads them so.
- A cannibal's animator runs at speed 1.2 and a crossfade on a copy is
  wrong without it: the speed is recorded (`xe|..|speed|1200`, when it is
  not 1 or changes), and the playback uses the proved fade, not the arms
  copy's.
- A kind is the material and the blend shapes, not a flag: the look
  holds scale, renderers shown, their materials and the blend shape
  weights, read once a renderer is on (far away none is). Its format
  changed after step 3: *The look, second format* below.
- Posing a copy costs about 0.34 ms a frame, so 16 would be about 5 ms:
  the playback poses at most the 6 nearest the replay's camera each frame
  (about 2 ms) and holds the others in their last pose. A choice of the
  thread's; the number goes down or up with a measurement in a real
  replay.
- A copy from the pool's prefab works with nothing left on it, and
  `CutDown` from outside breaks, sounds and is put back by `PanelKeeper`:
  both parts of the plan stand. 36 panels the game leaves out of its list
  are not put back by the keeper (T-1090, its own fix); their breaks are
  recorded by place with index -1.

**The boss on the PC (2026-12-22, step 7; the coordinator's relay, the
tester's notes on its own branch): she works.** One object
(`girlMutant(Clone)`) from the seat to her death, one plain controller, so
the swapped-clips doubt did not show; a stripped copy of
`setupGirlMutant.realPrefab` played the 65 s transformation and the fight
to 0.0 cm outside crossfades and 0.0-0.8 cm in them with the corrected
fade (6-7 ms to build). What it changed:
- Her speed is 1 until the cutscene ends, then 1.2: the speed mark covers it.
- Her look changes (scale 1.00 seated, 1.25 in the fight, the toy plane
  hidden 24 s into the cutscene, a blend shape): the boss's look is read
  again 5 times a second and each change kept (`xl|<id>|<t>|<look>`).
- At her death the animator goes off and 0.04 s later she is replaced by
  `girlMutant_RAGDOLL(Clone)`; no death state plays. The recording ends
  her with `dead` and `gone`; the playback hides the copy there and shows
  no falling body until a ragdoll is worth its own task.
- Babies are in `MutantControler.activeBabies` (prefab `mutant_baby`,
  speed 0.88 on the one read): the recorder reads that list too.
- Not checked: one fade around `idle1` was 103 cm off for at least a
  frame, when exactly the scale changes, the boss through a real run's
  door and cutscene.

**Keeping live enemies out of a replay (step 8, PC 2026-12-22, notes on
`claude/project-thread-d7gqup`): works.** `Cheats.NoEnemies = true` plus
`mutantController.removeAllEnemies()` removed 13 cannibals and 6 babies
within 1 s, none came back in 21 s, and restoring the savestate brought
the 13 back in their places. Not tried in a cave, at night or in a fight.
The playback sets the switch only inside WATCH (never in a run) and
puts it back. Nothing is marked by it (read in the code at the build):
the run report reads five named `Cheats` fields (`RunIntegrity.CheatFields`:
GodMode, InfiniteEnergy, NoSurvival, UnlimitedHairspray, DebugConsole),
`NoEnemies` is not one, and the audit listens to the game's event bus,
which a write to that static field does not use.

**The playback as built (T-1075, project thread, 2026-12-22; nothing of
it seen in game yet).** The thread's choices, the author asleep; each is
his to overturn.
- *Only inside WATCH.* A live run's
  ghost gets no enemies: copies cost 0.34 ms each to pose, and a live run
  must not hitch. An old run has no copies; the watcher's own are hidden
  there too since T-2838.
- *Copies are shared.* A kind gets as many copies as it had on stage at
  once (at most 17), all made when the replay starts (7-18 ms each, a
  hitch there and none while it plays). An actor takes a free copy when it
  comes on, dressed from its look, and gives it back at `gone`.
- *Posing budget.* Every shown copy is moved each frame; the 5 nearest the
  camera are posed each frame and one of the others in turn (about 2 ms a
  frame at worst). Far ones therefore animate in steps.
- *The look, second format (PC step 3, 2026-12-22: eight kinds spawned,
  each copy compared with the live one renderer by renderer on 19888d21;
  four faults, all fixed here).* A look is now
  `2;<scale>;<renderer>=<material>[@rrggbb],..;<n>:<weights>`: every shown
  renderer **by name** (`#k` for the k-th more of a name) with its own
  material and, where its property block tints it, the `_Color`.
  - Numbers did not line up: a live body has one renderer fewer than its
    prefab (`mutantWorldPosition (1)/Sphere` is gone), so a female lost
    her hair and showed her hit box, and the pale leader's mask got the
    default material.
  - A list of material names could not place a skinny female's skin
    (another of her meshes wears it) or her hair (`FemaleHair` live,
    `Female_Mutant_Hair` on the prefab): the material is per renderer now,
    found among the loaded materials by name.
  - The pale kinds are a tint in the block (`_Color` 0.61, 0.73, 0.81):
    recorded and put on. `_Damage1..4` (burnt: 1 / 0.5 / 0.5 / 1) were not,
    and that made a clean cannibal's copy red: the skin material alone is
    bloody and the live block sets the four to 0 (PC 2026-12-22, T-1352).
    The entry is now `material[@rrggbb][@d1d2d3d4]`, "@" alone for a
    block with neither; a copy whose live renderer had a block gets the
    four, 0 where none was written, so older recordings come out clean
    too. Known: each change of them writes that actor's look again, and
    an actor keeps 1000 looks (32 until T-1233).
  - **Flames on a burning body** (T-2270, 2026-12-24; the tester saw
    burning cannibals without flames in the replay). Recorded as a mark
    on the actor, `fire` 1 / 0: "a flame of the game's stands at one of
    its fire markers" (`spawnParticleController.spawnedPrefab`), not
    `onFire`, because a cannibal's flame outlives the burn by about 7 s.
    On the copy: an instance of the same flame prefab (the marker's
    `go`), stripped like a copy before it wakes (scripts, colliders,
    bodies, sound sources: a script only switched off would still get
    its Awake), under the copy's top object and moved to the marker's
    place each frame as the game's flame is; particles and light only.
    One that dies burning: T-2271 below. One flag an actor, not one a marker: the game lights
    them together. The sound is left to the sound recorder. Cost: a few
    field reads an actor a reading, markers found once when it is taken.
    After a jump while paused they are made once the body has its pose, along the way it came, and the watcher's own burning
    cannibals' flames are hidden with them (T-2838).
  - **Flames on one that died burning** (T-2271, 2026-12-24; game-notes
    *Flames at a death*). At the swap the game hangs the same flame
    objects on bones of the dead body. The actor recorder remembers the
    flame objects of every body it saw start to burn (`ActorFire.Live`);
    the body recorder looks in a body's first 3 s whether one of them
    has become its child, then only asks whether it is still there. In
    the run: `cf|id|t|n|bone|flame|x y z|turn` when flame n comes
    (place and turn against the nearest part above it that the recording
    follows), `cf|id|t|n` when it goes; at most 8 a body. On the body's
    copy: the same stripped flame as a living copy's, as a child of that
    bone. By identity, not by a type or a name search, so an animal's
    flame is recorded if the game lets it live through the swap and is
    not if it destroys it there (expected: the marker's `animal` flag is
    True live, T-0424, so an animal's body has no flames in the run
    either). The flame takes the copy bone's size, none is recorded
    (B2 asks). A still body over 12 m away is read twice a second, so
    its flames can go out up to 0.5 s late.
    Not covered: flames a bat's or bird's body lights by itself
    (`setupCreepyFire.enableFire`) and a body that burnt before the run
    began.
  - **Flames the game leaves in the world at a death** (T-2287, 2027-01-02,
    I-1752; not seen in game). When the burn length is over before the
    swap the game does not hang the flames on the body: they stand where
    the living one was, without a parent, and burn on for seconds. They
    were lost with the living copy. Now one that is within 8 m of a body
    in its first 3 s, and whose own burning one is gone, is recorded as
    that body's flame, standing at its place in the world (a `cf` line with
    `@` before the flame's name; an older version shows none, as before).
    A piece cut or blown off takes none. Not covered: a body that goes
    within the flame's last seconds takes it along in the replay. One that moves over 1 m from there has gone to
    something else and ends. Runs recorded before stay without them.
  - **When a flame is out** (T-2311, 2026-12-24; PC: I-1200 to I-1202 on
    v0.24.504). The first build went by the flame OBJECT and burnt too
    long: the game's flame stops making particles when the burn ends,
    they fade in 2 s (a life of 4 at a simulation speed of 2; first taken for 3.4 s from a singe's length), and the object lives on for seconds (a
    singed cannibal: out at 17.4 s in the run, 20.6 s in the replay; a
    body 20.2 against 29.0 s). Now "burning" is "a marker's flame still
    has particles" (`particleCount`, with the flame that ran out
    remembered a marker so it is not taken for a new one), on the actor
    and on the body (`cf` ends then; a flame that came over burnt out
    gets no line). The copy's flame loops, so the prefab's own length
    (11.4 s) no longer ends it or starts it anew; it stops making
    particles one fade (its `startLifetime` over its `simulationSpeed`: 4 over 2 = 2 s, read on the PC; the first build left the speed out and the flames went out 2.0 s early on v0.24.506) before the
    recorded end (emission off, never `Stop`, so it can be worked out
    and played on) and is destroyed at the end. A flame made in the
    middle of a burn or on a dead body, and every flame whenever the
    replay's time did not just play on (a jump, a drag, a step while
    paused: back in time, more than 0.25 s on, or any change at time
    scale 0), is worked out anew for that moment (`Simulate`: up to 5 s
    of burning, then its quiet time), so a paused jump shows it, the
    swap to the body has no gap, and going back out of a fade gives the
    full flame. A copy that is released loses its flames. A burning
    body is read ten times a second however far and still. A body's flame keeps its own size: the
    bone's is taken out again (1.21 against 1.10). Runs of v0.24.504
    have marks by the object: their flames still end late.
  - Every copy lost its animator: `layerCount` reads 0 under the inactive
    holder, so asking for 2 layers matched none. Picked by its controller
    now; a copy with no animator is not shown.
  - The look is read at every 5 Hz pass for every actor, not once: one
    first seen far off was recorded with its far model
    (`char_male_mutant_LOW`), and a burning one changes skin later. Each
    change is an `xl` line, at most 1000 an actor.
  The first format (numbered renderers) was never released; it reads as
  no look. Right on the PC before this: the main skin of seven kinds, the
  leaders' and fireman's props and weapons, scale, blend shapes.
- *Deaths (PC step 5, 2026-12-22).* A cannibal's body stays the same
  object, plays its death state and leaves the list 0.5 s after health 0;
  its limbs then go loose (physics) and 4 s later a
  `mutant_*_Dummy(Clone)` corpse replaces it. The copy plays the recorded
  death state and is hidden at `gone`: it falls like the live one but the
  corpse that stays is not shown (the dummy is not recorded; an open
  item). Armsy and cowman play a death state for 1.6-1.9 s and are
  replaced by a ragdoll; virginia, a baby and a blown-up one are replaced
  in the frame of the hit and were never read at health 0 or below, so
  their tracks end with `gone` and no `dead`. A pooled despawn resets
  health in the frame the body is switched off (the reader's last value
  is then the reset one; `dead` was written earlier for those read at 0).
  Instant-spawned cannibals are in `activeCannibals` too, so they are
  recorded.
- *No fade.* The ghost's opacity setting does not apply to enemies (the
  game's own opaque materials).
- *Live enemies.* **Hidden and frozen where they stand while a replay
  plays, and switched back on as they were at its end (T-1152; always,
  no setting), also when the run recorded none (T-2838).** **A state
  restored during a replay ends the replay
  (2026-12-22, I-0375 / I-0352):** a quick load, a checkpoint or a
  savestate loaded under it ends it as the restore begins, the way a
  restart does (`ReplayEnemies.Restoring`), and the runner stays where
  the load puts them: no cave switch after it, no way back to the WATCH
  place, the spot and the hands as the load left them. Before, only the
  enemies and breaks stopped and the camera went on. A panel that came
  with a cave loaded during the replay is added to the replay's list
  before it is broken, so the end puts it back too (I-0376; whether
  those panels stream with their cave is not confirmed). The panels the
  replay broke are put back as the restore begins, before the state
  sets its own. A state from the endgame loaded while the lab is not
  ends the replay before the lab loads, not after. Known and left: if
  the game then refuses the restore, the replay has ended anyway and
  the runner stands where the replay left the world. **A RESTART within
  a second of WATCH lost the live enemies (PC, 18 to 1; T-1175):** not
  the replay's doing (lost with `ReplayActors` off too) but a race
  between two setups of the game's a second apart, which a replay's
  start makes easy to hit; the rebuild now waits for the last setup's
  cannibals to be gone (game-notes.md *A setup in the frame the lock
  ends*). How it got
  here, oldest first:
  *First* **left in by default** (fifth check, 2026-12-22): they
  share the replay, as they did before this task. Taking them out was
  built but behind `[Runs] ReplayClearsEnemies` (config file only, off),
  because the code shows they would not always come back: a cave start
  state keeps the live enemies instead of rebuilding them
  (`SavestateModule`, "cave capture - the live ones kept"), and "Killed
  enemies after a restore" on STAY DEAD rebuilds none. The glitchless
  panel case is in a cave, so the PC has to show where removed enemies
  return (a cave spot's restart, `alreadySpawned` after
  `removeAllEnemies`) before the default can change.
  **PC, 2026-12-22 (7d0d739f, flag on, by a probe):** on the surface it
  works (5 instant-spawned ones gone within 1.5 s, all 5 back at their
  places after a RESPAWN restart, twice). In a cave it does not: of the
  L1 cave's own 11 (7 babies, 4 big ones) only 3 go, the same 8 stay in
  all 4 replays (why is not known: `despawnGo` branches on distance over
  70 m and on being off camera). A RESPAWN restart of the cave spot does
  bring the 3 back (the comment above expected it would not); a STAY DEAD
  restart does not, though without a replay it keeps all 11. And WATCH
  from a TIMES row never takes them out at all (it plays the run as a
  recording, which the set-up excludes; only the replay key does).
  `Cheats.NoEnemies` was back to off after every replay. So removal
  stays off, and the next try is **hiding and freezing the live ones for
  the replay and putting them back at its end** (the coordinator's idea;
  T-1152): nothing has to respawn, so it could be the default and the
  parked question falls away. It waits for a PC probe of what switching
  a live enemy off and on does to it (rule 7).
  **Built that way (T-1152, 2026-12-22; `[Runs] ReplayClearsEnemies` and
  the removal are gone).** The PC's probe (tester-2, L1 cave with its 11,
  a surface family of 5) settled the recipe: switching the whole object
  off restarts its Animator and FSMs (crouched cannibals stand up and
  stay up), so each live enemy's *parts* go off instead:
  `RestartOnEnable` false on every PlayMakerFSM (true on all 28 of the
  game's enemy FSMs), every non-kinematic Rigidbody kinematic (without:
  7 of 11 slid up to 3.4 m), then Renderers, Animators, FSMs, Colliders
  and every other MonoBehaviour off (with only the movers off,
  `mutantMeshSwitcher` shows the bodies again), and all back in reverse,
  each flag to what it was. Animator and FSMs then carry on from the same
  state and time; the player 1.2 m in front of a hidden creepy took no
  damage in 8 s; restarts after it give what they give without a replay
  (cave 11 under RESPAWN and STAY DEAD). Two leftovers are handled: each
  root's place is held every frame and put back at the end (3 of 12
  shifted up to 0.27 m), and the parts are held off every frame (the
  game switches a far sleeper's FSM back on). The enemy lists are read
  again twice a second, so one the game spawns during the replay is
  hidden too. After the first check: while the spot's restore is still
  placing enemies (`EnemyKeeper.Restoring`: captured places a moment
  after the restore, sleepers 4.5 s later) an enemy only loses its
  renderers (and its `mutantMeshSwitcher`, which would show it again)
  and is frozen once the restore is through, so the runner gets them
  where RESTART would have put them. For that wait (1.5 s at least,
  about 5 s in a cave with captured sleepers, 6 to 12 s for a surface
  state without captured families under RESPAWN, longer after a Full
  load) the live enemies
  are unseen but still live: they can move and attack, as all of them
  could for the whole of a replay before this task. Freezing the awake
  ones as soon as they are placed (only sleepers need the 4.5 s) would
  shorten it; it is not built, the PC first shows whether it matters
  (the task's contract says so). While waiting, their parts and the
  enemy lists are read every frame, so a rebuilt family or a renderer
  switched on is not seen. An enemy the game puts back in its pool
  during the replay is let go at once, flags as they were; a part the
  game switches on during the freeze goes off too and on again at the
  end. Choices of this thread (the author asleep):
  - *When:* every WATCH, by the replay key and from a TIMES row alike,
    with or without a saved start. No setting: nothing is lost by it.
  - *A run that recorded no enemy* first left the live ones alone.
    Since T-2838 (2026-12-31, builders' call after the author's word on
    the animals below: hide what would interfere) they are hidden there
    too: they were not in the run, they came at the held player, and the
    flames of a burning one stood in the air for 7 s (PC).
  - *A restore during the replay* (a quick load, a restart) switches
    them back on first, then the replay stops its own enemies and breaks
    and leaves the restored world alone (if that restore fails, panels
    the replay had broken stay broken until the next one that works).
  - *The watcher's own animals* (T-2331, 2026-12-24; the author 03:20
    UTC: hiding what would interfere with the replay "makes complete
    sense"; PC I-1206: live birds were drawn in a replay, one hung
    before the paused camera). The
    watcher's live land animals, fish, sharks, birds and geese are not
    drawn. Hide only, and by another way than the enemies': each of
    their renderers gets a material that draws nothing as a camera
    begins to cull and its own back when that camera has drawn
    (`Game/ReplayAnimals`; the first build switched the renderer off,
    and on v0.24.506 the PC saw raccoons, squirrels, deer and boars
    stand still: the game's `animalAI` stops the animator of an animal
    that is not visible, over 10 m away and behind the player, and a
    renderer off at every cull is never visible; it came out of 506), so
    between frames everything is as the game left it, the game's own
    model switching goes on, and there is nothing to put back at ESC,
    RESTART, a Quick load or the title beyond taking the hooks off. Not
    frozen: they move, sound and can be bumped into. Since T-2838 also for a
    run that recorded no animal.
    Seen in game on v0.24.508: the animals keep moving. One flaw there:
    the game's "Sunshine Cascade Camera 0" calls onPreCull and never
    onPostRender, and when it was the camera they were hidden for,
    nothing came back before the next Update (see-through at the end of
    496 of 496 frames). Now a camera whose leftovers the next Update
    finds is remembered as silent: until it reports a draw again, the next camera that
    culls takes the hidden animals over and puts them back at its own
    draw. A camera is trusted until it fails, so a camera nested in an
    unknown main camera never takes over from it (that would draw the
    animals for a frame). Left: see-through until the next Update in
    the one frame that finds a silent camera out, and in any frame where
    a silent camera is the last to cull. A copy of the see-through material
    (by its shader) is recognised as ours too.
    Passed in game on v0.24.510 (1 see-through frame end in the first
    replay after a start, 0 in the second). T-2502 (I-1245): a hidden
    animal that burns kept its flames in the air, because the game's
    flame is an object of its own; each hidden animal's fire markers
    are now asked every frame for their live flame, which is hidden
    the same way.
  - *The watcher's own dead* (T-2839, 2026-12-31; PC: a dead cannibal lay in
    replays) are hidden the same way, animals and cut-off or blown-off pieces
    too, whatever the run recorded: nothing of a body changes, so it can be
    searched and cut afterwards. The flames of one that died burning too, and an
    enemy just dying as the replay begins (in no list, no body yet), which is
    not frozen. Not seen in game yet. `BodyWatch.Lying` knows the bodies, so not with
    `RecordActors` off. A dummy that is a fixed part of a place stays.
  - *What they dropped* (T-2840, 2026-12-31; PC: clubs of dead cannibals in the
    replay): clubs and teeth are not drawn either. What lay there when the world
    was loaded or a state put back stays, and so does what the run took: the run
    may need it. Other loose items stay. Clubs seen in game 2026-12-31, teeth not proved. A bird's feathers the same
    (T-2892, 2027-01-02, PC: one was drawn in a replay; gone in game the same day).
  - *The live endgame boss* (T-2835, I-1655, 2026-12-31; not yet seen in
    game): the same, with her scripts for the music, her health and her
    waking left on, since switching those would end the music for good and
    wipe her blood; her health is held and put back, the nine
    colliders of her hits (`weapon...`) are left to the game's own timers, her flames
    are unseen too (two lights at her fire markers are not: 4 to 5 s of glow). A burn (4 to 5 s) goes on: after a longer replay she no longer
    burns and has the health she had.
  - *Not covered:* the enemies' FMOD sounds while hidden (not listened to yet), a hit
    by the player on a hidden one (its colliders are off).
  First game run (9fe335e2): unseen for the first 1.4 s, then every
  freeze failed and all 11 came back - `Fsm.RestartOnEnable` is a public
  *field* in the game's PlayMaker 1.6.0.0, and the code asked for a
  property (written from the probe's notes without the member's kind:
  rule 7 means the kind too). Fixed to take either; a freeze that fails
  after the start is now logged.
  Second game run (c1dbc961): the cave passes (0 of 2225 and 0 of 2557
  frames with a live enemy, RESPAWN from a TIMES row and STAY DEAD by
  the key; the freeze holds at 0.00 m, all 11 switched back on, still
  males within 0.01 m of a plain RESTART). The surface failed: the
  restore rebuilds its families as new objects, and those showed in 719
  of 1799 frames, from 0.56 s to 5.14 s, until the freeze. The tester's
  frames (listed and hidden in one frame, shown in the next) point to a
  script switching them on after Update; both that and being listed
  late are covered: the rebuilt families' members are
  read straight from their spawners, and the waiting enemies are veiled
  once more just before the cameras cull. Open from that run: the cave
  creepy did not move for 14 s after the STAY DEAD replay (stuck, or its
  normal rest: no plain STAY DEAD restart was watched to compare).
  Third game run (765a07b4, read at the end of the frame): the surface
  is down to one frame (1 of 421 and 1 of 1179), about 0.2 s into the
  replay: the frame a family spawns, when its members are in no list
  yet. While a restore runs, whatever the game's "enemies" pool has out
  is now hidden too (the pool lists a member in the spawn call itself).
  With main's v0.24.489 merged in: a replay keeps the runner from harm
  (PR 127, since T-1181 `DeathModule.HoldUnharmed` from the replay camera's tick), so
  an enemy still live during the wait cannot hurt him; and an enemy
  copy is posed by the player model's own routine (`ArmsReplica.Pose`,
  one posing for every copy).
  The question parked for the author on T-1075 (remove by default?)
  falls away with this.
  A copy the strip could not clean fully is not shown.
- *Panel breaks.* The game's own `CutDown` on the live panel within 0.75 m
  of the recorded place, so pieces fly and the sound plays as in the run.
  A seek back and the end put every panel back from a snapshot taken at
  the start (`PanelKeeper.Restore`). Only while the savestates are armed
  (a spot was gone to): a panel that could not be put back is never
  broken, the log says so. A panel whose cave is not loaded is skipped
  with a log line.
- *Animals (T-1151, built 2026-12-22 from PC step 6; nothing of it seen
  in game).* The nine animals whose prefab is named `<kind>Go`, from the
  creatures pool (game-notes *Animals as a replay sees them*), in **8
  slots of their own** (the nearest within 40 m, out at 50 m) so wildlife
  never takes a cannibal's slot, with **their own share of the cap**
  (a third of the keys; T-1171, T-1233): when it is used up the animals
  stop and the enemies go on. Place and yaw from the Animator's object
  (the root lags and does not turn); the copy's animator object is put
  there too. Kind `animal:deerGo`; other `...Go` prefabs (goose, worm) are
  not taken. Health is not read (`animalHealth.Health` exists, but a kill
  switches the animal off in that frame and it reads full again), so
  an animal's track ends with `gone` in the frame of the kill; its ragdoll
  is not shown. A panel break is never credited to an animal. The grass-bending quad is left out of every look. Fish
  and sharks (same pool) and birds are not recorded: none was alive to
  read. **Worms are not recorded**: a hive is 15 to 34 single worms
  parented to moving joints, so they need a full rotation (the track
  holds a yaw) and more slots than an actor budget of 16; rare in runs.
  Filed as an idea, not built.
- *Not built:* the dead body
  after `gone` (step 5 is open), a burning or lit enemy's fire and light
  (stripped), held weapons that are separate objects, the boss's ragdoll.
- *No screen or setting row.* `[Runs] ReplayActors` in the config file
  turns it off.
- *When PR 117 is merged:* `ActorReplica.Pose` is the same method as its
  corrected `ArmsReplica.PoseLayers`; one of them should call the other.

**Still to see on the PC for the recording** (the fourth check's notes,
from the code): a run that ends on the kill itself may stop before the
dead enemy's last reading; whether a pooled despawn resets health before
the body's last reading is taken; whether the boss's health is found
from `girl_base` (the log line `Replay actors: the boss is followed`
says).

**What the PC has to read or try** (sent to the coordinator 2026-12-22;
answers go to game-notes, then T-1075 is built):
1. Flag on, a fight with 3 cannibals for 2 minutes: the recorder's ms a
   frame (mean, worst), allocations, and the file's KB a minute with and
   without.
2. A cannibal: where its Animator sits, layers, float count; does the
   root or the animator's object carry the position and yaw.
3. Kinds: what differs between regular, skinny, pale, painted, leader
   (renderers, materials, scale, blend shapes).
4. A stripped copy from the pool's prefab with nobody alive: components
   left, errors, ms; posed from a live cannibal 0.5 s late: does it match;
   any AnimationEvent or Mecanim event error or sound.
5. A death: does the body stay the same object or become a ragdoll or
   another object; what leaves `activeCannibals` and when.
6. The lists for babies, worms and instant-spawned cannibals; for
   animals, the live list and the animator (`animalAI.animatorTr`).
7. The boss: the objects at each phase, whether a stripped copy of each
   plays the recorded states, whether the swapped cutscene clips are in a
   copy made after the fight started.
8. Keeping live enemies out of a replay and back after it: which way
   leaves no trace after the spot's reload.
9. `CutDown` called on a panel from outside, with `PanelKeeper` armed:
   breaks, sound, put back; and which other breakables runs use.
## Saved runs are packed (project thread, 2026-12-22, T-1230 / T-1231)

The author asked for the smallest replay data there can be, with 2 hour
100 % runs and 20 minute glitchless runs in mind ("even tiny percentile
savings will be huge").

- **Only one thing is rounded** (author, decision card, 2026-12-22): how
  much of each movement an enemy's animator mixes in (`xf` lines: two
  decimals, one for angles; at most 0.7 % off where the recorder allows
  2 %). It takes 13.5 % off a packed fight. Rounding everything (25 %;
  4.4 cm, 1 degree, 39 ms at worst) was offered and not taken. All other
  numbers stay as recorded and packing is exact to the byte.
- **Enemy recording is not to be clipped** (author, 2026-12-22). The caps
  are only a stop against running out of memory now (T-1233): 3,000,000
  keys, about five hours of six fighting cannibals, 1,000,000 of them the
  animals' and 100,000 the boss's alone; a run that hits one says so in the log.
- **Our own packer, `Data/RunPack`.** Unity 5.6's Mono has no working
  DeflateStream, and knowing the text is lines of numbers does far better.
  Measured on tester 1's recordings: six cannibals for 72 s, 1,531 KB of
  text, is 360 KB with gzip, 240 KB with xz, 112 KB packed (97 KB with the
  rounding); the same run without enemies 521 KB, 22 KB packed.
- **It works on the finished text and knows no line kind**, so a new kind
  needs no change here. Packs best: ids and words first, then the time,
  then numbers with a fixed count of decimals; a value and its rate as
  `name=value:rate`; a line per change, not per tick.
- **On the main thread, in steps** (`Core/PackPace`: 0.45 % of the frames'
  time, saved up for steps of 0.05 to 0.1 ms, so about every third frame at
  250 a second; 3 ms a frame in a pause or load), not on a thread of its own: another
  thread's memory use during a scene load is what the native crash needs
  (T-0612). Its memory is kept for the next run, so it leaves next to no
  garbage. The one use of pool threads, reading a spot's saved runs, has
  the main thread waiting for them.
- **Read straight into numbers** (`Data/AttemptReader`, T-1232): no text and
  no string per line, so a two hour run does not need hundreds of megabytes
  to open. The 72 s fight under Mono 6.8: 160 ms packed by way of the text,
  112 ms straight; the same run as plain text took 66 ms before and 18 ms
  now. So on disk a packed run opens a little slower than text did and is a
  fourteenth to read; from the website the download is what shrinks.
- **A run is packed while it is played** (`Data/LiveRunPack`, T-1234), from
  20 s on: writing and packing two hours at the finish froze the game for
  seconds. At the finish only the last six seconds or so and the header are left. This
  works because what a recorder has put in a run's lists stays as it is. What
  does not is written at the finish: buildings (their logs come and
  go later; at most 500 with 6,000 logs), an actor's last look at the cap
  of looks, its last position key (T-1278) and a standing prompt's bar and
  size. The tracks that came with the replays of 2026-12-22 are written live
  too (`Data/ReplayLines`, T-1282; `Data/SceneLines`, T-1292), a thing's end
  once everything before it is. Dense made-up data with a line of every kind,
  Mono 6.8: the finish takes 1.4 ms after 2 minutes, 1.3 after 30, 2.3 after
  two hours (written at the finish, on .NET 8: 32 ms, 530 ms, 2.4 s), 0.006
  ms a frame at 60 a second. Their numbers keep the zeros at the end (each
  field a fixed count of decimals, `RunText.Fixed`; only a weapon upgrade's
  place and a prompt's bar size drop them): the text is longer, the packed file smaller (thrown
  things by half, bodies' poses and screen by a third or more). A new
  list must stay as it is too, or be held back so (`Data/AttemptLines`,
  which writes every run, live or at once).
  Under Mono 6.8, a made-up two hours with twelve fights: 64 MB of text is
  2.63 MB (2.55 in one go: lines of one kind stand in shorter rows), 0.003 ms
  a frame at 250 a second, 8 ms at the finish against 750 for writing the
  text alone. Buildings add to the finish: 3 ms with 200 logs, 15 with 1,500,
  about 60 at the cap. A run under 20 s is saved as text first, as before.
- **Dropping an old run's recording reads no file** (T-1236): after each
  finish the runs outside the kept ones lose their recording (T-0915), in the
  finish's frame. That read the old run's file; once files were packed it
  unpacked it: 40 ms and 5.9 MB of garbage for a 31 s fight, 76 ms and
  11 MB for 79 s (Mono 6.8), growing with the run. The file is now written
  from the attempt in memory: under 1 ms, 25 KB. The PC saw a collection
  at 6 of 9 finishes with the packed files (9b5b2790); that this was the
  cause is not proved in game yet. At the finish the packed parts are written
  to disk and into the upload queue one by one, not joined in one more block
  (sending, later, still joins them).
- **A run's keys stand in blocks of 32 that never move** (`Data/KeyList`,
  T-1424): a `List<T>` doubles, copies and leaves the old block as garbage, in
  sizes the game's heap has no gap for. Every list a run has is one, but for
  those a test names with their reason (the things themselves, names, scratch,
  what the playback or the finish makes) and a body's bones, which move for
  seconds; a new one fails that test. Storing tester 1's fights (Mono 6.8, the
  storing alone; those recordings hold runner, enemies, keys and stats): 31 s 45 to 19 KB/s, the 72
  and 79 s ones 30 to 12, without enemies 7 to 3; nearly all of the rest is the
  recording itself. Ten made-up minutes of 30 sounds and 30 screen changes a
  second: 7.6 to 3.4 KB/s, the most asked for in one frame 1.8 MB to 18 KB. The blocks are
  not kept for the next run: a saved run, a ghost or a line may still read them.
- **In parts** (`Data/RunParts`, "FORUNPK" 2): header, recording, performance
  summary, each packed by itself. So the upload changes the runner's id or
  leaves the summary out without unpacking the rest, and is queued as
  `<name>.foseg.fpk` in the frame of the finish.
- **Two limits** (T-1235): 32 MB for what is unpacked as text, 128 MB for a
  run in parts, which goes straight into numbers on the site too; there also
  512 MB of memory by an estimate made while reading, as a hostile text can take
  twenty times its length. The two hours: 3.4 s to take, 2.5 s to open a
  page, 250 MB at the most, of 1 GB. Runs over 4 MB of text take turns.
- **A page gets about 36,000 samples at the most** (20 minutes of them): of two hours
  every sixth, five a second. The game's download is the whole run.
- **A changed model is a new version byte with the old one kept**: a packed
  file must read for good (`RunPackTests` holds a sample).
- **An older plugin does not see packed files** (a downgrade shows fewer
  saved runs until it is updated again); nothing is lost. An older site
  answers 400 to a packed upload, and the plugin then sends the text.

## The ghost's figure (T-0979, author's QA #30; build choices of the thread, 2026-12-22, author asleep)

FIGURE is "the player's own model, one to one" (mock `T-0712-views`). What
the mock does not say was chosen while building, all open to change:

- **Solid at every opacity, in its own colours.** Never see-through:
  the game draws its sky and water over anything see-through, so by day a
  ghost lost its head and its hair (PC tester, 2026-12-22; two materials
  tried). The same for a replay's finished buildings. Below 100 they were
  tinted blue until the author read that as a fault (2026-12-23); the
  opacity is now the marker's, the line's, the blueprints' and the event markers'.
  A new install's Replay opacity starts at 100 (it took the run lines' 90),
  so the first look is the real one; a stored value stays.
- **LINES off is off in a replay too** (author, 2026-12-23: "run lines
  disabled doesn't hide the run lines when watching a replay?"): no line of
  the watched run, no dots or labels on it, no extra lines. The figure and
  the event markers stay.
- **Dark where the runner is dark.** No glow or light of its own in a cave.
  A light for the spectator is theirs to choose (*Replay world restore*) and
  has no place in the mock: filed.
- **First person in the Views preview** (T-0982, cloud thread 2026-12-22, the author's
  QA #33 asked for hands and no stray shapes): the player's own arm with the lighter up,
  whatever is in hand now, because a pose with empty hands shows nothing; the view stands
  further back on the sample path and looks along it, 75 degrees wide. The hand
  stands 11 degrees further right than in a replay, to fit the narrow picture, and is
  solid at every opacity, as there. No hands at the title.
- **Beside the runner in a live run** it goes away within 4.5 m and is back
  from 6 m: every run starts inside its ghost, which is solid now. Its
  torch lights the world in a replay only.
- **Behind scenery** is the run lines' setting: a body is hidden by a wall.
  MARKER still shows through with it.
- **A run with no recorded animation** idles, walks and runs by its path; it
  does not jump, crouch or swing, and its hands are empty (so
  are those of a comparison swapped in the middle of a run, until it ends:
  copying its held items then is a hitch). The ghost wears
  what the runner wore (T-1184, below); the viewer's face and clothes in an older run.
- **The camera behind the ghost** (until T-1188 where third person opened) stands 7 m
  behind, not 4.5: the body is 4.7 high and only its upper half fitted.
- **After a finish** the copy is set up for the new comparison 1.5 s later, a part a
  frame (T-2205): in the finish's own frame it cost some 16 to 29 ms (measured with the
  ghost on and off, T-1234), and nobody sees the ghost before the next run. A restart or a
  WATCH before that does the rest at once.
- **The copy is built** when the runner is placed at a spot or between runs,
  never during one. If there is none, the old wire figure is drawn.

## The runner in an official run (T-1079, project thread, 2026-12-23)

The author wants every look, sound and animation in a replay (2026-12-22). Until
now only the practice file recorded the runner's, so an official run's figure
stood, walked and ran. Build choices of the thread, open to change:

- **The readers are in the run file, what shows them is not.**
  `Game/RunnerReader` holds them, `RunTimerModule.Runner` sets them; RECORD in
  the practice file reads through the same one. They only read: what writes to
  the screen's effects stands alone in `Game/ScreenFxShow` (practice file).
- **`[Runs] RecordRunner`**, on, no row in a menu, as `RecordActors` and
  `RecordWorld`: off is for comparing the frame time.
- **A new player and every item are listed before the clock starts**, once per
  load, from two seconds after the player is there, a step a frame while
  no run goes: the player's own parts are the long ones, 12 ms in all, the rest small. As an item first came to the hand it was up to 2.3 ms in one frame
  (PC, 2026-12-23), the player 12 to 13 ms at once. A run that starts earlier lists the rest as it
  needs it. An item whose objects are others in number when first held is listed again.
  After a load in the middle of a run the player is done in the first frame read.
- **Cost in game** (v0.24.500's build, PC, 2026-12-23): 3 to 4 us a frame; with
  `RecordRunner` on and off the frame time is the same within the noise.
- **A reading that fails is left out until the next load.** The timer's module
  is switched off by an exception, and no recording is worth a run's time.
- **Nothing is rounded or left out for size**, as only the enemies' `xf` lines
  may be. Measured on 18 runs of the PC testers, packed with and without the
  runner's lines: 3 KB a minute of quiet play, 7 to 12 of normal play, 14 to
  19 of a fight; the body's look is about 1 KB once. So 20 minutes are 0.1 to
  0.4 MB more, two hours 0.4 to 1.4, 2.2 if all of it were a fight. The
  testers hardly turned the view; a person's mouse adds to that, by an
  estimate up to 5 KB a minute, and where the drawn body stood (T-1626)
  about 3 KB. Packed as it is played, like the rest.
- **An official run records the keys, the quick slots, and what happened as marks**
  (deaths, pauses, caves, crafted, kills and the rest a spot run has) **and sends them
  to the website with the run** (author, 2026-12-24: "i don't see why official runs
  shouldn't record those features"; the input recorder in the run file was agreed on
  2026-12-11; T-1690). The run file does it for every timed run, practice for its own
  recordings only (`Game/EventMarker`, one per recorder). Build choices: no switch, as
  spot runs never had one; the list of actions and the first reading come before the
  clock starts, by T-1691's rule.
- **An official run records the box of each blueprint placed and building finished**
  (`b|` lines), so the website's maps show them (coordinator, 2026-12-24, reading the
  author's words above as covering it; T-2328). `Game/BuildWatch` moved into the run file, once for
  the timer's run and a recording. Not worked out by the site from the replay's meshes
  (`nt|`, `nm|` lines): those keep a mesh's size but not where its middle is, so a box would stand
  beside its building. It also gives an official run's ghost its buildings, and a finished
  dock its own name instead of the game's Stairs. Runs made before have no boxes. To
  hold T-1691's limit the logs of a wall or floor are read some a frame; a run's last
  lines say what the dearest frame cost.
- **What is made of logs gets the box round its logs** (T-2327, 2026-12-24; in the game a
  floor's box was 6.6 x 6.2 m round logs lying over 22 x 18 m): read with them, some a frame, for a
  blueprint and for the finished building, whose box its blueprint then shares. For a run recorded
  before, the website grows the box to where its recorded logs start (`BuildingBox.Cover`), good to
  one log's length, because a run keeps no mesh's middle; the file itself is not changed. The
  first building after a game start took 0.97 to 1.21 ms in one frame, over T-1691's limit, so that
  first-time work is done once before a run, as the replay's own list does it (`BuildWatch.Prepare`).
- **A run's own page draws the buildings and markers of the run it was saved as** (T-2327), found by
  its runner, timer and time of day: neither file names the other, and a new field would do nothing for
  runs already sent. A run held back or hidden gives none.

- **A mark is recorded in the game's words and shown in the player's** (project
  thread, 2026-12-24, T-2310; the bar said "Crafted axecrafted"): `RunAudit.Say`, at every
  place that shows one, the website's too, so older runs read right. Items by
  `ItemWords`, as everywhere else; buildings, story and settings split into words;
  an enemy by what its object is called ("Cannibal", "Armsy", "Virginia", "Cowman"),
  one that hits the runner by the game's kind, in the same names (T-2329; every run records it since,
  only the attempt log had it before). In the bar, actions that read the same within 10 s are
  one mark with a count, whatever the game's words were.

## Replays: bombs, bodies, prompts and menus (author, 2026-12-22, project thread; T-1190 to T-1196)

The author chose "All of it, bombs first" (bombs and explosions, bodies,
prompts, the book, a simple inventory panel), then: "we want to preserve all
of the relevant sound, visual and animation effects - so that replays (and
hence quickloads) are as accurate as possible". What is covered and what is
not: `replay-coverage.md`. **The author's:** the scope, the order, prompts
only near the runner. **Build choices of the thread, open to change:**

- **Recorded by the run file, shown by the practice file**, as the enemies
  are: an official run records them and plays them in WATCH.
- **A replay's blast is a picture and a sound.** It is a copy with no scripts,
  colliders or rigidbodies, so it hurts nobody, pushes nobody and breaks
  nothing. What the blast broke in the run comes from its own lines.
- **Thrown things keep their path, not the throw** (`Data/PropTrack`): the
  game's physics would land them elsewhere. 3 cm and 6 degrees of tolerance,
  about 8 keys a second in the air, none while it lies still. Every bomb
  and blast of the run is kept, near or far: there are few, and a far blast
  is heard.
- **Everything thrown, shot, dropped or put down goes the same way** (T-1195,
  `Game/ThrowWatch`), a cannibal's molotov too, from ten seconds before the
  start on. Which of its parts are seen is kept as well, so a molotov breaks
  and a flare burns out. Its sounds come from the sound recording alone.
  Pieces of bodies are bodies.
- **The fire a molotov leaves is a flame of its own** (T-2282, seen in game 2027-01-01; a jump into it while paused mended by T-2283): the game takes it from the pool its
  burning plants use and hangs it on nothing, so it goes with those (`flame|` marks, `Game/BurnWatch`), not with the bottle.
- **The bottle's pieces fly by themselves** (T-2285, built 2027-01-01; seen in game): each that moves from its place in the bottle is a thing of its own in the
  run, by the kind `Molotov/SmirBroken/<piece>`, with its own flame. An older version plays such a run without the pieces.
- **What falls as a building breaks is followed by when and where it comes, not by who made it** (T-2607,
  builders' call): the weapon of a broken rack is a new pickup at the scene's root and the method that makes it is not known.
  For 4 s after a break the recorder looks for new pickups within 15 m, at most ten times a second and only when the roots' number changed.
- **Effects run on the replay's clock** (`Data/PropPlay`): a pause holds a
  blast, slow speed slows it, a jump on the bar shows the moment it lands
  in. A sound starts only when the replay plays over it, never on a jump.
- **Prompts are drawn in FIRST PERSON only**, our own copy; the game's own
  prompts are hidden during a replay and put back however it ends. The copy
  (T-1192, `Data/PromptTrack`, `Game/PromptStage`) is the game's icon with
  only its pictures and text, seen by a camera of its own; the run keeps the
  action, so the watcher reads their own key. Icons inside the game's HUD,
  the book and the bag are not in it.
- **The pictures at a building's keys are the runner's** (T-2255, thread's pick): the
  watcher's own, at the buildings the replay stands in for, are off in every view, or
  the one over food the runner ate stayed. Third person and FREE CAM show none there.
  At a plant or thing the run took, the watcher's own goes with it (T-2261).
- **What the HUD shows at a building** (T-1520, the author's finding of
  2026-12-23, `Game/UiWatch`, `Game/UiStage`): the count over a blueprint, a
  trap's, and every icon of the HUD's own are kept piece by piece as drawn,
  like the inventory's cards, so their keys are the runner's own bindings. The
  count is kept by its place in the world and put on the screen as the game
  does it. All of the icons' part of the HUD is read, not only the ones known,
  so none is left out. The lines bottom left: *The runner's
  bottom-left lines in a replay* (T-1603).
  A holder has a card of its own (`UiTrack.Holder` on), pieces the game makes
  while playing are found later, and the small pictures in the world at a key
  (a shelter's disk) are in the prompt's own lines with their corners, because
  their mesh is made by the game: any key's, not only a building's. One without a
  key (a trap's skull) only at buildings, because a pickup's glint is in the
  watcher's own world; none is drawn where the watcher's game shows its own (not at
  a building the replay stands in for, T-2255).
  Everything else of the HUD that stands on something in the world (a drying rack,
  a garden, a fire) is found by its `UiFollowTarget`, not by a list of names, so a
  kind nobody listed is in the run too; the run says where in the HUD it is (`uc`).
- **The book is the runner's** (T-1193, `Data/MenuTrack`, `Game/BookStage`): the
  run keeps which of the open book's parts are drawn, its texts and where it
  is held from the eyes, so page, ticks and numbers are theirs. FIRST PERSON
  only. Opening and closing (2026-12-23) is the other book, the one in the
  hand of the runner's copy (`Game/HandBookCopy`): the run keeps its own
  animation's state and its page, not a time to play it by. It shows in
  every view and on a live run's ghost. A page's bars and the
  map's cells are the watcher's.
- **The inventory is recorded as changes** (T-1194): open, the item under the
  cursor each frame, the mat, whether its recipe can be made, the storage.
- **The author's (2026-12-22, on the mock of three panels): the game's own
  inventory is shown**, with the runner's cursor, hovers and clicks, and so are
  the book and the menus; no tile panel. The replay bar over it is enough to
  tell the runner's from the watcher's (the replay's title while the bar is away, T-1601). Built as a copy of the game's inventory
  models before a camera of its own (T-1291, `Data/BagTrack`, `Game/BagStage`):
  the run keeps what was drawn, in which materials and where, not why, so
  upgrades, rot and shine need no rule of their own; the watcher's own
  inventory, view and time are never used. Several of the game's materials share
  a name, so a part takes its own of that name first (T-1522). The cards over it (T-1281,
  `Data/UiTrack`) are kept the same way, piece by piece with their finished
  texts, in the runner's language: the game makes them from its own amounts
  and wear, which in a replay are the watcher's.
- **One recorder for every sound** (T-1196, `Data/SoundTrack`): the game's
  own start of a sound, by its event name and place, whoever makes it. Not
  kept: music, wind, water and birds (the watcher's world makes them), menu
  clicks. A replay plays the event again through the game, so volume and
  hearing distance are the watcher's; the pitch does not follow the speed.
  A run holds 300,000 sounds, more than two hours of fighting.
- **Bodies have one home here** (T-1191, `Data/BodyTrack`): animals',
  cannibals' and creatures'; the enemies' lines end where the body begins.
  Each bone is kept where it was, ten times a second while the body moves:
  physics would let it fall another way each time. A skinned hide and a cut
  limb are changes of the look. At most 8 of a kind are shown, the nearest.

## A replay's buildings (T-0980, author's QA #31; build choices of the thread, 2026-12-22, author asleep)

The game's own models instead of wire boxes; all open to change:

- **Watching a replay**, a finished building looks as the game's; a placed one
  has the game's blueprint look, in the player's own GHOST BUILDING TINT.
- **In the live world all of them have the blueprint look**: a solid cabin with
  no walls to bump into would pass for a real one.
- **Fires are unlit**, lamps too: a run does not record which were lit.
- **Walls, floors, stairs, fences, docks, roofs and foundations** have no
  model to copy. New runs record their logs one by one (T-0972) rather than
  the points the game lays them out from: it turns each log at random, and
  running its code again in a replay would add colliders and roofs to the
  world. A run from before that keeps their boxes, and shows only the fixed
  part of a crane, a zipline or a cabin on a foundation.
- **Made all at once** when a replay starts or between runs, never in a run;
  a comparison swapped in the middle of one keeps boxes until it ends.
- **Views' preview** shows the game's log cabin and a shelter blueprint (plain
  blue there: the game's blueprint look is black on the dark ground); at the
  title screen, plain grey houses like the mock's.

## The replay's views, keys and health (author, 2026-12-22, project chat)

- **One PLAYER view and FREE CAM** (T-1188, author 2026-12-22, after seeing the three): "by
  default it's in first person ... if you scroll out, then obviously you'd get the third
  person view ... if you scroll in too close, it will just put you into the first person
  mode". The bar, V and Views > REPLAY offer the two ("your names are just fine"). One notch
  out opens third person at its closest, the way the runner faces; a notch in from the
  closest is first person. PLAYER opens each replay in first person (FREE CAM stays FREE CAM
  from one replay to the next); back from FREE CAM within one, PLAYER is as it was left.
- **Three views before that** (T-1180): "get rid of the CHASE view as it's kinda useless, and just then
  have 3 view modes: first person (default), third person (allows you to move your
  camera pivoted and centered on the player, with zooming in/out DOES NOT SHIFT
  CAMERA AUTOMATICALLY LIKE THE WEBSITE ...), free cam (as is) ... i think the other
  modes are redundant". CHASE and TOP are gone from the bar, the V key, Views > REPLAY and its
  preview; this replaces the mocks' four words (T-0712-modes, T-0712-views). Build
  choices of the thread: the wheel zooms (SCROLL ZOOM in the key row); no wall pulls
  it in, which would be a zoom nobody asked for.
- **The website's Follow** (T-1182) is the same rule: "the follow 3d view keeps
  shifting the camera and makes it hard to see what's going on". It keeps the angle
  the viewer had in 3D. A wall in the way is cut away instead of moving the
  camera in front of it (the 2026-10-02 fix did that).
- **No start-over key in a replay**: "a bit unnecessary, i mean we already have playback keys
  + a scrub bar, and space at the end of the replay would do the same". R and its
  row on KEYS are gone; SPACE at the end plays it again.
- **The restart keys do nothing in a replay**, or while WATCH loads its start (only Esc cancels it), whatever they are bound to: "if you're in
  the replay view, you probably want to watch the replay rather than instantly going
  to restart a run". Restart, Restart from checkpoint and the new-game key; Esc
  leaves the replay first. The menu's RESTART still works.
- **Noclip and replays never refill health** (T-1181): "noclip + replay shouldn't refill your
  health". The game's god mode did it: its update writes 100 every frame. Now
  damage is skipped and health left alone; after a replay the runner gets back the health,
  stamina, energy, food and water they had at WATCH, also when no start was loaded (the game's
  own healing, 0.5 a second, runs on during it: tester, 2026-12-22). After it they heal as ever. A load
  or a restore during the replay sets its own.

**The lighter and other lights in the hand** (T-1183): "that it accurately
captures the lighter state ... since we want accurate replays" (author,
2026-12-22). Build choices of the thread, open to change:

- New runs record it; the flame on or out, the flashlight's brightness, fire
  on a weapon, a lit molotov or flare, the player on fire, logs on the shoulder. A flame's flicker is noise
  in the game, so a replay makes its own: by the run's time and with a fixed pattern, so every
  viewing looks the same and a pause holds it still (tester, 2026-12-22, a timed bomb's glow).
- **An older run** never shows the watcher's own flame: its lighter and
  flashlight are lit while in the hand (they come on by themselves), nothing burns.
- **The watcher's own lights** (a lit lighter, a bomb in the hand) do not shine in a
  replay, and are as they were when it ends (tester, 2026-12-22, T-1187).
- A replay sounds the lighter's strikes and what burns, while it plays; a paused
  one is silent, and so is a run's ghost beside the runner. Left out: the clicks of the
  flashlight, putting the lighter away and quenching a weapon, which are among the
  run's recorded sounds (T-1196). A run that has those plays its strikes and fires
  from them too, and the copy in the hand stays silent for each it finds there.

**The runner's own look** (T-1184): "we want to preserve all of the relevant
sound, visual and animation effects" (author, 2026-12-22). A new run records its
runner's clothes, hair, face, armour with the pieces that broke off, blood, mud, paint and
wounds, and its ghost shows them, online runs too. Seen up to 0.3 s late: an
eighth of the body is read each time, to keep a run's frame cost down. An older run
keeps the watcher's look.

**The runner's own screen** (T-1185, the same words of the author's): a new run
records blood and frost on the screen, the grey of low health, the look under
a lake's water and the camera's shake and lean, when they change.
- **FIRST PERSON** shows them as they were. **THIRD PERSON and FREE CAM** show a clear
  screen (builder's choice: they are nobody's eyes).
- The watcher's own blood, frost and grey are never in a replay, and are back as it ends.
  Thirst no longer reddens their screen meanwhile (nor in noclip), and a paused or
  jumped replay shows the blood of its moment, not of the one before (T-2252).
- The lamp a dive switches on is the runner's too, at their eyes in every view, and the rebreather's
  mouthpiece it hangs on is seen in first person, as in the run. The watcher's own, still
  fading after a dive, is out of every view (tester, 2026-12-22: a whole replay went cyan).
- An older run shows a clear screen and a camera that does not lean.

**The run's field of view** (T-1344; the coordinator's ask, 2026-12-22, not reviewed by the
author): in first person a replay zooms as the run did. The watcher's own setting
stays and the runner's zoom goes on top of it (twice as large there is twice as
large here); only an open book is shown at the run's own degrees, since the game has one view for
it and the recorded cursor fits its page nowhere else. The way there and back goes straight from
the watcher's own, as far as the runner's had gone (T-2276).

**What is stuck on the runner's weapons** (T-1189, the same words of the author's): a
new run records each feather, tooth, coin and so on with its place, as it comes on, and the
ghost's weapon has those instead of the watcher's. An older run keeps the watcher's. Not
recorded: the pieces poison puts on a weapon at random (I-0491).

## Replay world restore (author, 2026-12-21, project thread decision cards)

The PC tester's replay research (T-0974 / T-0975 / T-0979 / T-0980) left open
questions; the author answered them on cards on 2026-12-21:

- **WATCH in a game reloads the spot's start** first, like RESTART, always.
- **When a replay ends** the runner is put back where they stood before it
  started (not at the spot's start).
- **The watcher's own game comes back whole** (T-2511, thread's call on the
  coordinator's order "watching must never cost the player anything",
  2026-12-25). Loading a start replaces the whole player and the world, and
  the single put-backs (bag, hands, stats) only covered what someone had
  thought of. WATCH now captures the game in memory before the start loads,
  and every way out that loads nothing of its own (ESC, Go, Go to, a
  restart to a spot without a start, a start that fails) loads it back as a
  Quick load. The place is back at once, the rest about a second later, then
  the single put-backs run as before. Rejected: a save of the player alone
  (the bag's views hang outside the player) and putting armour, clothes and
  weapon pieces back one by one (the game's methods give pieces away, and the
  next thing nobody thought of is lost again). A restart that loads its own
  start, or a loaded savestate, replaces the player on purpose: nothing comes
  back. Off: `[Runs] ReplayKeepsOwnGame`, config only.
  ESC while a Full load start still loads (T-2515): the load can't be stopped,
  and the player stands in its new world with empty hands until their own game
  is back. The start is then held, once the game is in, only until the game has
  asked for its cannibals (0.3 to 0.9 s; asked later, that setup would send
  their own game's away) instead of 1 s; a start in the lab, in a cave or
  without cannibals keeps the 1 s, and so does a player who was in a cave
  (loading a cave game back does not set the surface's cannibals up). Their own game takes about half a second
  more. No hit lands on them meanwhile.
  Cannibals when a replay crosses a cave (T-2518): a cave start's setup that
  still waits is dropped before the player's surface game comes back, and
  finished first before a cave game does. A player in a cave gets rid of the
  start's surface cannibals; their own are rebuilt only if the game still kept
  them (the first 30 s in a cave), else the way out starts new ones, as the
  game does.
  In a cave (T-2602) a member of another kind stands in for a captured one
  that did not come. After kills in the same world a Quick load still brings
  back fewer: the game lowers a family with each kill. The rest of the
  cave comes as in the game, so a cave family killed before WATCH comes back
  when the start needed a Full load (I-1539). For 20 s after they are put back
  the cave's cannibals are kept at their captured places against the game,
  which moves some of them high up as they fall asleep (T-2603); one that
  wakes and walks is let go.
- **Nothing hurts the player while a load runs, nor while a spot waits for the
  first move** (T-2513, coordinator, 2026-12-25). Cannibals beside the
  player hit in the second between ESC and his own game, and between any load
  and the first-move wait: health was put back, armour was gone for good. A
  hit there is the tool's doing (the game has no such moment), so it is
  skipped as in noclip, for every savestate load: RESTART, a loaded state, a
  Full load, the own game after a replay. Damage counts again within three
  frames of the load's end or the first move; a load that never ends gives up
  after 3 minutes at most. Not while a run spot loads the game's own way
  (`IRunStart`: as the plain game), not in an official run, not with
  `[Runs] HoldFreezesWorld` off (the wait part), and not by the game's god
  mode, which would fill the health the state was captured with.
- **No save during a replay** (T-2511): the game's save is refused while a
  replay is on and until the own game is back, its load's late step included
  (`Game/SaveHold`), with a notice. A replay writes nothing to disk itself, so a crash or a closed
  game leaves the slot as it was last saved.
- **Cave light:** the spectator chooses. The replay shows the run as the
  runner saw it, and the spectator can add a light while watching. The
  author asked for both; "as recorded" being the default is the
  coordinator's reading, not the author's words.
- **An online run whose spot is not on this PC:** WATCH fetches the spot's
  start state from the site, then loads and plays. Built in T-2663 for a spot
  that is not here and for a run made on another version than the one here. The
  start goes to a file of its own (`savestates/replay/start.fosave`), so
  neither your spots nor their starts change. Nothing from the site for 5 s
  (the coordinator, 2026-12-30: a 20 s wait was taken for a hang), or no such
  start there: the replay plays as before, says so, and the site is asked for
  that start again after 5 minutes at the earliest. While data keeps coming the
  fetch may take longer, `Fetching the spot's start...` on the page. From the title screen the watcher ends
  where the start puts them, nothing armed (thread's call).
- **A watched run shows its own splits** (author's question 2026-12-30, the
  coordinator's go; T-2662): the timer lists the splits of the spot version the
  run was made on, also when the watcher has no copy of the spot or another
  version of it. Your own times stand beside them only when they are of that
  version. It is the website's copy, read with the ONLINE page: never added to
  your spots, never armed. Official runs stay as they are (*Answers
  2026-12-02*: against the watcher's own splits).
- **How the world follows the ghost:** the hidden player rides along with
  the ghost, so the game streams caves and areas and plays the surrounding
  sounds itself (QA notes 5 and 6, 2026-12-21). This was the coordinator's
  call as a build choice, since it is the only way proven live. If the
  triggers it passes cause visible side effects, tell the coordinator.
- Defaults taken (no card): a replay never starts an official run; at the
  title, a replay with no spot asks the runner to load a game first; a
  new-game run's replay loads a fresh game under the cover. After a replay
  loaded from the title there is no place to go back to, so the runner ends
  at the spot's start, armed, as RESTART from the title leaves it (the
  thread's default, T-0974, 2026-12-22).
- Built (T-0975): the cave state follows the recorded cave events; riding
  the hidden player through the doors does not switch caves (live,
  2026-12-22).

## Timed spot sounds (author, 2026-12-21, project thread decision card)

QA note 4: one Settings row, off by default, plays a short sound on a
checkpoint and on a finish, and a different one on a new best.

Defaults, the author's to change once heard (T-1055, 2026-12-22, from the
PC tester's measured picks, relayed by the coordinator): checkpoint and
finish `ui_upgrade_success` (0.80 s), a new best `ui_complete` (3.33 s); at
the game's own volume (its FMOD mix); the row "Sounds at checkpoints and
the finish" sits in Edit HUD > Timer > LAYOUT beside the timer's settings,
stored in `[Runs] SegmentSounds`, not in a HUD profile. A run's first
finish counts as a new best.

## Answers 2026-12-22 (project thread: the timer's backdrop, T-1073)

- **Only the Backdrop slider darkens the timer** (author): the small
  black box behind each delta is gone ("nasty black backdrop ... doesn't
  respect the transparency of the backdrop ... definitely wasn't in the
  mocks"). A build thread had added it on 2026-12-13 for red over sunlit
  leaves; a contrast fix that draws something new is the author's call.
  Every layout has the slider (author, same day: "backdrop should be
  customisable for all modes"). As built: COMPACT keeps a value of its
  own, 0% until moved, so nobody's changes by itself; its current
  split's band is the yellow tint too, not dark.
- **No TRANSPARENT timer** (author: "redundant if that functionality is
  also achieved by just dragging the opacity slider to 0"): a saved one
  becomes the panel at 0%. The one difference: the current split's band
  is the panel's yellow, not dark. Replaces the first of the two
  transparent layouts of 2026-12-13; COMPACT stays.

## Replays: the world's changes (author, 2026-12-22, project thread)

- **The world stands with the replay** (author: "there's 3 things i noticed
  that are moving while the replay is finished/paused: time of day / birds /
  tree leaves"; T-1216). Paused, at the end or with the playhead held, the
  game's time scale is 0; else it is the replay's speed. One lever instead
  of a list of things to stop: wind, birds, water, clouds, particles and the
  day all run on it. The camera, the bar and the replay's clock run on
  unscaled time. The game's sounds pause with the world (thread's choice:
  FMOD ignores the time scale, and a standing picture with running rain is
  wrong); in slow motion they keep their own speed.
- **Exceptions** (thread): at the start until the restore's enemies are placed
  and its despawns through (as for the first move, T-1179), and for 1.5 s after a cave or lab
  switch the game runs at 1 or more even in a paused replay, since it places
  enemies and streams areas on its own time. The same after a far jump on the bar in a pause, and once
  a free camera that flew over 30 m comes to rest in one; half a second after a shorter jump (1.2 to 10 m) where the
  runner comes to a bush or leaves one, or it would stand upright until the replay plays (T-2848). Nothing is heard meanwhile (T-2808): the sounds are muted there, not paused, so what
  starts then does not come all at once later. A cave's light fades for 6 s
  of the game's time: a standing replay runs what is left of it at x10 after those 1.5 s, 2.2 to 2.6 s in all, seen in game (T-2874; the author, 2027-01-01: the movement is okay
  "as long as there's not a better way to do it"). The pause menu keeps its own 0
  and 1, and the sounds are on under it so its buttons click. In co-op the
  time scale is not touched, as the game's own pause doesn't.
- **Clock, weather and wind as recorded** (T-1212; thread's choices). A run
  keeps them twice a second as straight stretches (`wc`, `ww` lines): an even
  clock costs one line a minute. The author's idea (2026-12-22) of saving a
  clock or seed instead of an animation is used where the game has one: the
  sway of trees and bushes is three counters (IL), recorded and set. Terrain
  grass and clouds have no such value that can be set for sure; the game's
  two clocks are recorded so that they can come later.
- **The sun has a line of its own** (T-2519): the game lets it trail the clock
  by up to 5 degrees, so shadows drawn by the clock lay elsewhere. The light goes
  by the recorded sun, moon and night by the clock. Older runs: the clock.
- **The replay never makes the game's day turn.** The game acts on the time
  it finds (a new day, night's spawns, cannibals sent to sleep), so its clock
  stays in the part of the day the replay began in and only the light goes
  on. Hunger, thirst and days survived stand still meanwhile. The moon and the
  night's brightness go by that clock too, so those two scripts alone are
  shown the run's time while they work (`Game/NightSwap`, T-1221), and the
  night's or day's background sounds are switched. How bright the moon is, is
  a roll of the game, recorded since T-1221.
- **Rain is the game's own**, by `TurnOn` / `AllOff`, for its caves, snow and
  sounds; the rolls for new weather are stopped until the end, when the next
  one is 60 s away. The lightning is its lights alone, by the replay's clock;
  no rainbow yet.
- A run from before T-1212 gets the clock alone, at the game's pace.
- **What the runner takes, cuts and chops** (T-1210; thread's choices) is
  recorded as it happens (`wm` lines) and shown as a picture: the live thing
  stays and is only not drawn, a chopped tree is a copy of the game's own
  model without its scripts. The game's cut or pickup is never called: it
  would count in the stats, fill the bag and change the save. A falling
  trunk's way is recorded, since the game works it out from physics. Logs and
  sticks lying around belong to the thrown and dropped things (T-1195).
  Left out for now: the leaves and splinters of a cut, berries, mushrooms.
  A bush's berries share item and place, so the taken one's own name is kept and no
  other is hidden for it (T-2262); runs from before may hide the wrong one.
- **Doors, lifts, what breaks, fires, traps, rides, cutscene props** (T-1211,
  T-1213, T-1214, T-1215; thread's choices) go through one recorder and one
  table (`Game/PartTable`), not one per feature: the game's own call that
  starts a thing moving tells of it, then its share, place, animation or
  on / off is read 30 times a second until it rests (`wp`, `wk`, `we` lines).
  Nothing is read before, so a run pays only for what moves. How it was found and
  the change can have one time (read in that very frame): what rests until then is
  asked with the replay's own time (T-2858). In the replay the
  live thing is posed with its script asleep, or hidden and shown by a copy
  without scripts, and put back at the end; no method of the game that opens,
  lights, springs or breaks anything is called, bar the door's own placing of
  its leaves (`UpdateDoors`, no sound, event or state in it: IL).
- **Pieces that fly are recorded, not thrown anew:** the game pushes them by
  chance, and a second throw would land elsewhere than in the run.
- **What the run built** (a fire, a raft) is shown by a stripped copy of the
  building's prefab whose parts move, in place of the still copy. A wall, a
  floor or a big raft has no prefab with its logs: the model put together
  from the recorded ones is moved, log by log where a hit turned them. Logs
  put into a blueprint are shown finished from the moment they went in.
- **A raft or sled goes as a copy, also when the live one is here** (that one
  is hidden meanwhile): the live one's scripts would carry the watcher.
- **A quick load puts rafts and sleds back** where they stood at capture
  (`Game/DriftKeeper`), at rest.
- **What is taken with no call to hear** (mushrooms, berries, mud, T-1220)
  is gone in the replay when it went alone, within 5 m of the runner and 1.5 s
  of the Take key: else the game may only have unloaded it.
- **A burning plant is a picture too** (T-2292, new runs; `Game/BurnWatch`, `Game/BurnStage`): the run keeps
  each flame with its place, start and end and how far the plant has burnt; the replay puts up stripped
  copies of the game's flame and lends the live plant's renderers the burnt material. Nothing of the
  watcher's is lit, so nothing spreads or is saved. Ends are looked for each frame, not hooked: there are too many
  ways out of a fire. A burnt bush's pieces are a row of `Game/PartTable`, as a cut one's.
- **What hangs on a rack or grows in a garden is in the run as a picture**
  (T-1583; thread's choice): the game makes a copy in that moment, so nothing in
  the watcher's world is it. Meshes and materials by name with their places
  (`Data/HungState`), a new one when it changes; the replay draws them from its
  first second on and hides what the watcher's own rack or garden has there.
- **The game's health dial shows the runner's values** in every view (author,
  2026-12-22; T-1219; how: thread's choice). A stripped copy of each piece
  hangs beside the game's own, which stays as the game writes it but at no
  size: the game reads two pieces back into the watcher's stats. Bars come
  from the values a run records anyway; what is on, air, eye, fuel and the
  armour kinds are read off the dial five times a second (`Dial...` channels).
  Where the runner had no dial (book, cutscene) there is none. A run from
  before has the bars without marks. What blinks on it goes by the
  replay's time and stands with it (author, 2026-12-22 and 2027-01-02; T-2286,
  seen in game). The `Cold` value is now the game's
  `IsCold`; before, it never changed.
- **What a held thing shows** (T-1218; how: thread's choice): the squares and
  the pin of the map, the camcorder's film, and the animator any held model has
  of its own (the camcorder's lid, a bow). Which drawing it is and which pieces
  of the map there are come with the model's material and parts, recorded
  since T-1183 / T-1184. The engine can only play a film from its start (IL):
  one the replay runs into plays, muted, at its own speed; one the bar is
  dragged into stands on its first picture until it ends or the next begins.
- **The black screen** (asleep, knocked out, dead) is shown in first person
  only: from outside there is something to see.
- **Never left behind:** `Game/WorldPace` lets go by itself when the replay
  has not answered for five frames.
- **Buildings are recorded by one method** (author, 2026-12-23: "surely one
  good capture method would encompass all of them"; T-1588): every mesh of
  every building near the runner, once, then what changes on it (comes, goes,
  moves, wears something else), whatever did it. A kind nobody thought of is in
  it like any other. Conditions the coordinator set for it: it only reads,
  costs about 0.1 ms a frame, adds no hitches (smoothness before
  completeness), and no row of the older table goes before
  `scripts/all-blueprints.py` shows no more differences than without it.
  Which buildings are near is asked every 1.5 s (in a thicket less often), one column of ground a reading
  (T-2891; coordinator, 2027-01-02: spread it over the frames): all at once it took up to 0.99 ms. A run's first round and the one after a jump go three columns a reading.
- **The table stays beside it** for what is no mesh of a building: flames,
  smoke, lights, what flies about, doors, lifts and crates of the world,
  rides, cutscenes. In a replay it draws no mesh of a building recorded whole.
- **A replay chooses a building's level of detail itself**, by its own camera,
  and draws none past the last one's distance, as the game does (T-2500; until
  then the coarsest stayed however far): the game's switches follow the
  watcher's body. A level the run never saw switched on is recorded as it hangs there.
  Within 6 m of a border the distance does not decide, since the game switches metres late: there the run says
  which level it drew (`nv` lines, T-2519), used in first person only; from any other
  place, and in older runs, the distance alone.
- **The foam round a raft or houseboat is not recorded for now** (T-2608, coordinator: smooth beats foam): with it v0.24.519's gate had 9
  readings over 0.5 ms in 16 stretches of rowing, up to 2.2 ms, v0.24.518 had 1. That the foam is the cause is not shown; `SceneWatch.TakesFoam` switches it. As built,
  and as the runs of that build still show it, it is recorded like a mesh (T-2519), by its
  name (Foam, Splash): there as long as the game has it there, but each puff is
  thrown anew. Foam that comes after the raft was first listed has
  no level by distance and is taken at most 40 times a raft in a run (T-2604). After a jump it is made up as if 3 s old. Flames and smoke stay with the table.
- **A slanted mesh** (turned under a stretched parent: a large raft's ropes) keeps
  its middle and its longest side where the game draws them, the thin ones not (T-2501, `Data/SkewedPlace`):
  a copy has a turn and a size only.
- **The watcher's own building in the same place lets go of its meshes** and
  gets them back at the end; its renderers' switches are the game's, which goes
  on setting them by distance. One the run did not meet stays in sight.
- **What the new recorder has, the older table no longer writes down** (T-1622,
  after the all-blueprints test of 2026-12-23): a hit log, a stick put in, a
  rack's things, a gate's or wall door's swinging logs, a splinter until it comes off. It takes over the moment a
  piece leaves its building. Kept on purpose: the logs of a finished wall or
  floor (`RunBuilding.Pieces`), as the ghosts of a live run are drawn from them.
- **What comes off a building says how it looks** (T-1624): mesh, materials and
  size from the run's own lists, in the piece's key (`Data/PieceLook`). Its number
  among the building's pieces is another one in the prefab as soon as something
  was lit, added or taken, so a leaf flew as a whole stand. The game's own piece
  of that number is copied only for its light, flame or bones, or when the run's mesh
  is not found, and only when its mesh is the same. Runs from before this, and ones
  recorded with `RecordBuildings` off, still go by the number. A collider box
  (Unity's `Cube`, switched off) is neither recorded nor lit up in a copy (T-2294, T-2857).
- **What burns or shines on a building ends with it** (T-1630): the game breaks a
  fire without putting it out, so the replay asks whether the run's building still
  stands (`SceneSet.Stands`; one that a load brings back counts), and for one on a raft, or
  in a run without the building lines, whether the call that broke it was over a second ago.
  Until the last of a broken building goes (`SceneSet.OverAt`, 0.6 to 1.9 s in game) only its
  meshes are hidden here, its flames and light stay (T-1890). A fire that burns as
  the run meets it is written down as burning, from the run's start when it stood there
  before (`PartWatch.Met`): no call tells of it, and the watcher's world may not have it.
  A flame is no piece that comes off, and a piece begins when the game lets go of it.
  What stands on a raft goes along with it (`SceneSet.Carry`), so a fire lit in one place and
  broken in another is one fire.
- **What a load brings back is there from the load on** (T-1891): a building that was
  broken before stands again from when it is met (`SceneSet.BackSince`; such places are
  looked at in turn, two every 0.2 s), one that went with all the others from that moment, and one the game
  replaces within a second (a trap set again, a repair) from when the old one went: without a gap.
  A log that comes off is no longer drawn with its building from the moment it flies.
- **Bones are compared by turn too**, not by place alone: a stick that falls
  over about its end turns in its place (the deadfall trap).
- **Buildings without a collider** (a skull, a skin, a path's stones) are found
  by the names of the scene's roots, forty at each reading of a run's first seconds and again
  after a load, and among the last roots just after something was put up.
- **The first reading's work is done before the run** (`SceneWatch.Prepare`):
  the methods are compiled and gone through once as the player is first there. So is the look for what falls
  from a broken building (`ThrowWatch.Prepare`, T-2610): the first break after each game start took 0.6 to 0.83 ms, later ones 0.1.
- **Loose stones and bones gone after a replay are the game's doing**
  (game-notes *A dropped copy's despawn timer*: a minute old and the player
  over 20 m away): an effigy that burnt out drops them, and the test looks again minutes later.
- **A repair is one moment** (T-2152, I-1191): the game throws a building's meshes away
  and puts up new ones in the same frame, the recorder finds a hundred of the new at
  a reading. What went or came with the first that went is written at that one's time
  (`SceneSet.SwapAt`), rather than all read at once, which would be felt.
- **A mesh that is off went only once it has stayed off for a second** (T-2293), and is then written at the
  time it was first found off: the game switches near and far looks a moment after the border, and the
  replay had no wall until it came. Only meshes with a level by distance wait; one of those off for less
  than a second (a log taken and put straight back) never goes. If its level is left while it waits, it
  went only if it was on in that level: else the runner turned back before the game had switched. A new object that takes the place of one
  switched off came at that moment (as at a repair). One whose whole object is off went, also near
  a border, unless the game's distance script lists that object itself (T-2611: a fire lit from 5 m off, its border is at 10 m,
  kept its unlit sticks under the burning ones).
- **Loose stones and sticks are the run's own** (T-2612, `Game/LooseWatch`, `Game/LooseStage`, `ns` and `nx`
  lines, `[Runs] RecordLooseStones`): the game rolls them round the player's body, so no replay can work out
  where they lay. The run keeps those within 40 m of the runner (about 70 bytes each before packing; how many a
  second on foot is not measured yet); further off a stone is a few pixels. In a replay they are bare copies, and the watcher's own
  within 45 m of the runner lose their mesh meanwhile. They are found under the game's two pools by
  name, some a reading, never by a search of the scene. Runs of older builds show the watcher's own, as before.
- **Far things look as they did beside the runner** (T-1226, `Game/FarViews`,
  `[Runs] ReplayFarViews`): the game's `PlayerLoc` is lent the replay camera's
  place each frame. The watcher's body does not go along (each step cost 81 to
  136 ms), so loose stones on open ground come from the run (T-2612). Two more scripts go by the body and are
  handed the camera's place as well (T-2010, `Game/FarCells`, same switch): which cells are
  asked for plants, rocks and trees at all (from 480 m on there were none), and how far large
  trees are drawn (from about 400 m on there were none). Waterfalls and their rocks have a setting of
  their own that asks for the nearest player: it reads as off while the place is lent and is never written (T-2846); so do the zones with `MpSync`
  (suitcases, flare cases), but for those that show as the replay begins: a suitcase the watcher opened stays as it is, unless the body is moved for a run that goes into a cave (T-2847). After the replay the places it went
  through are asked again bit by bit, every other frame, never the whole map at once: that
  was a long frame and took pickups the watcher owns away 1,780 m off (PC, 2026-12-24).
  That begins only once the plant zones out there are hidden for sure (the second look, 3 s),
  so asking them again changes nothing of the save.
  Surf, ponds and tree wind go by the body too: they get the camera's place (T-2815, `Game/SoundEar`, with `ReplayWorld`; ponds and birds need `ReplayFarViews` too).
- **An animal's call is heard only when the replay plays over its start** (T-2887, thread's choice): it has no end of its own, so a jump to any later moment began it again. A fuse, a chase or a loop is taken up in its middle.
  The plant zones' seeds and taken plants are in the watcher's save, those of the zones outside the game's list
  (at least 45 of suitcases) only with the zone itself (T-2851): they are kept
  as the replay begins (`Data/ZoneLoan`; a zone in view is read as the game first
  hides it) and all given back in the frame it ends, before a restore too: one
  longer frame rather than a wait in which the watcher takes a plant that is then
  undone. A save written meanwhile gets what was kept, and for 10 s after it takes no plant
  for taken that the game has yet to put up again (T-2291). The sticks and rocks around
  trees hang on the pool, not on the save: `GreebleKeeper` keeps them the same way.
  `Random.seed` is not kept: every zone sets it wherever a player walks.
  Near views come in on the game's time: a paused replay lets the world run 1.5 s
  once the camera rests 30 m or more from where it last did (or, not in FREE CAM, the runner 10 m or more: a tree's near look has 15 m, and a far look bends for nobody; T-2848), and a spot that waits
  for the first input stops the world that much later after a far replay.
  Once the camera is 30 m off the body is held still, and until there is ground
  under it again (1.5 s at most): a rock's collider can go with its near look.
- **A capture is in a run's track, but is no cave event** (T-2297): the first death
  drops the runner in Cave 2. A split on that cave's entry must not fire for it, as
  before, so only the track gets the entry, for the replay. Runs from before have it
  worked out from the jump after the death to the one place the game uses. A WATCH
  with no start state follows the caves of any run that has some, from the surface too.
  Builders' call.
- **A load puts the food on a fire back as it was** (T-2296, I-1207): the save has a
  fire's fuel but not the food on it, so a start state's meat burnt from RESTART to
  RESTART. The capture writes it down itself (`Game/FoodKeeper`, header line `food`).
  A piece told by name and place, as it has no id in the save. What has cooked too far
  is put on anew by the game's own method: its look has no way back. A Full load does the
  same, or the first attempt would differ from the next. Left out: racks
  (their food is in the save) - wrong for food dried since, in since T-2888. Builders' call, not the author's word.
- **The watcher's own fires, food and collectors stand still under a replay**
  (T-2150, T-2151, I-1190, I-1210): the game's time runs on, and a replay's rain is the
  game's own, so whatever goes by them and is saved would differ afterwards. Held where
  it happens rather than put back at the end, so a save made meanwhile is right too:
  what takes the time of a frame is skipped (`Game/HeldSteps`); what goes by a kept
  moment has that moved along each frame, and what comes by an Invoke is put off by as
  long as the replay took (`Game/StandStill`, `Data/LateCalls`: how long an Invoke still
  has can't be asked). Which food, effigies and spawners there are is noted as the game
  wakes them, so WATCH searches nothing (T-2154: three searches were 27 ms). After a
  replay that restored a start, the bag given back is the watcher's own: its meat turns as
  long after ESC as it had left at WATCH (T-2290, `Game/MeatClock`). Not held: the runner's own values (put back otherwise), a trap
  something walks into, the tree sap's and the cannibal counts' next turn, which a
  replay can use up without effect, the red man's appearances once he was set off, the turtles'
  number, a body burning in a holder, `Fire` (its fuel isn't saved) and `FireStand` (none should stand in a loaded game).
- **WATCH's longest frame is made shorter, not spread out** (T-2616; the author: one larger hitch beats
  a stream of small ones). What the start asks the world for is noted as it wakes (`Game/WakeNotes`), kinds without
  an `Awake` are searched for as before; the pause menu and HUD are copied before a Quick load, which keeps the
  game's own, and only looked over after it. Thread's call, not yet measured in game.
- **The game's way-finding reads the watcher's hidden buildings with their meshes on** (T-2617, `Game/NavGather`):
  a replay hides them by taking the mesh off, and a tile worked out meanwhile would miss them after the replay.
- **The game's timer takes no loose stick or stone while a replay plays** (T-2606): it goes by how far the
  watcher's body is, which stays at the start, while the run's runner may stand beside them. What it took in
  the run is written down (a `wm` line) and goes in the replay at that moment. What hangs under a cut sapling comes back with a
  Quick load and has its whole minute again: the capture does not know its age, and a run and its replay should begin alike. Builders' call.
- **Bushes give way to the replay's runner through the game's own code** (T-2153,
  I-1193): nothing is recorded, so old runs have it too. An object with the player's two colliders as triggers
  and the game's `touchBendingPlayerListener` goes where the runner went
  (`Game/BushVisitor`, `Data/BushWalk`), on the one layer that meets the bushes and hardly
  anything else. A bush takes strength and direction once, as somebody comes in: after a
  jump on the bar, or steps while paused, it leaves and comes in the way the run did; for
  2 s a bush that comes up round it still gets that, as near views take up to a second
  (lent for the physics step alone: a bush that lies goes by the speed of every frame). A bush it jumped out of
  is told that its five seconds of swaying are over (T-2295): it draws a new visitor only then. Paused, a bush
  stays as it is until the replay plays: letting the world run for it would show. For a bush it comes
  into right after a jump, the bush's own trigger says when the run came into it, and the game's listener worked out over
  the recorded way from then on says which way, how fast, and how far the bush has settled since (T-2600, I-1565). The way alone cannot
  say it: one who stops before a bush and one who stops inside it leave the same one. Shown in a model of the listener
  and the bush (`BushWalkTests`), not measured in game. The visitor goes by the steps of the physics, as the player's own body does:
  a smooth one is heard about a third slower at 255 frames (T-2859, I-1322; worked out; seen in game 2027-01-01). At another pace
  the steps stay as many a second of the watcher's. The run's frame rate is not recorded, the watcher's stands for it. The visitor has the player's two colliders, the
  body's and the head's: a plant bends once for each (T-2859; read from the code, seen in the run and in its replay 2027-01-01).
- **The flames of a fire's or an effigy's stand-in are as old as the run's** (T-2601, I-1564): switched on after
  a jump they grow by the game's time, and paused none passes (read from the code, not measured). `Data/FlameAge` compares the
  two and has them made that old at once. The watcher's own fires are never touched.
- **What the run built where another building broke is not that one** (T-2613, I-1564; two of one kind within 5 cm do share
  one line, and the first shows both, with only what was switched on since the second was built,
  unless a load put that one back): a part's
  owner must be of the same kind of building, not only of the same name and place (every fire's script is on a "Trigger"), and
  one of the same kind gets a stand-in of its own (`SceneSet.TookPlace`); the run keeps a line for each kind in one place
  (`PartSet.Find`). A repair, or what a load puts back, is the same building.

## Every kind in replays and spot states (project thread, 2026-12-22)

- **The author (2026-12-22 11:41 UTC):** "we want to preserve all of the
  relevant sound, visual and animation effects - so that replays (and
  hence quickloads) are as accurate as possible. i'm also looking towards
  100% - and i agree on your proximity capture, that makes sense, but i
  still think it's a miss not capturing fish, sharks and whatever else
  you mentioned." And 12:15 UTC: enemy recording is never clipped (the
  caps on keys go; the thread "Shrink saved replay data" changes them).
- Who builds what: live kinds, a cannibal's state and silencing hidden
  live enemies are this thread's; bodies, ragdolls and cut limbs of
  animals and cannibals and the one sound recorder are the thread "Show
  bombs, prompts and menus in replays"; the world's pace in a replay is
  "Show world changes in replays".
- Each kind is built only from its live read (rule 7): the questions,
  split into IL and live, are tasks/notes/enemies-missing-kinds/questions.md.
- **Fish and sharks in replays (T-1255, built from tester-2's reads;
  nothing of it seen in game):** recorded as animals (`animal:fish_large`,
  `animal:shark_base`) in **8 slots of their own**, so a pond's ten fish
  never take a land animal's slot (the last of the 8 is the shark's
  alone); same reach (40 m in, 50 m out). **They still share the
  animals' share of keys (16,000 keys, 150 tracks) until the caps go**
  (the author, 12:15 UTC; the thread "Shrink saved replay data" changes
  `ActorSet`'s limits, this thread leaves them alone): in a long run by
  water fish could use that share up and land animals would then stop
  being recorded, so this task is released only together with or after
  that change. Nothing new in the file format: a fish's random
  type is its material in the look, and the copy takes the mesh that
  belongs to that material from the prefab's own `fishTypeMesh` /
  `fishTypeMat`. The copy has `Fish` stripped like every script, so a
  shark's copy cannot bite. Left out, said plainly: pitch and roll (a
  track holds a yaw: the shark's 6 to 13 degrees of tilt and a dead
  fish's roll are not shown; a dead fish sinks upright), the shark's
  ragdoll (bodies thread), fish in a spot's start state (next).
- **Birds and geese in replays (T-1258, built from tester-2's reads and
  the IL notes; nothing of it seen in game):** recorded as animals
  (`animal:lb_sparrow`, `animal:gooseGo`) in **8 more slots of their
  own** (16 since T-2644: 11 geese were counted at one lake;
  still at most 8 taken up in one pass), the nearest within 40 m. Their copies come from the bird
  controller's `birdPrefabs` (else one of its own birds) and a goose
  controller's `goose`, since neither is in a pool. **The two lists and
  those prefab fields are known from IL only** (the tester found its
  birds by type): if a name is wrong the log says `reading birds:False`
  or `geese:False` and nothing is recorded, nothing else changes; that
  log line is the first PC step. The goose flocks' controllers have no
  list, so the scene is searched for them **once per loaded level** (15
  to 25 ms in this game, gotcha 11; at the recorder's first pass with a
  free slot, never on a timer; the first draft searched every 5 s, which
  the check caught as a hitch in official runs). Left out: pitch and roll (a flying
  bird's 31 degrees, a climbing goose), feathers and ragdolls (bodies
  thread).
- **Already covered, no code:** sea turtles and tortoises are among the
  nine land kinds; a trapped rabbit is a creatures-pool rabbit and is
  recorded as one (a new actor: the one that walked in ends with `gone`);
  a fish in a fish trap is a pool fish (T-1255). **Not covered:** the
  rabbits shown in a cage are the cage's own objects, part of the
  building (the buildings recorder's, not an actor).

## A spot that waits for the first move: the world waits too (project thread, 2026-12-22, T-1179)

- **The author (2026-12-22 11:32 UTC):** "if a spot with cannibals/animals
  captured is 'waiting on first move', it should also freeze the other
  instances too - not just the player."
- **How (the thread's choice of mechanism; his to overturn):**
  the game's time scale is 0 for the hold, the pause menu's own way, and
  not the replay's per-enemy switch-off (T-1152). Reasons: a switched-off
  script's `Invoke`s and coroutines run on, so attack and despawn timers
  would be skewed by the wait, which is what must not happen; animals,
  fire, thrown things and the time of day wait as well with no code per
  kind; everything starts in the frame the clock starts. Vanilla writes
  only 0 and 1 during play (game-notes *timeScale*), and the hold is the
  practice file's, never run mode.
- It starts only when the restore is through, because the restore's own
  work needs game time to pass: never in the hold's first two frames; not
  while a savestate action runs; not until the enemies are on their spots and the ones the
  placement sent away are gone (`EnemyKeeper.Clearing`: 1.2 s of game
  time after any placement, whether its step still runs or not; the
  game's despawn takes 1 s of game time); not while
  `SavestateModule.Settling` is on, which counts every late job of a
  restore while it runs (`Late`): held items put back (the lighter's
  put-away), the rope grab, a ride, a door, a cutscene's fast-forward,
  the blueprint pulled out. So the enemies move until they are placed:
  at least 1.5 s on a surface quick load (the old plane hull is
  cleared then, and the hold waits for that too), longer after a full
  load (the game rolls its families first). Not reached: on a cave quick
  load with a captured sleeper that clear can still run up to 3.3 s into
  the run. A new restore during the wait lets
  time run until it is through.
- Windows that wait in real time for something the game does in game
  time count only while time runs (`Core/RanClock`): the story-spot,
  stick and new-pickup watchers, the setup hold after a full load, a
  sleeper's fix-up 4.5 s after placement. The late cave pickups' window
  is game time. Under the pause menu they ran out before; no longer.
- Known and accepted: a captured sleeper is set back on its spot 4.5 s
  of running time after placement, which is now up to 3.3 s into the
  run; one from a capture before T-1254 may stand awake during the wait.
- Sounds already playing play on, as under the pause menu. The pause menu
  opened during the wait keeps its own 0 and 1; one frame of time can pass
  when it closes.
- **The picture and the finish card** (T-1355, tester-1 2026-12-23): the
  wait begins with the body and camera put where the player is, and again
  as the world stops, because the game only eases them there in game time.
  The last run's finish card closes as the wait after a restart begins, as
  it would lie over the spot he asked for (the thread's choice). Not after
  the auto-restart, which comes on its own 1.2 s after the finish: there it
  stays until the next clock starts. The splits panel keeps the last times
  until then in both, as before.
- `[Runs] HoldFreezesWorld`, config only, on. No row (a row needs a mock).
- The coordinator (2026-12-22 11:49 UTC) agreed to time scale 0 if the PC
  shows: looking around and whatever the hold allows today still work,
  the lighter and held item look as before, the first press is never
  lost or late (first second of movement against the option off, at 60
  and 240 fps), the timer starts on that frame, the menu or a load during
  the wait leaves the scale right, an official run never sees it. If
  looking around does not work at scale 0: back to the per-enemy way.
- **First PC look (tester-3 at 15e58245, 2026-12-22, bridge input, 60
  fps):** places, poses and the count of 5 enemies stand still through
  the wait at time scale 0; the first forward axis ends the wait on its
  first frame at time scale 1 (0.106 m a frame later, 6.2 m after 1 s).
  **The camera does not turn during the wait, with the option on or
  off** (the same bridge mouse move turned it 69.5 degrees outside the
  wait): the older hold locks the view (T-0497, `LockView`), so the
  runner cannot look around while waiting, T-1179 did not cause that and
  it is no reason to go per enemy; the older hold is not changed for it.
  A real mouse was not tried. The captured sleepers standing or crouching
  on that spot are not T-1179's either (the same with the option off):
  T-1254.
- **Captured sleepers lie before the world stops (T-1254, built
  2027-01-01; seen in game):** asleep for the game at once, a body
  spawned anew goes down by its Animator's own steps, for seconds; the wait
  stopped it on its feet. Letting time run until they lie down by themselves was
  tried first and is out. The capture now keeps the sleeper's pose and the restore gives it
  back once the body is on, about 1 s after it spawned. In a header line of
  its own, `sleepers`: a version before it would refuse the longer `enemies`
  entry and leave the cannibal out. A capture from before it has no pose:
  its sleepers still go down by themselves until it is taken anew. Seen in
  game on 2027-01-01 (508aa5d25): right but for the first RESTART after the
  world was loaded, where the bodies come on 1.8 s after the placement and
  the world stood by then. Now the world stops once the sleepers within
  170 m lie, at most 3 s after the placement; without one as before.
- **A captured cave family whose last member died comes back without a Full
  load (T-2284, built 2027-01-01; seen in
  game).** The game destroys its
  spawner with it, so another cave spawner is copied to the place with the
  captured settings (`EnemyKeeper.BuildCaveSpawner`), and one beside it is
  left to the family it fits (`FamilyRecord.Pick`).
- **A jump into a fire shows its flames as old as the run's (T-2283, built
  2027-01-01, seen in game, its dying
  seconds too).** Flames of molotovs and plants are worked out
  again with each jump, in the particles' own seconds. For 20 s after a
  thrown fire the game's flame pool is looked through for flames no hook told
  of: once two and a burning plant were missing in a run, cause not known.
- **Cave cannibals captured on the floor get their turn back (T-2281, built
  2027-01-01, seen in game).** A spawner's `paleOnCeiling` covers the whole
  family, but its members walk and sleep on the floor too: only one captured
  more than 1 m over the ground counts as hanging. And where a wait for the
  first move is coming, the place is held until the world stands, like the
  turn: an awake one ran up to 12 m off in the last 0.4 s. Seen in game the
  same day: right, but for a sleeper that turned on after it was laid down, 8
  of 10 RESTARTs. What turns it is not known, so it is turned back each frame
  while it sleeps, until nothing has turned it for 1 s (20 s at most;
  `Game/SleepersTurned`; seen in game 2027-01-01). A cave family one of which died
  came back one short after Quick loads (I-1339): the live spawner's number is raised
  to the captured one first, never lowered.
- **Captured cannibals stand on their places from the first frame (T-2280,
  built 2027-01-01, seen in game the same day).** They stood at their camp for 0.7 to
  0.9 s after a load with no wait. The place is written again in LateUpdate
  for the first second, so whatever else moves them in the frame is never
  drawn (`Game/PlacesHeld`). The spawn's own routine is left running: it
  can't be stopped alone, only all of the spawner's at once.
- **No noise wakes captured sleepers while they are placed (T-2279, built
  2027-01-01, seen in game the same day):** in 1 of 22 RESTARTs a family stood
  awake, its sleeping FSM in the states a noise leads to; in 3 of 5 where a
  captured cannibal did not spawn and the rest stood about for 1.5 s first.
  For 1.2 s after the placement, and before a wait until the world stands (3 s
  at most), one in those states is sent back to sleep: its sleeping FSM off,
  then the game's own `initWakeUp`, which takes 0.2 s.
  A hit and the game's own waking are left alone; after that a noise wakes
  them as always.
- **Awake captured cannibals face as they did (T-2278, built 2027-01-01,
  seen in game the same day):** only the `_BASE` object turns, the root never
  does, and the capture read the root. Its turn is kept in a `turns` line and
  held for 1.2 s of game time after the placement, and where a wait for the
  first move is coming until it has stopped the world (5 s at most); then
  their AI has it.
- **Second PC look (tester-3 at 15e58245, 13:53 UTC; T-1271):** standing
  still, sounds, first move at 60 and 240 fps, pause menu, RESTARTs and a
  quick load in the wait all pass. Three faults with the option on:
  (1) the world stops 1.5 s after the restore and captured attackers 3 to
  5 m away hit in that time (100 health to 40-58 in 4 of 5 restarts).
  **Now a held runner keeps his health and cannot die:** each frame of
  the hold, once the restore has given him his own health, what a hit
  took is put back (`RestartHold.KeptHealth`: the highest seen since),
  and `CheckDeath` / `Fell` / a shark's bite do nothing
  (`DeathHooks.HeldFrame`). The
  first version held the game's god mode as a replay does; the checker
  stopped it: god mode sets health to 100 every `Update`, so a spot
  captured at 40 would have started at 100. The hit's own reaction
  (stagger, sound, the red blur) still plays in those 1.5 s. The
  thread's choice: stopping time sooner is not possible (the restore
  needs it), and a runner who cannot act should not lose health to a
  wait. Only with the option on, never in an official run. (2) After a surface Full load the lighter and axe
  were not in the hands through the wait and came back 3 s into the run:
  `RefreshHeld` ended when Equip was accepted, and taking an item out is
  animated in game time; it now ends half a second of running time
  later, once the hands are free. That was enough for the axe; the lit
  lighter was held and burning but below the picture, the animator's
  `leftArm` layer stopped at 0.61 of its raising state (tester-3's read,
  2026-12-23). The job now also waits until that layer has left the
  raising state (hash 425455377) and is in no transition, 3 s at most. (3) Small, open: the red blur of a hit
  just before RESTART stays for the wait (it fades in game time):
  needs the blur's members read first.
- Still to prove on the PC: the first-input
  reader works at time scale 0; enemies and animals stand in their pose and
  go on in the clock's first frame; a RESTART pressed during the wait
  still places everything; ESC during the wait.

## The finish screen's keys (author, 2026-12-22, project chat, T-1295)

- **A key watches the run just completed**, beside the restart and hide keys
  (author): `run.resultsWatch`, F9 by default, the practice file's, the same
  WATCH as an attempt's on the Practice tab. The build thread's calls: F9
  (free in the game's maps and ours); no key after a run from a checkpoint,
  which is never saved and has no WATCH anywhere; watching cancels an
  auto-restart that is waiting.
- **No buttons on the finish screen** (author: "ugly" legacy buttons on ESC):
  the key caps stay with the pause menu open, where the keys work. Copy link
  went with them; F4 opens the run's page.

## The first input and the wait (author, 2026-12-22, project chat; T-1346, T-1347)

- **The author:** "if you hold a movement input through the restart, you can
  move freely without triggering the clock, and only trigger it once all
  movement keys are released together and then a movement key is pressed
  again". The wait ended on any key that was down, the start event wanted a
  new press after 0.25 s without one. Now the start is primed by the
  placement and the first reading with an input down fires it, held or new.
- The thread's choices: what is down from the restart itself is not a first
  input (Restart bound to a key of the game's, the click on GO, Enter in the
  search), until it is released; movement counts even then, because it moves
  him. A Go is primed the same way, as nothing holds him there. Looking
  around and Esc stay out, as before. Run mode's own start is unchanged. An abort
  or an edit does not prime it (a spot that waits stays primed): there he is on the
  move, and a held key would start the next attempt at once.
- **The author:** the wait "puts the player incorrectly into a free-fall
  state, which raises the viewmodel and plays a ground hitting noise when the
  spot was not captured that way". Cause (IL, and seen live by tester-3: the fall
  state one frame after the body is held, the jump pose 0.2 s later, the
  landing sound 0.07 s after the first input; the height never changes): one
  physics step without ground contact after the placement starts the game's
  fall, and a held body never lands. With ground within 0.15 m under him the
  hold ends that fall by the game's own soft landing and lets him go standing;
  with none (captured in the air) his fall stays as it was. The wait counts
  as no air time for the landing sound in either case.

## Zones and the body (author, 2026-12-22, project chat; T-1348)

- **The author:** "any touch of the character's playermodel or hitbox should
  be enough to trigger it (probably the playermodel, because the collision
  hitbox seems to trail ahead a little?)". Until now one point fired it: the
  middle of the body.
- **What touches: a fixed upright cylinder at the model's root**, feet to
  head (4.7 m, 3 m crouched), radius 0.66 m (`GhostBody.TouchRadius`). Measured
  on the PC (tester-3, 2026-12-22): the capsule's own radius is 0.66, and that
  is where the model ends in front too - at a sprint the toe joint reaches
  0.53 m ahead of the root, the hands 0.13, the head stays 0.1 to 0.5 behind.
  Outside it: hands hanging at the sides (0.9) and the back leg of a sprint
  (up to 2.2 m behind). Not the hitbox:
  the game moves it 0.4 m forward when the runner looks down (game-notes), so
  a time would depend on the view; that also fits what he noticed. Not the model's bones: hands
  and feet swing with the step and the held item, so the same crossing would
  split at different moments, and the run file does not read them. Cost: one
  position, two collider numbers and a few multiplications a frame, nothing
  allocated.
- **Leaving a start zone he spawns in is unchanged** (the thread's choice,
  his to overturn; it departs from T-1348's first contract, "stops when no
  part does"): the clock starts when the middle of the body goes out. Waiting for all of him to be out was
  built first and taken back: it started the clock with him already in, or
  past, a zone set close behind, and gave shorter times for no gain (the
  checker's rounds 2 to 4).
- **What it does to times.** An end or a checkpoint comes earlier by the
  radius: 0.05 s at a sprint (13.5 m/s), 0.10 s at a walk (6.5 m/s). A start
  by leaving a zone or on first input does not move, so such a segment gets
  that much shorter; a start by walking into a zone comes earlier too, and
  the total stays about the same. A zone entered from above or below fires
  up to 2.35 m sooner.
- **Old times are kept** (the thread's choice, his to overturn): the route
  fingerprint does not change, so old and new times share a board and the new
  rule is slightly favoured. Nothing is published yet, and retiring every
  zone spot's times for less than 0.2 s would cost more. Official
  runs start and end on game events and do not change. Recorded paths and
  run files do not change.
- **A zone he already touches from outside** (the spawn just beside the start
  zone, the end zone a step past the start or right under it) fires as before
  the change: when the middle of the body goes in, or at the next touch once
  he has let go of it. Firing at that first touch would start or finish the
  run standing still; waiting for him to leave first would never fire (the
  checker found that one). A start zone lower than his middle counts by its
  outline on the ground: with his feet in it he is in it, and leaving the
  outline starts the clock. Walking into the start
  zone starts the clock at the touch, but the zones after it wait until his
  middle is in the start zone too: with his middle in both then (a loop,
  whose end lies about the start zone) he must leave the end first, exactly
  where he had to with a point. He has left it once his middle is out.
  His middle never reaches a start zone lower than it: there the zones after
  it stop waiting as soon as he stands in it clear of them.

## Run lines at the feet (author, 2026-12-22, project chat)

"Run lines should be drawn at the feet rather than the middle of the
torso, otherwise they ... get in the way during a run as they're too close
to the player's camera." Every run line - the comparison's, your own, the
failed run's, the extra runs', a replay's and its trajectory stretch - and
the checkpoint dots and the ghost's marker are drawn 0.12 m over the feet
(`GhostBody.LineDrop`, 2.23 m under the recorded capsule centre; the
crouched capsule keeps its feet there too). Where the feet sank into the
terrain (beach sand, ~0.24 m; PC tester 2026-12-22) by at most 0.5 m, a
line point is kept 0.12 m over the terrain instead, read once when the
line is built (`GhostBody.OverGround`); more is a cave's roof, and terrain
under the feet (buildings, water) changes nothing. Only the drawing moves: what is
recorded, and the timing, zones and comparisons computed from it, are as
before, so old recordings draw at the feet as well. The website's 3D view
draws its lines the same way (`map3d.js` `LINE_DROP`), and its ghost ball
sits on the line, Follow framing it there (the coordinator's call: a ball
2.23 m over its own line read as wrong).

With the lines at the feet, **Behind scenery** defaults to **Faint** (the
coordinator's call, 2026-12-22, the author's to overturn): the PC tester
found them mostly hidden in tall grass with Hidden (no piece beyond ~10 m
on the meadow, dashed by cave bodies), whole with Faint. A stored Hidden
moves once (`[Runs] RunLineBehindMoved`, as T-0400 / T-0893), since it
cannot be told from a pick; the changelog says to pick Hidden again.
Grass alone not hiding the line is a filed idea (it is drawn in the same
depth-writing pass as walls).
- **A feature switched off never looks available** (author, 2026-12-22, after
  the demo to the speedrun.com admin: a freecam chosen with Views off was "a
  stuck camera rather than hiding or greying out the feature"; it "came off as
  broken functionality rather than opted-out features"). As built (T-1250 to
  T-1253, table in tasks/notes/T-1250.md): hidden everywhere, the search menu
  and Edit HUD too, and nothing of it stays applied. Replays leave Views
  (they were its since T-0786): they play whole with Views off, as WATCH is on
  TIMES and ONLINE. The build thread's reading of "I wanted to showcase
  replays, but I had views disabled", easy to turn round.

## Answers 2026-12-22 (project thread: the Views filter, T-1066)

- **The collider filter is worked in freecam, not on Views > WORLD**
  (author, on mock `docs/mocks/T-1066.html` rev 2: "moving it all into the
  free cam ... having like the largest drawn and hidden lists in the free
  cam version of the menu. Sort of like we have the edit HUD overlay ...
  a lot more centralized and easier to manage. And then we can just keep
  the views tab for just toggling it on and off"). Views > WORLD keeps
  the MOVE and SHOW switches; the filter rows and the two lists go to a
  panel in freecam / noclip. He likes the aim design ("I do like the free
  cam design. I think it's kind of neat"). Drawn in rev 3; the build waits
  for his yes on it.
- **The filter is its own mode, opened from Views, not hidden behind
  freecam** (author, on rev 3, 2026-12-22 15:14 UTC: "it's going to be
  confusing hiding the world filtering behind the FreeCam. So it still
  needs to be available as like a separate option, similar to the zone
  editor. When configuring timed spots"). Views > WORLD gets a `Filter`
  row that opens the flying view with the panel open; TAB in freecam /
  noclip stays as the short way in. Rev 4 draws it and is the mock the
  build follows ("once that's all addressed, the stuff that I've mentioned,
  you can go ahead and build the filter mock"): no further review.
- **CLEAR ALL and scrolling lists** (same message: "how it looks like when
  there's a lot of filtered options and maybe a button to clear all. And a
  way to potentially scroll through"). HIDDEN carries its count and CLEAR
  ALL; a long list scrolls inside the panel.
- **Shading for colliders and triggers** (same message: "some sort of
  shading on collisions and triggers, because sometimes the boxes are kind
  of out of proportionately large. And it's hard to see exactly where they
  line up with the actual game terrain"). A `Shading` strength in the
  panel: a see-through fill in the shape's colour, cut off where scenery
  is in front, so the line where a box meets the ground shows.
- **Nested shapes: NEXT** (his question: a big cube with tiny cubes in it,
  keep the big one and hide the small ones or the other way round). The
  thread's answer, built: the crosshair takes the nearest shape; MOUSE 3
  NEXT steps to the shape behind it along the crosshair and round again; a
  shape the camera is inside is not in front of it; HIDE takes only the lit
  one.
- **The thread's calls in the build, not the author's word** (forest-ux
  and the checker, 2026-12-22; his to change): opening the filter with
  Colliders and Triggers both off switches Colliders on (they are off at
  every launch, and the panel would open on nothing); Views' `Filter` row
  shows `N HIDDEN` while a filter is left on (it hides shapes on foot
  too); CLEAR ALL also removes names typed on the Developer tab; the lists
  show 4 and 6 rows before they scroll, so a full panel ends above the key
  row; the fill is always cut off by scenery, whatever Behind scenery says.
- **No ONLY** (author: "kind of a useless extra feature when you can just
  filter out one item anyways"). Cut from the mock, never built.
- **WORLD's PREVIEW goes** (author: "the preview is kind of redundant
  because you're always going to sort of suck at making a preview ...
  they're just really bad in terms of showing how things are really going
  to look in practice"). The live world in freecam is the preview. This
  narrows *Views previews live* (2026-12-14) for WORLD. Open, his idea, not
  decided: the other pages' previews as "a glass through to their real
  game scene" (T-1003 is the task for the preview scene).

## Answers 2026-12-19 / 22 (project thread: the website's UI pass, T-0961)

Mock `docs/mocks/T-0961-site.html`; the build follows it once each page is accepted.

- **The site's frame:** one header line (title, tabs RUNS / PRACTICE / COMPARE / INSTALL, account); RUNS is a list of categories and each board its own page; no subtext under a page title; a band always reaches the page's edge; no ALL difficulty; no "place when set" column (author, 2026-12-19).
- **RUNS and PRACTICE stay two tabs with one search for both** (letters match in order, matched letters yellow, results under a band per kind), not one merged list (author, 2026-12-19).
- **No file downloads on the site**: runs reach it by themselves, a runner handles no file (author, 2026-12-19).
- **A spot's page:** one map for everyone, no background or layer options, no values panel; the replay bar is the tool's own minus what the site has not, its key row small under the bar; FULL SCREEN top right on the map, EXIT FULL SCREEN with its ESC cap in the same place; underground, the map follows the runner's layer and dims the rest (T-0965) (author, 2026-12-19).
- **FOLLOW always rides the picked run** (its camera: *The website's Follow*, T-1182): picking a runner whose run is off the map puts it on until the next pick (T-1289's reading).
- **COMPARE stays for 1.0, as a retiming tool first** (replacing the moderators' retimers) and a comparison of videos second; frame rate, start, end and splits read automatically as far as that proves reliable - a server-side experiment the author judges afterwards (T-1279) (author, 2026-12-21 / 22).
- **Directions on the site are paths and lists, not sentences:** where something is in the game reads as key, tab, row; features are bullets; no text that assumes the runner already knows (author, 2026-12-22: the sentence form "reads AI coded").
- **INSTALL** has no ModAPI restart step: the installer is to place the patcher (T-1280). No big heading over a band of the same name, no link the footer already has (author, 2026-12-22).
- **A runner's name** is the Steam name, or the speedrun.com name once linked; a changed name is fine as long as it stays tied to the same runner id (author, 2026-12-22).
- **The site's top bar is one width on every page**, COMPARE's 1560 px (author, 2026-12-30: "i kinda prefer it filling the top bar in the compare page vs the rest so if you could make it consistent would be great"); the pages under it keep their own widths.
- **The site's tables, one standard** (author, 2026-12-22: "we should have a standardized ruling on tabulated data ... apply it everywhere"; the pass's reading of it, on top of *One spacing rule for table columns*): columns as that rule says (32 px gap, 16 on a phone); every column name in the band white at one size; every cell on the first line's baseline with the same space above and below; the name white, numbers (times, places, counts) white, words about the row (who, when) light grey, all data at one size; colour only with a meaning (yellow own, gold the best, green / red a delta, grey a rank number or a tag). In `tasks/notes/T-0961-tools/new.css` under *ONE TABLE STANDARD*.
- **The account page:** BEST RUNS as drawn, with its own endpoint (author, 2026-12-22: "a nice touch"); speedrun.com can be unlinked on the site too, not only in the game (author, 2026-12-22). Built so UNLINK works from either sign-in: from a game's it drops that game's link, from the key's it drops every game linked to the account, since no one game is signed in (T-1283's reading of it).
- **A runner signs in on the website from the game with or without a speedrun.com account** (author, 2026-12-22, decision card "Yes, straight from the game"): Settings > General shows Runs on the website > OPEN to everyone who uploads; it was for linked accounts only since T-1010, so the others could not open their own private runs (T-1343).
- **The site's DISCORD link** is the community server's one invite, not the QA server's (author, 2026-12-22).
- **The site mock is accepted for the build** (author, 2026-12-22: "the frames are more or less fine ... we could go through a redesign again later"); not drawn: admin, COMPARE's detection (waits for T-1279).

## Online spots update by themselves (author, 2026-12-22, project chat)

"I thought we discussed automatic updating so that spots wouldn't need to
be manually updated? ... the online spot is made by me, but I don't have an
option here to delete it off of the website"; and "it mentioned it as a
personal best although I already had a better time on this spot ... I can't
find a way to view my last 5 attempts on this online spot." As built
(T-1320, T-1321; the details are the build thread's):

- **No UPDATE.** A downloaded copy follows the website (T-0983); the
  runner's own spot sends its edits there once it is saved, left alone 10 s,
  not open in EDIT or the zone editor and no clock runs. Only a spot already
  on the website and theirs goes, only with sending on; an edit never puts a
  spot there. This replaces the website half of 2026-10-10's "only gets what
  is explicitly uploaded"; "never a half-edit" stands (the wait).
- **A moved zone or start is a new version of the spot**: it is the one
  listed and downloaded at once, with an empty board; the earlier times stay
  under their own version (only the same route compares). A later run on an
  older copy, the maker's other PC's too, does not bring the old zones or
  name back. That PC's local spot stays the older one: deleted there,
  DOWNLOAD brings the new one.
- **DELETE ONLINE for its maker**, asked once. It takes the spot and its
  runs off the website; the local spot stays. While other runners have runs
  on it the website refuses (their times are not the maker's to delete; an
  admin can), and a later run of its maker puts the spot back, both as before.
- **The online best is the personal best** when it beats the runs saved on
  this PC (a reinstall has none).
- **ATTEMPTS beside TOP TIMES** for a spot that is here: LOCAL's TIMES page.
- Answers to a click stand at the pane's foot and never move the tables;
  what worked and shows is not said.

## Spot editing: first input, item change, no ZONE kind (author, 2026-12-22, project chat; T-1340)

The author, on editing a spot: "we need to simplify the event system and make
starting on first input the default start trigger rather than a zone", "get
rid of the start on key trigger, and just keep that functionality for the
manual timer", the item split "should keep it simple and just look for any
change in relation to that item (gained, lost, acquired) - but not something
that detects a change where for example an item is detected as changed by -1,
but it was actually just equipped", "get rid of the zone kind entirely, as
that's what the zone editor is for". Runners had said the LiveSplit
autosplitter splits late: it sees an item only once it is in the bag.

- **A timed spot's clock starts on the first input**: ticking TIMED sets it
  (the end stays a zone where the runner stands). A start zone is drawn in
  the world zone editor; its remove key on the start puts the first input
  back.
- **No key start.** The clock's Kind list is FIRST INPUT / ITEM / EVENT.
  Starting by hand is the free timer's. **No KEY split either** (author,
  2026-12-23, T-1356: "i don't really like the idea of key splits at all.
  we have a manual timer for that functionality"): a checkpoint's and the
  end's list is ITEM / EVENT; an old spot's key split keeps working and
  its row lights no Kind. ITEM / EVENT stay for the clock (the thread's
  reading; his to cut).
- **No ZONE in a Kind list**, and none of the typed zone fields
  (coordinates, Here, radius, box size, polygon points): a zone row shows
  ZONE and EDIT IN THE WORLD, which opens the editor on that zone.
  + Checkpoint still makes a zone where the runner stands (the thread's
  call: the quickest way to a checkpoint, and it needs no field).
- **An item split is the item alone**: any change of its count, written
  `item <id> change`. It counts from the clock's start, then from each split
  that counted the item, so two checkpoints on one item take two changes and
  an item taken early splits when its checkpoint comes up (as an item
  already in the bag always did). The >= / <= / == button, the amount and
  the relative tick are gone from the editor.
- **Counts are the game's own, the held item included**, read every frame:
  an equip is no change, and a pickup counts at the E press, not when it
  reaches the bag (game-notes *Counting an item*). The in-tool autosplit
  list reads the same counts.
- **Old spots are untouched**: manual and zone starts, sphere / box /
  polygon zones and `item id >= +n` rules load, write, fingerprint and fire
  as before; an old item rule has a row under the item ("Fires at 3 or
  more") whose USE ANY CHANGE makes it the new kind. A Kind word clicked on
  a zone row asks first ("Replace this zone?"): the zone is gone with it. A build before this one does not read `item <id> change`
  (it warns and drops that checkpoint), so a spot made here and fetched by
  an older build loses its item splits until that build updates.

## The command line (author, 2026-12-22 / 23, project chat; T-1441 to T-1443)

The author, on the search menu's redesign: after Roblox's Cmdr bar, "not
1:1", "an enhanced, more user friendly and powerful version of the game's
built-in terminal". On mock rev 1: the centre placement; Enter runs and
closes (Shift + Enter stays); the game never pauses while it is open; the
list scrolls by the wheel; no `game` in front of the game's commands. On
rev 2 (`docs/mocks/T-0713-command-line.html`), 2026-12-23: "command line is
fine for now - i'll give more design feedback later as i use it. just get it
built for now". So it is in before 1.0.

- **`/` is the command line**, the search menu there is. Its bind keeps the
  old search view's id, `panel.search`.
- **The run file has open, set, hud, do, compare, run, bind / unbind, rebind,
  alias / unalias, update, tool, reports and help**: no practice command and no game console command (rule 12).
- **It is to have "full functionality of the tool via that command-line
  interface"**, for "quickly achieving things without navigating the UI" (the
  author, 2026-12-24). T-2192 lists what the tool does against what can be
  typed (tasks/notes/T-2192.md) and adds the first part;
  T-2194 to T-2198 add the rest of that table.

The thread's own calls where the mock left it open, his to change:

- Ours win a name the game also has; the game's version is `game <name>`.
- `run` is not in the practice file: no run can be started there, and a word
  that never works must not be offered (T-1250). The mock lists it there.
- `show` has colliders and triggers, not zones: the Zones row itself is held
  off the Views page (T-0916).
- `set` offers what the pages offer: a tick, a choice, a slider, by its label
  ("timer backdrop" for Edit HUD's); not action rows, nor the picked value's
  or spot's own pages. A greyed row refuses.
- `do` does what a key does (T-2192), by a name of its own, the key grey at
  the right; a plain word finds it too ("abort"). Not there: keys that are
  held, a mode's keys (a replay's, flying, the zone editor), and keys whose
  work has a command. A switched-off feature's are gone with it. No hold is
  asked for restart or abort: the line was typed. What does nothing now says
  so ("no run is on"), where the key itself stays silent.
- `open` also takes a page of Settings, Practice, 100% or Views: `open settings keys`,
  `open views world` (T-2558; only the pages the tab shows now).
- `hud <name> [on | off]` (T-2196) is Edit HUD's ticks: the timer, the finish
  screen, the inputs, each value and item, and an item with no row yet is
  added. Where a value stands and its text stay Edit HUD's.
- `set feature <name>` is an OVERLAY FEATURES tick; "feature" in front, as the
  bare name ("paint", "game") is a page's too.
- `rebind <action> <key>` is a row of Settings > KEYS, a mode's keys with the
  mode in front (`rebind replay pause p`); `none` clears it, `default` gives it
  back. A key that is taken is given all the same and that is said, as the page
  does; `bind`, which makes a new key, refuses one.
- `savespot [name]`, `watch [spot]` (the best own run saved on this PC) and
  `compare <run>` (the page's own list) are the Practice page's by typing.
- `run <category> [difficulty] [plane spawn]` (T-2194): the two its page has,
  in either order; left out, each is what the page has picked. What is typed
  becomes the page's pick, as a click there does.
- `downloadspot`, `sendspot`, `removespot` and `deleteonline` (T-2195) are the
  Practice page's DOWNLOAD, On the site, REMOVE and DELETE ONLINE. The last
  three ask for Enter twice, and so never run from a key: sending too, though
  the page's tick sends at once, as a typed line can be a slip. Two spots of one name have their id behind it.
  The website's list is asked for when one of these is typed, not when the
  line opens.
- `edit`, `renamespot`, `duplicatespot`, `starthere`, `cleartimes` and
  `deletespot` (T-2197) are a spot's simple changes; splits, the end and zones
  stay on the EDIT page, which `edit <spot>` opens: they are placed by looking
  at them. The last three ask for Enter twice; `cleartimes` and `deletespot`
  want the spot named, as a blank one could be another than meant. (The
  thread's call, 2026-12-24, agreed by the coordinator; the author's to change.)
- `update`, `tool <run | practice>` and `reports` (T-2198) open the page with
  its question, which is answered there: a restart or a sent report can't be
  taken back. `update` starts a check at once, as that asks nothing. The Enter
  that ran the line is no answer until it was let go. The 100% list is `open
  100% missing` and `open 100% all`. (Same call.)
- `goto` knows the runner's spots and the twelve crash sites. The mock's
  "East" and "North" hints are left out: the game's axes are not those.
- While the line is open every key typed and every click is its own (the overlay's
  own hotkeys, F2 say, still work as they do over the menu); what is behind it
  waits as it was, a box that asks too (I-1172), and is answered once the line
  is closed. The Enter or Esc that closed the line counts again only after it was let go.
- A click on a row takes it, as Tab does; a click beside the bar closes it.
- What a command shows by itself (a tab, a load) gets no notice.
- Shift + Enter stays only where there is something to stay over: a command
  that opens a tab, loads a spot or moves the player closes the bar.
- `bind` takes only a free key: not one the overlay or the game uses, not a
  left or right click, not a pad's button (hold a second key: `shift+f6`).
  Its row is on Settings > KEYS under COMMANDS, where another key or none can
  be given (none is `unbind`: the line is gone); RESET ALL KEYS leaves it alone. To put another line on the key,
  `unbind` it first.
- A line on a key does nothing over a menu, and waits as the bar does: not
  while a replay shows, in a run only over the pause menu.
- **The game's console** (stage 3): of its 185 commands, 16 are never
  offered (`Data/ConsoleCommands.Never`: they run code, send something out,
  load a level under the player, fill the memory, belong to the console's
  window, or do nothing that lasts: `terrainpixelerror`, whose value the
  game's `PlayerPreferences.Update` writes over each frame, T-2204). Of the rest a command is offered when its code shows that it can
  run without the console being awake (no coroutine, no field its start
  fills, nothing left to its window); the log names each one left out and why. That reading cannot
  see everything: trying each offered one on the PC settles the rest
  (tasks/notes/T-1443.md step 9). The game's own cheat switch stays off.
- `game <name>` is there for goto and enemies only, the names both have.
  (On the PC, 2026-12-23: 156 offered, 14 left out. `enemies` is one of
  them, it goes on after the call, so ours by that name is not there either.)
- An answer of the game's that says it did nothing ("not found, cancelling",
  its usage line) counts as not done, whatever it may have done besides.
- A name of several words needs no quotes, and its words may come in any
  order: `open edit hud`, `give plane axe 2` for the item Axe Plane (T-1590).
  Quotes still work, and what Tab fills in has them. The exception is a key
  of two words: `bind "keypad 5" help`, as the words after it are the command.
- They need a loaded game, no load running and no run on. The four that
  destroy something (`save`, `clearsaveslot`, `clearallsettings`,
  `resetstatsandachievements`) ask for Enter twice and never run from a key.
- `give` / `remove` and `time` do not go through the console: its `additem`
  takes no count, and its time command moves the light only. `time` sets the
  clock (morning 8, evening 17, night 22), and no day is counted for it.
- `speed` is until the pause menu or the inventory closes: the game sets 1.
  **Any load ends it too, and `cavelight`'s lamp** (T-2517, thread's call on
  the coordinator's question, 2026-12-25; the author's to change): a Full load
  always did, a Quick load and a Keep loaded restart kept both, so a restarted
  spot was timed at double speed without a word. A loaded state is the game as
  captured. `god` and the tool's own switches stay, as they are settings. Cost:
  slow motion over many restarts is typed again each time. After a replay the
  lamp hangs there again if it did before WATCH, wherever the player's own bag
  comes back (not after a restart or a savestate that loaded its own state);
  the speed is 1, as after any replay.
- All of it goes with OVERLAY FEATURES' GAME tick, as `god` does.
- A named command is letters and digits and cannot take one of ours' names;
  naming it again replaces it. Both kinds are kept in
  `config/ForestOverlay/commands.txt`, as typed; RECENT lasts one session.

## The run timer keeps real time on long runs (author, 2026-12-23, decision card; T-1395)

Fixed before 1.0: the run clock and its load time are summed as doubles. Each
frame was added to a float, which rounds: a simulated even 144 fps was 20.9 s
short after an hour, and how much depended on the frame rate. Runs over about
30 minutes now read slightly differently from before and the same on every PC.
Times already saved stay as they are; nothing recomputes them.

## The replay bar steps aside while the run plays (author, 2026-12-23; T-1601)

The author: the game's bottom-left lines (GATHER LOGS 1/92, an item taken,
can't carry more) "keep as is"; for the bar "a method to hide the replay bar,
reposition it, or some sort of on hover ... run it through UX and pick the most
rational decision". Picked, with one `forest-ux` ruling, and his to change once
he has played with it:

- **The bar and its key row hide themselves, as a video player's controls do.**
  They are up when the replay is first seen (5 s, after the start's load), for
  3 s from any of the replay's keys (pause, a step, a frame, the speed, the view,
  SPLITS / INPUTS / ACTIONS), while the cursor is free (RIGHT CLICK) or the
  timeline is dragged, and at the run's end (SPACE plays it again). Then they
  fade out in 0.3 s, paused too: a paused frame is where the runner's lines are
  read. They come back at once. FLY's keys, the wheel and the mouse do not
  bring them back.
- **Every key acts while they are away**, and the same press brings them back.
- **No new key and no other place.** A hide key would be one more key for what
  the bar does by itself (the hide-all key still hides everything); the top has
  the title, the timer and the splits; a key row at the right still meets a
  long line. "On hover" cannot be a mouse move: the mouse looks or turns the
  view, and is never unlocked in play.
- **Nothing is left on screen while they are away** (no thin progress line:
  the timer has the time, check 23b). It did not until T-2660: a replay's timer
  was drawn without its clock, which the bar was to carry (ui-pass.md, third
  round, 2026-12-16), and the author saw a timer that "doesn't seem to be working"
  (2026-12-30). The clock is back under the splits, the watched run's time in
  the live timer's look, bar up or away, so the panel never changes height. How to bring them back is the key row
  seen at the start and the tick's hint.
- **Views > REPLAY > Auto-hide bar**, a tick, on by default; off keeps them
  up, as before. `[Runs] ReplayBarAutoHide`.
- **The bottom-left corner is the game's lines'.** Nothing of the overlay is
  drawn there while the bar is away. The input overlay no longer goes to the
  bottom left in a replay (that replaces the mock's place, T-0712-modes `rp
  .inp`, I-0215): it keeps the place Edit HUD gave it and is only lifted clear
  of the room the bar and key row take, the same room whether they are up or
  away, so it never moves as they come and go.
- **Telling the runner's from the watcher's** (the inventory decision of
  2026-12-22 named the replay bar for it): with the bar away the replay's
  title at the top, which stays, does that.
- **The timeline is the full width, and the game's dial moves up while the
  bar shows** (the author, 2026-12-30, T-2652: "since when did the replay bar
  not fit the screen width?", and to moving the dial up instead: "sure, it just
  looks awkward otherwise"). This replaces T-1609, where the bar ended before
  the dial (the dial had stood over the right end of the timeline in T-1601's
  check). The dial is measured on the screen (`Game/DialShow.Box`) and stands
  clear above the room the bar and its key row take (`DialShow.Lift`); as the
  bar fades it slides back, and it is in its exact own place when the bar is
  away, a window is over the replay, and however the replay ends. Outside a
  replay nothing is touched. Only where the dial cannot be moved does T-1609's
  rule still hold: each row of the bar level with it ends 14 px (1080 p) before
  it. SHOW HUD off, or a dial that cannot be measured: nothing is moved.
- **A mark's label and count stay clear of the keys** (T-1617, the thread's
  pick): the label stands over the key row where the row reaches it, and the
  input overlay is lifted 24 px (1080 p) more for it (38 with the key hints off); the timeline stands 2 px
  higher than the mock's at 1080 p (5 at 768), so a count never touches a cap.
- The watcher's own lines go off screen for the replay (T-1130); the runner's
  are drawn at the game's own place, which this leaves free (T-1603, below).

## The replay's camera trails as the run's did (T-1626, thread's call, 2026-12-23; not seen in game)

The replay's camera was 0.12 to 0.25 m ahead of the run's while walking (PC,
78abda40a). Not a time shift: the game eases the body, and the camera on it,
after the player (game-notes *A copy of the player's body*), and the replay's
copy stood on the player's position itself.
- **New runs record it**, official ones too, with the look and the animation
  (`[Runs] RecordRunner`) (`bl`, at the end of the frame with each position
  sample) rather than the replay working the easing out: the game does not
  ease on a rope, a ride or in a cutscene, and a teleport is its own case.
  About 175 KB packed for an hour of running without a stop.
- **Older runs stay as they were.** Working it out for them would put most of
  a run right and some of it wrong, and nothing in the run says where.
- The figure (also as a live ghost) and the third person view's middle go
  with the body; the marker and the run line stay where the player was.

## The runner's bottom-left lines in a replay (T-1603, 2026-12-23)

From I-0611; the author: the lines "keep as is", in the game's own place. How
is the thread's pick, for him to change after a look:

- **The game's own lines, piece by piece**: what to gather, items taken, can't
  carry more, tutorials with their key. Each text, picture, colour, fade and
  slide is recorded as the game draws it (`UiTrack.Lines`, `ul|<kind>`) and put
  on a copy of the game's own line of that kind, by the replay's clock.
- **In every view**, as the stat dial is, not in first person only: they are on
  the runner's screen and stand on nothing in the world.
- **Gone when the runner did not see them**: the bag open, asleep, the game's
  HUD switched off. The watcher's own come back when the replay ends.
- **They make way for the bar** (T-1608; the first look in game showed them
  through it, both hard to read): gone while it is up, in as it fades out,
  paused too. With Auto-hide bar off they stay away; where no bar is drawn
  (the HUD hidden) they show.
- **One switch with the prompts and counts** (`[Runs] ReplayPrompts`), no new row.
- Runs recorded before have none. A quick load needs nothing.

## The runner's pause menu in a replay (T-1670, 2026-12-23)

The author, 2026-12-22: "i'd want the true menu to be recorded alongside the
mouse navigation and interaction ... same with the book and menus". The run's
clock goes on under the pause menu, so a replay has those seconds. How is the
thread's pick, for him to change after a look:

- **The game's own menu, piece by piece**: the list with what is lit up, the
  options pages with the runner's settings, slides and fades, over the blurred
  world, with a cursor on the runner's way. First person only, as the bag.
- **Option rows look as the runner had them** (T-2256; the author, 2026-12-30:
  the mouse rows "seem to be recorded as the game's own UI rather than the
  tool's"): the overlay's dropdowns, sliders, numbers and open lists, drawn
  again from what it drew in the run. The game's own controls under them are
  not recorded any more. The overlay's title line above them is the watcher's
  own, and the little cubes of an open tint list are missing. New runs only.
- **The book's tabs rise under the cursor** as in the run (T-2256; the author,
  2026-12-30): every part of the book that moves or changes its material while
  it is open is recorded, not a list of names. New runs only.
- **Nothing of ours is drawn into the world while it is up** (T-1671): run
  lines, markers, outlines, hitboxes, paint and zones lay over the menu.
- **The cursor is the pointing hand** the player has there: the picture the
  game gives the system's cursor, 32 pixels high at any resolution.
- **What was opened of the overlay itself is not in it**: then only the blurred
  world and the cursor show. A save's picture is not either.
- **The ghost tint's two swatches** are shown in the run's colour as the runner
  saw them (T-2030, new runs).
- **Under the watcher's own Esc menu** nothing of ours is drawn into the world
  during a replay either, in every view (T-2030). The runner's menu, prompts,
  counts and bottom-left lines, and the replay bar with its keys, are away too
  until it closes (T-2250); the replay's title stays. Then the runner's menu is
  as it was, and the bar is up for 3 s, as after an F2 window or a replay key.
  F2 opens the game's menu too, so the same goes under the overlay's window.
- **Nothing is paused for the watcher**, and no new switch: it goes with the
  prompts and counts (`[Runs] ReplayPrompts`). Older runs have none.

## The game's icons over buildings in a replay (T-1551, 2026-12-23)

The white house stood over buildings of the watcher's world but not over the
hut the run built. The thread's pick, for the author to change after a look:

- **All of the game's icons over places, not the house alone**: a blueprint's
  hammer and a flag come the same way, and one that stands for several near
  each other stands where the runner saw it.
- **First person shows the runner's, and only those**: their colours, at their
  size in the picture; none for a runner who had the game's option off. The
  watcher's own are held back meanwhile, so none is there twice. Their option
  is not touched, and third person and FREE CAM show their own as ever.
- **With the prompts and counts** (`[Runs] ReplayPrompts`), no new row. A run
  from before has none recorded: there the watcher's own stay.

## Seven open design choices answered (author, 2026-12-23, project chat)

- **Practice times follow the timer's Decimals setting** (T-0922), lists and
  tables, LOCAL and ONLINE alike, minutes always (`0:06.77`). A delta that
  rounds to zero is a plain grey `0.00`: no sign, no green or red.
- **Key hints shrink, they do not wrap** (T-0923: "wrapping is honestly ugly
  when it happens"). At 16:10 and narrower the key row alone gets smaller, by
  whole pixels, down to 11 px; the mode's title, bar and labels keep the
  height's size (this replaces T-0902's one smaller scale for the whole
  mode). A row too wide even at 11 px wraps at its full size. The finish
  screen's keys and the search menu's key list do the same.
- **Speed is the bare number** (T-0928): no unit after it. Its label "Speed"
  in front stays, as every value has one (T-0336).
- **A fresh install shows nothing under the title line** (T-0928): no HUD
  value is ticked by default. The last one that was, the run timer popped out
  of the panel, is off now. A runner's saved ticks are untouched, and a HUD
  profile file with no line for it keeps what it showed (T-1620). With no
  value to bring back, Edit HUD's Values tick opens their page. While the
  timer panel shows the clock, the Run timer value would draw nothing: its
  row is greyed with "Shown in the Timer" under it, it is not counted, and
  the search does not offer it (T-1605; *A feature switched off never looks
  available*).
- **Key hints are white, gold only under the mouse** (T-0936), cap and word
  alike, everywhere: footers, boxes, Updates, the send box. It replaces
  "yellow like the other footer actions" (T-0940), PLAY's yellow (T-0594) and
  the dim caps beside a yellow word (T-0983, T-0990). The yellow marked the
  main action of a line; its place at the right and ENTER say that already.
  On Settings > KEYS a changed key is white too, told by its reset mark.
  The Runs tab's own pale yellow on words under the mouse, which no decision
  asked for, is that gold too (T-1613); the plane map keeps it for the dot
  under the mouse, as the picked dot is gold.
  Gold stays where it is a state, never a hint: docs/ux.md check 49. The
  small x, + and reset marks are no hints and stay grey (the coordinator's
  call, not the author's word; I-0635).
- **F6 NEW SPOT HERE stays on the empty Practice page** (T-0936), against the
  mock's bare BACK.
- **Edit HUD's headings and sliders are Settings'** (T-0937): dark bands and
  hairline sliders, as the closing review built them, not the Edit HUD mock's.
  The author may redesign further after a look.
- **The first-start box moves right only where it would cover the title's
  menu** (T-0938), 16:10 and narrower; at 16:9 it is centred, as the mock.
  It cannot be dragged, as no other box can, and darkens the world behind it
  also when it was opened at the title (T-1612; the coordinator asked for one
  behaviour everywhere, the author has not said which).
- **The HUD outline stays 2 px at 1080p** (I-0335), to be looked at again.

## One UI, the search menu on top (author, 2026-12-24, project chat; T-2190)

- **The MODE button and the modes behind it are gone.** The author: "get rid
  of the MODE button, and just keep the search menu as a feature extension of
  the current UI (the idea behind it is to have faster typing functionality
  for quickly achieving things without navigating the UI, having full
  functionality of the tool via that command-line interface)". The search
  menu is `/`, *The command line*, unchanged.
- **The panels mode and the search mode are legacy designs**: archived in
  `docs/legacy/`, not planned (T-0713 closed).
- A config with `[UI] Mode = Panels` or `Search` opens the one UI. The entry
  and `panels.txt` are left in the runner's files, read by nothing.
- **The small grey mark at the game's default** under the brightness and
  contrast sliders stays as built (the author, same message: "i think just
  keep it"; I-0340).

## The moderators' feedback, interim (speedrun.com, 2026-12-23 / 25; passed on by the author, 2026-12-27)

What the speedrun.com admin and one verifier of the game answered so far. More
moderators may still write, so nothing here is the game's ruling yet; *settled*
means settled between the author and the admin.

- **Runs with the tool on speedrun.com** (admin): generally yes, as long as a
  run is as hard to fake as with the base game; no test period needed. The
  tool must stay optional. *His opinion, not the moderators' decision.*
- **The vault door's freeze** (admin, author): not changed in runs, as every
  old run would have to be retimed; the background load is the practice
  tool's only. *Settled.* So since T-2210; T-0868 is closed.
- **The plane crash opening at x3** (admin): fine, it is before the timer.
  *His opinion; nothing to change.*
- **Fewer processor cores** (admin): fine if it changes no timing and nothing
  else in the game, to be tested. *Open:* only the frame rate has been
  measured with it on (T-0797); the comparison is T-2621.
- **One key to one other key** (admin): fine, remaps are used already.
- **Sending a run to speedrun.com from the game** (admin): fine if it is the
  same as sending it on the website.
- **Restart on death** (admin): unsure at first, later in favour; the verifier
  has no problem with it. *Open:* they describe it as a jump back to the save
  with no load, which is the practice tool's Quick load. In an official run a
  death ends the attempt and the tool starts a whole new game (a real load and
  the opening, *Answers 2026-12-10*). The load leak's fix is a separate one,
  on in both files.
- **A ghost during a run** (admin against, would reconsider; verifier for
  it): *open*, and nothing changes: *No ghost, line or other drawing in
  official runs* (author, 2026-12-11) stands.
- **Other mods** (admin): assumes none, as always. The tool reports any other
  mod as a problem already.
- **A run played offline** (admin): watched like any other run, the codes only
  an extra check. As built: it reads "Partly checked", never a problem, and a
  moderator's approval puts it on the board.
- **Replays beside the video** (verifier): replays as the only proof would
  shut out most viewers and make verifying more work; video and replay
  together would be a good check; maybe a vote. *Open.* As built: the video
  stays the proof, and a run's page plays its route in the browser.
- **The categories are set up from speedrun.com by themselves, and the
  moderators look them over** (author, admin). *Settled.* T-2620.
- **The rules are ticks** (author's proposal, the admin agreed): a moderator
  ticks per category what is allowed, and one tick gives both the rule in
  plain words ("No bomb boosts") and the detection in a run. Easy to copy
  between categories, as many are alike (admin). *Settled.* T-2619.
- **A detected move is a hint, never a rejection** (author, admin): a rough
  sieve; the moderators watch the run as always, and the detection is
  adjusted as they find false or missing hints. *Settled*, and as built.
- **Every category is configured completely before the moderators see it, and
  they only skim it before publishing** (author with the admin, passed on
  2026-12-30). *Settled.* T-2805: whatever a category's own rules on
  speedrun.com say is filled in, moves included; what they do not say stays
  undecided and is marked, never guessed; publishing stays a moderator's.
- **Not answered:** which moves are banned where the written rules name none
  (the admin: too many to go through; marked "to decide"), what Any% Bombs is
  (its rules ban the explosives glitch its name is about),
  whether the on-screen code is needed in every category, and fixes that only
  shorten loads or remove stutter in general.

## Answers 2026-12-30 (project chat, on the live admin page)

- **Creative is a difficulty, not a setting beside it** (author, 2026-12-30:
  "difficulty and creative are the same option, creative is a difficulty
  option"). T-2810: one Difficulty control on /admin's category form and the
  same words in a category's public rules. The stored `difficulty` and
  `creative` values and the judging stay (the plugin reads them); a free
  multi-select of modes is still T-0607's.
- **The rules a runner reads are generated from the category's settings**
  (author, 2026-12-30: "i don't see the point of a bunch of extra text boxes
  that will just get messy"). T-2811: the two text boxes are gone from
  /admin; the form shows the generated rules. Imported lines no setting
  covers are kept: three recurring ones are ticks, the rest a short list.
- **Event names are internal, a moderator never reads one** (author,
  2026-12-30). T-2811: *Run ends when* is a list of what happens in the game.
- **"Difficulty picked first" is not a moderator's setting** (author,
  2026-12-30: no point beside the difficulty). T-2811: off the form; the
  saved value stays (Bathrobe% and Shark% offer Creative first).
- **The overlay feature locks are redundant and off the form** (author's
  question, 2026-12-30; answered from the code: official runs start with
  the run tool alone, which holds none of the 16 features). T-2811.
- **Manhunt stays a draft; making it an official run is after 1.0** (author,
  2026-12-30: "more of a gimmick qol feature for later that we can deal
  with after 1.0"). Its three forced features (logs in the inventory, item
  caps, fast building) are practice tools the run tool cannot apply.

## Decided 2026-12-31 (the second bug hunt)

- **The category given at a run's start decides which rules judge it**
  (coordinator, on the bug hunt's recommendation, 2026-12-31; I-1674,
  T-2833). A report that leaves its category out or names another one is
  judged by the start's rules and marked amber for the moderators, not
  refused: the mark says why. The builder's own addition: the same goes for
  a version of the category that was replaced over a day before the start, else naming an old, laxer
  version would be the same way round. No official run exists yet, so no
  verdict anyone relied on changes. docs/website.md *Which category judges
  a run*.

## One mouse sensitivity, and distance per 360 (author, 2026-12-31, thread cards; T-2841, T-2842)

- **One MOUSE SENSITIVITY row on the game's CONTROLS page, a SEPARATE X AND
  Y tick splits it** (card, variant A of `docs/mocks/mouse-sensitivity.html`).
  The game's two values stay underneath; an install whose X and Y differ
  opens with the tick on and both untouched, and taking the tick off is the
  choice that makes them equal. The author's reason: nobody sets the two by
  hand any more. The number gets one decimal (the thread's call: 7.84 and
  8.46 both read "8").
- **The sensitivity row changes its unit: GAME, CM, IN as three underlined
  words, no list** (card, variant D; the words instead of a list are the
  author's, same day), and a MOUSE DPI row while a distance is picked. A
  distance past the game's range stops at its end. The factor was measured
  in game the same day (0.05 axis units a count; game-notes *Mouse look*).
  The thread's calls (T-2842): no DPI typed reads NONE and the rows keep the
  game's number until one is; apart, the Y row reads its own distance (the
  game turns up and down at 4 to sideways' 5), so equal distances are equal
  turns; centimetres with one decimal, inches with two. The unit words and
  the DPI take the pointer only, like the tick row.
- The thread's calls, not the author's (T-2841): apart, the rows keep the
  game's own translated names X SENSITIVITY / Y SENSITIVITY, not the mock's
  HORIZONTAL / VERTICAL; the tick row takes the pointer only, the keys and a
  pad step past it (the game's page has no key step to give it).
- Official runs: it writes only the game's own two values inside the
  slider's range, so the thread reads it as allowed; not yet put to the
  moderators.

## The second game copy's results count (author, 2027-01-01, project chat)

- "Yes of course", asked whether results from the second copy of the game may
  close checks of the 1.0 plan: it is the same build on the same PC. `tasks.py`
  takes `--by tester-2` for `confirmed` as it takes `forest-tester`; a task
  with a step nobody saw stays open all the same.
