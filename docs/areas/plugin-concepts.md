# Area: the plugin - key concepts

How the plugin's features behave and why: spots, triggers, split order,
endgame events, deaths, savestates, sharing, runs, loads. Read the
concept before changing its feature. Where the code lives:
[`plugin.md`](plugin.md) *Where things live*. Restore detail:
[`docs/savestates.md`](../savestates.md).

- **Spots and segments are one thing.** Every Practice entry is somewhere to
  teleport; tick "Timed segment" and it gains start/end triggers and
  checkpoints. There is no separate "anchor". **F7 and the bottom line's
  Restart follow the selection** (author, 2026-10-10, T-0256): the spot
  selected in the list when it was selected after the last placement was asked for
  (also while its load ran, T-1564),
  else the *current* spot (the last one teleported to, restarted or
  captured on). Go on a list row selects that row too (T-0271), so the
  strip, F7 and the HUD's Spot line name one spot. A death's restart and
  the auto-restart stay on the current spot.
- **Editor edits save themselves** (T-0217): an edit marks its entry
  *(unsaved)* and is written to its local file once the edits pause
  (1 s quiet, at most 5 s - `Data/EditDebounce`), or at once on selecting
  another entry, Export / Submit and quitting. The file is replaced
  through a `.tmp` (`Data/SafeFile`; a crash mid-write is put right at the
  next load). There is no Save or Reload button. A failed write says
  "Autosave failed (n unsaved). Retrying." and tries again; an
  entry that is not valid (no spawn, or no start and end) stays unsaved and
  is reported once (`Data/HeldReport`). Only a spot already on the website
  and the runner's own is sent there, later (T-1321, *website spots* below).
