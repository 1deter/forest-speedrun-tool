# Savestates - how they work

The detail behind docs/areas/plugin-concepts.md *Savestates* (moved out 2026-09-26). IL and game internals are in game-notes *Saving and loading*.

- **Savestates** (no tab: Practice start states + the bridge; practice-only; game-notes *Saving and
  loading* has the IL). The game's own level serialization
  (`LevelSerializer.SerializeLevel`) written to
  `config/ForestOverlay/savestates/*.fosave` — never a save slot or Steam
  Cloud. Capture mirrors the game's save routine. Two restores:
  - **Quick load** = in place (~0.15 s on a fresh heap, no load): `LoadNow`, plus what
    `LoadNow` does not do for a full-level save — delete objects not in the
    save (walls built since; **never weapon-upgrade receivers**, v0.22.7),
    clear their build-mission HUD line, stash held items — and
    `Game/PickupKeeper` puts taken world pickups back. Afterwards the
    **cave state is sent outright from the file's `cave` flag**
    (`PlayerTeleport.ForceCaveState`): the serializer restores the flag without
    its effects; since v0.24.123 it also switches the cave mouths' black
    walls as walking in / out does. A surface state closes the ground before
    the load too (`GroundForLoad`, T-2855): loaded in a cave, or a replay's, the
    player stood over open terrain for some frames, fell 0.2 to 0.3 s each time
    and, seen over a replay only, was at times left in the ground. Cave panels broken since come back
    from one intact copy each (`Game/PanelKeeper`, v0.24.123: a swing
    ran `CutDown` twice and the second, piece-less copy was rebuilt).
    The buildings' lists of points are cut back to their saved length
    (`Game/PointLists`, T-2648): a defensive gate's came back doubled.
    A thing on a weapon rack, a rock thrower's holder or a food or armour rack
    is there once and as captured (`Game/RackCopies`, T-2802, seen in game 2026-12-30).
    A lake the player is taken out of gets its own bounds back, else it may
    not be drawn (`Game/LakeBounds`, T-2649).
    Restart closes the game's pause menu / inventory first
    (`Game/MenuClose`, v0.24.123: their timeScale 0 stalled the restore). Spears and limbs left since the capture are removed;
    trees chopped since regrow, one that gets no model is asked for again
    (`Game/TreeViews`, T-2647), what stands or falls of one felled at capture
    goes and its stump stays one (T-2801) (a tree half-chopped at capture is left
    so, or chopped again as captured: `chopped` header, T-0067), bushes /
    saplings cut since come back,
    and their new logs / sticks go (`Game/NatureKeeper`, v0.24.61-62); boss
    Megan is put back seated when she was at capture (`megan` header,
    `Game/MeganKeeper`, v0.24.35-37; game-notes *Megan after a Quick
    load*); the endgame elevators and active area as at capture
    (`ElevatorKeeper`, `AreaKeeper`, v0.24.40-41; a ride under way is
    stopped first, v0.24.64). A capture outside the endgame restored with
    the endgame flag set leaves it the game's way (`ExitEndgame`,
    `CapturedAreas.ShouldLeaveEndgame`, T-0075): the flag is not in the
    save, and with it set the caves' props scenes stay unloaded (a Cave 6
    spot restarted from the lab had no body piles, ropes or planks).
  - **Full load** = with a scene load (~5-15 s): `LoadSavedLevel` — the
    second half of the game's own load. Afterwards (v0.24.25-0.24.28): the
    player is held at the captured spot until every scene loaded at
    capture is back, the endgame area is force-loaded if the capture had
    it (`endgame_streaming` loaded or loading, or `endgame_animPrefabs`
    with `endgame yes` - the vault door's load caught mid-way; a lone
    `endgame_animPrefabs` outlives a tp out of the lab and does not
    count, nor is it waited for - `Data/CapturedAreas`, 2026-10-04; a
    Quick load loads it first by the same rule), placed pickups taken before the capture are removed, the captured
    cannibal families are rebuilt, the held items are equipped again
    for the animator (v0.24.43), bushes / saplings cut at capture are cut
    again (`cutbushes`, v0.24.65-66) and a cut sapling drops its two sticks
    again (T-0067), trees half-chopped at capture are chopped again once
    their view is up.
  Both: a sun still out of step with the restored time is snapped
  (`Game/SunSync`, v0.24.67). A cutscene capture is fast-forwarded (25x) with the held weapon's
  memory put back (`heldbefore`) and its sounds kept in step
  (`Game/CutsceneAudio`, v0.24.36).
  **From another save** (sharing): every game gives its objects its own
  `UniqueIdentifier` ids, so an in-place restore first **adopts** the saved
  ids — every live identifier the save lacks takes the id of the saved
  object with the same name, prefab class and parent id, shallowest first,
  unique matches only; identical siblings pair in order
  (`SavestateBridge.AdoptPlayer`; unmatched ones are named as `other
  misses:`). **Across Creative and survival** (the mode is not in the
  save) the restore is a Full load that switches the game to the
  capture's mode first (v0.24.211, author 2026-10-02; refused before, and
  the `AllowCrossModeRestore` testing switch is gone). Captures since
  v0.24.211 also write `basedifficulty`; a Creative file loads Peaceful
  underneath, as the game does (2026-10-05). Another difficulty is a
  Full load too (*Category start states* below). Confirmed over the bridge:
  Normal -> Creative (GodMode / InfiniteEnergy / NoSurvival on) and back
  (all off).
  The file header lists the world pickups at capture and whether streaming
  was unloaded; `Data/SavestateFile` is pure and tested. The view at
  capture (`look = <yaw> <pitch>`, T-0571, 2026-12-09) is pointed back by
  every restore (`PutLookBack`; a Quick load in place left it as it was -
  game-notes *Camera / look angles*); files without the line leave the
  view alone, and a restart to a spot's start still turns to its spawn look. Sticks / rocks
  around pooled trees are given back as captured (`greebles` header,
  `Game/GreebleKeeper`, v0.24.70; game-notes *Greebles*). The small zones
  of the two streamed scenes that no save holds (the snow camp's meds and
  coins, a flare case, lake plants) are read right before the capture
  unloads them and given back as they come in, after the capture too
  (`campzones` header, `Game/StreamedZones`, T-2856; a file without the line
  brings them back whole, as before). Breakable
  cave stalagmites are put back as captured (`broken` header,
  `Game/BreakableKeeper`, T-0273; game-notes *Breakable stalagmites*):
  broken since -> whole, broken at capture -> broken again (in place and
  after a Full load), a later break's debris removed. A scene's crates (the
  same script, not in the save) broken since come back from a copy each, as
  the panels do (`Game/CrateKeeper`, T-2631; not yet seen in game), in the
  same loaded world; a Full load should have them whole. The scenes' heads on
  stakes (`CutEffigy`) go the same way, and the loot a break let go is laid by
  for a capture made after it (T-2173; not yet seen in game). **Enemies**:
  capture writes `families` / `enemies`; after a Quick load on the
  surface and after a Full load, `EnemyKeeper.Rebuild` runs the game's
  `startSetupFamilies`, builds each captured family and places every
  member by kind with its health (sleepers back asleep, and since T-1254
  lying as they lay: a `sleepers` line holds where each layer of their
  Animator was, which of the two sleeping poses, which way the body faced;
  `Game/SleepersDown`, seen in game 2027-01-01 on the
  surface; an awake one faces as it did since T-2278: only the `_BASE` object
  turns, a `turns` line holds it, `Game/BodyTurns` keeps it (and `Game/SleepersKept` the sleepers asleep, T-2279) for the first 1.2 s or until a wait stands,
  seen in game 2027-01-01; for the first second `Game/PlacesHeld` keeps each on its
  place against the spawn's own routine, T-2280, seen in game 2027-01-01, and until a wait
  stands, T-2281; a sleeper is kept turned as captured for as long as something turns it (20 s at most),
  `Game/SleepersTurned`, seen in game 2027-01-01); a cave capture's
  cave families are kept and moved back (`RestoreCave`); in one of the ceiling only
  a cannibal captured over 1 m above the ground counts as hanging and is not turned
  (`KeptPlace.Hung`, T-2281), and a family's dead are added to its spawner's number again
  (`FamilyRecord.MoreThan`, seen in game 2027-01-01); a spawner the game destroyed with its last member is made
  again (`BuildCaveSpawner`, T-2284; without the number the game keeps its amounts under, `_dataKey`, or its `Start` writes the copied one's over them: a game saved afterwards still counts the family as dead). Open: does
  `updateSpawns` top up a random family; weapons are whatever the spawn
  gives (game-notes *Cannibal kinds and families*). **From the title
  screen** a restore is a Full load through the menu's own load
  (`Game/TitleLoad`, v0.24.212; game-notes *Saving and loading*); a Quick
  load there is still refused (v0.24.73).
  The nature guide's ticks are set back as the save lists them
  (`Game/NatureGuideKeeper`, v0.24.187) and the book's to-do list is set
  up again (`Game/TodoListKeeper`, v0.24.188) - both only prepare
  themselves once (game-notes *Survival book*). A capture with the book
  open takes the held items from what the book put away (v0.24.188).
  With *Logs in the inventory* on, the `logs` header keeps the stored
  count and it is set back when the restore ends (`LogStore.Apply`,
  v0.24.135; the game's own `_logs` round trip was unreliable once).
  **Rides** (v0.24.201-202, `Game/RideTools`, `ride` header =
  `Data/RideState`): a capture on a zipline, log sled, hang glider (held
  or flying) or cliff climb notes it (read before the capture's frames);
  a Quick load (after the hands are back - the climbing axe) and a Full
  load (after the hold) put the player back with the game's own entry
  calls: on the line at the captured spot and speed, pushing the sled at
  its captured place, gliding at the captured velocity (the save's
  dropped glider picked up), on the cliff. **A raft's oar and a chair** (T-2889) hold the player too, at the oar as a child of the raft: both are left the
  game's way first (`RideTools.LeaveSeat`: `offRaft`, `UpFromBench`), before a Go as well; so are the crane and the rock thrower's seat (T-2890: `ForceCraneReset`, `exitThrower`).
  The chair they were taken out of is told it is free. A state captured at the oar saves the
  player under the raft: they are taken off it after the load (`FreeFromRaft`, by the code). Before a Quick load a ride in
  flight is ended and a held glider dropped (one not in the save is then
  deleted by the restore). Ropes (cave ropes, fishing stands, the built
  Climbing Rope): `Game/RopeTools` (`rope`) - since T-0065 entered from
  the bottom, the rope picked by path and nearest the captured spot (built
  ropes share one path), the captured height set again once the climb
  idles (`... : on the rope at y 35.0.`); before, the top entry put the
  player near the top, or stuck in the ground low on a rope. The wall
  climb (`PlayerClimbWallAction`) has no trigger in the game. Rafts and
  sleds nobody holds are put back where they stood (`Game/DriftKeeper`,
  `rafts` header = `Data/DriftState`; T-1214, seen in game 2027-01-02); a
  *Keep loaded* restart leaves them (author: "Player + endgame movers"). A
  player who was rowing at capture stands on the raft, not at the oar.
  **Blueprints and menus** (v0.24.203, `Game/BlueprintKeeper`,
  `blueprints` header = `Data/BlueprintState`): the capture lists every
  placed blueprint's ingredient counts; a Quick load deletes a blueprint
  whose counts changed since (its HUD share cancelled) so LoadNow builds
  it from the save, then recounts the build HUD tally from the live
  blueprints. An untouched one stands through the load, marked as set up
  right before it, or the game would set it up a second time (T-2895;
  game-notes *A blueprint across a Quick load*). Capture and every restore close the game's inventory /
  pause menu first (`MenuClose`): the crafting cog is not in the save,
  and both run over game time.
  **Weather** (`Game/WeatherKeeper`, `weather` header =
  `Data/WeatherState`; 2026-10-04, unreleased): the game's save has no
  weather (only `LastRainTime`), so a Quick load kept the live rain /
  clouds / fog (maks's fog after a Quick load) and a Full load came back
  clear. The capture writes the weather's state and rain type, the rain
  rolls, every cloud value (current, target), the cloud materials as
  drawn and `TheForestAtmosphere`'s fog distance (`FogCurrent`,
  `Visibility`); a Quick load (with the other keepers) and a Full load
  (after the hold) put them back - the rain objects through the game's
  `AllOff()` / `TurnOn(type)`. Older files have no line and leave the
  weather as it is. Log: `weather: Raining (Heavy), overcast 1, fog 300 m
  put back (was Idle, overcast 0, fog 1294 m)` in the restore line (Quick)
  or `Savestate after the load: weather: ...` (Full). Not kept: a
  rainbow, a lightning flash, when the next roll comes (random anyway).
  **The frames after a Quick load** (T-0148, 2026-10-07, unreleased): every
  spot restart was followed by two `Load timing: hitch` lines (the author:
  ~380 + ~255 ms). The first is the restore's continuation (all the keepers
  in one frame): six scene walks (`FindObjectOfType` / `FindObjectsOfType`,
  20-37 ms each) - now kept between restores in `Game/SceneCache` (rules in
  `Data/LookupCache`, tested: until a scene loads / unloads or a kept
  object dies or goes inactive; nothing found is never kept). Single
  objects and the trees only; the elevators are still searched every
  restore (~24 ms - they could appear without a scene event; a teleport's
  "stop a ride under way" walks only the elevators that started one since
  T-0184, `Game/ElevatorRides`). The second
  is the plane wreck the Quick load re-creates running the game's crash
  clearing again (~165-195 ms): when a wreck already stands at that spot
  (`Data/WreckSites`, tested) its plant / LOD removal still runs as the
  game's does (~25 ms) and only the grass cut is skipped - it only ever
  writes 0, already there (`Game/WreckClearing`, `Plane wreck:` line).
  The restore line ends
  `after the load: N ms, S scene search(es), K kept`. Left: LoadNow's own
  frames (150 + 170 ms on the Labskip spot) - the game's deserializer
  (game-notes *The frames of an in-place restore*).
  **A Quick load's garbage** (T-0202, 2026-10-10, unreleased): a restart
  loop made ~36 MB of garbage a restore, a quarter of it the plugin's
  (game-notes *Performance*). The last state file read is kept parsed
  (by path, size and write time; each restore gets its own `Copy()`), the
  last level data read for its ids is kept (by content: the decompressed
  bytes, the id set, the saved objects) and handed to `LoadNow` as bytes,
  and the cave panels are matched by a number (`Data/PositionKey`), not
  490 strings: **27.8 MB a restore (19.1 on the main thread), from 35.9
  (27.2)**; the named savestate 28.9 (19.7) from 37.8 (28.6). Still one
  collection a restore - the game's loader forces it (left as it is:
  skipping it moves it into play; T-0202's question). An old wreck's
  root-level nav cutter now goes with the wreck (`plane: 1 old wreck(s)
  removed with 1 nav cutter(s)`; 12 had piled up after 12 restores; the
  navmesh is the same). With the allocation tracker counting (Debug
  views), the restore line ends `garbage (main thread) 8.6 MB: LoadNow
  7.6, ..., GC x1` and the line a few seconds later says the total since
  that restore started (`Game/RestoreGarbage`).
  **A Quick load during the game's own death** (T-0248, 2026-10-09,
  unreleased; runner maks): the death ran on through the restore - the
  capture went ahead, a real death's `GameOver` still loaded the title,
  a restart while hanging in the cave left the player at the spot upside
  down with the rope on the hips - and `DeadTimes` (not in the save) kept
  counting, so the death after a capture was a real one. Every Quick load
  now sets `DeadTimes` 0 / `doneDragScene` false as a load does, and one
  that finds the death in progress (`Data/DeathProgress`, tested: `Dead`,
  hanging, the drag-away's cannibals, the death view, a pending
  `BlackScreen` / `KillPlayer` / `KillMeFast` (a drowning or a shark's
  kill, T-1606) / `GameOver`, a dead cam - each set only by
  the death chain in single player) ends it before anything else
  (`Game/DeathSequence`, game-notes *The death chain and a restore in
  place*): PlayerStats' coroutines and the chain's Invokes stopped, the
  cutscene clones and the rope destroyed, controls, look, body physics,
  animator, cameras (only what the chain changed) and HUD as the game's
  wake-ups leave them (every hide of the HUD taken back: a drowning hides it
  once per hit), health 100 if it was at 0, and no new death starts until the
  restore is through (T-1606). If anything still shows the death after that, or
  a step throws, the restore is a Full load instead (author: only then).
  Go ends it the same way before it moves the player. Proved step by step over
  the bridge (the fall, the drag-away, the hanging, the dead cam) and
  diffed against a Full load of the spot: left over only `CamRotator`'s
  range (the game's own reset 135 vs a fresh player's 145) and what is
  not the death's (body temperature - T-0269, cave flags). Log:
  `Savestate restore <what>: ended the game's death (hanging in the cave;
  removed 1 cutscene object(s)).`, the fallback's warning `... - a Full
  load instead.`, and `death count 2 -> 0 (as a load)` in the done line.
  **A stagger** (T-1063, 2026-12-22, unreleased): a hard landing, a
  knockback, a hit and the view shake live on the player object, which a
  Quick load keeps; `Game/StaggerReset` ends them before the load (and
  again after it, for a capture mid-stagger), and the screen blood goes to
  a load's 0.
  **The cold** (T-0269, 2026-10-10, unreleased): body temperature, the
  cold flag, the shiver and the screen frost are not in the save either
  (game-notes *The player's cold is not in the save*); every Quick load
  sets them as a Full load does - 37, not cold, no frost
  (`Game/ColdReset`) - and the game's cold routine sets them again from
  the place (rain at night, the north, a cave swim). Log: `body
  temperature 20 -> 37, cold off, frost 0.45 -> 0 (as a load)` in the
  done line; nothing when the player was warm.

## Category start states true to the game (2026-10-05, unreleased)

Backlog item (QA `1553867722964607110`): a start state - a run spot's
above all - must give the game it was captured in, as the game's own
load of that save would. Method (bridge, v0.24.245): a new game per mode
(Normal, Hard, Peaceful, Creative), captured in the plane right after the
intro; GameSetup, `Cheats`, `GameSettings.Survival / Animals / Ai`,
`Clock`, the player's stats, `mutantSpawnManager` and `mutantController`
read after each restore and diffed against the fresh game of the
capture's mode. Found:

| Restore | Before | Now |
|---|---|---|
| **Any Full load in a launch whose first game was New** (same mode or not) | **hung on LOADING for good** - the game's prefab list was empty (game-notes *The prefab list*) | the list is filled as the menu's load does (`Game/PrefabList`); a Full load from that state came up in 11 s (proved over the bridge) |
| A Quick load in such a launch | an object destroyed since the capture came back as empty `CreatedObject`s (a blueprint: identifiers +2, no `Craft_Structure`, its build HUD share missing) | the same list; with it the blueprint came back whole (bridge control) |
| Quick load into another difficulty (Normal capture in a Hard / Peaceful game, Peaceful capture in a Normal one) | kept the live game's difficulty: its `GameSettings` (Hard: cannibal damage x2, health regen 0.5, ...), spawn caps (Hard 4 skinny + 2 regular, Normal 6 skinny), Peaceful's no enemies (`Cheats.NoEnemies`, 0 spawners) | a Full load (`MustLoad`, `SavestateFile.ModeMismatch`), as for Creative <-> survival |
| Full load across Normal / Hard / Peaceful / Creative, either way | as the fresh game of the capture's mode (only `Init` Continue, as any saved game, and the clock's few seconds) | unchanged |
| Full load of a Creative file without `basedifficulty` (before v0.24.211) | kept the live game's difficulty under Creative (e.g. Hard) | Peaceful, the game's own rule for Creative (`LevelSerializer.Resume`) |
| A cheat left on by the console / bridge / a mod (`GodMode`, `InfiniteEnergy`, `NoSurvival`, `Creative`, `UnlimitedHairspray`) | came through any Full load (statics; the game's own load keeps them too) | **a run spot's start** turns them off before its load (since T-0469 a run start is not a savestate restore: `Game/RunReset`, docs/run-mode.md *What starts a run*); a Creative save's `GameMode_Creative` turns its four back on as it loads |

Log: `Savestate restore (load): difficulty Hard -> Normal for the load
(the capture's).`, `Savestate restore (load): prefab list filled as the
menu's load does (352 prefabs; empty after a new game this launch).` (also
`(in place)` and `Savestate slot load` - the death reload's `Resume` in
game), and `Savestate: ... restores with a Full
load - captured in a Normal game, this one is Hard - the load sets the
difficulty.`

Not changed (vanilla does the same): `PermaDeath`, `NoEnemiesInternal`,
`NoEnemiesDuringDay` (the cheat codes, kept in PlayerPrefs), `DebugConsole`
(the report flags it), Creative's *Allow enemies* preference. Not tested
live: the death reload's `Resume` from a new-game launch (same hang
expected - the same list now filled first).

