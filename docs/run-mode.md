# Run mode and anti-cheat

Designed with the author on 2026-10-02. The goal is to let runners use the
tool in real runs, so they can practise with it and run with it, **without
asking more of new runners than installing the plugin, and without adding
work for verifiers**. The speedrun.com moderators have not ruled yet; this
gives them something concrete to judge.

## The honest limit

Anything on the runner's PC can be beaten by someone who rewrites it. The
plugin is open source, so a fork can report anything, and no key hidden in
the DLL stays hidden. The author's example: a mod that makes Megan repeat one
attack. Such a mod can cheat an **unmodded** run today, and nothing catches
it. So the bar is:

1. During a run the tool can do nothing the unmodded game cannot.
2. It makes the common cheats harder than they are without the tool,
   splicing above all.

**Why splicing is the verifiers' worry:** savestates turn "a perfect segment
to splice in at a cave animation" into an unlimited supply. Without the tool,
a splicer needs two full attempts that reach the same point.

**Security rests on what the server knows** (the nonce, when each checkpoint
arrived, which upload came first, whether the video's codes match the log),
never on secrecy. The format is public, so an admin who knows it has no
advantage.

## Decisions (author, 2026-10-02)

- **Runs start from preset saves, not new games** (author, after phase 1
  shipped: "we don't do runs from starting a new game. we already have
  preset saves that we could potentially transfer into spots"). Decided
  and built in v0.24.213 - see *What starts a run* below. What a run
  allows should come mainly from the **community spots** (one per
  category, made from the preset saves) - "don't worry too much about it"
  (author) for the per-feature details now.

- **Automatic, fully locked.** Every new game from the title screen is a run
  attempt. Practice features are *locked*, not just marked, so an accident
  cannot spoil a run. There is no End run mode (T-0574): a game loaded
  any other way ends it and its attempt (reason `another game loaded`, T-2550: it stayed open
  until the title screen), and the title screen is a reset. Practice earlier in the
  session does not block a run; the report notes it.
- **Back to the title screen = a reset** (author). The next new game is the
  next attempt. Run mode stays on in between.
- **The F2 window** no longer counts as practice. During a run it opens only
  over the game's pause menu, which already holds the player (holding the
  player mid-run could stop a fall).
- **Reload save on death stays on in a run** (author, 2026-10-02: an
  optional QoL that saves runners menuing and load waits). Since T-0554 (2026-12-04) a
  reload in run mode ends the attempt; before, the attempt went on through
  it. A run started from a run spot has its save in no slot: there the reload is the run spot's
  Restart, which ends the attempt as a reset and starts a new one (author,
  2026-12-03, T-0552; decisions.md). In the Race profile it is
  **Automatically restart attempt on death** (author, 2026-12-04, T-0554:
  "you die, run is dead"; renamed 2026-12-10, T-0617): the death ends the
  attempt and the next starts the way the run started - a new-game run
  skips the death and starts the same new game (its difficulty and spawn;
  `DeathOutcome.RestartRun`, `Core/IRunRestart`; Hard Survival too, no
  save being reloaded), a run started from a run spot reloads the save and that
  load starts the next; the boss fight always restarts, and the only other
  toggle is *Restart on the second death instead of the first* (the
  capture). The practice revive (back to a spot)
  stays locked. Run mode **never switches it on**. (Until T-0531 it did not follow the
  runner's *Skip the title screen* setting: in a run the reload went through
  the menu path, until T-0464 proved the in-game path
  (`LevelSerializer.Resume`) gives the same game as a manual reload (exit to
  the main menu -> Continue -> the save) - author, 2026-11-17. **T-0464
  (bridge, 2026-12-02): equal** - player, stats, inventory, time of day,
  the world, the cave state and every managed static matched; enemies are
  random per load either way (T-0531: 45 more reloads, 17.4 vs 17.7
  cannibals, no bias); the one leftover is the console's rain bonus
  (`RainEffigy.RainAdd`, a cheat). Details: game-notes.md *Reload from in
  game vs through the menu*. **T-0531 (author, 2026-12-02): the in-game path is
  back in runs** - *Skip the title screen* decides again and shows in run
  mode; the rain bonus is reset to 0 before an in-game `Resume`.)
  (Its default is on for everyone today, from before run mode; ask the
  author whether that should change.)
- **Anti-splice codes** beside the timer: big, readable on YouTube, out of the
  runner's way.
- **Receipts for every attempt**, resets included, uploaded once the runner
  says yes to the one-time send question (off until then, T-0457). The
  server has ~200 GB, shared with other uses. Estimate: ~1 KB/s raw for a run
  log (a 137 s `.run` = 143 KB), so 1 h is ~4 MB raw and ~1 MB compressed;
  a reset's receipt is a few KB. That is well under 10 GB for years at this
  community's size. If it grows: keep full logs for PBs and submitted runs,
  receipts for the rest.
- **A finished attempt's report is public** (runners check their own
  before submitting; anyone can double-check). **A reset, death, closed
  game or one still running is private** (author, 2026-12-12, T-0650):
  it answers 404 to anyone but its runner - the game's token, or a
  browser signed in from the game (Settings > General, T-0652) - and the
  admins (`Attempts.MaySee`). Admins can verify or reject (in the admin
  log), but nobody can edit a receipt or a report; a runner can delete
  their own (T-0478). Secret finished runs are the hold back switch
  (T-0292, site half built; protocol and rules: website.md *What is
  built*): the attempt still uploads live for the evidence, is judged on
  arrival, and stays off every list and Discord until released; its page
  opens by its link while held.
- **Offline runs** are queued and uploaded later in order. The link exists at
  once (the run id is made on the PC). They show **amber**: "checked by the
  video's codes only". An edited queued log no longer matches the video's
  codes. The moderators decide per category whether amber is accepted.
- **Changed game code is named in plain words**, by area ("Megan boss fight",
  "player movement"), never as code. The internal names sit behind a details
  fold.
- **Categories are defined by the moderators on the site** (/admin, their own
  keys): difficulty / mode, the overlay features allowed in a run, banned
  moves (e.g. a bomb boost flagged automatically), *Reload save on death*,
  the linked community practice spot. The floor cannot be configured away:
  state-changing features are always locked. Seed the drafts from
  speedrun.com's categories **and their rules**, as a head start for the
  moderators.
