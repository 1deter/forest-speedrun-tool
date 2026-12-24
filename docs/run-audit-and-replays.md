# Run audit log and replays (ideas, 2026-10-03)

The author's ideas from the session that built banned-move detection
(v0.24.227-229). Parts are built since - each section's *Built*
paragraph says what; the rest sit after the open tasks
(`scripts/tasks.py`) unless the author moves them up.
Each idea comes with what the plugin already records, so the first
session on it starts from facts.

## 1. An audit log of the run ("what happened during the run")

**Idea (author):** smarter run detection and reports - detect in-game
interactions and keep an audit log of everything that happened in a run.

**What exists today:**
- The attempt log (`Data/AttemptChain`, hash-chained, uploaded) has `step`
  (IGT + position), `split`, `flag` and `move` lines. Moves are leads for
  the verifier, never flags.
- Events the plugin already sees: the endgame cutscenes (`Game/GameEvents`),
  cave enter / exit per cave, clothing, passengers, plane meal start,
  first input, rope grab / leave (`Game/WorldEvents`), carried items as
  changes (`Game/ItemCounter`, the run's `ItemChange` track), deaths and
  Reload save on death (`Game/DeathHooks`), rides (zipline, sled, glider,
  cliff climb - `Game/RideModes`), the pause menu (`Game/MenuClose`),
  bomb boosts / huge speed / cave force loads (`Game/MoveWatch`).
- The site's attempt page already lists moves with a time, a place and
  the category's banned move they may be.

**What a full audit log would add** (each an `event` line beside `move`,
same shape: real ms, IGT, kind, place, plain-words detail):
- Building: a blueprint placed (kind, place, turn), finished, destroyed
  (`Game/BlueprintKeeper` already reads blueprints).
- Crafting and inventory: combines, item pickups / drops / uses (the item
  track has the counts; the *why* - picked up, crafted, eaten - needs the
  game's own calls).
- Fights: damage taken (from what), cannibals / mutants killed, the
  player knocked down.
- World: doors and keycards (`keycard-door` exists), saves at a shelter,
  sleeping, the time of day jumping, the console / cheats (the report
  already re-reads `Cheats` each second).
- Movement: falls with their landing speed (the fall-damage detector,
  *Next*), climbs, swims, each cave entered and how.

**Built (2026-10-04, not yet released or checked in game):** run mode
attempts write `event|ms|timer|kind|x|y|z|text` lines (`Data/AttemptChain`,
folded; old logs without them still read). Kinds, labels, groups, the
item merge, bursts and the rundown: `Data/RunAudit` (tested, linked by
the site). Plugin: `Modules/RunModeModule.Audit` takes GameEvents /
WorldEvents (cutscenes, keycard doors, caves, clothing, passengers, the
first input, ropes), ItemCounter (merged: a line after 2 s quiet, at most
every 10 s), DeathHooks (`Deaths` counter) and Reload save on death, and
`Game/AuditWatch` - one postfix on the game's own event bus
`EventRegistry.Publish` (built, crafted, used / eaten, enemy / animal
kills, hits taken, trees, bombs, sleep, story, endgame area, settings
changed), `HudGui.TogglePauseMenu(bool)`, and the rides' enter / exit
methods (then `RideModes.Current()` for 3 s). At most 3,000 lines; one
`audit-full` line counts the rest. Runs tab: the last attempt's rundown +
its last 10 lines. Site: *What happened in the run* on the attempt page
(rundown, then the timeline with filter chips per group). Not done:
blueprints *placed* (only finished ones, via the bus), damage amounts,
falls, climbs / swims.

**The report lists everything but tree cuts (T-0244, author 2026-10-09,
run a-943153246891dcf2):** the rundown counts the moves the game saw on
one line after the deaths ("Moves the game saw: Bomb boost (2)", the Runs
tab too), and the site's timeline puts the `move` lines beside the events
by their time (group / chip "Moves the game saw"; a log with no events,
from before the audit log, keeps its moves in their own section only).
Tree cuts are a bomb boost's aftermath and noise for a verifier: the
plugin still writes their `event` lines and the replays still show their
markers (`Data/ReplayMarks`), but `RunAudit.InReport` leaves them out of
the rundown, the timeline and the Runs tab's last lines. Old uploaded
logs get the same view (the site works it out from the log on a view).

**Where it would show:** a timeline on the attempt page, each entry with
its time on the video (real ms from the start - the run code already
ties the video to the log), filterable by kind; the Runs tab shows the
last attempt's. A verifier jumps from a line to the moment in the video.

**Cost / risk:** every event is a postfix that writes a line - cheap.
Log size: a long run might have a few thousand lines (fine; the server
has room, docs/run-mode.md). Detection rules stay leads, never verdicts.

## 2. Replays that show what happened

**Idea (author):** improve replays in game and on the website - show
interactions, buildings as schematics where they were placed, first-person
replays that play the real first-person animations from the runner's
point of view, and a way to see the trajectory of tech (bomb boosts,
ziplines) - "maybe something similar to the CS grenade camera".

**What exists today:** a run records position at 30 Hz, about 60 player
stats at 5 Hz, the item changes and (2026-10-04) its interactions and
buildings (`Data/RunRecorder`, below). Ghosts and run
lines in game; on the site, the 2D / 3D map with lines, ghosts, a scrub
bar and the *State* panel. Since the replay camera (below) the look
direction is recorded too (`l|` lines), and since T-0387 the player's
animator (`anim` / `ak` / `af` / `ay` / `ah` lines, below).

**What each part needs:**
- **Interactions and buildings on the replay:** the audit log's events
  (part 1) drawn at their time and place: icons on the line, a blueprint
  as a ghost outline (in game: the game's own blueprint ghost model; on
  the site: the building's model from the world export, see-through).
- **First-person replay true to the runner's view** (T-0387, built): the
  look (`l|`, 30 Hz) and the player's animator as **changes only**: each
  layer read every frame and keyed (`ak|`) when its state or crossfade
  changes or when the playback's own advance (normalized time, crossfade
  progress, weight by their rates) would drift more than 0.02; the 35
  blend-tree floats (`af|`) and the body's yaw (`ay|`) read with the
  position (30 Hz) and keyed when their extrapolation drifts (0.003 /
  0.5 deg); the held items (`ah|`) from the live equipment slots, and what
  their parts do (`hp|` / `hs|`, T-1183, `Data/HeldFxTrack`): the lighter's
  flame, the flashlight, fire on a weapon, a lit molotov or flare, logs on the
  shoulder, as switches when they change; and how the runner looked (`la|` to `ls|`,
  T-1184, `Data/BodyLookTrack`): the body's visible meshes (not the book in the hand) and materials by
  name, wounds and skin colour, when they change; what is stuck on the held weapons
  (`hc|` / `hu|`, T-1189, `Data/HeldUpgradeTrack`): each piece's kind and place as it
  comes on; what a held thing shows (`ha|` / `hm|` / `hv|`, T-1218,
  `Data/HeldViewTrack`): its own animation, the map's drawn squares, the
  camcorder's film; and the effects on their screen
  (`sx|`, T-1185, `Data/ScreenFxTrack`): blood, frost, grey, under water, a dive's lamp,
  the camera's lean and shake, and its field of view (T-1344), when they change; and how far
  the drawn body trailed the position (`bl|`, T-1626, `Data/BodyLagTrack`). About
  48-64 KB a minute (a run file is ~250-320 KB a minute without it); 3-19 KB packed
  (decisions.md *The runner in an official run*). Recorded by the run file since T-1079.
  Chosen over 30 Hz and 10 Hz samples after measuring all three against
  the live arms: tasks/notes/T-0387.md. Playback in game: a copy of the
  player's body (`Game/ArmsReplica`) posed per frame with a crossfade
  replayed as one, the camera at its head with the recorded look. On the
  site: the recorded view over the 3D world (no arms at first; T-0281).
- **Trajectory view:** for a bomb boost, the path after the unpause with
  marks (blast, pause, unpause, peak speed, landing), the predicted arc
  from the velocity (gravity, drag 0 - game-notes) beside the real one,
  and a "grenade camera" that follows the player along it in slow motion.
  For ziplines: the rope's two ends (from the placed blueprint), the ride
  along it, and before placing, an aim helper showing where the rope
  would go (Next up 6, "placing ziplines precisely"). Works in game
  (`Game/DebugDraw` lines) and on the site (3D lines coloured by speed).

**Built (2026-10-04, not yet released or checked in game):**
interactions and buildings on the in-game replay (*Order* item 3, in
game). Every timed run - practice or run mode - records two more tracks
in its `.run` (`Data/AttemptFormat`; older readers and the site skip
unknown lines, old runs parse with empty tracks; tested in
`ReplayMarksTests`):
- `e|t|kind|x|y|z|detail` - what the runner did, in the run audit's kinds
  (`Data/RunAudit`, so labels and groups match the attempt log). Sources
  (`Game/EventMarker`, in the run file since T-1690): `Ctx.Events`' general names
  (caves, clothing, passengers, ropes, keycard doors, the endgame, and the
  bus events from `Game/AuditWatch` - built, crafted, used, kills, hits,
  trees, bombs, sleep, story, endgame area - and rides; the mapping is
  `Data/EventMarks.KindFor`), the pause menu (`AuditWatch.PauseOpen` /
  `PauseToggles`, every run) and deaths (`DeathHooks.Deaths`). At most
  2,000 a run, deaths and pauses beyond that too.
- `b|t|state|kind|x|y|z|rx|ry|rz|cx|cy|cz|sx|sy|sz` - a blueprint placed
  or a structure finished: place, rotation, and its box in its own frame
  from the blueprint's meshes (`Game/BuildWatch`, in the run file since T-2328, read-only prefixes on
  `Create.ClearReferences` and `Craft_Structure.Build`; game-notes *A
  blueprint placed / a structure finished*), else a default box per kind
  (`BuildingBox.DefaultSize`). What is made of logs (`bp|`) has the box round them instead
  (T-2327), once they are read. At most 500 a run. One `Replay:` log line
  per structure, a second one with that box.
- `bp|mesh|x,y,z,rx,ry,rz[,s | ,sx,sy,sz]|...` after a `b|` line - the logs
  of a wall, floor, roof, fence, stairs, dock or foundation, in the
  building's own frame, by the name of the game's mesh (`Data/BuildingPieces`,
  `Game/BuildingPieceReader`, T-0972; read some a frame, from the frame after they are laid): about 30 bytes a log, at most 300 a
  building and 6,000 a run. A placed wall is one `b|` line per piece the
  game splits it into (before T-0972: one default box at the cursor, which
  a replay now drops when a piece near it is finished).

Playback: the comparison run's (the ghost's) buildings from their time on
as the game's own models (`Game/ReplayBuildings`, T-0980; decisions.md *A
replay's buildings*), one for a blueprint and what it became at the same
place (the nearest of its kind within 1.5 m). A kind without a model is a wireframe box, pale
blue as a blueprint, orange when finished (`Game/ReplayDraw`, GL lines,
main view only); a marker (a post with a diamond, coloured by the
audit group) at each interaction along its line - behind the ghost in full
colour, ahead of it faded; labels ("Crafted: Bomb") over the 6 markers
nearest the camera within 25 m (picked 5 times a second, cached text,
drawn on Repaint). With no run going it shows the run's end state. Runs
tab: *Replay shows: buildings / interaction markers* (config
`[Runs] ReplayBuildings` / `ReplayMarkers`, on) and a line saying how many
the comparison run has. Site: `/api/runs/<id>` carries `events` and
`buildings`; the State panel lists the last 5 things done up to the scrub
time.