**A run start without the savestate path (T-0468, bridge 2026-12-02).**
Two preset saves loaded by the menu (title -> Continue) against a
capture of each restored with a Full load: every saved component the
same; the menu load rolls the families and greebles again each time
(the save has neither), the Full load rebuilds the captured families.
So a preset's own `SaveEntry` through the menu's loader (`Game/TitleLoad`
with no `AfterLoad`) gives the save as the game does; a capture of a
preset is not the preset (other bytes, serialized seconds later, and a
v3 preset's greeble states land on another zone list - game-notes *What
the game's own load keeps and what it rolls again*). **Built in T-0469**:
a run spot no longer goes through this module at all (docs/run-mode.md
*What starts a run*); `RestoreStartState` is practice only. A start
state file may carry a `resume` line (a run preset: the game's own save,
`Data/SavestateFile`); the practice restore still loads its `data`, and
the spot's `startstate` hash is then the save's (`SavestateFile.HashedText`).

## Reload the save in place on death (2026-10-04, unreleased)

The author's idea (the author's old *Next up* list, item 3). Deaths tab, under the reload:
**Reload the save: with a load (as the game does) / in place (fast)** -
`[Deaths] ReloadInPlace`, **off by default** (the game's own load stays
the default: true to the game, and the only one run mode uses). A *Quick
load the slot's save* button did the same until v0.24.106; it went with
the Savestates test panel (author's call), not for a fault.

- **How**: the death is skipped as for the in-game reload (health back,
  `DeathAction.QuickLoadInGame`, now counted as a revive so a fall's hard
  landing is cancelled), then `SavestateModule.ReloadSlotInPlace` reads the
  slot's save (`SavestateBridge.ReadSlotData`, the data `Resume` loads) and
  runs the Quick load path on it with no file: streaming as the game saved
  it (`MemorySafeSaveMode`), every pickup taken since put back, the cave
  state from the save's own flag (`Data/SlotSaveFlags`), enemies restarted,
  nature / guide / to-do list as for any Quick load. Nothing outside the
  game's data is put back (held items stay stowed until the game's own
  re-equip, Megan, elevators, weather). Marks practice.