- **One button, one job** (author, v0.22.0: "buttons shouldn't have
  double-purposes"). **Go only teleports**, start state or not. Restoring
  is **Restart**: F7, the bottom line's RESTART, a death revive, the
  *Restart* button on the editor's Start state row and the Practice tab's
  bottom line (the start strip on top went with T-0884; no Practice mode
  toggle since T-0574). F7 or the Practice tab's RESTART with the overlay
  open closes it and the pause menu under it to the game (T-0986; not when
  the restart is refused, which is said under the button; the editor's
  Start state Restart keeps the window), as WATCH does for a replay
  (T-0976) and the zone editor for itself (T-0809): the runner sees the
  load or the replay, and Esc then belongs to the mode. While the game's
  own loading screen is up (a slot loading, from the title too) a restart is
  refused, "Still busy." (T-1139).
- **Noclip** (Views > WORLD, `Keypad -`, T-0451; author, 2026-12-21): the
  real player flies through everything with the FLY keys, the mouse turns
  him, SCROLL sets the speed (freecam's too, kept for the session). The body
  is kinematic and moved every frame, no collider is switched off, so cave
  mouths, water and story triggers still notice him; the cave state follows
  the position four times a second. His air under water does not drain
  (`Noclip.HoldsAir`, one constant), and nothing takes health or gives any for
  the flight (`DeathModule.HoldUnharmed` -> `DeathHooks.Unharmed`, T-1181: damage,
  hits, bites and fall triggers are skipped; not the game's god mode, which
  refills health; never in a run). Taking off ends a timed attempt as Go to
  does; the restart key goes back to the spot. It is refused, with a notice
  that says why, on a rope, a cliff, the raft, the sled or the glider, in the
  plane, a cutscene or a death; when one of those, a teleport or a load takes
  the player in flight, noclip lets go where he is; saving a spot or the
  game in flight only holds him still. Esc, the key, the tick,
  freecam or a replay end it with a **landing** (`Noclip.Land`): up to the
  ground when under it, out of what he overlaps, out of a rock's hollow
  inside (most of six directions show a surface from behind,
  `Data/LandingSearch`) to the nearest free place with ground, else back to
  where he took off; ground within 3 m is stood on, higher he falls from
  rest. One `Noclip: off` line says what was done. WATCH of a spot with a start
  state lands him before it keeps his place (`PracticeModule.HerePlace`), so
  the replay's end puts him back on the ground, not in the air or a rock; with
  no ground within 3 m below, that place is where he took off.
- **Fullbright** (Views > WORLD, last under SHOW; its key is unbound,
  T-0451): an even white light in the night, the caves and the lab, 0 to 100
  (`Data/BrightLevel`, kept; the tick is off at every launch). It is added to
  the game's ambient light, so it is never darker than off, written after the
  game does and taken away again (T-1110); the
  gamma options, the time of day, the sun and the moon are not touched.
- **Go to** (Views > WORLD, T-0451; author, 2026-12-21): typed or pasted
  `x y z`, ENTER. The same move as Go (cave, area, rope, ride, fall), the
  view's direction kept; the overlay closes to the game. A timed attempt
  under way ends as unfinished and nothing is armed - a clock that starts
  on the first input would start far from its spot - and the current spot
  stays, so F7 goes back and arms it.
- **Practice mode is the practice file being loaded** (author, 2026-12-12,
  T-0574: no switch, no F9, no `[Runs] PracticeMode`). With it loaded every
  placement at a timed spot arms its run - Restart, Go, a death's restart
  and the auto-restart alike - and a Restart on a timed segment no longer
  says "practice mode turned on". A run spot's Restart is run mode's to
  time (`Data/RunTiming`). Run mode is never switched by hand either: the
  run file alone starts official runs from a new game (F7 / START RUN); a
  category with no new game cannot be started.
- **The practice file's features are ticks** (author, 2026-12-16, T-0786): Spots
  always, then Timing, Views, 100%, Paint, Game and Online, picked in a first-open box
  (all off, for an install from before the ticks too - author, 2026-12-17; A takes
  everything) and later on
  Settings > GENERAL. The box is modal (shade, no page, dead tabs, no BACK; Enter and A
  only while it shows). A feature off has no tab, page, keys or HUD piece and does
  nothing: Timing = the timer / splits HUD and keys, timed spots time nothing, the
  editor's timed rows (the practice file has no Runs tab since T-0762 stage 3), zones, the finish screen; Views = colliders, run lines, freecam (the Views
  tab, in the Dev build the Developer tab's speed graph and recordings); ticked back on, its
  settings are as left. A replay needs no Views: it is whole wherever WATCH is, on TIMES
  (Timing) and ONLINE (Online), and only its look page is in Views (T-1251). What a
  feature applies stops with it too: Game off = no god mode (T-1252). The run file has no such ticks and hides nothing. No Map tab
  in 1.0 (author: dropped in the UI pass; `MapModule` stays, tab and key not offered).
- **While a spot waits for the first move the world waits too** (author,
  2026-12-22, T-1179; `PracticeRunModule.RestartHold.cs`): once the
  restore has placed its enemies the game's time scale is 0 until the hold
  ends, as under the pause menu, so cannibals and animals stand visible
  and every timer of theirs waits; all of it starts in the clock's first
  frame. `[Runs] HoldFreezesWorld` (config only) turns it off. Not in run
  mode (the hold is the practice file's). Seen in game 2026-12-22
  (decisions.md). For the whole wait, the 1.5 s before the world stops
  included, no hit lands on the held runner and he cannot die (T-2513,
  `DeathModule.HoldUnharmedInLoad`; T-1271: health lost another way is put
  back, `CheckDeath` / `Fell` / a shark's bite do nothing; not god mode,
  the spot's own health stays).
  A replay watched meanwhile does not count for that health, and in co-op the
  world does not wait (a replay there shows no recorded enemies and leaves the live
  ones and the panels alone; T-1363).
- **A restart holds the clock and the player until the first input**
  (author, 2026-11-28, T-0497; `Data/RestartHold`, `PracticeRunModule.RestartHold.cs`).
  After a restart from a checkpoint, or to the start of a segment that
  starts on the first input (`RestartHold.Wanted`, T-0570; not a Go, not
  run mode) the player is locked and his body held still, also in the air
  (`PlayerTeleport.HoldBody`: the game's LockView stops a fall only on the
  ground, T-0568; the pause menu keeps its mouse, T-0569) (`HoldsPlayerKeepInput`: the lock, but the
  game's input stays on so the reader works) and the clock gets dt 0,
  also on the input frame, so it resumes at exactly the restored time
  (or 0). Released by `WorldEvents.AnyInputNow` (the first-input list), where the
  clock waits for the first input only in the frame the clock starts, so he
  is never free with it standing (T-1389, `HoldAndClockTests`);
  ended by a death, leaving the segment, no reader, or 2 s of a cursor
  with no window / pause menu. A toast says why you are held. Log:
  `Run '<id>': held after the restart` / `hold ended (<reason>)`.
  A key held through the restart counts: the first-input event stays primed
  from the placement (a Go too) until it has fired, so he never moves with
  the clock standing. The restart key's own press and a click or key still
  down from a menu count only once released; movement always counts
  (T-1346, `Data/FirstInputGate`, `InputGuard`). At a spot on the ground he
  stands through the wait: no fall, no landing (T-1347).
- **A finish shows the results panel** (`Data/RunResults`), auto-restart
  or not; it closes when the next run's clock starts, or as he restarts
  into the wait for the first input (T-1355; not the auto-restart). A run resumed from
  a checkpoint gets one too: only the rows it ran, golds among them, "from
  checkpoint N - practice, not a PB" (author, 2026-10-15, T-0036). The
  auto-restart's 1.2 s toast shows only with `[Splits] ResultsPanel` off.
- **TAS record / replay is inputs, not positions** (experimental, practice
  only). Record (Runs tab, or every timed run with `[TAS] RecordTimedRuns`)
  restarts the current spot and, from the frame after the player is placed
  (frame 0), stores every value the game reads through
  `TheForest.Utils.Input` - changes only, plus position and look at 30 Hz -
  to `runs/<id>/inputs/<stamp>.tas`. Replay restarts the same spot and
  replaces what the game reads with the recording's values on the same frame
  numbers, which also blocks the player's own input; at the end the 30 Hz
  positions are compared and the log says the max drift. It is not
  deterministic (physics, loading), so drift is reported, not hidden. With
  `LockFrameRateOnReplay` (default on) each frame runs with its recorded
  delta time (`Time.captureFramerate`), put back afterwards. A timed run
  the replay itself times is never saved as the runner's attempt. Stop is
  `]`. Run mode refuses it (feature `tas`, not in any category). Log prefix
  `TAS:`. Dev build only until rebuilt (author, 2026-12-04; T-0472).
- **The trajectory preview predicts a let-go flight and only reads the
  game** (experimental, Developer tab switch - Dev build only until rebuilt,
  author 2026-12-04 - off at every launch, practice
  marked; run mode refuses it unless a category allows feature
  `trajectory`). Ten times a second it steps the player's live velocity with
  the game's gravity (Physics -16 plus the controller's 10), the 55 m/s cap
  and the rigidbody's drag, sweeping the body's capsule along the path until
  it hits something, and draws it with GL lines: blue, orange during an
  explosion knockback, a green / red landing mark (red = fall damage). Your
  steering in the air is not simulated. In the pause menu during a
  knockback it shows the bomb boost the pushes piling up will give. One log
  line per flight (`Trajectory preview:`) compares the prediction made at
  its start with where the player really landed. Known gap: off where a
  jump clips an edge (T-0088).
- **Triggers** (`zone`, `box`, `item`, `event`, `manual`) are the spine —
  splits, segment bounds and eventually autosplits are all "a trigger fired".
  An item trigger is **any change** of that item's count (`item 37 change`,
  T-1340; decisions.md *Spot editing: first input, item change*): gained,
  lost, the first one. It counts from what was held when the clock started,
  then from each split that counted the item; an item taken before its
  checkpoint came up splits as the checkpoint does, used up again or not
  (a change is remembered until a split counts it). While a restore is
  still putting its items back in the hands (`SavestateBridge.HandsSettling`,
  `LoadStep.HandsPending`) no item change is judged and the held item coming
  back is none (`ItemSnapshot.Track`); a pickup in that moment is not seen
  either. Counts are the game's
  `AmountOf(id, false)` plus an item on its way to a hand, asked every frame
  (`Game/ItemCounts`): an equip is no change and a pickup counts at the E
  press. Older spots' amount rules (`>= 3`, relative `+3` = three more than
  at the start) still load and fire; the editor shows the rule in a row with
  USE ANY CHANGE. A timed spot's clock starts on the **first input**
  unless a start zone is drawn in the world editor (its remove key puts the
  first input back); Practice > EDIT's Kind lists are FIRST INPUT / ITEM /
  EVENT for the clock and ITEM / EVENT for a split - no ZONE, no KEY (an
  old spot's key start or key split keeps working, T-1356;
  `Data/TriggerKinds`); a zone row has EDIT IN THE WORLD, no fields.
  A new end / checkpoint is a 3 m **box** facing the player's look;
  the editor makes boxes only - sphere (`zone`) and polygon (`poly`) zones
  are read only: an existing one keeps working and drawing, nothing makes
  a new one (author, 2026-12-16, T-0782) and, since T-1340, nothing types
  one's fields either: redrawn in the world editor it becomes a box. Which zones are drawn (ALL / NEXT
  ONLY - during a run the trigger that fires next - / OFF) is a row on
  Views > WORLD (T-0782).
  **The zone editor** (T-0492, `Modules/ZoneEditorModule`, geometry in
  `Data/ZoneBuilder`, tested; its words in `Data/ZoneEditorLegend`, T-0521): *Edit zones in the world* on a timed
  segment flies the view free (the body held), and a box is three clicks
  on what the crosshair hits - two ground corners, then the height on the
  upright plane through the footprint facing the camera. G cycles the grid
  (off, 0.5, 1, 2, 4 m; x / z only - the ground keeps its height), the
  mouse wheel turns it 15 degrees a step and the box takes the grid's turn
  (R / Shift+R turn it too, T-0523); Tab / Shift+Tab pick start / a
  checkpoint / a new checkpoint / end - for about a second the zone before
  and after show grey beside the title, sliding sideways, with one mark per
  zone under it (the pick yellow, the start green, the end red; idea D,
  T-0783) - and the view jumps
  to a drawn zone, facing it from outside: back along the view's heading,
  30 degrees up, 2.5 times the zone's reach (at least 5 m clear) (T-0778,
  `Data/ZoneSwitch`, tested); right click takes back a
  click, Backspace removes a checkpoint, Enter or Esc leaves. Those are the
  defaults (T-0783; a runner's stored binds keep loading): every key but
  Esc, Enter and the wheel is a bind under Settings > KEYS ZONE EDITOR (the
  view's under FLY; the editor owns its keys while open). On screen as every
  in-world mode (T-0783, mock `docs/mocks/T-0712-modes.html` z0 / z2 / zD /
  zn): the zone and its spot at the top centre, a dot at the crosshair with
  what the next click does (FIRST CORNER / OPPOSITE CORNER / HEIGHT), the
  key row at the bottom; a refused click is a notice. Each placed
  zone is an edit like the tab's (autosaved, the armed run re-arms).
  Practice only, refused in run mode.
  `event` triggers fire from `Game/GameEvents`; the segment editor steps
  through the known names with `<` `>`.
- **A zone holds while any part of the body touches it** (author,
  2026-12-22, T-1348; `Data/PlayerBody`, tested): an upright cylinder round
  the player object, feet to head, lower when crouched, 0.66 m round
  him. Entering fires at the first touch; a start zone he spawns in
  starts the clock when the middle of the body leaves it. Why not the hitbox or the bones: decisions.md.
- **Split order** (`Data/SplitSequence`, v0.22.7, tested): the start fires
  on *crossing*; checkpoints fire **in order**, and **the end only once all
  have fired** (reached early, it says which checkpoint is missing; F12
  skips one - not in an official run, where F12 never starts or finishes
  the run, T-0536). A checkpoint that becomes current because the previous one
  fired **fires at once if it already holds** (keycard in the bag, standing
  in its zone). The one prime kept: a *zone* that is current when the clock
  starts must be entered (a loop route's end is its start zone).
- **Endgame events**, route order: `vault-door`, `timmy-pickup`,
  `megan-transform` (approaching Megan), `megan-pickup`, `megan-to-machine`
  (Megan into the artifact), `gold-door`, `red-elevator`, `end-button`
  (the frame the end button's second press starts either ending - an
  official run's end, T-0536), `game-end`
  (`end-crash` / `end-shutdown`). Official runs add `end-button-crash` /
  `end-button-shutdown` (the same moment, one per ending; 100% ends on the
  crash one) and `shark-ragdoll` (the shark's ragdoll, Shark%'s end; T-0645,
  `docs/run-mode.md`). Also `endgame-cutscene` (every cutscene —
  the old autosplitter's behaviour), `keycard-door`, `keycard-door-<itemId>`,
  `timmy-goodbye`, `raft-out-of-world`. Each but `end-button` fires on the
  rising edge of `endGameCutScene`, so split times are **frame-identical to
  the LiveSplit autosplitter**; the Harmony postfix says which cutscene it
  was and records `end-button` at the end routines' call, 1 frame to
  seconds before `game-end`.
  The rest of the autosplitter (v0.24.184, `Game/WorldEvents`):
  `cave-enter-<cave>` / `cave-exit-<cave>` (cave01..cave10, hellcave,
  snowcave, underwatercave, underwatercave2/3) and `cave-enter` /
  `cave-exit`, `clothing-<id>`, `passenger-<n>` / `passenger`,
  `hold-interact` (plane meal start), `first-input` (any input but Esc
  and the camera - replaces the velocity start `moving`, T-0282; a stored
  `moving` reads as `first-input` and its old times retire; at a run mode new-game start a key already held
  when control arrives fires it in the control frame,
  `WorldEvents.RearmFirstInput`, T-0536).
- **Run marks** (`Data/RunMarks`, T-0644): while an official run's clock
  runs, every *specific* event name above (the cave, clothing, passenger,
  item, keycard door, story, built, crafted, kill names with their suffix,
  the endgame names and `end-button`; not the general companions such as
  `cave-enter`) is recorded with the timer of its frame and its occurrence
  number: a `mark|` line in the attempt log, a `marks|` line in the `.run`,
  1000 at most per run. A split list is then a view over the marks, so any
  two runs compare at the same points. The finishing frame's events are
  taken before the attempt is saved (`IRunTimer.BeforeFinish`), so the end
  event has its mark. The site serves them as
  `/api/attempts/<id>/marks.txt`.
- **Deaths** (Settings > DEATHS *On death*, T-0759; no category sets or forbids it, `[Deaths] OnDeath`, decided in
  `DeathPlan.Decide`; the answer reads DEFAULT - DEFAULT / RESTART in the run
  file, a list of four in the practice file, T-0774): **the game's own death by default** (T-0316, author
  2026-10-15: the default is what the vanilla game does, runners opt in;
  the old *Automatic* rules - restart a spot with a start state, revive
  with practice mode on, else reload - are gone, and a stored `Automatic`
  reads as `GameDeath`). The opt-ins: *Reload the save* (was "quick-load";
  config keys still `QuickLoad*`, `QuickLoadOnDeath` no longer read) -
  every death, the first-death capture and the boss-fight wake-up each with
  their own toggle (both on; the boss toggle is the author's call);
  *Reload spot on death* (Practice profile; T-0558, author 2026-12-08:
  replaced *Restart the current spot (F7)*, same stored choice - the
  current spot's start state, Quick / Full as the spot says; a spot with
  no start state, or no current spot, reloads the save; either way the
  reload ends the practice run timer's current attempt, author
  2026-12-12 (a spot's restore through its restart, `OnRestartStarting`;
  the save's reload through `IRunTimer.EndAttemptForReload`, run from
  `DeathReloadModule.Tick`); *Revive at the current spot* (teleport only). A choice that
  cannot apply (no current spot, locked by run mode) falls back to a
  reload, then the game's death. Never permadeath or multiplayer.
  The **Race profile** (T-0554, author 2026-12-04) shows only
  *Automatically restart attempt on death* (the boss fight always
  restarts) and *Restart on the second death instead of the first*
  (`QuickLoadOnCapture` off); a stored spot choice reads as a reload there
  (`DeathPlan.InEffect`). In run mode the death ends the attempt, stops its
  clock (T-1561) and the
  next starts the way the run started (T-0617, author 2026-12-10): a
  new-game run skips the death and starts the same new game (its
  difficulty and spawn; Hard Survival too, as no save is reloaded); a run
  started from its category's run save (T-0638) skips the death and loads
  that save again.
  The reload **skips the title screen** by default (`QuickLoadSkipMenu`,
  author: "faster load with no compromise") via `LevelSerializer.Resume()`,
  falling back to the menu path. Run mode follows the setting too
  (T-0531, after T-0463 had forced the menu path there) but never reloads
  in place; an in-game reload first resets the console's rain bonus
  (`RainEffigy.RainAdd`, cleared only by the title screen).
  The author rules it **allowed in normal runs**: it is the game's own
  load of the same save.
  A revive from a fatal hard landing cancels the landing's aftermath (a
  postfix on `FirstPersonCharacter.HandleLanded`; game-notes *Deaths*).
- **Live session** (Dev build: the Developer tab's Live session fold, off
  the Practice tab since T-0885 - not in its mock; practice-only,
  T-0490): *Let deter see this game* opens a session on forest.deter.cloud
  and shows a 6-character code; deter's session then drives this game over
  the test bridge, guarded to the game and its engine (nothing of the PC).
  A banner with Stop stays on screen; it ends on Stop, the game closing,
  30 min with no command, the site closing it or run mode starting.
  Details: [`docs/bridge.md`](../bridge.md) *Live sessions*.
- **Savestates** (no tab: Practice start states + the bridge; practice-only):
  the game's own level serialization to `config/ForestOverlay/savestates/*.fosave`,
  never a save slot. **Quick load** = in place (`LoadNow` + the keepers put back
  what the save misses), **Full load** = `LoadSavedLevel` + fix-ups after the load;
  works across saves (`AdoptPlayer`), across Creative / survival and from the title screen as a Full load (v0.24.211-212); Quick load refused at the
  title screen. What each keeper restores, by version:
  [`docs/savestates.md`](../savestates.md) - read it before touching a restore.
- **Segment start states** (Practice editor, *Start state* row: Capture /
  Delete / Restart): a savestate at
  `savestates/segments/<safe segment id>.fosave`, restored on every restart
  before the usual teleport (which then skips its terrain-based cave guess).
  **In place by default; `restore = load` on the segment** for the full
  reset (author: fastest by default, the validated method as the
  alternative). Capturing moves the spawn to where you stand, makes the
  segment current and **saves the segment**. No start state = the restart
  keeps the game as it is (routes need that). **A new start state is a new
  route** (author's call): capture writes `startstate = <SHA-256 of the
  data>` (spots named by the old 8-digit FNV hash still match; own spots
  re-hashed once, T-0414), folded into `RouteFingerprint()` only when set, so old times
  retire as when a zone moves; Capture and Delete ask for a second click
  when attempts would be retired (`AttemptStore.CountOnRoute`). A restart
  whose file does not match the hash logs a warning. Each restart logs
  `Restart '<id>': ...`; a refused or failed one still teleports and says
  why under the buttons, or — window closed — in `Ctx.Notice`.
  **A game-save start state** (T-0469; made over the bridge,
  `BridgePresetFromSlot` - the editor has no *Run* row since T-0544):
  the game saves into its current slot as at a shelter, and that fresh
  save becomes the start state (a run preset, `resume` line), the spawn
  where you stand. In the practice file a spot with one loads it through
  the game's own load on Restart, timed as practice, never a run
  (docs/run-mode.md *What starts a run*). Practice restarts still restore
  it the savestate way. **A new-game run spot** (T-0595, `newgame =
  <difficulty> <plane spawn>`, no start state) starts as the game's own
  New Game instead - the spawn pinned, the opening fast-forwarded under a
  cover showing the game's loading screen (docs/run-mode.md *What starts a run*); it keeps a spawn
  like any spot (its wreck: Go, the map). At control the runner already
  has the plane axe, as after a category save's load (T-1061).
  **Keep loaded** (*Start state* row toggle, `keep = loaded`, not part of
  the route; T-0212, author 2026-10-10 - lab skip needs the endgame loaded
  once, not every restart): the first restart restores; 2 s on, when the
  areas are the capture's (`OnRestoreSettled`), the world is kept
  (`Data/KeepLoaded`). Later restarts then skip the restore: the player's
  stats + item amounts as the restore left them (`Game/PlayerKeep`, taken
  at its `done`), the elevators / sliding doors / active area / held items
  / stored logs from the file, then the teleport (`Restart '<id>': kept
  loaded - no restore, ...`, ~0.01 s against a 0.4 s Quick load). Any
  scene load or unload since (`SceneCache.SceneEvents`), another restore
  or load (`SavestateBridge.Restores`), a death, another spot, a new
  capture or a start state captured in a cutscene makes the restart a real
  restore again and logs why (`keep loaded - loading the start state: ...`).
- **Sharing** (v0.24.71-72): a `.foseg` file is one
  segment: `[segment]` + optional `[startstate]` (.fosave verbatim) +
  `[attempt]`s (.run verbatim) - `Data/SegmentBundle`, tested. Export
  (Share row) writes `config/ForestOverlay/shared/<name>.foseg`; Import
  lists that folder; the same id = the same original (a second click
  replaces). The repo-curated community packs (`community/*.foseg`,
  v0.24.71 - T-0563) are gone (author 2026-12-08, decisions.md); an old
  `segments/community.txt` is skipped on load and left on disk.
  **Website spots** (Import view, `CommunityModule.Website`) carry the
  start state their creator recorded (author, 2026-10-08, T-0194): an
  upload of a route with a `startstate = <hash>` line and no data on the
  site is answered `startstate: "wanted"`, and the plugin queues the same
  bundle again with its `[startstate]` once (`SiteProtocol.
  StartStateResend`; `Upload: the site has no start state for ...`). The
  site keeps it per route only from the route's owner (a copy of someone
  else's spot stays teleport-only) and when its data hash matches; Add writes
  it as the segment's own (`Website spots: added '<id>', start state.`).
  The runner's **own** website spot (the list's `owner` line is their
  runner id; T-0265) goes into their own list instead - editable, same
  id, its uploads change the site's copy - with the website's start
  state (`Website spots: own '<id>' added back, ...`). One already in
  their list has nothing to take: its edits go the other way by themselves
  (T-1321, `CommunityModule.OwnSend`: Practice's `Touch` marks the id, kept
  in `uploads/changed-spots.txt`; `Data/SpotEdits.Step` sends it, asks the
  list or drops the mark; `RunUploadModule.EnqueueSpot` queues a `.foseg`
  with no attempts, `Upload: ... -> the website has the spot's changes`).
  A click's answer shows at the pane's foot. Practice's **Delete** is
  local only (the site copy stays until *Delete from the website*); the
  old retry queue `uploads/deletes.txt` (v0.24.248-267) is removed once at
  startup, never sent (`Delete: removed the old retry queue ...`). Pending
  uploads of a locally deleted spot are still sent.
  A spot whose creator has not uploaded since keeps restarting as a
  teleport (`Restart '<id>': no start state - teleport only.`); before
  T-0194 that was every website spot ('Elevator Boost', s-9cdb6a6808ad,
  T-0151: after one red-elevator ride the car stays at the overlook).
- **Runs** record position at 30 Hz and ~60 named player-state channels at
  5 Hz (read only when a sample is due), discovered by reflection so a game
  update adds stats for free. Attempts persist per segment id and carry a
  **route fingerprint**, so moving a zone retires old times instead of
  letting them compete. Lines are cleared when the current entry is a plain
  spot or another segment.
- **The live delta** (`Data/LiveDelta`, T-0745, idea I-0083; tested on
  synthetic paths): ahead or behind right now, from where the runner is on
  the comparison's recorded path. The position is projected on the line
  through its 30 Hz samples, searched only within 3 s behind / 8 s ahead
  of the last match (widened 2 s per second off the path) with a cost on
  straying further, so a loop or a backtrack never jumps to another pass;
  a line across the comparison's own teleport is not matched along. A dash (`LiveDelta.NoValue`, T-0758)
  past 10 m off the path (back within 8 m). A jump of 25 m in a frame (a
  teleport, a cave, a restore) searches the current split's stretch
  afresh; the run's start, each split and a checkpoint restore anchor it
  at the comparison's time there (`RunTimerModule.AnchorDelta`). Shown
  smoothed (0.35 s), 4 times a second, one decimal, in the current split's
  delta cell (`[Splits] LiveDelta`, on; off = LiveSplit's running delta)
  and as the HUD's Live delta value (`ShowRunDelta`, placed freely in Edit
  HUD; its own switch). Both only when the splits compare against that
  recording (`LiveDelta.Fits`: personal best, last run, a runner's run);
  best segments, the average, a LiveSplit file and a board row have no
  live delta (the cell keeps LiveSplit's running delta, the toggle is
  greyed with the reason under it). Always one decimal, whatever Delta
  decimals says. No allocation per frame (tested).
- **Loads and memory** (the load fixes on the Developer tab, Dev build, T-0807; the census in Developer via `DrawCensus`): `Game/LoadWatcher`
  sees every load by `Scene.FinishGameLoad`; 1.5 s later `Game/MemoryCensus`
  logs the heap, destroyed Unity objects still reachable from statics (per
  root, with growth) and Unity objects by type (switch
  `Diagnostics.MemoryCensusAfterEveryLoad`, **off** since v0.23.6 - a
  hitch of ~0.6-1.0 s after a load, noticed by the author; the old key
  `MemoryCensusOnLoad` is orphaned). *Memory census now* runs it on demand.
  `Game/LeakedThreads` (switch `Fixes.StopLeakedThreadsOnLoad`, on) stops
  the two threads each load leaves running; `Game/StaleSubscribers`
  (switch `Fixes.PruneDeadSubscribersOnLoad`, on) drops the old world's
  event subscribers the game keeps until the title screen - memory only,
  no gameplay effect, so not practice-only.
- **Paint** (T-0219): hold Mouse 4 in practice mode (the practice file loaded) and dots go where the
  crosshair ray hits (300 m, triggers / the player / Ignore Raycast
  skipped), one per `Spacing` (half the size) - joined by a ribbon to the
  dot before when within 1.5 m, so a flick across from a near wall to the
  far ground leaves a gap, not a line through the air. Erase (Mouse 5)
  removes dots within 30 cm (or the size) of the crosshair and cuts the
  join after them; undo (X) takes the last stroke. The selected spot's
  paint is drawn and saved (its own file, rewritten after each stroke /
  erase / undo / clear - CLEAR on Settings > PAINT's MARKS row asks
  first, T-0781 - removed when empty); with no spot selected the
  paint is the session's. Nothing is drawn or painted outside practice
  mode, in run mode, or while a window / game menu has the mouse. Capped
  at 30 000 dots (a notice says so).
- **Tabs know when they are showing**: `OverlayModule.TabShowing` (the main
  window open on this tab). `PanelOpen` is only for a module's OWN window
  and is never set for a tab - the old Inventory tab refreshed behind it and
  opened empty (fixed v0.22.7).
- **The one window is a fullscreen menu** (T-0622; decisions.md *The
  fullscreen menu as built*, *The Runs tab in the fullscreen menu*): in
  Window mode it is opaque black over the whole screen. F2 in a game
  pauses it the way Esc does (`PlayerInventory.TogglePauseMenu`, timeScale
  0 in single player), slides the pause list out and opens the menu; BACK,
  Esc or F2 close it and unpause (`PauseBack.PausedByUs`). From the pause
  menu's OVERLAY entry they go back to the list instead. F2 at the
  title screen opens it, Esc closes it. An open list (it opens in place
  under its row, T-0774) takes the first Esc and keeps its pick, then a focused text box. EDIT HUD leaves for the HUD editor
  (the old window look) over the still-paused game and comes back. The
  overlay holds the player and blocks game input while open, always, in
  every mode; the game's own menus (title screen, pause menu) read no
  click, key or pad either, until the click that closed the window is
  over (`Game/MenuShield`).
- **The Runs tab opens on a category list** (T-0594): a click or Enter opens
  that category's page (the setup, the board); PLAY starts it, Enter starts
  only when no attempt is open (a restart is a click), Esc / Backspace step
  out of the rules panel, then the page; the tab reopens on the last page.
- **The Runs tab keeps only what the mock shows**: the runner name is in
  Settings; no "Website: on" line; no status lines between the setup and
  the board (run mode, the site's category check, a NOT OK finding: the
  log only; decisions.md *No status lines on the Runs tab for now*), so the
  board / picked-run divider always meets the setup's line as a T. YOU is one row of the board (sticky to the bottom
  edge while below the view, in place, sticky to the top once passed);
  every delta reads from the runner's side (+ red = you lose time); the
  Compare to pick drives a board run's comparison too (SPLIT | THEM |
  pick | SEGMENT); a board run's splits show even with no runs of your own.
- **The HUD hides while the world is not on screen** (T-0604, author
  2026-12-09 and 2026-12-12): during a load, under the new-game start's
  cover and **on the whole title screen** - `Game/GameLoading.Now`
  is true on the title and from launch to the first load
  (`Scene.FinishGameLoad` is false there), and the author wants the title
  clean. `Plugin.OnGUI` tells `ModuleHost` the screen (`HudGate.ScreenOf`:
  play, load, title - `Game/PlayerRef.AtTitleScreen` - or cover), whether
  an attempt is open (`HudGate.InAttempt`) and whether the HUD editor is open (`SetHudGate`), and
  each piece asks `Shows(HudPiece)` (`Data/HudGate`, tested): **while an
  attempt is open a loading screen keeps the HUD's title line, the run code box and the
  timer** (a video needs the code and the clock on every frame, the title
  names the tool) and **the title screen the code and the timer** (no
  title line there); between attempts and outside a run nothing, as before
  (leaving for the title screen ends the attempt, so in practice the title
  shows none of it); the cover hides
  everything. The rest hides: `DrawHud`'s column and placed values, and
  every `DrawScreen` piece but the timer's (`OverlayModule.ScreenPiece`:
  results, input overlay, practice labels, the paint crosshair). The F2
  window, notices, the LiveLink banner and the zone editor still draw.
  **The in-world modes' one form** (T-0783, mock `docs/mocks/T-0712-modes.html`;
  `Core/ModeHud`, `Core/KeyRow`, `Data/KeyRowLayout` + `Data/ModeKeyText`, tested):
  the zone editor, a replay and freecam draw only their title at the top
  centre on the tool title's line and the key row at the bottom (28 px at
  1080 p): ESC DONE then the mode's keys, each a dark cap (14 px, a thin
  light edge) naming the bound key and a white word with a 1 px black
  outline, evenly spaced, the row alone getting smaller on a screen too
  narrow for it (T-0923; at 11 px it wraps upward instead); no
  background blocks (notices and the run code keep theirs). While a mode
  is on the HUD column hides but its FOREST OVERLAY line (`OverlayModule.ModeOn`).
  KEY HINTS on Settings > GENERAL (`Core/KeyHints`, `[Modes] KeyHints*`, on by
  default; with the practice file) hides a mode's keys, ESC DONE and the
  replay bar's caps included. The hide key hides the modes' pieces too
  (the zone editor keeps its dot). Freecam: FREECAM, the fly keys, Esc
  leaves it. Paint is no mode: the crosshair is a dot in the paint colour
  while its key is held; PAINT FULL is a notice whose key opens Settings.
  **A replay restores the world it ran in** (T-0975; decisions.md *Replay
  world restore*): the WATCH click ends a timed practice run that is going
  (aborted as the abort key does, re-armed after; T-1285) once nothing else
  refuses, and if the start then fails to restore or Esc cancels it, that run
  stays aborted; the replay key still refuses while a run is going. While a
  WATCHed attempt of another spot plays, the timer panel shows that spot from
  your own attempts of it, your spot and run untouched (T-1284), its clock the watched run's time (T-2660); an online run of a spot that is not here, or is here in another version, shows the website's version it was made on (T-2662, `Data/OnlineRunFile.SpotOf`): its split names and times, your own times beside them only when yours are of that version; and it starts from that version's start state, fetched at WATCH (T-2663, `SavestateModule.LendStart`); an online run still being fetched as the overlay closes or a run begins is
  kept, not played (T-1361); after a Full
  load start your spot is shown again when you are put back. WATCH of a spot with a start state restores it first, as RESTART
  does, then the camera comes on; Esc before it is on cancels the WATCH (no
  pause menu; the runner is put back once the restore lands, T-1143; the
  HUD column hides from the click, as in the replay). While it plays, the world follows the ghost
  by switching the cave state from the run's recorded `cave-enter` /
  `cave-exit` events (not by the hidden player riding along, which does not
  trigger the cave doors), and an endgame entry loads the lab; the timer
  reads no events meanwhile. A cave the runner got into without its door (no
  event) is marked too, 2 s late and as "unnamed cave" (`Data/CaveSide`, T-2265).
  A run whose clock starts in a cave says so in its `began` line, which counts over the start state (T-2267,
  not yet seen in game). A replay switches at the event's time (the Take
  press; the game's own switch is ~2.5 s later). A paused replay lets the game's time run on until a cave's light
  has faded as far as the run's (6 s at most, `ReplayWorld.LightBehind`, T-2268, seen in game 2026-12-31), at x10 after the first 1.5 s (T-2874, seen in game 2027-01-01). When it ends the runner is
  put back where they stood at WATCH, and a spot that was armed is armed
  again (not after a load, a restart, a Go, practice off or run mode). The
  place goes back, and what the hands held and what was worn at WATCH (the
  rebreather, the warm suit; T-1135, T-1141), equipped from their own bag:
  their whole game from before WATCH is loaded back when it loaded a start
  (`PracticeRunModule.OwnGame`, T-2511: armour, clothes, weapon pieces, quick
  slots, world), and the game can't be saved nor the player hurt until it is
  (`Game/SaveHold`; `DeathModule.HoldUnharmedInLoad`, T-2513: also through every
  other savestate load and a spot's wait for the first move);
  the inventory is the runner's from WATCH again, item counts set back
  before the hands are filled (author, 2026-12-22, T-1350), and the carried
  logs (the game's own PutDown before the hands are filled, Lift after, one log
  at a time, then the weapon the logs had put away is remembered again;
  T-1351), the bag upgrades (the game's SetMaxAmountBonus, T-1354) and each
  item's own upgrade (sticky, burning, poison...: the views' properties as the
  game's load copies them, T-1770); until they
  are back a savestate capture is refused (T-1362);
  health, stamina, energy, food and water are the runner's from WATCH again
  (T-1181). A Go to any spot, a Go to, or a restart to a spot with no start
  state, during a replay (or its wait for a cave's walls) leaves them where it
  puts them, with that same bag, hands, logs and upgrades (T-1357); a restart
  to a spot with a start state loads that start's, and when that start fails
  to restore ("teleported only") their own bag comes back (I-0614). A Go is
  refused while a restore runs, a WATCH loading its start too (I-0615). The
  time of day,
  weather and wind are the run's while it plays, and what the run took, cut
  or chopped is gone, notched or fallen, doors, lifts, fires, traps, rafts and what broke
  move as recorded (what happened up to 0.25 s before the clock started, the pickup that
  started it, is there from 0.000: T-1369), in the picture alone; at the end
  the watcher's own world is back (T-1212, T-1210,
  T-1211, T-1213 to T-1215). The replay bar and its key row hide themselves while the run
  plays and come back on any replay key, the freed cursor and the end (`Data/ReplayBarTuck`,
  T-1601; decisions.md *The replay bar steps aside while the run plays*), so the bottom-left
  corner stays the game's lines'; the watcher's own lines go off screen for the whole replay
  (`Game/GameHudLines`, T-1130) and the runner's are drawn there while the bar is away (T-1603, T-1608), and there is no harm while watching, and
  no healing: damage is skipped and the breath held, as in noclip (T-1100, T-1181, T-1367). Before the run's
  first reading (one frame in) it shows that reading (T-1364). A recording with no
  spot, a spot with no start state and a run
  spot (its start loads the game's save; T-1099) play in the world as it is,
  but in the cave state the run began in: when that is not the runner's, or the run goes in or out of a cave (T-2297), the
  held runner goes to the run's first place in it, the caves follow the run
  and the runner is put back after (T-1302). In a cave the camera waits up to
  10 s for the cave's walls around the held runner (`AreaReport.CavePiecesNear`,
  the count steady for 0.5 s), after a restore too (T-1302).
  At the title screen there is no world (T-0974): WATCH of a spot with a start
  state loads the game through it, as a restart from the title does, and the
  camera comes on once in game; any of those three is refused there ("load a
  game first"). No place exists to put the runner back to, so the replay ends
  with them in the game at the spot's start, armed as RESTART leaves it.
  A replay (mock rp / ra / rc / rf / rn; `PracticeRunModule.ReplayBar`):
  keyboard first, no bar buttons - the timeline with the checkpoints and
  the actions as marks (repeats merged with a count, `Data/ReplayActions`),
  the clock with the last action, SPEED centred, SPLITS / INPUTS / ACTIONS
  (1 / 2 / 3, `Core/ReplayShow`) and the views (V) with their caps; the
  cursor locked (the free view looks) until RIGHT CLICK frees it for the
  bar (seek, the words, an action mark names itself, a split row in the
  timer jumps to its stretch's start, `IRunTimerListener.SeekWatch`). The timer drops its
  title and VS line (the comparison heads the name column, the
  column headings always on), ACTIONS lists the actions under their split
  (four at most); the input overlay lights the keys whose game action the
  run held and draws only those the run pressed.
  While a replay plays the game's own actions do nothing (`Game/ReplayButtons`,
  T-1102); Esc and the pause menu are left to the game. The game's time runs
  at the replay's speed and stands while it is paused, at its end or dragged,
  its sounds and the shine on pickups too (`Game/WorldPace`, T-1216, T-2808).
  Water, wind and birds are not recorded: the watcher's world makes them, round
  the replay's camera (`Game/SoundEar`, T-2815).
  Timing is untouched. While the HUD editor is open the HUD draws
  wherever the runner is (EDIT HUD opens from the title's menu too, and
  it edits what it shows). T-0779 (author, 2026-12-16, the closing review
  of the UI pass).
- **The title screen keeps one line: the key and the version** (T-0604, author
  2026-12-12; T-0709; the key since T-1018, author QA #43): `F2 TO OPEN OVERLAY -
  FOREST OVERLAY V0.24.n` (the bound `panel.main` key; left out when unbound) beside the game's own
  `BUILD ID: n` at the bottom right, three font sizes to its left. **The
  game's own menu draws it**: the line is a copy of the game's
  "BUILD ID:" label with the overlay's text (`Game/TitleBuildLabel`;
  game-notes *The title screen's build number*), so it looks exactly
  like the build number at every window size - an overlay label in the
  same font did not (thinner, sharper; author: "just make it
  identical"). The copy's side anchors are the caption's moved left
  (`Data/TitleLine.Beside`, tested), so the menu keeps it in place
  itself; `Core/TitleLineView` drives it from `Plugin.Update`. It goes
  with the menu: gone on the loading screen (the title's menu is
  destroyed as a load begins), made again on a return to the title -
  once per visit (`TitleLine: ... (title visit n)`), never twice. Hidden
  (the copy's GameObject off) while the overlay is switched off (F5) and
  in the HUD editor, where the HUD's own title line shows
  (`HudGate.TitleLine`). No build number found, or a label that is not
  as known (a game update): no line, one `TitleLine:` warning.