**Built (2026-10-04, branch `ghost-camera`, not yet released or checked
in game): a ghost with a body and the replay camera** (*Order* items 1,
4's follow camera and 5's camera view, in game):
- **Look track.** Every timed run records `l|t|yaw|pitch|eye` with each
  position sample (30 Hz): the view camera's world yaw / pitch (Unity's
  angles, pitch + = down) and its height above the recorded position
  (`PracticeRunModule.ReadLook`; skipped while freecam / the replay
  camera flies the view). `Data/AttemptFormat` (F2 numbers); older
  readers and the site skip the lines, old runs parse with no looks.
- **Ghost look** (Views > REPLAY, `[Runs] GhostLook` = Figure | Marker, Figure
  by default): since T-0979 the player's own model
  (`PracticeRunModule.Figure`, `Game/ArmsReplica` + `Game/FigureLook`;
  decisions.md *The ghost's figure*). Before it, and still when no copy of
  the player can be made: `Data/GhostFigure` - a capsule body (rings, sides, rounded
  ends), a head, an arrow out of the chest along the facing and a gaze
  line along the look; 164 GL line vertices built in Tick into
  `RunLineBehaviour.FigureVerts`. Height = 2.35 + the recorded eye + 0.33
  (a crouch is shorter), else 4.7; feet 2.35 under the recorded position
  (the body's middle). Older runs face where they moved
  (`ReplayCamera.HeadingAt`, over +-0.25 s).
- **Replay camera** (Runs tab *Watch the comparison run*, hotkey
  `run.replayCamera` unbound; Experimental, practice - marks "replay
  camera", run mode feature `replaycam`, locked by default): plays the
  comparison run on its own clock (`Data/ReplayClock`: pause, seek, a
  frame step, 0.1x - 2x, a scrub slider in the tab) and flies the game's
  own camera through a second `FreeCamBehaviour` (gotchas 56 / 58: nothing
  copied or switched off; `FreeCamBehaviour.InUse` refuses a second flyer,
  so freecam and the replay camera exclude each other). Views
  (T-1180, T-1188, two since 2026-12-22, PLAYER and FREE CAM: decisions.md *The replay's views*;
  `Data/ReplayCamera`, `Data/OrbitView`, tested): **first person** (the default: the
  recorded eye and look, not smoothed; no look track = the heading, level),
  **third person** (the wheel out from first person, back in past its closest; centred on the ghost's chest; opens 2 m behind; the mouse
  turns it, the wheel zooms 2 to 60 m, nothing else does; no wall test) and
  **free** (flown on FLY's keys). The player is held (HoldsPlayer) and no
  triggers are read while it is on, so no run arms or starts. Keys with
  the window closed: Space, Left / Right (Shift 5 s), `,` / `.`, Up /
  Down, 1 2 3 / V, Esc; Space at the end plays it again, and the restart
  keys do nothing (`HotkeyMap.HoldRestarts`). Ends on Esc, its key, F9 off, run mode, a run
  starting, or a load tearing the camera down. Log lines `Replay camera:
  on / view / off`; HUD `Replay`.
- **Bridge check:** a segment with a finished run (practice mode on, Go
  to it), then `call BepInEx_Manager OverlayPlugin._host._modules[practicerun].ToggleReplayCamera`,
  `wait 2`, `shot replay-fp`; `set ..._modules[practicerun]._camView ThirdPerson`,
  `wait 1`, `shot replay-tp`; `set ..._clock.Paused true` + `set ..._clock.T <s>` to
  pick the moment; `call ..._modules[practicerun].ToggleReplayCamera` ends it
  (check `_camOn` false and the view back on the player). A run recorded
  on this version first, for the look track (`l|` lines in
  `runs/<id>/*.run`).

**Built (2026-10-04, site, not yet deployed or seen with a real run):
buildings and markers on the site's maps.** The spot page's 2D / 3D maps
draw the focused run's structures (footprints / wireframe boxes, a
blueprint pale until finished, a finished one orange) and interactions
(diamonds in the audit group's colour along the line, faded ahead of the
scrub time; hover / tap for the label, a tap moves the clock there), with
*Buildings* / *Markers* switches kept per browser. `/api/runs/<id>` gained
each event's group and each building's box centre, tilt and blueprint end
- docs/website.md *Buildings and interaction markers on the maps*.

**Next steps (not built):** the look track on the site (a first-person
view over the 3D world; `/api/runs/<id>` does not carry it yet); the
arms / animations in first person (needs the animator in the recording,
*Order* 5); the trajectory view's other variants (the predicted arc beside
the real one, marks for blast / pause / unpause / peak / landing, a slow-
motion follow of a boost, a zipline aim helper - *Order* 4); blueprints
destroyed / cancelled after placing (the box stays until the end); the
walls' chain placement checked live.

**Built (2026-12-22, T-1074; on by default, T-1176, decisions.md):
everyone but the player in the recording.** With `[Runs] RecordActors`
on, a timed run also keeps the cannibals and babies within 60 m of the
runner (the 16 nearest; out at 75 m) and the endgame boss as tracks of
changes - position with velocity (12 cm), yaw, every animator layer and
float, as the player's arms but at looser tolerances (T-1171) - plus health, the animator's speed, the
look (each shown renderer by name with its material and tint, read
again 5 times a second and each change kept), `dead` and `gone`, and one `w|` line per
cave panel that broke with who stood within 4 m of it (`Data/ActorTrack`,
`Game/ActorReader`, `Game/BreakWatch`, `Modules/RunTimerModule.Actors`,
in the run file so official runs carry it). For the whole run: the cap (3,000,000
keys, about five hours of six fighting cannibals, T-1233) only guards the memory. Older readers and the site skip the `x*`
and `w` lines. WATCH plays them back (T-1075, built 2026-12-22, not yet
seen in game): copies without AI (`Game/ActorReplica`, `Game/ActorCast`),
the live enemies hidden and frozen for a replay that has recorded enemies
and switched back on after it (`Game/ReplayEnemies`, T-1152), panel
breaks made with the game's own call and put back
(`Modules/PracticeRunModule.Actors`, `Game/PanelKeeper`). Animals near the runner are recorded and shown too (T-1151: the nine
`<kind>Go` animals, 8 slots, 40 m, their own share of the keys); worms,
fish and birds are not. The flag is on by default (T-1176), after the PC measured the frame cost and
the file's growth. The plan, the limits and the PC's steps: decisions.md
*Replays: enemies, animals, the boss and breakables*.

**Bombs and explosions** (T-1190, built 2026-12-22, not yet seen in game):
each lit bomb's way as few keys and each blast, in `o*` lines
(`Data/PropTrack`, `Game/PropWatch` and `ThrowWatch`, run file); WATCH shows copies that can
hurt nobody, on the replay's clock (`Game/PropReplica`, `Game/PropStage`).
**Sounds** (T-1196, built 2026-12-22, not yet heard in game): every sound the
game starts near the runner, in `y*` lines (`Data/SoundTrack`,
`Game/SoundWatch`); WATCH plays the same events (`Game/SoundStage`).
**Dead bodies** (T-1191, built 2026-12-22, not yet seen in game): bone by
bone with their look, in `c*` lines (`Data/BodyTrack`, `Game/BodyWatch`),
shown by `Game/BodyStage`.
**Key prompts** (T-1192, built 2026-12-22, not yet seen in game): action,
place, time and hold bar, in `q*` lines (`Data/PromptTrack`,
`Game/PromptWatch`), shown in FIRST PERSON by `Game/PromptStage`.
**Book and inventory** (T-1193, T-1194, built 2026-12-22, not yet seen in
game): `m` lines (`Data/MenuTrack`, `Game/MenuWatch`); the open book is shown
by `Game/BookStage`, the inventory by nothing yet.
What replays still miss: `replay-coverage.md`.

**Decided (author, 2026-10-03):**
1. The audit log is for verifiers and runners alike; its point is a
   **rundown** - a short summary of a run's interactions a verifier can
   skim (counts and highlights per kind, e.g. "3 blueprints placed, 41
   items picked up, 2 deaths, 1 cave force load"), with the full timeline
   behind it. Not a must-have; worth it as a summary.
2. All interaction kinds matter equally.
3. First-person replay: **in game first**, the website as a later extra;
   the camera view first, the arms later if they are a lot of work.
4. Trajectory view: build every variant (follow camera, scrubbable arc,
   prediction before the move) and let runners say which ones help.
5. **Run mode attempts only** - no audit log for practice runs (the
   author saw no reason; neither did Claude: practice already has run
   lines, splits and the item track, and the `Move seen:` log lines stay
   in LogOutput.log for testing the detectors).

## Order, if picked up

1. Look direction in the recording (cheap, needed by everything else) -
   built (the `l|` track, 2026-10-04).
2. Audit `event` lines for what is already seen (run mode attempts) + the
   attempt page's rundown (summary first) and timeline.
3. Buildings and interactions on the in-game and site replays.
4. Trajectory view (bomb boost first, then ziplines).
5. First-person replay with animations.