- **The game's load instead** (`DeathPlan.InPlaceRefusal`, tested), with
  the reason on the `Quick-load: loading slot N from in game (no menu) -
  in place cannot apply: ...` line: run mode (docs/run-mode.md - a run's
  reload is the game's own load), a save of another difficulty or mode than
  the game now (a Full load of a spot switched it), the save and the player on different
  sides of the vault door or the lab not loaded (game-notes *A save slot's
  data*), the save unreadable, a savestate action running; and when the
  in-place restore itself fails (`... - in place failed after N s: ...`,
  e.g. a cross-save adoption refused).
- **Log**: `Reload save on death: slot N reloaded in place in 0.85 s (a
  Quick load of the slot's save).` plus the usual `Savestate restore slot
  N's save in place: ...` line.
- **Timings** (bridge, game-notes): the game's reload ~6-10 s, in place
  ~0.2-0.9 s.

## Checkpoint states and Restart from checkpoint (2026-10-04, unreleased)

"Saveloc" for long timed segments (author, QA Discord 2026-09-26):
`Data/CheckpointStates` (pure, tested), `Modules/PracticeRunModule.Checkpoints`,
`SavestateModule.CaptureCheckpointState` / `RestoreCheckpointState`.

- **Checkpoint states** (the tick on Practice > EDIT, `[Runs] CaptureAtCheckpoints`,
  **off** by default): each checkpoint a practice run fires by its trigger
  (not an F12 split) is captured to
  `savestates/segments/<safe id>.cp<N>.fosave` + `.cp<N>.meta` (N = 1 for
  the first). The meta holds the route, the run's split times up to N,
  its item baseline (relative item triggers), with a spot that has an
  item-change trigger also what each such split counts from at that
  checkpoint (a `marks` line, T-1340; left out otherwise) and the clock **when the
  level was serialized** (a few frames after the split - a resumed run
  counts them). **Newest wins**: holding every run's captures until a PB
  is known would cost files and hitches, and the state you want is the
  one you just played into.
- **The hitch** (T-0072, measured frame by frame with `FrameTimer.Spikes`,
  Slot 5 surface, 5 captures each): the level is serialized on the main
  thread (Unity's serializer keeps its state in statics - never on a
  worker). A checkpoint capture is "light" - `SavestateBridge.Capture(light)`
  skips the save routine's `UnloadUnusedAssets` and forced GC - and
  **lean** (`[Performance] CheckpointCaptureLean`, on): it takes
  `SerializeLevel(false, null)`'s bytes instead of the string wrapper (no
  `UnloadUnusedAssets`, no 2-3 `GC.Collect` - game-notes *What a serialize
  costs*), cancels the asset sweep its streaming unload queues, and builds
  the data text with the file on a ThreadPool thread (the old meta deleted
  first, the state via `.tmp` + move, the meta last, so a cut write is never
  offered). **Spread** (`[Performance] CheckpointCaptureSpread`, **on**
  since v0.24.286 - author, 2026-10-11): the keepers' snapshots before the serialize
  (`SavestateModule.CaptureParts` / `SnapshotStep`, ~15 scene searches) run
  ~4 ms of work or one step a frame, world pickups last (the frame before
  the serialize, as before); the state is then ~7 frames after the
  checkpoint (the resumed clock counts them).

  | Capture | Frames of 25 ms or more | Worst | Sum |
  |---|---|---|---|
  | before (string wrapper) | 156, 570, 327, 35 | 570 | ~1090 ms |
  | lean | 137-151, 46-48, 33-36 | ~150 | ~225 ms |
  | lean + spread | 7 of 25-41, 42-48, 34-35 | ~48 | ~250 ms over ~9 frames |

  The parts: snapshots 122-140 ms (one scene search each, 14-20 ms: Megan,
  elevators, sliding doors, area, bushes, greebles, pickups), the
  serialize 39-47 ms (listing 27, components 8, packing 4), the streaming
  reload ~35 ms. Under one frame is out of reach: the searches and the
  listing alone are ~150 ms. Never in run mode (`Ctx.Run.Active`), skipped
  with the pause menu / inventory open (`MenuClose.AnyOpen`, not closed
  mid-run) or another savestate action running. One log line each:
  `Checkpoint state checkpoint 2/5 of 's-...' captured: N ms of frame work
  on the main thread (snapshots N ms (megan 20, ...; over 7 frames, 34 ms
  the most in one), serialize N ms - objects listed + 1st component N ms,
  173 components N ms (largest N ms), packed N ms, no memory clean-up, no
  asset sweep), N KB written in N ms on a worker thread` (plus the usual
  `Savestate captured` line); a skip logs `Run '<id>': checkpoint N state
  not captured - why`.