- **Anti-splicing is optional per category / run spot** (author, QA
  2026-10-02: "may not be really necessary for the manhunt vs a new player
  getting a WR"). A moderators' setting in phase 4: off = no code on
  screen and no codes / checkpoint judgement on the attempt's page.

## What starts a run (author, 2026-10-02; v0.24.213)

**Only the run file starts an official run** (author, 2026-12-08, T-0474;
decisions.md *Refactor and race build*): while the practice file
(`ForestOverlay.Practice.dll`) is loaded - the Practice profile with the
file installed - run mode starts no attempt at all, from a new game or a run
spot, so nothing official is uploaded. `RunModeModule.OfficialRunsAllowed`
is false; the old window's start button is hidden and START RUN's blocked
reason is `RunModeModule.PackBlockedText`, and a run spot's Restart loads its
save as practice (`Run mode: '<name>' loads as practice - ...`). Practice
timed runs and ghosts are unchanged. Official runs come from the run file
alone or the Race profile (which never loads the practice file); the
report's `practicepack` line says which: `not installed` or `installed,
not loaded` (`Data/RunReport`; the site does not judge it yet).

- **A run spot.** A spot with a run category (`run = Any%`, the editor's
  *Run* field; author: only *marked* spots, so packs can still hold
  practice segments) **and** the game's own save as its start state (a
  run preset - author, 2026-12-02: a spot is a run spot only once fully
  configured). A category over a capture (or no start state) is a plain
  practice spot: its Restart restores the capture, no run, no refusal;
  the editor says what is missing. Restart (F7, the Runs tab, the
  editor) on it loads the start state **through the game's own load**
  (T-0469; decisions.md *Refactor and race build*) - not the savestate
  restore: no fix-ups after the load (`SavestateModule` is not involved,
  no `Savestate ...` line), and no teleport after: the save puts the
  player where it has them, as vanilla does. The attempt starts once in
  game. The report's `started` line and the chain header name the
  category, the spot (community or own, its id) and the start-state hash
  - SHA-256 of the preset save as shipped.
- **How it loads** (`Core/IRunStart`, `Game/RunStartLoad`): the mode's
  cheat statics off first (`GodMode`, `InfiniteEnergy`, `NoSurvival`,
  `Creative`, `UnlimitedHairspray` - they survive the game's own load,
  T-0468); game type Standard and InitType Continue (what the title
  screen / the pause menu's exit leave); then from the title screen the
  menu's own load (`Game/TitleLoad`), in game T-0531's in-game reload
  (prefab list, the rain bonus reset, `LevelSerializer.Resume`). Once in
  game the slot is set to none (no save slot is read or written; a later
  in-game save asks for a slot). The run start owns the one timeout
  (180 s); until it ends, a Resume read the preset does not answer gets
  nothing, never the runner's slot (`Data/PresetServe`, tested; log
  `TitleLoad: ... the runner's slot is not read; nothing loads.`). A
  start asked while another load runs (a death's reload, Continue) waits
  for its end first (T-1560, gotcha 141); with the practice file, F7 on
  a run spot is refused meanwhile, as any Restart is.
- **A new-game run spot** (T-0595; author 2026-12-09, T-0547 option A:
  standard categories start as the game's own new game). The spot file's
  `newgame = <difficulty> <plane spawn>` (`Normal planecrashPos14`;
  difficulties Peaceful / Normal / Hard / HardSurvival, the spawn by its
  crash marker's name, `Data/PlaneSites`) plus a category makes a run
  spot with no start state. The runner's pick goes there: the Runs
  tab's plane spawn list opens on the category's suggested spawn
  (preselected, marked SUGGESTED, decisions.md *The plane spawn opens on
  the category's suggested spawn*) and the runner's own pick is kept; a
  hand-written spot names it itself. The line defaults what the spot
  leaves out (`SegmentFormat`, tested): no `start` line = `event
  first-input`, no `spawn` line = 2.9 m above the spawn's wreck at its
  yaw (where you wake; Go and the map use it). A death on it is planned
  as the save kind's (`Next death: restarts '<spot>' (Full load of its
  start state)`): the next attempt. Its Restart (`Game/NewGameStart`,
  routed by `RunStartLoad`): cheats off; in game the pause menu's own
  exit to the title (`MenuMain.OnExitMenu`), then the title's own New
  Game at the difficulty (`TitleScreen.OnSinglePlayer` +
  `OnNewGame(D)`; Creative (T-0695) is `GameSetup.SetGameType(Creative)`
  + `OnNewGame(Peaceful)`, named `Creative` in the log, the report and
  the hash, never cleared after Activation; offered whether or not the
  account finished the story, unlike the game's menu, which hides its
  Creative button until `AccountInfo.StoryCompleted`: author, 2026-12-13,
  T-0708 - nothing in the start reads it); the game's own crash-site override set to the
  marker's index in the live list (resolved by name, so an update cannot
  move it) in a prefix on `planeCrashHeight.setPlanePosition`, the
  skipped `Random.Range` draw made in the postfix (the stream is
  vanilla's after it); the game's own skip from the plane's first frame
  (a `Skip` button-down through a `TheForest.Utils.Input.GetButtonDown`
  postfix, only until the cutscene took it); the crash and wake-up at
  `timeScale` 10 until control (FpCharacter on, inventory in World
  view). Hidden: a cover (the plugin's OnGUI, under the HUD; drawn as the
  game's loading screen from its own logo texture and font - the logo
  grey with its lit part sweeping in as the start goes (the game's own
  load progress while it loads, real time against the last start's
  lengths for the hop and the opening; `Data/LoadingSweep`), LOADING
  pulsing, `Game/LoadingLook` + `Data/LoadingLayout`,
  T-0949; black if the logo is not found) from
  the click over the hop to the title and over the whole game scene
  until control, the title's own loading screen included (only shown
  between when the logo is not found); the
  game's own loading screen object is never held (birds and three other
  readers wait on it). Mouse look reads 0 while the cover is up (a
  `TheForest.Utils.Input.GetAxis` postfix, only `Mouse X` / `Mouse Y`,
  T-0947: a mouse moved under it turned the camera the runner got at
  control), and Esc's button-down reads false (T-0949: it opened the
  pause menu behind the loading screen and hung the start). At control
  the runner is given the plane axe by the game's own call, as a
  category save's load gives it (T-1061, decisions.md *Answers
  2026-12-21*; the log's `plane axe given (item 80, ...)`, or `plane axe
  NOT given (<why>)` with a warning - the start goes on and the axe is
  still in the plane; quiet as the load is: the game's "plane axe
  collected" line is skipped for that one call, a prefix on
  `HudGui.ToggleGotItemHud`, and the 100% list's pick-up notice takes
  the axe as its baseline through `RestoreClock`), and the game's slot is set to none, as a
  preset load does (a New Game keeps the slot the menu last used): a
  save in the run asks for a slot, and picking one that holds a save
  asks before overwriting. Silent: FMOD's master channel group muted from
  the click to control; sounds started during the fast-forward are put
  where a 1x run has them (`Game/CutsceneAudio`). The hash (the report's
  start state) is SHA-256 of `newgame <D> <spawn> mechanism <n>`
  (`RunPreset.NewGameMechanism`, raised when the skip, the fast-forward
  or what the start gives changes; 7 since the plane axe, T-1061). The
  site judges a report's hash at every view against
  `RunPreset.AcceptedMechanisms`: 7, and 6 too - the same world, the axe
  taken by hand - so a run from v0.24.486 or older keeps its green line
  with "Earlier tool version: the start did not give the plane axe."
  Mechanisms 1-5 read red, as they did before. Log `New game start: ...` (the pick `index n of 12,
  crashSite n, the skipped draw made`; `control after N s (fast-forward
  N s real time, N frames); clock <s since the level load> s, time of day
  <degrees>; Health 28, Energy 10, at x, y, z; muted N frames; slot <was>
  -> none`). Measured (bridge 2026-12-09,
  Dev build, practice pack loaded): 5.6-6.0 s from the title, 7.3-7.5 s
  from in game, the fast-forward 2.4-2.8 s of it; the same wreck and
  place to 0.01 m on every start at a spawn (4 x planecrashPos14, 2 x
  planecrashPos2). **The game's clocks at control are a vanilla start's**
  (T-0623, mechanism 2): while the fast-forward runs `Time.
  maximumDeltaTime` is `NewGameStart.ForwardStep` / `FastForward` (0.1667
  / 10 then, the smallest Unity takes at x10, so one frame moved the
  game 0.167 s at most; since T-0790 round 4 the game's own cap, at most
  Unity's default 0.3333, over 3: in a fresh process a long frame moves
  the game as far as in vanilla, 0.333 s; after a save load vanilla's
  moves it its full length and the start's 0.333 s at most) and goes back
  to what it was at control and on every way out.
  **The rate is x3 since T-0790** (tester, 2026-12-17, site 4): at x10 a
  start had 113 spawned trees at control against vanilla's 127 and the
  player up to 3.5 cm off vanilla's place; x1 matched vanilla, x3 too on
  one start at site 4 (the sampler rerun owes the rest; x6 part way,
  122), mechanism 3 in the start hash; site 8 stayed at 113 / 178 at x3
  and at x1.1, so round 4 also changes the forward's frame cap (mechanism
  4, the cap paragraph above). Holding x1 until the streamed scenes
  loaded, then forwarding, changed nothing (113 trees at site 4). Control comes ~3 s later (about 9.5 s from the title, EXPO off).
  Round 4 confirmed it (tester, 2026-12-17): with the game's cap, x3
  gives vanilla's trees at sites 4, 5 and 8 (site 4: 10 of 10 starts,
  place within 2 mm); the old 0.1667 step at x3 gives 113 at site 8
  again; x4 sits on the edge of vanilla's range and x5 / x10 below it, so
  x3 is the fastest rate that matches. After a save load: T-0832.
  **x1 until the plane is down since T-0831 / T-0832 (mechanism 5).**
  The camera's pass over the forest on the way in spawns greeble zones
  through a background thread that samples in real time: at site 5 x3
  left 21 far fern / bush / cliff zones unspawned (slots 498 against
  1198, x1 1198), and after a save load x3 gave 176 trees at site 8
  against vanilla's 179-185. `NewGameStart.FlightRate` (1; 0 = x3 all
  the way) runs from the skip until `Clock.planecrash` goes false (~4 s
  of game time), then x3 with the cap. About 2.7 s more to control; the
  tester's round 6 decides.
  Round 6: the trees after a load are back (179-180 against 179-185),
  ~2 s more to control; site 5's slots are not (498): those zones spawn
  after the plane is down, `FlightExtra` (game seconds of x1 past it)
  is T-0838's lever to find when. Round 8: 0.25 s gave 1192, 0.5 s 1198
  (vanilla's), so `FlightExtra` is 0.5 (mechanism 6, ~0.35 s more).
  **What x3 still changes (T-0792 / T-0791, 2026-12-19; the author's
  call is open).** Two things move once a rendered frame, so x3 gives
  what vanilla gives at a third of the frame rate: the sizes of the six
  first cannibal families (12-18 from the same groups; the draws come
  from the part of a greeble-seeded stream the setup lands on) and the
  place the get-up leaves the body (0-3 mm at ten sites, 1.3 cm at
  site 6, 2.7 cm at site 8; vanilla's own place there moves 3.9 and
  4.1 cm between 60 fps and uncapped). Over ten sites, 5 starts a side,
  the family counts do not lean either way (13.4 vanilla, 13.2 tool).
  `FlightExtra` 4.5 puts the family setup on vanilla's part of the
  stream (+2.7 s to control); only `FastForward` 1 makes both equal at
  the runner's own frame rate (+6.9 s). Numbers:
  game-notes *What moves once a rendered frame in the opening*,
  `tasks/notes/T-0533.md` Round 6.
  Before it (mechanism 1) a long frame at x10 was up to 3.33 s of game
  time and control came 7.5-11 s of game clock and 0.9-1.1 degrees of day
  late. Measured (bridge 2026-12-12, 26 starts): clock 16.23-16.55 s and
  time of day 303.41-303.43 at control, against 16.05-16.16 / 303.38-303.39
  for the same start at 1x; 5.8-6.5 s from the title (6.4-6.5 on a
  launch's first start), 7.2-7.9 s from in game, the fast-forward 2.6-3.0 s
  (game-notes *The clock at control*). A start that finds the game back at
  the title after the plane began (the pause menu's exit, a scene load)
  ends at once with `failed - the game went back to the title before
  control` (before T-0623 it held the fast-forward, the black cover and
  the mute there until the 120 s timeout). **The run clock is primed at control** and starts on
  the first intentional input (author, 2026-12-09): the spot's start
  trigger is `event first-input` (looking around does not start it - a
  turn of 120 degrees left it armed; a step or strafe started it).
  Not yet run in game: an official attempt (the run file alone - the
  bridge needs the practice pack, so the starts above loaded as
  practice).
- **The run's start rule and end** (T-0536; author 2026-12-02: official
  runs without zones; 2026-12-12: game events only, the end by
  speedrun.com's rule). A category carries two fields, written only when
  not the default (`Data/RunCategory`, tested):
  `clock = first-input | control` - when a new-game run's clock starts -
  and `end = event <name>` - the game event that ends it (default `event
  end-button`); a third, `requires = 100-percent` (T-0645), makes a
  finished run red "not 100%" unless its log's `hundred` line says
  nothing is missing; a fourth, `difficulty default = creative | peaceful |
  normal | hard` (T-0695), is the difficulty the Runs tab and `newrun`
  offer first (Bathrobe%, Shark%: creative; the others stay allowed; the
  runner's remembered pick for the category wins, and a default the
  category does not allow is ignored). Only `event` reads, and only a name the tool records
  (`Data/EventNames.IsKnown`, tested: the endgame's, the autosplitter's,
  the event bus's, with the patterns `clothing-<id>`,
  `cave-enter-<cave>`, `kill-<animal>`, `built-<structure>` ...): a zone,
  an item count, `manual` or an unknown name is refused
  (`RunCategory.Refused`; the site's save answers 400 with the reason).
  A category this version cannot read - a newer site naming an event it
  does not record - does not start: START RUN is blocked with "This
  category needs a newer version of ForestOverlay. Update, then start
  it." (`NewGamePick.NeedsUpdate`).
  - **`end-button`** (`Game/GameEvents`, names in `Data/EndgameEvents`):
    recorded in the postfix of `doEndPlaneCrashRoutine` /
    `doShutDownRoutine`, the frame the end button's second press starts
    either ending and the E prompt goes (detail `crash` / `shutdown`; log
    `Game event: end-button (crash) frame N`). `game-end`, `end-crash` and
    `end-shutdown` stay on the cutscene flag, 1 frame to seconds later
    (game-notes *Endgame splits*), so practice segments and LiveSplit
    comparisons keep their times. The audit log holds the run's end event
    under its own name, past the line budget too.
  - **`end-button-crash` / `end-button-shutdown`** (T-0645): the same
    postfix, one event per ending, recorded just before `end-button`; 100%
    ends on `end-button-crash` (the plane panel). `shark-ragdoll`
    (`Fish.doRagDoll`, 3.3 s after `kill-animal` shark) ends Shark%;
    `clothing-30` (the bathrobe worn) ends Bathrobe%. Both clocks start at
    control. The 100% check (`Data/HundredPercent`, ruling embedded in the
    DLL, never the config folder's lists) writes one `hundred` line at the
    end: `<n> missing[: names][; not checked: ...]`, or `cannot check:
    <why>` when the list or the book did not read (the site judges that
    red). Toy pieces, flintlock parts and Timmy drawings are "not
    checked" (rule 7).
  - **The start.** `first-input`: the first gameplay input
    (`Data/FirstInputGate`, tested: the rising edge after 0.25 s still).
    A key held when control arrives starts the clock at control:
    `NewGameLoaded` arms the timer, then `WorldEvents.RearmFirstInput()`
    - the run start's callback runs before the input reader in
    `Plugin.Update`, so the event lands in the control frame itself;
    `RunTimer.ArmedAtControl` primes the start trigger at the arming (an
    event on a trigger's first look only primes it) and leaves the control
    frame's dt out of the run, so that clock reads 0 at the end of the
    control frame. Log `Run mode: clock primed - a key held now starts
    it.` when an input is down at the arming, then `Run '<id>': clock
    started on event first-input (frame N)`. `control`: the clock runs
    from the arming with no event (`ArmRunStart(..., startNow)`; log
    `clock started at control`). A later first input counts its own
    frame, as every start does.
  - **F12** (`RunTimer.Advance(..., official)`, tested): in an official
    run - armed by run mode with the practice file not loaded
    (`RunTiming.Official`) - it never starts the clock and never finishes
    or skips an event's checkpoint; it only moves a runner's own manual
    split. Otherwise it says what does: armed, "The clock starts on your
    first input: any key, button or movement, not the camera." (a clock
    that starts at control is never armed - it runs from the arming);
    running, "The run ends at the end button." It logs `manual split key
    ignored`. With the practice file loaded F12 is as before.
  - **Abort** (`[`; `RunTimer.AbortByRunner` / `CanArm`,
    `RunTiming.RearmAfterAbort`, tested): an official run whose clock has
    run is never armed again - its clock starts by the category's rule
    only, and that moment is behind it (armed again, the next key press
    would start a clock mid-game, or with `clock = control` nothing could
    start it). The timer remembers that the clock ran (`RunTimer.ClockRan`,
    set at the clock's start, cleared only by a new placement - a new-game
    start, a run spot's restart - or when the run is dropped), not whether it is running now.
    So the first `[` (held 0.5 s past 30 s into the run, T-0516) stops the timed run (kept as an unfinished attempt,
    the notice says "Run aborted. The next run starts with a new game.", for a
    run spot "... starts at the spot again.", `RunTiming.OverStatus`, T-2209)
    and **a second `[`, or any number more, does the same nothing**: the
    timer stays stopped, no input and no end button starts or finishes
    anything; the same after a finished run. With nothing running (a
    second `[`, or one after the finish) the notice says "The run is over.
    The next run starts with a new game." (a run spot's as above) and the log `abort key with no
    run going - nothing aborted` (`RunTiming.AfterAbort`: Ended / Over,
    T-0647).
    `RunTimerModule.ArmRun` asks `CanArm` too, so no other path arms it
    (log `not armed after <cause>`). The abort ends run mode's attempt
    with reason "aborted" (`IRunTimer.Aborted` -> `EndAttempt`, T-0694),
    so the Runs tab and `newrun` can start the next one; the next official
    run only comes from a new-game start or a run spot's restart. An armed run that has not started stays
    armed through `[`; practice's abort arms its spot again as before.
  - **The site** (`Attempts.StartEnd`, tested): a finished attempt of a
    `start = newgame` category from plugin v0.24.459 on
    (`Attempts.StartEndSince`: the release this ships in - an older
    plugin ended its runs by hand and is not judged) is **red** when the
    `end` line is more than 100 ms after the last `event` line of the
    category's end ("The run did not end at the category's end"), or when
    the clock's zero (real ms minus timer ms of the log's first reading of
    a running timer) is more than 100 ms after the first `first-input`
    event line - the attempt's first step for `clock = control` ("The
    clock did not start at the category's start"). Before the start rule
    the zero may sit up to 1 s (`StartEarlyMs`): a clock started by an
    input counts the frame the input came in, so it is a frame early by
    design and a long frame is not a wrong start; past that it is red
    too. The end line carries the moment the attempt ended
    (`RunModeModule.EndAttempt`), not the time after the report file was
    written. /admin's category form has *Clock starts* and *Run ends on*.
  - Not yet (follow-up tasks): the runner's own splits (the split
    editor), marks, and the end events of Bathrobe%,
    Shark% and 100% checked live.
- **A co-op category's run** (T-2806; seen with two players 2026-12-30:
  start, own clocks, end and report; its restart from inside the co-op game not yet). *The host* presses HOST (or F7) on the category's page:
  the pause menu's exit to the title when in game, then the title's own way
  to the game's HOST GAME screen at the category's difficulty
  (`Game/CoopRunStart`), where the tool stops - name, players, private,
  CREATE LOBBY and START GAME are the host's clicks. The plane spawn is
  pinned as in single player. No skip, fast-forward, cover or mute: the
  players share the game's clock, so the opening is the game's own; the
  plane axe is given at control as in every run start. *A teammate* joins
  the lobby as usual and presses nothing: the host's tool writes one line
  into the Steam lobby's data (`Data/CoopInvite`: category, version,
  difficulty, spawn, a random team word) and theirs reads it once a second
  (`RunModeModule.Coop.cs`), so their attempt opens when they get control.
  Nothing goes over the game's own network. A teammate with the practice
  file loaded, or without the category, gets a notice and no attempt:
  at START GAME and, as the loading screen outlasts it, once more when they have
  control (T-2836).
  One who joins with CONTINUE (a saved character) gets the notice too: a run
  needs a new one. *Clock:* each player's own first input. When control comes
  differs between players (the game waits a fixed 1.3 s for the host, a random
  1.5 to 2.5 s for a teammate), but no clock runs before its player's input,
  so that wait is in nobody's time. *End:* the clock's value of the
  frame this player's screen shows every player at the end panel
  (`Data/EndReady`, read as the game counts it), dropped when someone
  leaves with Esc, used when the cutscene starts about a second later.
  Log events `all-ready` (`2/2`) and `all-ready-off`; report line
  `team = <word> <players>` (the most seen); the start's hash covers
  `coop newgame <difficulty> <spawn> mechanism 1`; the website judges it
  (`RunReport.NewGameHashOk`), the report file only carries it. *Restart:* the host's F7
  goes back to HOST GAME with a new team word. In a co-op game the pause
  menu's exit only works while that menu is open, so the tool opens it first and
  presses again if it closes before the title (`NewGameStart.TickExit`); the
  overlay's own window closes at HOST. A teammate cannot restart, from the lobby to
  the end of the attempt ("The host starts the next run."), whatever category
  they have picked. When the host leaves, the game keeps a teammate in the old
  world (HOST NOT RESPONDING); the tool only tells them HOST LEFT and to exit to
  the main menu (T-2834, from the lobby's own "destroyed" mark; a host whose game
  or connection dies leaves no such mark). The teammate's start waits for no load (the lobby reads
  as one); on the lobby screens any other start is refused ("leave the lobby
  first"). Leaving the lobby ends the start
  without a notice. With three or four players nothing differs: each
  tool joins, times and stops by itself; if a player leaves at the end panel the
  others are complete in that frame (3/3). A co-op death never ends an attempt (the game's own
  respawn).
- **A new-game category in the run file** (T-0539; author 2026-12-09:
  standard categories start as the game's own new game). A category with
  `start = newgame` (`RunCategory.Start`) needs no run spot: on the
  category's page the Runs tab shows a **Difficulty** pick (only when
  `NewGameDifficulties()` gives more than one; default Normal when
  allowed, else the category's first), a **Plane spawn** pick of the 12
  (`PlaneSites.All`, shown by the runners' names in name order - Yacht,
  Geese Lake, ... (T-0596; game-notes *A new game: the plane crash site*)
  - never the marker, which the logs, config and report keep; no
  default) and **Start new game** (F7, `run.startNewGame`, too), greyed with "Pick a spawn first." until a spawn is picked. The
  pick is remembered per category (config `[RunMode] NewGamePicks`,
  `Data/NewGamePick`, tested) and a changed pick applies at the next
  start. Start loads `RunPreset.NewGame` through `Ctx.RunStart` (title
  screen or in game); once in game (`RunModeModule.NewGame.cs`) the
  clock is armed through `IRunTimer.ArmRunStart` - a timed segment of
  the category's own, its start and end built from the category's two
  fields (T-0536, *The run's start rule and end* below) - and the attempt
  opens as for any run: the
  report's `newgame = <difficulty> <marker> <hash>` line and the chain
  header's `spot|newgame <difficulty> <marker>|<hash>` name the start.
  F7 (or the button, then "Reset (new game)") during an attempt ends it
  as a reset and starts the next at the same pick; a real death (Real,
  PermaDeath; not the first-death capture or the boss wake) ends the
  attempt, and F7 starts the next - with *Automatically restart attempt on
  death* on, any death it covers ends the attempt as a death and starts
  the same new game at once (T-0617; log `Run mode: restart on death`,
  `new game start (death)`), and an attempt from a category's run save loads
  that save again the same way; the title screen is a reset as today;
  a game loaded any other way ends run mode. A category without `start =
  newgame` cannot be started (T-0574: no start by hand; START RUN is blocked with
  "This category has no new game to start, so it can't be run here yet.");
  with the practice file loaded nothing starts (F7 is the practice file's). Logs: `Run mode: new game
  pick`, `new game start (<how>)`, then `attempt n started`.
- **A run preset** is the game's own save held in the start state file:
  the `.fosave`'s `resume` line is a slot's `__RESUME__` text verbatim
  (author, 2026-12-02: the stable form that replicates vanilla exactly;
  a capture of a preset is other bytes - T-0468). The game's own Resume
  reads it in place of the slot's file and sets the difficulty from the
  save's name; its hash is the run's start-state hash. The file still
  carries the save's level data as `data` (older versions and the
  practice restore read that; they ignore `resume`).
- **Making one** (T-0544, author 2026-12-03 / 2026-12-11): run spots
  are configured only in the run file, after an admin signs in (T-0598,
  not built); the practice file's spot editor has no *Run* row and no
  *Save game here* button since v0.24.452. The flow is kept for the
  bridge: `call ..._modules[practice].BridgePresetFromSlot <spot id>` -
  the game saves into its current slot its own way, exactly as a player
  at a shelter (`Game/GameSave`: `PlayerStats.JustSave` + the slot
  screen's `OnSlotSelection`; game-notes *The game's own save*), then
  that slot's freshly written `__RESUME__`, unchanged, becomes the start
  state (hash = the file's SHA-256), and the spawn moves to where the
  player stands. Never a copy of an older save, never a capture. Refused
  when the game cannot save: no slot (a run start or the title-screen
  practice load sets none), dead, the overlook area, a multiplayer
  client, a load running, run mode. Log `Game save: saving into Slot N
  ...` / `saved Slot N in N s`, then `Savestate: start state of '<id>'
  is now the slot's own save`; the tab status says `Saved.` or `Not
  saved: <reason>.`
- **Custom starts** (events, hunger games; planned, not built): a start
  made in the running game from a new game or another start, saved by
  the game, with a sheet of every change shown with the run -
  docs/save-editor.md (T-0546; the author's picks are open).
- **In the practice file a run spot is load-only** (T-0544): its Restart
  loads its game save (or its new game) through the game's own load and
  times it as practice - never a run (`OfficialRunsAllowed`). The start
  strip says nothing of a run: such a spot reads like any spot with a
  start state. Runner-facing text names what the runner needs, never how
  it works (author, 2026-12-03); the log keeps the mechanism. Cannibal
  families and greebles are rolled again on every start, as vanilla does
  (author, 2026-12-02: fine for runs).
- **Restart on the run spot during a run is a reset** - the attempt ends,
  the next starts after the load. Only a run spot's Restart is allowed in
  run mode; every other one stays locked. The title screen is a reset too
  (Restart from it works - v0.24.212's title load).
- **A run-spot category with the run file alone** (T-0638; author
  2026-12-12, decisions.md *A run-spot category starts from the quick
  start's Play*): a category with `spot =` and `starthash =` (and no
  `start = newgame`) is runnable; Play (the page, Enter, F7, the bridge's
  `newrun <category>`) loads the spot's save through the game's own load
  (`RunStartLoad`, as above) only when the save's SHA-256 is the
  category's `starthash` (`Data/SpotStart`). The spot is read from the
  site (`/api/spots/<spot>/foseg`, its route's start state) once a session
  per category version and kept in
  `config/ForestOverlay/run-starts/<spot>.foseg`; later starts that
  session (a reset) take the kept copy with no request, and so does a
  start the site cannot answer (or answers with another save) while the
  copy is still the official save (a site that did not answer is not
  asked again on that attempt's resets; Play from the page asks again). When neither is, nothing starts
  and a notice says why. The site's read names the save
  (`foseg?state=<starthash>`): the newest route holding that start state,
  since an official run makes a route of its own (the category's end)
  with no state kept. The clock: the spot's own start trigger (none or manual = the
  first input, primed at control as a new game's), the spot's checkpoints
  as splits, the category's `end`. During an attempt Play is a reset. Logs:
  `Run mode: run spot start (<how>) - ...`, `the clock starts on the spot's
  start (...)`, then the run spot's usual `attempt n started`.
- **A run spot's timer** - its run start arms the timed segment (splits in the attempt log, the splits panel, the results panel). There is no practice-mode switch (T-0574): the practice file loaded *is* practice mode (timing on, always), the run file alone has no practice tool (`Data/RunTiming`).
- **A game loaded any other way** (the menu, a new game) ends run mode.
- **No start by hand** (author, 2026-12-12, T-0574): the run file alone runs
  new-game categories and run-spot categories (above); Start / End run mode and the
  practice-mode switch (F9) are gone. Which files are installed decides:
  run file alone = official runs with the anti-cheat checks, practice file
  loaded = practice (the report's `practicepack` line, the HUD).
- **A new game no longer starts a run** (phase 1's trigger, removed).
- **The game mode follows the start state** (v0.24.211; since T-0469
  the save's own name decides, through Resume): a Creative preset in a
  Normal game switches the game to Creative with the load and back.
  Saving in game afterwards writes that mode into the slot picked
  (author: fine - "they could do the same in reverse"; never blocked).

## Codes and receipts (phase 2, v0.24.216)

**The log** (`src/Data/AttemptChain`, shared by the plugin and the site):
text, one record a line - a header (attempt id `a-<16 hex>`, runner,
plugin, category, spot + start-state hash, a local random seed, the PC's
start time), then a `step` a second (real ms since the start, the timer's
ms, the player's position in whole cm), `nonce`, `split`, `flag` (run
mode's flags as they happen), `move` (detected moves), `event` (the run
audit log - docs/run-audit-and-replays.md part 1) and `end` (reason,
final timer). Every line
before `[report]` is folded into a SHA-256 chain (head = SHA256(head +
line)); the run report follows unfolded (it is the plugin's own claim).
The **code** is the first 30 bits of the head after each step, as six
Crockford base32 characters (no I, L, O, U; a typed I / L reads as 1, O as
0). Logs before T-0479 (first line `forest-attempt 1`) showed four (20
bits: a code repeated about six times an hour, REVIEW.md item 6); they
still read and are checked with their four; new logs start
`forest-attempt 2`. The attempt page says green means "the log matches
what the site received, on time" and that a moderator compares a
record's path and events with the video (T-0479).

**The performance summary** (T-0953, `src/Data/PerfSummary` / `PerfSampler`,
`Core/PerfFeed`): with the runner's send answer yes and `[Site]
SendPerformance` on (the default; the first-start box's "Performance data" row beside the send
question and Settings > General "Performance data", one declaration; for a
runner who answered the send question before that row, a one-time notice,
`ToldPerformance`, shown at the title screen or when a run's summary is
queued, never while a run clock or attempt is running; a send waits for it,
`PerfSummary.NoticeDue`; answering the box sets the flag), an attempt's log ends with
`[perf]` and its `perf` lines (frame time by area and split, a 1 ms
histogram per area, every hitch (a frame over `[Site] PerfHitchRatio` (2.5) x the median of the last ~2 s and `PerfHitchMinMs` (4) above it) with its
place and cause, loads, GCs, the PC and settings; past 500 hitch rows the
rest are folded into `perf.burst` aggregates (256 at most; past that only a `perf.overflow` tally, no span), not dropped).
T-0967 adds where the main thread's time went: `perf.phase|<area>|<frames>|<wait ms>|<physics ms>|<scripts ms>|<render ms>|<physics-step frames>`
(and `perf.splitphase|<row>|...`) summed over each area / split row's frames, and a trailing `|<phase>` (wait / physics / scripts / render,
left off when unknown) on `perf.hitch` rows and on `perf.burst` aggregates (the biggest part of the burst's worst frame). The split of a
frame is `Data/FrameTimeline`'s last finished frame's work (start-to-Update, Update to LateUpdate, render submission and OnGUI) plus the
wait at present AFTER it, which is the wait of the frame in progress; `Core/PerfFeed` reads it in that frame's update, where the engine's
delta time is the same stretch (start of frame N to start of N+1), so the four parts add up to it and a hitch caused by the GPU is
charged `wait` on its own frame. "physics" on a frame with a physics step is the whole start-to-Update stretch: physics, FixedUpdates and
the game's scripts that run before ours (no mark tells them apart). `FrameTimer` runs from the run file (`Plugin.Awake`), read-only. Older readers skip the lines and the extra field; version stays 1. It follows the report,
is not folded into the chain and the site's `Replay.Perf` holds it; a log
without it reads as before. The line format is in the header of
`Data/PerfSummary.cs`; the same lines end a finished run's `.run` text.

**What the site knows that a cheater cannot make up**: the nonce (random,
given when the attempt starts, so no code can be computed before then)
and its own clock for every checkpoint (the head after a step, about once
a minute). `site/ForestSite/Attempts.Judge` (tested):
- **red**: the log contradicts the site - a checkpoint's head differs
  (a splice: the uploaded log is not the one the game was hashing), a
  nonce that is not the site's, a log whose clock runs ahead of real time
  (a checkpoint or the log itself arrived before it could have), or run
  mode flagged the attempt.
- **amber**: parts only the video's codes can check - started offline
  (no nonce: the attempt still goes up later, in order), the nonce
  arriving more than 30 s in, a stretch over 150 s without a checkpoint,
  a late checkpoint (> 45 s), no end (the game closed: the open log is
  kept and sent on the next launch).
- **green**: online from the start, every checkpoint matches, and they
  cover the attempt in real time.

**Why a splice fails**: the video's codes come from the chain the game was
hashing. A piece from another attempt shows codes from that attempt's
chain (another nonce, other positions) - checking a few codes from that
part against the log fails. A fork that keeps "continuing" the first
attempt's chain during the second still has to send the site checkpoints
in real time: the gap between the two attempts shows as a missing or late
checkpoint (amber) or a mismatch (red).

**Plugin**: `Modules/RunModeModule.Codes` (the chain: a step a second from
a `Stopwatch`, a checkpoint a minute once online, the log's new lines
appended every 30 s to `run-reports/attempt-<time>.log` and
`uploads/attempts/open/` on a stream kept open (T-0459; the report in
progress beside it as `<id>.attempt.report`, so a crash recovery still
sends chain + `[report]` + report),
ended on every attempt end incl. a finished timed run and the game
closing; the code box, `[RunMode] CodeX / CodeY / CodeSize`, drawn by
`DrawScreenAlways` - shown with F5's overlay hidden too, and over a
loading screen and the title screen while an attempt is open (between
attempts and after a finish nothing shows there), never under
the new-game start's cover: `ModuleHost.Shows(HudPiece.RunCode)`,
T-0604, T-0779; a valid run shows the code alone, no run number - a
flagged one NOT VALID and its reason under it),
`Modules/RunUploadModule.Attempts` (the nonce request, tried ~25 s; the
checkpoint POST; the outbox `uploads/attempts/*.attempt`, sent oldest
first, refused ones to `refused/`; `sent.txt` + the Runs tab's last 5
with **Copy link** - when the tab opens, each one not yet seen on the site
this session is in one `GET /api/attempts/exists?ids=<id>,<id>` (T-0266):
`gone` takes it off `sent.txt`, `there` is not asked again, anything else
leaves it; a site from before that answers 404, and then each one gets
`GET /api/attempts/<id>` for the rest of the session - the site's 404 ("no
such attempt") takes it off, 200 is not asked again, anything else leaves
it (T-0144), `Data/SentAttempts`; `[Site] SendRunAttempts`, off until the runner says yes once, T-0457).

**Site**: `POST /api/attempts` (nonce; a retry gets the same one),
`POST /api/attempts/<id>/checkpoints` (one per 20 s, 600 max),
`POST /api/attempts/<id>/log` (judged on arrival; never replaced - the
same text again is fine, another is 409), `GET /api/attempts/<id>` (the
public view: verdict, why, report), `GET /api/attempts/exists?ids=`
(which of at most 20 still exist, `{ there, gone }`, nothing else - the
Runs tab's check), `GET .../log`,
`GET .../code/<code>` (where a code from the video shows: phase 3's
"check a code" box), `DELETE /api/admin/attempts/<id>` (owner only). Rate
limit `attempt`: 3000 an hour per address. Logs in
`<data>/attempts/<id>.log.gz`.

**Not yet**: the full 30 Hz `.run` of a finished attempt still goes up
as an ordinary run, not linked to the attempt.

## Load-removed time (author + sxczurass, QA #general 2026-10-04)

An extra timer beside the real-time one; **the real-time timer is
unchanged** and stays what runs are ranked, compared and judged by.
Nothing to follow: speedrun.com times every category in real time (loads
and pauses count - `knowledge/cards/categories-and-rules.md`), and the
LiveSplit autosplitter (1deter/auto-splitters, `The Forest.ASL`) has no
`isLoading` / game time - it reads `Scene.FinishGameLoad` only to reset
on the menu and to gate its starts. So the definition is ours:

- **A load** = the game's own load state (`Game/GameLoading`, IL):
  `LevelSerializer.LevelLoadingOperation` under way (set by
  `LoadSavedLevel` to its `LoadSceneAsync`; the loading screen's progress
  bar reads it; LevelLoader clears it) **or** `Scene.FinishGameLoad`
  false (from the game scene's `LoadSave.Awake` to the end of the
  activation sequence - the autosplitter's "loaded"). That is every save /
  level load: Reload save on death (`Resume`, the menu path), the title's
  Continue, a Full load restore.
- **Not loads**: cave streaming and the endgame's streamed scenes
  (additive, neither field moves, no loading screen - a hitch is not a
  load), the cave door fade (`CaveTriggers.CaveDoorRoutine`, a fixed
  1.5 s), Quick load (in place), the pause menu.
- **LRT = the timer minus the time the timer counted during loads**
  (`Data/LoadTimes` LoadClock, fed each frame the timer advances). It never
  subtracts what the timer did not count: the timer pauses while the
  player object does not exist (a scene swap), and that stays as it was.
- **Where**: the splits' **LRT** column (off by default), the HUD's
  *Load-removed time* line (off by default), the results panel (when the
  run had loads, or the column is on), the finish log line, the `.run`
  `loads|<n>|<s>|<s by checkpoint>...` line (no line = an older run, read
  as no loads), the site's run splits ("Load-removed" when it differs) and
  the attempt page. Run mode's attempt log gets a folded
  `load|<end real ms>|<length ms>|<ms on the timer>` line per load
  (`Data/AttemptChain`): the site's LRT is the final timer minus the
  lines' timer ms; logs without them read and verify as before.
- **Not done**: comparisons, PBs and golds in LRT (the column shows this
  run's own LRT splits only); a category judged by LRT would be the
  moderators' call.

## The report page (phase 3)

**`/attempt/<id>`** (`wwwroot/attempt.js`; the server adds the verdict to
the link preview, `Pages.AttemptSummary`): the verdict in plain words
(Checked / Partly checked / Needs a look / Problems found / In progress;
under it the lines that made it so, the category's rules the attempt broke
among them, the view's `offRule`, T-0872), the facts (time, load-removed,
place, date, start), the replay on the map and the splits (T-1303: every
time on the run's timer). Behind MODERATOR DETAILS: *Check a code* (where
a code from the video shows in the log), *The site saw* (the receipt's
lines), *The log* (the site's own checks of it, T-0476), *Ran in the game*
(the report's findings; the report as written behind its own button),
*Moves the game saw* and *Events*. An attempt
played with ModAPI loaded has it as a red finding under the verdict
(T-0295, `Attempts.ModApiSession`: run mode's flag of that name - every
attempt of a session whose Assembly-CSharp references ModAPI's BaseModLib,
`Game/ModApi` - in the chain or the report's flag lines). It is a flag, so
the receipt is red; in game the code box says NOT VALID with the reason
and PLAY warns first (T-0740; the HUD's session line went, T-0739).
Any other external code (T-0308: a BepInEx plugin, a patcher, a DLL from
outside the game folders, a foreign Harmony patch; `Game/ExternalModWatch`
over `RunIntegrity.GatherMods`) is flagged the same way: run mode's flag `Mods Detected: A, B` on every attempt
(appended again, longer, if one turns up mid-attempt; readers take the
last), `flags|Mods Detected: ...` in the `.run`, a **Mods Detected** tag on
the board, a red finding on the attempt page (`Attempts.ModsSession`).

**The verdict = the worst of three parts**, worked out when the page is
read (so the allow-list and new checks apply to old attempts too):
- the receipt, `Attempts.Judge` (stored when the log arrives);
- the log against itself, `Attempts.Implausibles` (T-0476, tested; from
  the stored log): splits out of route order, a final timer longer than
  the log's real time since any timer reading, or the game's own clock (the
  step line's last column, T-0530: Time.time since the attempt began less
  the plugin's own loads / cutscene fast-forward) ahead of the real time
  between two steps = amber, with the time; a log without the column
  judges as before unless its plugin is 0.24.431 or later (then missing = amber). No
  speed check from positions (author, 2026-12-01). No category or client
  turns them off (docs/website.md *Official runs*);
- the report, `Attempts.JudgeReport` (tested; reads the report with
  `RunReport.Parse`, linked into the site): an unknown or unreadable game
  hash, another mod / patcher / outside code, a foreign Harmony patch, a
  game cheat = red; no report or a hash still being read = amber;
  practice before the attempt = a note. Run mode's flags are judged by the
  receipt (they are in the chain), not again.

**Allowed mods** (`/admin/allowed`, any admin): every mod, patcher,
outside code and patch owner a report has named (`attempt_items`, filled
when a log arrives), with Allow / Stop allowing (`allowed_code`). The
entry is exact - a new version is a new entry; a mod and its Harmony
patches are two entries (a plugin's patches are listed by its Harmony
id). Logged in the activity log with the entry.

**A changed game, part by part (v0.24.217).** When Assembly-CSharp's file
hash is not a known build, `Game/RunIntegrity.HashTypes` hashes every
top-level type of the *loaded* game code on the hashing worker thread
(SHA-256 over the sorted lines `<type>::<method> <IL hash>` of every
declared method and constructor, nested types folded in, plus one
`<type> type` line per type; 16 hex). The report carries them as
`typehash = <type> <hash>` (~3,700 lines, only for a changed game; the
page leaves them out of the shown report). The site (`GameCode.cs`)
compares them with `GameCode/steam-types.txt` - the Steam build's table,
**written in game by the same code**: `call
static:ForestOverlay.Game.RunIntegrity WriteTypeHashes "<path>"` on a
clean install - and names the changed / added / missing parts by area
(`GameCode/areas.txt`, regexes on the type name, first match wins, case
counts), the type names behind a fold. The same code in a different file
(only resources differ) is amber. Fields are not hashed (a constant's
change shows in the IL that reads it). An older plugin's report without
type hashes stays "not the Steam game's", unnamed.

## Categories (phase 4, v0.24.218)

Decided with the author (2026-10-02):
- **Every option is customisable** by the moderators ("in case they want
  to host some experimental events"), the obvious ones locked by default.
  Each feature is *locked*, *runner's choice* or *forced on* (switches
  only - an action like Go can be allowed, never forced). The floor in
  *Decisions* ("state-changing features are always locked") is replaced
  by these defaults.
- **Categories follow speedrun.com's** ("as long as it follows the
  speedrun.com categories i don't care"): one per category x subcategory
  value (Any% - Normal, ...). A run spot's `run = ...` names its category
  (id or name) and wins; the Runs tab's pick is for START RUN only.
- **speedrun.com sync**: daily + "Check speedrun.com now". New ones are
  drafts; a category nobody edited follows speedrun.com by itself; an
  edited one shows "speedrun.com changed this" (before / now) with Accept
  (name + rules taken, changed settings kept) or Keep ours; one removed there is
  marked (Accept hides it). A draft comes set up (T-2620): the new-game
  start, the players speedrun.com allows (up to 4 on Bathrobe% and Shark%:
  either), a subcategory's own rule text when it says more than the
  difficulty, 100%'s "Normal or Hardmode" (`difficulty = normal, hard`; a
  plugin from before T-2805 reads it as any), and the moves its rules settle
  (below). A draft somebody has saved gets the same, except each setting a
  person changed in any version and its name and rules (T-2809,
  `SetUpEdited`); the players follow speedrun.com by themselves in a draft
  unless a person set them (Accept is for the name and rules only); a published or hidden one is never touched. A moderator looks it over and publishes it (decisions.md
  *The moderators' feedback, interim*).
- **One role**: any admin edits categories, every save in the activity
  log (author: "i'll leave it up to you"; 5-10 active runners - admin /
  moderator / verifier roles are not worth it yet).
- **The moves the tool detects are answers, not text** (T-2619; decisions.md
  *The moderators' feedback, interim*): per category *undecided*, *allowed* or
  *banned* (`RunCategory.Moves` / `MovePolicy`; a `move <kind> = banned |
  allowed` line, none while undecided). A rule that bans a move by its name
  answers it on a draft, unless a person answered it (T-2805, `RuleBanning`: "No
  explosives glitch" = bomb boosts, "No clipping through walls" = clipping);
  nothing is ever answered *allowed* by the site, and Any% Bombs stays
  undecided, as its name contradicts its rule (`Categories.Clash`). /admin
  shows an undecided move as "To decide" with a yellow edge and counts them on
  the list, where Any% Bombs also reads "rules contradict name". Banned gives the rule in words (`MoveRules`, "No bomb
  boosts") on the board, the run's page and in the game's rules, and the
  detected move is pointed out on the run's page; allowed is not pointed out.
  /admin's *Copy from* fills in the checks, overlay features, caps and moves
  of another category. An older plugin skips the `move` lines.
- **Other banned moves are text** (what the tool can't detect, e.g. OOB),
  seeded from speedrun.com's "No ..." rule lines. While a move is undecided,
  a text whose words name it is the hint (`BannedTextFor`).
- **Reload save on death** is the runner's own choice, no category's:
  it changes nothing a category rules on, so no category sets or forbids
  it (author, 2026-12-13, T-0759; the `reload` feature is gone). **Later** (author): the check that both reload paths
  give the same game as a manual reload, then circle back.
- A **Manhunt** preset draft (logs in the inventory, item caps, fast
  building forced on; multiplayer; no anti-splice) - "just do your best",
  the admins review configurations before real use.

How it works:
- `src/Data/RunCategory` (pure, tested, linked by the site): the text
  format, `Features` (key, label, switch or action, default, the practice
  mark reasons it covers), `GameMismatch`, `Find`, `Slug`.
- **Site** (`site/ForestSite/Categories.cs`): tables `categories` (current
  text + speedrun.com's last text + a pending change) and
  `category_versions` (every save); `GET /api/categories.txt` (published,
  the plugin's), `GET /api/categories/<id>/<version>`; admin `GET
  /api/admin/categories`, `PUT .../<id>` (one block; the site sets the
  version; `?from=<version read>`, 0 = new, refuses a save over a newer one), `POST .../<id>/accept|dismiss`, `POST .../sync`, `DELETE
  .../<id>` (T-0250: the category and every version; 409 while any
  attempt names it by id or name; a speedrun.com one is remembered in
  `category_sync` as `deleted:<src>` so the sync does not re-add it). The
  sync runs a minute after start, then daily (`FOREST_SRC_SYNC=off` in
  tests). /admin's *Categories* tab edits them (*Delete category* in the
  open form, a second click within 4 s).
- **Judging** (`Attempts.Overall`, `Categories.Judge`): the category is
  the one the attempt was started as, the report only says its version
  (docs/website.md *Which category judges a run*); the game must match
  (difficulty / Creative / multiplayer: red); features used are listed
  (allowed, or red if that version locks them); a category the site does
  not have is amber; **anti-splice off** = the receipt's amber (offline,
  gaps) is not judged, its red still is; **amber not accepted** turns
  amber red. The attempt page shows the version's rules, banned moves and
  unlocked features. A `start = newgame` category (/admin's Start field)
  also judges the report's `newgame` line: a hash that is not its
  difficulty + spawn's is red; no line in such a category is amber;
  the attempt page shows the spawn. Its finished runs are also judged on
  where the clock started and ended (`Attempts.StartEnd`, red; *The run's
  start rule and end* above).
- **Plugin** (`Modules/RunModeModule.Categories`): fetched 6 s after
  startup, every 2 minutes, when an attempt ends and when the Runs tab
  opens (T-0254; no *Check categories* button), kept in
  `config/ForestOverlay/categories.txt`; picked with `<` `>` (config
  `RunMode.Category`). `Core/RunMode`: `Begin(..., category)`,
  `Refuse(feature, what)`, `Locks` / `Forces`, `Use` (an allowed
  feature's practice mark is recorded as used, not flagged). The report
  gains `category`, `difficulty`, `creative`, `multiplayer`, `used`.
  In Creative also `creativeenemies = yes / no` (T-0708): the game's
  own "Allow enemies" option (`PlayerPreferences.AllowEnemiesCreative`),
  read at the start and each second, yes once it was on. Recorded only
  (author, 2026-12-13): never forced or refused, the verdict and the
  category judging do not read it; yes adds a Note (plugin) / note
  (site attempt page) that enemies were on.
  Anti-splice off: no code on screen (the chain and receipts still run).
  No category known: the defaults (everything locked, Reload save on
  death the runner's).

Done in v0.24.220 (author, 2026-10-02, after v0.24.219; confirmed over
the bridge against a local site):
- **Values, not only switches.** A manhunt host sets the numbers
  (sxczurass): the category carries the log cap and item caps (item by
  name -> max) under their features. *Forced on* applies the category's
  numbers and greys the inventory tools tab's fields (practice file) during the run; *runner's
  choice* keeps each runner's own. The host changes them by editing the
  category (a new version).
- **Refresh without a click** (author: "Check categories" may never be
  pressed; decided here - no push: Unity 5.6 has no cheap long-lived
  connection, and polling is negligible at 5-10 runners): the plugin
  re-checks `/api/categories.txt` every 2 minutes and right before each
  attempt starts, with an ETag (the site answers 304 when unchanged). A
  new version applies at the next attempt, never mid-attempt. The button
  stays as a manual refresh.
- How: `RunCategory.LogCap` / `ItemCaps` (`logcap = 8`, `cap Rock = 50`;
  names are the game's item names, matched case- and space-blind by
  `InventoryReader.IdForName`; a log in the caps is refused - logs have
  the log cap); `InventoryToolsModule.ResolveRunCaps` (per category version,
  again once the item list is readable); `RunModeModule.Categories`
  (`RefreshEvery` 120 s, `CheckCategoriesSoon` on an attempt's end and a
  run spot's start, `_etag`; a change during a run is a notice + the Runs
  tab line "from the next attempt"); `WebRequest.Send` with headers and
  one response header back; the site's `Categories.ETag` / `Unchanged`.
- **Not in an official run since T-0474** (open, for the author): logs in
  the inventory, item caps and fast building are the practice file's
  (`InventoryToolsModule`), and an official run never has it loaded - so
  a category that forces a log cap or item caps cannot apply them in an
  official run. Item caps decided (author, 2026-12-12, T-0546): the cap
  patch moves into the run file, on only while the running category sets
  caps (not built; inbox I-0038). The log cap and fast building stay
  open.

## Banned moves: detection (bomb boost + huge speed v0.24.227-228, cave force load v0.24.229, fall damage cancel v0.24.230, lifts + clips v0.24.231-234)

How each common move works is in [`game-notes.md`](game-notes.md) *Speedrun
tech and the endgame gate*. Whether a move is a glitch is the community's
call; this is what the plugin could see. Each would be a run event in the
attempt log (time, place, numbers), shown on the attempt page and matched
against the category's banned moves - a flag for a verifier, never an
automatic reject.

| Move | What the plugin would watch | Certainty |
|---|---|---|
| Bomb boost (pause during a knockback) | postfix on `PlayerStats.Explosion(float,bool)` (knockback started: `isExplode` rose) + `HudGui.TogglePauseMenu(true)` within its 0.5 s of game time; log the seconds paused and the speed after | exact - the boost cannot happen without both |
| Any huge speed | the player's speed over ~150 m/s (a sprint is ~10, a knockback ~100) outside our own teleports / restores | exact as a number; says nothing about how |
| Cave state force load | `InACave` sent by `playerEnterCaveAction.doCave` while the player is not under the terrain (the game's own rule: `SampleHeight - y > 3`); also cave state above the terrain for > 2 s away from a cave mouth | high |
| Fall damage cancel | prefix on `FirstPersonCharacter.HandleLanded`: our own fastest downward speed over the last ~0.2 s > 28 m/s while the game's `prevVelocity` <= 28 (or > 3.8 s in the air and no death) | high for "a fast landing took no damage"; a long natural slide may show too - amber |
| Wall / axe clip | a line from the capsule's last centre to the new one (each FixedUpdate) crossing a static, non-trigger collider, outside known movers (our teleports, cutscenes, elevators, the death warp) | medium - needs a filter list built from real runs |
| Game speed changed (T-0109, built) | `Time.timeScale` read every frame of an attempt in a loaded game (`RunModeModule.Tick`, pure state in `Data/SpeedCheck` `TimeScaleWatch`): anything but exactly 1 flags the episode's first frame (a 0 only outside the pause menu / inventory, after 0.5 s unscaled) ("the game's speed was changed (time scale N)"); one log line when it returns to normal or the attempt ends (peak, unscaled seconds). Every episode flags and logs, repeats too (the flag list dedups by text; the end lines are the record). Excused: a save loading (0.1), a savestate action, a cutscene fast-forward | exact for the value; it cannot say who wrote it (the debug console, another mod) |
| Run / swim speed raised (T-0413, built) | `FpCharacter.runSpeed` / `swimmingSpeed` read every frame of an attempt (`Game/SpeedRead`, `SpeedCheck.RunSpeedFlag`): above 13.5 / 3.75 flags once per attempt ("the player's run speed was changed (run N, swim N; ...)"). Walk speed and the other movement values: the T-0414 F3 row below | exact for the value; it cannot say who wrote it |
| Game clock ahead of real time (T-0414 F1-F2, built; confirmed live v0.24.399) | every frame of an attempt while `timeScale` reads 1 or less: `deltaTime` > 1.01 x `unscaledDeltaTime` (vanilla never) flags the episode's first frame ("the game's clock ran faster than real time (xN, time scale read N)"), one log line when it ends ("game clock xN lasted N s (back to real time)"; `Data/SpeedCheck` `ClockWatch`); `Time.captureFramerate` not 0 flags once ("... locked to N frames a second (capture frame rate)"). Same excuses as the time-scale watch; a frame whose time scale reads above 1 is held (the time-scale watch's flag), and so is the frame after any held or excused one - `deltaTime` is fixed at the frame's start, so the frame a time scale is put back to 1 still ran at the old one (v0.24.398 gave a second flag, fixed in .399) | exact; catches a time scale put back before run mode reads it |
| Movement constants / physics changed (T-0414 F3, built) | every frame until it fires, once per attempt (`Game/SpeedRead`, `SpeedCheck.MovementFlag`): `walkSpeed` > 6.5, `strafeSpeed` > 6, `crouchSpeed` != 4.5, `jumpHeight` != 8, `gravity` != 10, `Physics.gravity` != (0, -16, 0), `fixedDeltaTime` != 1/60 (30 Hz *Low quality physics* included, author D1; not in multiplayer) - one flag naming every value off | exact for the values |
| Log boost | an upward speed spike not from a jump, explosion, ride or cutscene, with a log wall / structure within ~2 m | medium |

Cost: the two exact ones are two Harmony postfixes and a comparison; the
clip line is one `Physics.Linecast` per physics step. All read-only.
Order to build, if wanted: the bomb boost and huge-speed flags (exact,
cheap), the cave state flag, then fall damage, then clips / log boosts
with recorded runs to tune them.

**Built (v0.24.227-228, 2026-10-03)** - the first two rows, done better
than the table's plan:
- **Bomb boost**: not "explosion + pause menu within 0.5 s" but the
  mechanism itself - a prefix / postfix on the knockback coroutine's
  `MoveNext` (`Game/MoveWatch`) counts every push made while
  `Time.deltaTime` is 0 (both push phases, IL in the file). One stop of
  game time = one boost, reported after 1 s of game time with the seconds
  stopped, pause menu or not, the time since the blast, the frames piled
  up, the peak speed and the distance. Fewer than 4 piled pushes are not
  reported; a stop the player never comes back from (a load, the player
  gone) is dropped and logged.
- **Huge speed**: 200 m/s, not 150 (a plain knockback reaches ~260; a fall
  is capped by the game at 55.4 m/s, live). Both the rigidbody speed and
  the distance really covered over 0.1 s of game time; a frame moving
  further than the speed allows over a physics step is a teleport and
  restarts the window (v0.24.228: a tp while the body held 300 m/s was
  reported in v0.24.227); kinematic bodies skipped; excused from a
  knockback's first push until under 30 m/s for 1 s.
- **Where it goes**: `Data/MoveDetector` (pure, tested with the false-flag
  scenarios) -> `Modules/RunModeModule.Moves` -> a log line `Move seen:`
  always (practice too) and, during an attempt, a `move|ms|kind|x|y|z|text`
  line folded into the chain (`Data/AttemptChain`), listed in the Runs tab.
  **Never a flag** - the attempt stays valid; the site lists the moves on
  the attempt page (*Moves the game saw*), each with the category's rule it
  may break (`Attempts.MoveNotes`: the moderators' answer for the move, else
  a banned text whose words name it), and leaves the verdict alone.
- **Live checks (v0.24.227, bridge, 288 fps)**: silent for a plain
  knockback (154 pushes), a 3 s pause with no knockback, a 3-push pause
  (below the line), a 1,050 m fall, death by explosion + Reload save on
  death, a forced 300 m/s that the game's air control held to ~78 m/s of
  real movement; reported: ESC 1.02 s 0.02 s after the blast (217 frames,
  1,904 m/s, 293 m), a late pause 0.62 s after (229 frames, 35 m - the
  late regime's hop, a real boost), a real 300 m/s with the controller
  off (146 m in 0.5 s). In run mode the move reached the attempt log and
  the live site's page (test attempt deleted). One false positive found
  and fixed (the teleport above).
- **Cave state force load (v0.24.229)**: not "InACave while above the
  terrain" but the entrance's own let-go - a prefix / postfix on
  `playerEnterCaveAction/<doCave>c__Iterator0::MoveNext` notes where an
  entry (`enter`) took hold and, when it returns false (the player let
  go; the Timmy goodbye hand-over skipped), logs `MoveWatch: a cave
  entrance let go of the player at ..., N m under the terrain, in cave
  state ...` and reports an entry ending in cave state no more than 3 m
  under the terrain. Survey (2026-10-03, bridge, every crawl and swim
  entrance): normal let-gos 7.5 m (Cave 2) to 300 m under; the mouths
  stand 0-3 m above. Live: normal entries silent; an entry cut short
  (`Animator.Rebind` after `InACave`) let the player go standing at the
  mouth in cave state - reported. The site's `MoveNotes` matches banned
  moves containing "cave". **Not built**: a general "cave state above the
  terrain" watch - the climb holes (Cave 9 ledge 2.1 m under), swim
  mouths (0.7 m above) and the sinkhole (terrain 0, cave state from y 0)
  sit inside its margin; it would need data from real runs. An entry the
  game never lets go of (killed coroutine) is not seen.
- **Fall damage cancel (v0.24.230)**: a prefix on
  `FirstPersonCharacter.HandleLanded` reads what the game is about to
  judge (`prevVelocity`, `allowFallDamage`, `jumpingTimer`, `jumpLand`,
  shell ride / glider over 32 m/s, `Clock.planecrash`, `swimming`);
  `MoveDetector.Landed` reports a landing that passes every gate but
  `prevVelocity` (<= 28) while the player really fell faster than 30 m/s
  within the last 0.25 s of game time (two half-window buckets fed every
  frame, plus the body's speed at the landing; kinematic frames clear
  them). The text gives the real speed, the judged one and the damage it
  would have been (fatal over 3.8 s in the air). `MoveWatch: a landing
  ...` is logged for every landing where the two speeds disagree, reported
  or not. Live (bridge): an 82 m drop onto the ground is judged at 55 m/s
  (silent); a drop into the big lake judged at 0 but swimming (silent);
  **steep terrain never builds speed** - the game holds the player on a
  55-80 degree slope (~3 m/s), so terrain slides are not a false-flag
  source; the cancel's game state faked (`prevVelocity` zeroed every frame
  of an 82 m fall) was reported (55 m/s, judged 0, 100 damage). 71
  landings seen, no other report. The site's `MoveNotes` matches "fall
  damage" / "fall cancel" / "slide cancel" (not "waterfall"). Not
  reproduced: the runners' own input (sliding on bodies, Cave 6) - the
  author's hands-on list.
- **Lifts out of a structure and clips (v0.24.231-234)**: `Game/ClipWatch`,
  a FixedUpdate on the plugin's own object (never a component on the
  player), reads the body capsule's centre each physics step; contacts come
  from the game's own collision proxies on the player (Harmony postfixes on
  `OnCollisionEnterProxy` / `OnCollisionExitProxy`) - the only way to see
  what the player really collides with, since the game unhooks pairs with
  `Physics.IgnoreCollision` in 50+ places and Unity 5.6 cannot read them
  back. One OverlapSphere + one raycast a step, nothing allocated.
  - **Lift** (custom wall boost; the log boost is the launch below): depenetration leaves no
    velocity (live: a box 0.8 m into the feet lifted the player 0.8 m at
    velocity 0), so `MoveDetector.PhysicsStep` sums the rise beyond what the
    vertical speed allows; reported at 1 m **only when a player-built
    structure was touched** in the episode (`BuildingHealth` /
    `BuildingHealthChunk` up the parents) - walking into the yacht cabin's
    bench lifts the 4.6 m capsule 1.2 m too (logged, not reported).
  - **Launch** (the log boost, T-0268): the runners' log boost
    is not that lift but a launch (live, recorded twice at the cave 6
    spots: jump, hold E to add logs to a custom wall blueprint under them,
    55-80 m/s up while logs go in, 24-32 m), so its rise is all speed. Also
    reported as a `lift`: 3+ physics steps rising faster than 25 m/s by
    position (a jump ~13, the cave 6 body bounce 22), 3 m or more, not in a
    knockback, with a player-built structure touched within 1.5 s before or
    during it; without one, logged only.
  - **Clip**: the line from the last place the capsule's centre was clear
    of every touched solid to the next one enters a solid through a front
    face (ending inside a rock counts; a face crossed from behind does not)
    - counted only within 1.5 s of one of the runners' two ways in (author,
    2026-10-03): an **axe ground smash** (`playerAnimatorControl
    .doingGroundChop`, ~1.5 s per smash, read through a DynamicMethod
    getter; the text says whether crouch was released) or **a structure
    they built** touched (a log / stone wall squeezing them into thin rock,
    the keycard cave clip in true any%). Other crossings are logged
    (`Move watch: a crossing, not reported`).
  - Never counted: 0.5 s after any teleport (the player is set down
    overlapping things and pushed out), kinematic steps, a solid that moved
    in the last second (the yacht's hull bobs on a kinematic body), terrain,
    triggers, moving bodies.
  - **Live (bridge)**: silent - the red elevator car tp, ride and walk out,
    sprint + jumps on rough ground, scraping a wall with jumps, the plane
    wreck, Cave 6, walking the yacht and into its cabin bench. Reported - a
    leaf hut's collider moved 1.2 m into the feet ("out of a structure they
    built ('LeafHutBuilt(Clone)')"), a 0.1 m wall with the centre set past
    its middle 0.15 s after a real ground smash ("not standing up from a
    crouch"); the same without a smash only logged, and set short of the
    middle silent. Not reproduced: the runners' own inputs (a panel /
    elevator smash clip, a log boost, the keycard cave wall clip) - the
    author's hands-on list. The site matches "clip" and "log boost" /
    "wall boost" in a category's banned moves.
- **Next**: the detected moves done for real (the author's hands-on list).

## Red team (T-0414, 2026-10-21)

Every cheat a runner could reach, tried live over the bridge in run mode
attempts on v0.24.397 (uploads off, the test attempts deleted from the
site after). A stand-in cheat mod (`RedTeamProbe`, a BepInEx plugin
driven by bridge `call`s; never shipped) did what needs code. Every test
attempt also carried the bridge's own flag; "flagged" below means a flag
naming the method. The build plan for the gaps: `tasks/notes/T-0414.md`.

| Method | Detected? | How / evidence | Fix or why not |
|---|---|---|---|
| `Time.timeScale` 2 / 0.5 | yes | "the game's speed was changed (time scale 2)" + "time scale 2 lasted 2.0 s" (T-0109) | - |
| `timeScale` 2 set from `LateUpdate`, back to 1 first thing in `Update` (`[DefaultExecutionOrder(-30000)]`) | yes (F1, confirmed live v0.24.399) | the game ran 9.6 s in 5.0 s of real time; run mode read 1 every frame | flag a frame whose `deltaTime` exceeds `unscaledDeltaTime` (vanilla never does: measured below) |
| `Time.captureFramerate` 30 | **built, live check pending** (F1, F2) | 16.9 s of game time in 3.0 s real (`deltaTime` 0.0333, `unscaledDeltaTime` 0.0063, `timeScale` 1) | flag any non-zero value (no game writer) + the clock check above |
| `Time.fixedDeltaTime` 1/120 | **built, live check pending** (F3) | no flag | any value but 1/60 flagged, the game's own 1/30 *Low quality physics* too (author, D1) - not in multiplayer (Bolt sets its own) |
| Debug console (`Cheats.DebugConsole`) | yes | "a game cheat is on: DebugConsole" - `_timescale` / `_speedyrun` need it | - |
| `_speedyrun` / `runSpeed` 20 | yes | "the player's run speed was changed (run 20, ...)" (T-0413) | - |
| `walkSpeed` 20, `strafeSpeed` 20, `crouchSpeed` 20, `jumpHeight` 40, `FpCharacter.gravity` 2, `Physics.gravity` (0,-4,0) | **built, live check pending** (F3) | no flag for any | flag above the game's values (`walkSpeed` / `strafeSpeed` only ever go down) or any change (the rest have no writer but the constructor) |
| `maximumVelocity` 200 | n/a | the game wrote 55 back within a frame | - |
| Savestate capture / restore, Go, `go` / `restart` over the bridge | locked | "Savestate capture is locked during a run", "Go is locked during a run" | - |
| Splice of two attempts | yes (site) | attempt A's code `YQZW` found in A's log (step 34), not in B's; B's `VAD7` in B's | - |
| Edited start state behind a run spot (the spot names one hash, the file is another) | **built, live check pending** (F4) | the log warns "the start state file ... is not the one the segment expects (12345678)", the attempt starts and reports `start state 12345678` | the report and the chain name the state loaded; a mismatch is a flag. Start states are named by SHA-256 now (author, D4) |
| An own run spot anywhere (`run = Any%` on any spot) | yes (site, T-0453) | the chain's `spot|<id>|<state>` line is compared with the category's `spot =` and its `starthash` (the official run spot's SHA-256) | red and rejected for a category that names another spot or another start state, or has no `starthash` yet (author, D2); docs/website.md *The category's spot* |
| Practice, then *Start run mode* by hand at a late point | gone (T-0574: no start by hand) | - | - |
| BepInEx plugin (explorer tools: UnityExplorer, RuntimeUnityEditor are plugins) | yes | "Mods Detected: RedTeam Probe" on every attempt | - |
| Foreign Harmony patch mid-attempt | yes | "another mod patched the game during the attempt: ItemDatabase.ItemIdByName (by redteam.cheat)" | - |
| Harmony patch whose id starts with our GUID (`com.deter.forestoverlay.cheat`) | **built, live check pending** (F5) | not in `ForeignPatches` | ours = owner prefix **and** the patch method in our assembly (every one of ours is, live) |
| MonoMod `Hook` on a game method (not Harmony) | **built, live check pending** (F6) | not listed; it is in MonoMod's `Detour._DetourMap` | list map entries Harmony does not own |
| Code loaded from memory (`Assembly.Load(bytes)`, what an injector does) | **built** (F7); a one-shot load seen since v0.24.399; a load under a name already loaded missed live on .399 (the count stays) and .400 (Mono keeps the same Assembly object, only its Location goes to "") - the watch's signature now folds each assembly's identity, Location and module version id (the ids of those whose object and file are the same are read again every ten seconds and at the attempt's end, T-1358); **confirmed live v0.24.401**: `LoadBytes` once gave "RedTeamProbe (loaded from memory)" in the flag and OtherCode within 5 s plus a "Run mode: other code loaded during the attempt" line | `OtherCode` empty; the assembly's `Location` is "" | list non-dynamic assemblies with no file, but the four known ones |
| A DLL in `TheForest_Data/Managed` loaded by a mod | **built, live check pending** (F8) | `OtherCode` empty (the folder is trusted) | list a Managed / BepInEx core file not in a clean install |
| Patcher in `BepInEx/patchers` | yes | "Another BepInEx patcher is installed: RedTeamPatcher.dll" | - |
| Patcher named `ForestOverlay.Updater.dll` in a subfolder | **built, live check pending** (F9) | not listed (skipped by file name, anywhere) | skip only our own path |
| Bridge `tp`, a position written over the bridge (a memory edit) | bridge flag only; `tp` refused in a run (D5) | `tp` is not refused in a run; a 110 m position write gave no move | not caught by itself: a teleport detector needs the game's own snaps filtered from real runs (a follow-up) |
| Items added by a call | seen, not judged | the audit's `+5 Rock (from 1:07)` with no source event | - |
| Health written | no | nothing | game state is unbounded; not watched |

**Not tried live, and why they stay open:** a Cheat Engine style speed
hack (hooks the OS clocks, so `unscaledDeltaTime` and the log's
`Stopwatch` run fast too) - the site's clock check catches it online
("a log whose clock runs ahead of real time"), offline it is amber;
native detours or code written into JIT output (invisible to every
managed registry); a modified `UnityEngine.dll` / `mscorlib.dll` on disk
(only Assembly-CSharp is hashed - hashing the other loaded Managed files
against a clean install's list would catch it, a follow-up); a doorstop
config pointing at another entry DLL in a trusted folder (the Managed /
core allow-list above catches its assembly); a forked plugin (the honest
limit).

**The baseline the new checks rely on (live, v0.24.397, BepInEx
5.4.23.5):** assemblies with no file in a clean session are exactly
`Rewired_Windows`, `Rewired_Config_Manager`, `Rewired_Config_ManagerA`
(the game's) and `MonoMod.Utils.GetManagedSizeHelper`; MonoMod's
`Detour._DetourMap` holds every Harmony-patched method (one detour each)
plus three of BepInEx / Harmony's own runtime fixes -
`ILHook+Context.Refresh` and `StackFrame.GetMethod` (targets in
`0Harmony`) and `HarmonyInteropFix.LoadFile` (a DMD of a
`BepInEx.Preloader` method); a MonoMod `Hook` adds a map entry whose
target is `Hook<...>` in a dynamic method; every patch owned by a
`com.deter.forestoverlay*` id has its patch method in `ForestOverlay`.

## Other uses of locked settings

- **Manhunt** (sxczurass, QA 2026-10-02: two players finish the game while
  four hunt them, with logs in the inventory and other inventory mods,
  locked so nobody changes them mid-game). Author, 2026-10-02: a community
  spot configured with the settings - the category settings of phase 4
  cover it once they exist; no separate mode.

## Known gaps (phase 1)

**Open items here are tasks since 2026-10-07** (`python scripts/tasks.py list --open --area plugin`); this section keeps the detail.

- The game's debug console has `_timescale`, `_speedyrun` and more
  (game-notes *The game ships a debug console*). The report flags
  `Cheats.DebugConsole` being on, but not what was typed into it. Since
  T-0109 every frame of an attempt checks `Time.timeScale`: each episode
  of anything but 1 (or a 0 outside the pause menu / inventory for over
  0.5 s) flags its first frame and logs one line with the value and its
  duration when it ends, repeats included (not while a savestate action or
  a cutscene fast-forward drives it, nor while a save loads).
  `_speedyrun` writes the player's run / swim speed instead; since T-0413
  every frame also reads `FpCharacter.runSpeed` / `swimmingSpeed` and
  flags the first value above 13.5 / 3.75 once per attempt. What else
  can change the game's speed, and what is caught: *Red team* above.
- **The run clock's start and end are the category's** (T-0536, built;
  bridge 2026-12-11 proved the two holes, tasks/notes/T-0536.md 2): a key
  held from the loading screen used to move the player with the clock
  still primed, and F12 finished - or started - a new-game run whenever
  it was pressed. Now a held key starts the clock at control, the run
  ends on the category's end event and the site judges both (*The run's
  start rule and end* above). Open: its in-game confirmation.
- A bridge `go` / `restart` refused by run mode answers the refusal
  (T-0110, done).
- The report hashes the game's code as Mono loaded it (T-0111): the
  in-memory image of Assembly-CSharp (`MonoImage` from the module's `_impl`,
  x64: `raw_data` at +16, length at +24), in 64 KB chunks on the startup
  worker. It equals the file's hash on an untouched game, so the known hash
  and the site's judging are unchanged. The file is hashed too; a different
  file is a `gamefile` line and a note, not a failure. A 32-bit game or an
  implausible image falls back to the file (`gamefrom` note). The per-type
  hashes (`HashTypes`) still run only for an unknown build, not on every
  launch: a pass keeps ~28-30 MB for the session and makes every full GC
  ~10 ms (+14%) longer (measured, game-notes.md *The loaded game code in
  memory*).
- Since T-0112 only BepInEx's own runtime fixes are skipped (a BepInEx
  owner id or `harmony-auto-*`, and a patch method in
  `BepInEx/core/BepInEx.Preloader.dll`; `Data/PlatformPatches`); every
  other patch is listed, .NET methods included. A BepInEx update that adds
  a new fix would show as a foreign patch until it is added there.

## Phases

1. **Run mode, done in v0.24.206-209.** It was confirmed over the bridge
   (`docs/confirmed.md`); the author has not yet tried it by hand.
   - `Core/RunMode`: the lock. Entry points call `Ctx.Run.Refuse(what)`;
     gameplay switches read `Ctx.Run.Active`.
   - `Modules/RunModeModule`: starts an attempt on the load edge when
     `GameSetup.IsNewGame`; draws its section at the top of the Runs tab.
   - `Game/RunIntegrity` + `Data/RunReport` (tested): the report, written to
     `config/ForestOverlay/run-reports/attempt-<time>.txt`.
   - Locked: Go, F7 / Restart, savestate capture and restore, freecam, noclip, fullbright,
     aerial capture, death revive, god mode, no blood / stagger, item caps,
     logs in the inventory, fast building. The test bridge stays usable but flags the attempt.
   - The report covers: the Assembly-CSharp hash against the Steam build,
     other BepInEx plugins and patchers, code loaded from outside the game,
     Harmony patches with a foreign owner, and the game's `Cheats` statics
     (GodMode, InfiniteEnergy, NoSurvival, UnlimitedHairspray, DebugConsole).
     Re-read every second (a loaded file's module id every ten, and at the end).
2. **Codes and receipts, built in v0.24.216** (see *Codes and receipts*
   below).
   - A server nonce when the attempt starts, and a hash chain over the nonce,
     the IGT and positions.
   - A code changing about once a second, shown beside the timer.
   - A checkpoint POST about once a minute; a receipt on every reset; the full
     log on a finish.
   - An outbox queue with links (offline).
3. **The report page** on the site, built in v0.24.217 (see *The report
   page* above).
   - Green / amber / red, in plain words, plus a "check a code" box.
   - On a hash mismatch, per-type hashes, compared on the server against a
     table built from the real game files and mapped to areas a runner
     understands.
   - Moderators can allow known-harmless mods.
4. **Categories on /admin, built in v0.24.218** (see *Categories* above).