- **Restart from checkpoint N** (Runs tab, a button per checkpoint; key
  `run.restartCheckpoint`, unbound = the last one used, else the latest):
  a Quick load of that state (a Full load only where `MustLoad` says),
  then the run resumes: clock at the meta's time (the first frame after
  the restore not counted), checkpoints 1..N fired
  (`SplitSequence.Resume`: N+1 is armed as next - fires at once if it
  already holds, as in the run that captured it), the splits table
  filled with that run's times. A state from another route (a zone or the
  start state changed) or for a checkpoint the segment no longer has is
  not offered and says why. Auto-restart after a resumed run goes back to
  its checkpoint.
- **A resumed run is practice**: never saved as an attempt - no PB, last,
  average, PB chance, unfinished entry, upload, run mode timer. The
  segments it runs live (every split after the resume point, and the end)
  are kept in `runs/<id>/checkpoint-segments.txt` and can be **golds**
  (best segments, sum of best - `PracticeGolds`): a real time from a real
  state on this route. Copied rows before the resume point never are.
- Not done: a death during a resumed run restores the spot's start state
  (Deaths tab rules), not the checkpoint; a Practice tab button.

## Quick load audit (2026-10-01, v0.24.187-188)

What a Quick load leaves different from the capture, found by diffing the
game's own serialization before and after (game-notes *Saving and
loading*: `JSONLevelSerializer.SerializeLevelToFile`).

Recipe (bridge, a `-f` script): `capture X`, dump `b0`, change things,
dump `changed`, `restore X`, wait 4 s, dump `b1`; diff `b0` against `b1`
with a control pair (two dumps 10 s apart, `--write-noise`) as noise - the clock, days
survived, time of day, the player's transform
(`scripts/save-diff-noise.txt`). `scripts/save-diff.py b0.json b1.json
scripts/save-diff-noise.txt` flattens
each component's JSON and groups changes by type; 2D arrays carry a
running counter in their key names (`contents126`), not a change. A
dump only sees saved fields - a field put back without its effect (the
nature guide's marks, the to-do list's set-up) shows only when the
component rebuilds the field from live state on serializing, so read the
component's DelayedAwake / OnDeserialized as well (gotcha 79).

| Changed after the capture | After a Quick load |
|---|---|
| Health, fullness, thirst, energy, stamina | as captured |
| Items added (rope, cloth, booze, map piece, manifest) | as captured |
| A passenger found, `GameStats._passengersFound` | as captured |
| A nature guide entry ticked | **was kept ticked** - fixed v0.24.187 |
| The book's to-do list | **stopped updating** (tasks never set up again) - fixed v0.24.188 |
| A capture with the book open | **restored empty-handed** - fixed v0.24.188-189, then T-0487: the capture takes the hand items (slots 0 and 1 of the "previously equipped" memory) whatever clothes are worn; a restore then skips the game's re-equip (`_equipmentSlotsIds` null: `OnDeserialized` skips its whole hide / Equip block, so the cap-1 axe and lighter, already in the bag, are not refused) and `ReEquip` equips them from the bag |
| The current cave (`ActiveAreaInfo._currentCave`) | as captured |
| The held items, the book open at restore | as captured |
| A long teleport, cave visit, a different item equipped | as captured |
| The cave map's visited areas | unchanged in the test (all false) |
| Worn clothing (`_wornClothingItems`, the visible outfit) | as captured |
| On a zipline / sled / glider / cliff at capture | **fell / stood there** - put back v0.24.201-202 |
| Pushing a sled at capture | **the sled went to the world origin** - fixed v0.24.201 |
| Gliding during the capture itself | **the capture dropped the glider** - fixed v0.24.201 |
| Blueprints placed, part-filled or built since (shelter, log holder, fire, workbench) | deleted, as captured (the diff is clean) |
| A blueprint finished since the capture | the blueprint back as captured |
| A blueprint at capture given more logs / sticks since | **counts back but the later logs still drawn, the build HUD's "GATHER" lines kept the later numbers** - fixed v0.24.203 (rebuilt from the save; HUD recounted) |
| An untouched unfinished blueprint at capture, placed by hand since the last Full load | **a wall's reinforcement asked for twice as much and left an outline, a platform bridge threw in the game's code** (live, 2027-01-02) - mended, T-2895 (reinforcement, bridge, stairs, a plain wall and a roof seen in game 2027-01-02) |
| Items on the crafting cog at capture (inventory open) | **the cog is not in the save - they would be lost; and the capture stalled until the inventory closed** - fixed v0.24.203 (the capture closes it first, as the game's save does) |
| The inventory open at restore, items on the cog | F7 closed it first; **a bridge / other restore stalled** - fixed v0.24.203 (every restore closes it) |

The audit's calls (bridge, Creative): a blueprint is placed with
`Create.CreateBuilding <type>` + `Create.PlaceGhost false`, filled with
`<ghost>/Trigger Craft_Structure.AddIngrendient_Actual <i> true null`
(the game's add, `i` = recipe index), finished with `Craft_Structure.Build`.
The inventory opens and closes by `LocalPlayer.Inventory.ToggleInventory`
(what the Inventory key and the options view call); the click on an item
moves it with `Inventory._craftingCog.Add <id> <n> null` + `Inventory.
RemoveItem <id> <n> true true` (`InventoryItemView.Update`). The build HUD
tally: `static:TheForest.Buildings.Creation.BuildMission ActiveMissions`
(per item, `_amountNeeded`).

The whole list, beside what a replay shows: `docs/replay-coverage.md`.
Not covered yet (no bridge call, or needs hands): achievements, the
bestiary (same shape as the nature
guide, not runner-facing), a built structure damaged or destroyed since
(`BuildingHealth` is saved; untested).

## A busy surface area, and pickups taken with a full inventory (T-0053, 2026-10-18, v0.24.343 + the keeper fix)

**Busy area, Quick load (bridge, Slot 2 Normal, god mode).** At (523, 57,
10): two cannibals 22 m away (a family), a built shelter 10 m away, a
Rock, two hanging ropes and cash greebles near, a stick held with 3 in
the inventory. Capture, change things, `restore` - five times in a row,
each compared with the capture:

| Changed after the capture | After the restore |
|---|---|
| Walked 40 m (into a cave mouth), took a rock, +2 sticks | position within 0.2 m, 3 sticks, stick held, rock back (`pickups put back 1`), 2 cannibals, shelter |
| Took a rock and a rope, weapon stashed (hands empty) | position exact, stick re-equipped by the game, both back (`put back 2`), 2 cannibals |
| Shelter destroyed, cash taken, +4 sticks, 20 m away | shelter rebuilt (`identifiers 165 -> 167`), 3 sticks, cash back |
| Rocks to the max (5), a rock taken at the max (fake drop) | 0 rocks, the fake-dropped rock back (`put back 1`) |
| Stood 9 m from the cannibals, hands empty | position exact, 2 cannibals back 22 m away, stick re-equipped |

No exception in the log. The cannibals come back as *new* objects at
their captured spots (`EnemyKeeper.Rebuild`: `mutant_female(Clone)0011`
-> `0021` ...); the player's position can differ by up to 0.2 m (a drop
onto the ground), exact when standing. A loose rock from the player's own
greeble layer (not a pooled one) can be somewhere else after a capture
already (random per spawn, game-notes *Greebles*) - not a restore fault.
Not covered: a fight in progress, building under attack.

**A pickup taken with the inventory full** (game-notes *A pickup taken
with the inventory full*): `PickUp.ClearOut(true)` is the game's fake
drop. Until this fix `PickupKeeper` skipped it, so a Quick load did not
put the pickup back (a stick at 10 sticks stayed gone) and the
`Pickup gone, inventory unchanged` line fired on every one. Now the
prefix keeps it and a postfix decides: when the game cleared the pickup
(`DoFakeDrop` false: a stick, a rock - the game spawns a `*_Dynamic`
copy) it is kept like a taken one; when the pickup itself became the
dropped item (`DoFakeDrop` true: a `Rock_Dynamic` picked up again at the
max) it stays active and the postfix puts `_disableInsteadOfDestroy` back
to what it was (live: the dynamic rock moved 0.8 m, kept count unchanged, flag
false). A Quick load removes the dropped `*_Dynamic` copy made after the
capture (T-0411): the file's `spawned` line holds the instance id at the
capture, and scene-root items with a lower id are destroyed (game-notes
*Dropped copies and instance ids*). A file without the line, or an
unreadable one, removes nothing; a file of another world (a Full
load since, or the game started again) removes every runtime-made root item but the copies a load
of it made again, and makes the captured ones that are missing again (T-0450, seen in game 2026-12-31). A pickup that has the
flag on already is kept as well, and one taken since the capture is found a step
(0.1 m) beside its listed place too, in the same world only (T-2634, not yet
seen in game). A pool's one that was hidden stays so where the game has put up its
own at the same place meanwhile (`Game/TwinPickups`, T-2263, seen in game
2026-12-30). One gone at the capture that the game puts up anew as the state loads
is taken again, within 10 s and near the capture's place (T-2266, seen in game but for an earlier state, then a later one); its place is watched, since the load likely unloads what stood and the game puts it up only after the restore's step. A Full load clears the dropped copies with the scene; since T-0422 it makes the captured copies again at their poses after the hold, despawn timers resumed a frame later. A root
with `CoopAnimal` (a live rabbit, lizard or bird) is never removed
(T-0415): the creatures pool leaves animals at the root, and a rabbit's
inactive `Rabbit Alive` pickup aims at it (game-notes *Live animals sit
at the scene root too*).

A Quick load of a file of another world (a title / Full load since the
capture, or an older file with no `bushes` line; `LitFires.SameWorld`)
also removes the placed pickups that scene load re-created though they
were taken before the capture, as a Full load does (T-0066,
`PickupKeeper.RemoveTakenAfterLoad`; of a pool's things only those near the
capture's place: greebles within 50 m, berries, plants and mushrooms within 8 m,
T-2264, not yet seen in game), before the "not at capture"
listing. A Full load also skips the player's layer rocks (`Pool_PickUps/Rock_*(Clone)`, T-0532: random per spawn, logged as "clone(s)" kept). Layer rocks also stay out of the matching, and the capture cannot tell its layer rocks from other rocks, so a placed Rock / Small Rock taken before the capture can match a spare captured rock entry and stay in the world after a Full load (accepted, T-0532 review 3).
Our capture / Quick load force-unloads streaming, and the reload
of `MainSceneWorldStorySpots` re-creates its taken pickups (tapes); once
that scene has reloaded, the ones the taken list holds are removed again
(`removed N story-spot pickup(s)`; only when the capture's areas include
that scene). "Reloaded" is the same load for a second (`Data/SceneReturn`,
T-2299): at a cave door the game's own unload lands after ours, and the scene
goes a second time. In the caves it stays away and nothing is left to do: the
game makes its pickups anew at every way out. A Take's own pass ends when a
restore goes through (with streaming unloaded it has its own list) or a game load begins.

A Quick load also mirrors the other scene roots (T-0416, `PickupKeeper.
MirrorRoots`, one walk before the load). The capture's `dropped` header line
(`id:item@x,y,z@qx,qy,qz,qw;...`, Data/DroppedPoses) holds the pose of every
loose root item, by GameObject instance id. For a file of the same world
(a real `spawned` mark) a copy that rolled since is put back at that pose
(velocities zeroed, put to sleep), and so is one taken since: its kept
pickup is moved and re-keyed so the pickups step matches the capture's key
and brings it back. Things thrown since (a lit flare, a flare-gun flare, a
molotov, a timed bomb and its blast) are roots with no pickup, not from a
spawn pool, whose own component (`destroyAfter`, `Molotov`, `Bomb`,
`Explode`, `FlareWeapon`, `effigyRangeDetect`) is one the game destroys them
with on a timer; they are destroyed (which also cancels a bomb's pending
blast). If the pools cannot be read, none are removed. The done line gains
`, removed N thing(s) thrown since the capture (bomb x1, flare x2)` and
`, moved N copy(ies) back to where they lay at the capture`.

Going back and forth between captures of one world: a pickup taken before
capture A and put back by restoring an older capture B is taken again when A
is restored (`Data/TakenSpans`, by the `spawned` mark; before, it lay in the
world while the restored inventory held it too). A cave panel broken at A and
rebuilt for B goes again the same way (`PanelKeeper`, no sound or pieces).
A bush too (`NatureKeeper`, by the `bushes` numbers), and one a restore cut for
a file of another world is kept, so the next spot's file gets it back.
Not yet seen in game.

A dropped copy gone since the capture is made again (T-0418; after a Full load too, T-0422). The game
despawns a `_Dynamic` copy on its own timer (`destroyAfter`: 60 s, then
every 10 s while the player is 20 m+ away; game-notes *A dropped copy's
despawn timer*), and restoring an older capture removes copies made after
it (T-0411). Each entry may carry a 4th segment of comma tags:
`id:item@x,y,z@q@p,t37.25`. `p` marks a runtime copy (negative id) named
after the item's own drop prefab (`ItemById(item)._pickupPrefab` +
`(Clone)`). When no root stands for that id after the walk, MirrorRoots
instantiates the prefab at the captured pose, at rest (velocities zeroed,
asleep). The new copy's id is below the capture's mark, so `PickupKeeper`
remembers which captured id it stands for (in memory, this launch): later
restores of that capture put it back or keep it like the original, instead
of removing it as "made since". The done line gains `, re-made N copy(ies)
gone since the capture (Stick x1, Rock x1)`.

The despawn timer is mirrored too. A postfix on `destroyAfter.Start`
(installed at plugin start) records when each root copy's timer began
(`Time.time`, scaled, as `Invoke` counts). The capture writes the copy's
age as `t<age>` when its timer is running, or `s` when the copy has one
that is not running. After the pickups step of a Quick load,
`PickupKeeper.ResumeTimers` handles every recorded copy: re-made, put back
after a pickup, rolled and moved back, or untouched. It cancels the timer
and, for `t`, starts it again from the captured age
(`Data/DespawnTimer.NextCheck`: the first check at 60 s minus the age, then
the 10 s steps). A copy with `s` keeps no timer, as at the capture. An entry
with no timer tag at all (a file from before T-0418) gets a fresh timer from the restore if its copy was put back or made again (T-0423); an untouched one keeps its running timer. A `u` tag (a new file whose timer could not be read) is left as the game has it (`Data/DespawnTimer.Decide`).
A put-back copy then has no timer, because hiding it cancelled the game's
own. The module's restore line gains `, despawn timers set as at the
capture N`. After a downgrade to v0.24.354-356, those plugins skip the
4-segment entries, so tagged copies are not moved back.

Loose pickups that hang under something, a cut sapling's sticks, are at no root. The game's timer clears them away too, so a Quick load of a capture that had them
left them out. Since T-2606 (built, not seen in game) a prefix on `destroyAfter.destroyMe` hides one and keeps it,
as a taken pickup is kept, and the pickups step puts it back by the capture's list. That list goes by the exact place, to 0.1 m: one that
was pushed after the capture, or settled by a hair, stayed away for good (I-1277, seen in game; that this was the cause is from the code). So since T-2609
(not seen in game) they are in the `dropped` line too, with their id and the tags `u,h` (`h`: hangs under a cut sapling): a restore of the same world lays each back where it lay, hidden or not. When an
earlier capture, with the sapling standing, was restored in between, those sticks are gone and the sapling is cut again, by the restore or by hand; in a capture of another world (the game started again, a Full load) no id tells.
There whatever stick lies or is kept hidden within 10 m and is not the capture's own takes the captured places, nearest first (`PickupKeeper.SettleSticks`); one left over is hidden, a new cut's destroyed. Those of a pool
(greebles) are not, as the pool uses the same object again elsewhere; a hidden one of these may be one step of 0.1 m off. Their age is not
in the capture: after every Quick load each has its whole 60 s again (`PickupKeeper.RenewHung`). While a replay
plays no loose pickup's timer takes anything (`StandStill.PutOff`); after it each has the time it had left at WATCH.

A Quick load puts out fire lit since the capture (T-0419, `Game/FireKeeper`;
game-notes *Fire, and what a Quick load leaves of it*). Hooks installed at
plugin start list what burns. `FireDamage.Ignite` numbers each new fire on
a tree or bush view with NatureKeeper's sequence, so the `bushes` mark
tells fires lit before the capture from fires lit after. `FireDamage.Burn`
(a bush's; it destroys the bush's scene object) and the spread's `Ignite`
keep a copy of the bush's LOD as a cut does (`NatureKeeper.KeepLod`). Unlike
a cut, a burning bush still stands: it counts as gone at a capture only
once the game has deleted it (Data/KeptBush; numbered and listed in
`cutbushes` by the first capture after that). So a bush burning at the
capture and burnt out since comes back on a Quick load and a Full load
leaves it; one already gone at the capture stays gone after either. `Fire2.On`, `enableEffigy.lightEffigyReal`,
`EnemyHealth.Burn` / `singeBurn` and `animalHealth.Burn` list the built /
cave fires, effigies, cannibals and animals they lit. The capture writes a
`fires` header line (Data/LitFires): the listed `Fire2`s lit then, each
`scene path@x,y,z`; empty when none was. Before LoadNow each listed
effigy's pending `die` / `ShutdownFire` is cancelled; the load invokes them
again from the effigy's own timer for the ones lit at the capture. After
LoadNow, before the bushes come back:
- a tree / bush view lit after the mark (every one for a file from another
  world) is put out the game's way (`enabled` off and on: `StopBurningEvent`
  + `StopBurning`), its fuel used set back to 0; a bush view whose LOD
  destroyed itself is despawned to `Pool_Bushes`, and the kept copy comes
  back with a view of its own;
- a `Fire2` not in the `fires` line that shows fire gets `Off()` and its
  unlit model (one with no starting fuel keeps the burnt model, as the game
  starts it); one in the line that went out since is lit again
  (`Action_LightFire`: a cave fire is not in the save). A file with no
  `fires` line (older, or a slot) only puts out the ones the save says are
  out but still show flames;
- an effigy the save says is not lit, with its fire on: fire and
  `effigyRange` off, `BirdMarkers` on;
- a cannibal on fire: `disableBurn()`, its pending one cancelled; an animal
  on fire: `cancelFire()`, likewise;
- the player was already put out by the wash; its pending `StopBurning` is
  cancelled.
The restore line gains `| fire: N put out (tree x1, bush x1, fire x1, ...)`,
`, M orphan bush view(s) removed` and `, K fire(s) lit again (burning at the
capture)`. Gaps left: a cannibal or animal burning at the capture is put out
too (T-0424: its fire timer is not recorded); a fire burning at the capture
keeps its current fuel, not the captured one; a built fire burnt out before
the capture and lit again since gets the unlit model, not the burnt one; a
cannibal's burnt skin is not put back.

The food on fires comes back as it was at the capture (T-2296, I-1207,
`Game/FoodKeeper`): the fuel is in the save, the food is not (PC, 2026-12-24).
The capture writes a `food` header line (Data/FireFood): each `Cook` beside a
`Fire2`, its place, decay, raw / raw but stopped (its fire went out) / cooked / burnt,
seconds on the fire and which of its two calls were to come; empty when none was. A frame after LoadNow, and
after a Full load:
- a piece still there (same name, within 5 cm) and no further than then gets
  its age back and its calls anew, as the game's own load sets them; one
  captured cooked or burnt is taken there by the game's own call;
- one cooked, burnt, moved or eaten since is put on anew through
  `Fire2.SpawnFoodPrefab`, at its captured place and turn, set once its `Start`
  has run: that casts down and lays it lower (T-2298);
- one put on since is taken off.
A file with no `food` line leaves it all alone. The log says `FoodKeeper:
<what>: food on fires: N as old as at the capture, N put on anew, N taken off`.

Food on a drying rack is in the save, and the game's own load sets its age but not its look: raw food that
dried after the capture stayed dried (PC, 2027-01-02, I-1753). The `food` line has it too, with `rack:` and its id in the save as an
eighth field. Before LoadNow a piece that is further than at the capture is deleted, if the save has it and its class is in the prefab list,
so that LoadNow makes it anew (seen with the rack gone too and with it standing, T-2888, 2027-01-02); a piece made anew begins at 0, so each one's age is set a few frames after the load (a Full load as well). Files from before: as the game does it.

Pots (T-2860): the pot and what is in it are in the save, its time is not, and a pot a load makes
anew begins again (its `Start` zeroes both times). The game's own saved time counts from the pot and not from the
last thing put in, so its load would finish a stew in a pot older than 30 s at once: for the moment of our save
each pot is given a time that changes nothing (`FireFood.SavedPotTime`, `FoodKeeper.LendPots`), then its own again. The same `food` line has each pot with two more
fields, when it is done and when it burns, counted from the last thing put in (`CookStew.UpdateCookController`
sets both calls anew then; Game/StandStill notes when). Set back a few frames after the load. A pot that is further
than at the capture and still the same object stays as it is, and so does one without water. Older files: left alone.
A pot whose fire a load in place deletes is thrown down there as `Pot_1_PickUP_Dynamic` (seen, I-1732; by which
method is not read): what comes up of that item within 1.5 m of a pot's place from the delete step to
a second after the load is taken away.

A kept animal's health, hurt skin and poison (T-0425; game-notes *An
animal's health, hurt skin and poison*; `animalHealth` is not in the save).
The capture writes an `animals` header line (Data/AnimalStates,
Game/AnimalKeeper): per live animal its root's instance id, `Health`, the
skin property block's `_Damage1-4` and whether `HitPoison` was pending. A
Quick load of the same world and launch (the `spawned` mark) sets back a
differing `Health`, rewrites the skin floats, and cancels `HitPoison` /
`disablePoison` on an animal not poisoned at the capture. The restore line
gains `| animals: N put back (health xN, skin xN, poison stopped xN)`.
T-0428 (game-notes *An animal's death, spawn and pool*) adds the header lines
`animalposes` (id, pool prefab name, zone index or -1, position, the
`animalAI.animatorTr` rotation), `animalzones` (per zone `MaxAnimalsTotal`,
`SpawnedAnimals` ids, `AddSpawnBackTimes` as seconds left) and `animalcounts`
(the `sceneTracker` curr / max animal ints); older files lack them and then
none of this runs. Same world and launch only, in this order: (1) a zone
animal live now and not captured is despawned (`AnimalDespawner.
UpdateSpawnState(false)`); (2) one captured and not live is brought back: its
root pulled to the head of the pool's `_despawned`, `SpawnPool.Spawn(prefab,
pos, rot)`, removed from the zone's list, `OnSpawnedFromAssetBundle`; if the
pool culled it and made a new root, a static stand-in map (new id -> captured
id, this launch) lets every later match read it as the captured animal;
(3) the kept ones off their spot by more than 0.25 m are moved back (root
position, `animatorTr` rotation); (4) the health / skin / poison step above;
(5) per zone the cap, the respawn timers and the `SpawnedAnimals` list, then
the `sceneTracker` counters. The restore line gains `brought back`, `removed
(spawned since)`, `moved back`, `zone(s) reset`. Gaps left: poison running at
the capture; a deer's longer flee distance after a hit; an animal's AI / FSM
state (a fleeing rabbit keeps fleeing from where it stood); zone-less animals
(trap rabbits, fish, turtles, birds): a live captured one is moved back like
the rest, but one spawned since is never despawned and one gone since
(killed, despawned or out of range) is not brought back (logged as "killed
since" on every restore; T-0429); the game's kill events of a kill since
were published.

## What still runs after a Quick load (T-1046, `[Performance] RestoreLessLateWork`)

The author, 2026-12-21: the small hitches after a restart are worse on a
short spot than one big one. Everything that can runs in the restore's own
frame or the two after it:

| Frame | What |
|---|---|
| 0 | every keeper; the held items equipped (T-1047); the new plane wreck made (`MakePlaneNow`: the game's 0.3 s + 0.15 s waits cancelled) |
| +1 | the wreck's own `Start`s; the captured surface families set up (`SetupHold` keeps the game's roll out until 1.5 s); they spawn the frame after, ~20 ms for 18, the old ones go 1 s on |
| +2 | one search of the world's pickups for every removal: spears, limbs, logs, sapling sticks |
| 1.5 s | the old wreck goes (its twin's nav cut and grass must be in first, WreckNav / WreckClearing); wreck pickups taken before the capture go, from the same search |
| 3.5 s | only when a restore cut saplings again (another world's file, or an older restore had put them back): their sticks, once they lie (one search); not for saplings whose captured sticks the file lists (T-2609): those are laid at once |
| ~1 s after the story scene is back | its taken pickups go, from the same search plus that scene's own |

Gone from play: the "not at capture" listing, the body candidates and the
nearest cave panel, each a world search for a log line. To study a restore:
`set static:ForestOverlay.Modules.SavestateModule ListLeftovers true`.
`SceneCache` keeps its lookups through `MainSceneGreebles` and
`MainSceneWorldStorySpots`, which every restore reloads itself. A newer
restore stops what an older one still had to do (`_inPlaceSeq`);
`FamiliesAfter` (seconds) delays the setup.
**The two ~180 ms frames in the second after a restart** were garbage
collections, set off by the held map redrawing itself
(`CaveMapDrawer.RevealMapRoutine`, 12.3 KB a visited cell a frame for 1 s;
players with the map only). `Game/CaveMapRedraw` (`[Performance]
RestoreMapAtOnce`) writes the finished colours once for a redraw within 5 s
of a restore; the log says "the held map drawn at once (n cells)". PC, EXPO
off, 2026-12-22: frames of 10 ms and more after a surface restart went from
12-14 summing to 871-1010 ms to 7 summing to 466-476 ms (n 3 each).
**The frame after the load**: every `FindObjectsOfType` is ~15 ms whatever it
finds. The animals ran five and now run one (`AnimalKeeper._found`,
`SceneCache` for the spawn controller); the sliding doors keep theirs
(`SlidingDoorKeeper.Doors`). The restore line names the steps of 5 ms and more.
The ~30 ms hitch every second for 10 s after a restart was `RemoveLatePickups`:
ten walks of the world for pickups that switch on late (a cave's coins),
after every restore of a state captured in another session. Now the
restore's one search also lists the pickups switched off
(`PickupKeeper.SearchAll`); `SeenLate` watches those, pools that grew and
scenes that loaded, and a removal pass runs only when some came on.

## Hands after a restore (T-0487)

- **Equipped at the end of the load, not 1.5 s on (T-1047).** Before the
  load only a hand holding something else than the capture is emptied
  (`Data/HandPlan`), so a lighter that stays lit no longer costs its
  ~0.45 s put-away. Logs captured in the arms stay there (the game's
  step used to put them down 1.5 s on). After it `SavestateBridge.EquipCaptured` does the
  game's own step at once for what is missing and takes
  `_equipmentSlotsIds`, so the game skips its hide-and-equip block. The
  coroutine of a load before it is ended (`Game/LoadStep`). First it
  drops the game's delayed "equip previous" (0.45 s), waits up to 1 s for
  an equip still on its way to land, and puts away what neither the save
  nor the capture has (a lighter's put-away: up to 2 s). At the end
  `SetCounts` puts the count of every item a hand held right, by one: one
  too many (kept through the load, or swapped out after it) goes, one missing
  (pulled out of the loaded bag, then dropped by the captured item's equip)
  comes back. It counts against the save's bag, read in the first step of the game's
  `OnDeserialized` (`LoadStep.BagLoaded`): until that step a key takes from
  the old bag, after it from the loaded one. Read at the load's end, an item
  pulled out in between was already missing and its return was taken away -
  the plane axe was gone (PC, 2026-12-22, item pressed 0.3 s in). If a part of the
  game's step is not found (a warning says which), the old way stands:
  matching hands are kept, others emptied, the game equips 1.5 s on. Captures inside
  a cutscene keep the game's timing; a Full load is unchanged, but its
  re-equip stops when a Quick load starts.
- **What is worn comes off too (T-1081).** The game's step
  empties the two hands only (`HideAllEquiped`, IL), and a Quick load keeps
  the player: a rebreather put on by diving in a cave stayed on after a Quick load to a spot saved
  without it, and `SetCounts` took the bag's one away. Now `TakeOffWorn`
  puts a worn item neither the save nor the capture has on into the bag,
  before the load and once more after it. What stays worn gets its equip
  effect again after the load (`RenewWorn`): the loaded stats have
  `UseRebreather` false, so a kept rebreather was worn without air.

- **Carried logs come down before anything is put on (T-2510).** The game's
  `Equip` refuses everything but the left hand while logs are carried (IL), so
  a start with the warm suit on and two logs came back without the suit.
  `EquipCaptured` puts them down first and lifts them after
  (`HandPlan.LogsBefore`), only for what the logs refuse (the lighter goes on
  over them), and what the first log puts away goes on again; with *Logs in the inventory* on nothing is in the
  arms and they stay. A replay's put-back (`HandsBack`) does the same.
- **Logs carried now go before the load (T-2512).** `LogControler.OnDeserialized`
  sets the count to 0 and lifts the saved ones; the models on the shoulder and
  the carrying pose of before stayed, so a load from two logs to none showed
  both with none counted, and no axe. They are put down the game's own way
  (`PutDown`, nothing dropped) right before the load. The pose follows the models by itself.
- **A start's logs out of the water and in a Full load (T-2514).** The game's
  lift refuses while the player still counts as swimming, so a RESTART from
  a swim to a start with two logs gave none; and a Full load's late step
  (`HideAllEquiped`) drops what was lifted before it. `Game/CarriedLogs` reads
  the loaded count as `LogControler.OnDeserialized` starts, and in a Full load
  hands the game 0 there, so nothing is dropped in front of the player. The
  put-back lifts what is missing once the hands are filled and, in a Full
  load, the late step is through (`SavestateBridge.LiftAgain`), asking again
  for up to 2.5 s, unless a replay's put-back has the hands by then; the held-items log line has `logs 0 -> 2`. A slot the game
  loads itself is untouched.
- **The bag's room and the late step (T-2510).** 1.5 s of game time after a
  load the game counts the room anew (`FixMaxAmountBonuses`), over whatever was
  put back meanwhile: 12 rocks were 10 again. `LoadStep.BagReplaced` marks that
  step, and the bag is kept through it.
- **A family setup still waiting in a cave (T-2518).** Asked for in a cave, the
  game's setup waits 3 s of game time first and then sends every cannibal away,
  also the ones a restore begun meanwhile has put back. `SetupHold.DropWaiting`
  (a surface state: before the surface message, its own setup follows);
  `SavestateModule.SetupFirst` (a cave state: the setup goes on at once and the
  captured ones are placed after it, as a new world needs it once for its cave
  spawners; also one that is just sending them away, 1.5 s at most, and after
  a Full load, T-2603). For the player's own cave game after a replay
  `EnemyKeeper.SurfaceFamiliesInCave` clears the start's surface families.
- **A cave's cannibals are kept at their places for 20 s (T-2603).** The game
  moves some of them high up as they fall asleep, seconds after they were put
  back; `EnemyKeeper.KeepPlaces` (rules in `Data/KeptPlace`) sets those back at
  once and lets go of one that wakes and walks.
- **Weapon pieces and armour of before the load go (T-2511).** That late step
  adds every feather, tooth and glass again and never clears first, so each
  Quick load laid a set over the last; `Game/WeaponPieces` keeps the newest.
  The load switches armour pieces on and never off; `Game/ArmourShown`
  switches off what the loaded state does not wear.
- **Upgraded weapons no longer grow with each Quick load (T-2511).** The late
  step adds the saved upgrades to a weapon's damage, speed and six more
  numbers and never resets them (IL); a Quick load keeps the weapon. Before
  that step `Game/WeaponNumbers` puts them back to what they are without
  upgrades (noted per weapon before the game adds its first upgrade) and
  empties the live counters. As after a Full load, the weapon in the hand
  works out its swing speed when it is taken out, so it can have the older one
  until then (I-1530).

- **The `cavelight` lamp and a typed `speed` end with a Quick load (T-2517)**,
  as the new scene of a Full load ends them: `GameConsole.LeftByCommands`, in
  every in-place restore and Keep loaded restart. A game time of 0 is left (a
  menu, the first-move wait).
- **The animation reset must not lower what the hands hold.**
  `Game/AnimReset` learns its rest (arms state and every bool) whenever the
  arms settle 0.4 s - also with the book open (`bookHeld`) or a blueprint out
  (lighter only). It now also records the two hand-slot views. On a reset
  (`Data/ResetPlan`) the hands count as the same only when every bool on at
  rest is still on **and** both slot views are the same objects. Only then
  are bools that were off at rest switched off; with changed hands none is
  (an axe back after placement, the lighter back after the book), and only a
  tagged action is cross-faded. Before, Cancel switched axeHeld / stickHeld /
  lighterHeld off with the item still in its slot, and "hands kept as
  captured" never raised it: the axe stayed lowered and unusable.
- **The placement memory.** The restore pulls the captured blueprint out
  (`BuildMode.PullOut`), but the load leaves `_equipmentSlotsPrevious[0..1]`
  null, and the game's end of placement (`EquipPreviousWeapon`) equips
  nothing from null. After the pull-out the file's `heldbefore` is written
  back (`SetPreviousHeld`) and again 2 s later, because `OnDeserialized`'s
  `HideAllEquiped` (1.5 s after the load) memorizes whatever is held.
- **A restore in a cave door's walk** (I-1170, T-2230). Within some seconds of
  Take at a cave door the player is the entrance's child and its coroutine
  goes on: a Quick load 1 s in stood them 600 m off, one at 0.6 s in cave
  state too (game-notes *The walk through a cave door*). `Game/CaveDoorWalk.End`
  is the first thing a Quick load, a Go / RESTART / Go to (`MovePlayer`), the
  replay's put-back and the bridge's `tp` do: it lets the walk's own let-go run
  at once, sends no `InACave`, and sets the cave mouths' black by the cave
  state. The log line says `ended the walk through the cave door`. A Keep
  loaded restart restores instead (the door has changed the current cave). A
  WATCH in the walk first puts the runner back at the door, on the side they
  came from (`PracticeModule.BackToDoor`), and ESC returns them there. A Full
  load builds a new player.
- **No capture in a cave door's walk** (T-2330). A state captured 5.5 s after
  Take came back 2.5 m under the cave floor (PC tester, 2026-12-24): the walk
  carries the player there, as the entrance's child, with their colliders off.
  A capture, SAVE HERE and a new spot now refuse until the door lets go
  (`NoticeRules.InADoor`). The walk is tested again as the
  level is read, some frames after the ask. A checkpoint state waits for it instead, since a
  cave's enter / exit split fires as the walk begins, and resumes at the clock
  read then; none when the run ends or reaches the next checkpoint first. A
  state captured in a walk by an older version is still wrong: capture it again.
- **A restore from the water** (T-0572). The game's swim exit
  (`disableSwimming`: `EquipPreviousUtility` + `EquipPreviousWeapon`) ran
  in the loader's frames once LoadNow moved the player to land and put
  the axe beside the restored blueprint (game-notes *Held items across an
  in-place restore*). `Game/SwimTools` (practice file): `Arm` at the
  restore's start when a swim is on; while armed a Harmony prefix holds
  `onRope` true for each `disableSwimming` (its re-equips are skipped on a
  rope) and a finalizer puts it back; `Disarm(r.Ok)` in the continuation
  ends a swim still on (an Invoked exit cancelled) the same way and adds
  `swim ended without its re-equip` (`(at its end)` when the continuation
  ended it) to the restore line. Unarmed (a restore from land) nothing
  changes. Not covered: a swim capture restored **from land** can lose the
  lighter - the restore (and the hold) puts the root at the captured y,
  where the game's own test `rootTr.y + 1 < WaterLevel` (head under) runs
  `StashLeftHand` (seen once: y 57.49, water 59.17); not the swim exit.
