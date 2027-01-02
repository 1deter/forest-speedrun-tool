# Quality document

Where the project is strong and where it is weak, area by area, so a
session knows what it is walking into (docs/harness.md 10d, the course's
quality-document template). Every part of the project is in one row: a
new folder or file that no area's *Paths* covers fails `lint.py` until it
is graded (author, 2026-10-07: "grade anything relevant ... removes
blindsiding things that do need genuine work").

**Keeping it current.** A session that changes an area re-reads its row
and updates the grades, the evidence and *Reviewed* in the same push
(the handoff, docs/areas/workflow.md). `session-start.py` lists the rows
whose paths changed after their *Reviewed* date; the weekly cleanup
(skill `weekly-cleanup`, logged below) re-grades them. A C or D row names at least one open task that
works on it - that is how the lowest grades feed the task list.

## How a grade is set

Four dimensions, each A-D; **the area's grade is the worst of the four**
(author, 2026-10-07) - `lint.py` checks it.

| | Verification | Agent legibility | Test stability | Known gaps |
|---|---|---|---|---|
| **A** | Pure logic unit-tested, the main path run end to end by a machine (e2e journey, CI smoke, live check) and confirmed on a recent version | An area doc names the files and the behaviour; no file over 1,000 lines | Its suites run in CI on every push; nothing flaky in its history | No open bug |
| **B** | Unit tests, but the main path is confirmed by hand only (bridge, author, tester) | Documented, but a file over 1,000 lines or the behaviour partly only in code | Deterministic, but some of its tests run only locally, or its live check depends on something outside (quota, the game) | Open bugs, P3-P4 only, none a crash |
| **C** | Confirmed by hand only, or its main path waits on a check (`author-eyes`, `tester`) | A file over 2,000 lines, or no doc for the behaviour at all | No automated tests, or a known flaky test | An open P2 bug or a crash, with its task |
| **D** | Shipped and neither tested nor confirmed | No doc and code an agent cannot follow | No tests for behaviour runners rely on | The main path is broken in the current release |

## Grades

| Area | Grade | Verification | Legibility | Stability | Gaps | Tasks | Reviewed |
|---|---|---|---|---|---|---|---|
| Savestates | C | A | C | A | C | T-0046, T-0424, T-0426, T-0429, T-0450 | 2026-12-20 |
| Timed runs | B | B | B | A | B | - | 2026-12-20 |
| Practice | C | A | C | A | B | T-0046, T-0432 | 2026-12-28 |
| Run mode | B | A | B | A | B | T-0243, T-0533, T-0645, T-0646 | 2026-12-20 |
| Information tabs | B | B | B | A | B | | 2026-12-20 |
| Plugin core and UI | B | B | B | A | B | - | 2027-01-02 |
| Performance and loads | B | B | B | A | B | T-0534 | 2026-12-20 |
| TAS and trajectory | B | B | B | A | B | T-0088 | 2026-12-20 |
| Dev tools | B | B | B | B | B | | 2026-12-20 |
| Bridge, e2e and QA | B | A | B | B | B | T-0394 | 2026-12-31 |
| Release and updater | A | A | A | A | A | | 2026-12-20 |
| Site app | B | A | B | A | B | T-0285, T-0304, T-0456, T-0488, T-0639 | 2026-12-20 |
| Site maps and 3D world | C | C | B | C | B | T-0061, T-0062, T-0191 | 2026-12-20 |
| Bot | B | A | A | A | B | T-0207, T-0209 | 2026-12-20 |
| Knowledge | C | B | A | B | C | T-0158, T-0163, T-0168 | 2026-12-20 |
| Harness | B | A | B | A | B | T-0311 | 2026-12-20 |

Lowest first: Savestates, Practice, Site maps and 3D world, Knowledge (C).

## Areas

Paths are globs from the repo root (`*` within a folder, `**` across
folders, `{a,b}` either, a trailing `/` the whole folder). Not graded:
`docs/` and `tasks/` (they are each area's legibility), the test
projects (they are each area's evidence) and the root files.

### Savestates

Paths: `src/Modules/SavestateModule.cs` `src/Data/DriftState.cs` `src/Data/{TakenSpans,CrateRule,CutWindow,RackStep}.cs` `src/Game/CrateKeeper.cs` `src/Game/{TreeViews,PointLists,RackCopies,TwinPickups,LakeBounds,PoolFade,StreamedZones,SleepersDown,BodyTurns,PlacesHeld,SleepersKept,SleepersTurned}.cs` `src/Data/{PointRepeat,OwnPlaces,ZoneMarks,SleepPose,BodyTurn,SleepAgain}.cs` `src/Game/SavestateBridge.cs` `src/Game/*Keeper.cs` `src/Game/{AnimReset,CaveDoorWalk,BookClose,LayerRocks,BookPages,BossHold,BuildMode,ColdReset,CutsceneAudio,DeathSequence,ElevatorRides,EndgameLoader,FullCapacityWatch,LoadStep,MenuClose,PathfindingWatch,PlayerHold,PlayerKeep,PrefabList,RideModes,RideTools,RopeClimb,RopeTools,SceneCache,CaveMapRedraw,SetupHold,SlotInfoGuard,SaveHold,ArmourShown,WeaponPieces,WeaponNumbers,CarriedLogs,StaggerReset,Stance,SunSync,SwimTools,TitleLoad,TransformPath,WreckClearing,WreckNav}.cs` `src/Data/{BlueprintState,ColdNote,HandPlan,SetupWait,KeptPlace,OwnValues,WeaponBase,MethodPick,StreamedScenes,DeathProgress,BookPageState,CapturedAreas,ChoppedTree,CheckpointStates,KeepLoaded,LevelText,LookupCache,StartedSet,WreckSites,WreckCuts,EnemyRecord,VectorText,GreebleRecord,PickupMatch,PositionKey,KeptRead,RideState,SavestateFile,SlotSaveFlags,SpawnMark,DroppedPoses,DespawnTimer,WeatherState,LitFires,KeptBush,AnimalStates,AnimalSpawns,ResetPlan,StaggerPlan}.cs` `scripts/save-diff.py` `scripts/save-diff-noise.txt` `docs/savestates.md` `docs/replay-coverage.md` `src/Data/PutAwayGuard.cs` `src/Data/FireFood.cs` `src/Data/SceneReturn.cs`

- Verification **A**: SavestateFile (33), CheckpointStates (21) and the
  record tests; the e2e `restores` journey (in place, with a load, the
  chain); confirmed in game through v0.24.249 (docs/confirmed.md), the
  spread checkpoint capture since (T-0072, v0.24.285). Released, not yet
  confirmed: Keep loaded (T-0212), stalagmites (T-0273), the cold
  (T-0269), the wreck's navmesh and asset-sweep cuts (T-0278, T-0279).
  A busy surface area (enemies, a shelter, pickups) confirmed over 5
  in-place restores, and the full-inventory pickup keep (T-0053, v0.24.344);
  rope restores keep the height and the rope (T-0065, v0.24.346);
  half-chopped trees and sapling sticks as captured (T-0067, v0.24.347); a Quick load removes items dropped since the capture (T-0411,
  v0.24.350); a Full load re-makes dropped sticks / rocks with their
  timers (T-0422, v0.24.393).
- Legibility **C**: `SavestateModule.cs` 2,539 lines, `SavestateBridge.cs`
  2,355 (both grew ~360 since 2026-10-07); 14 keepers; 17 restore
  gotchas, 14 of them judgement only. docs/savestates.md and plugin.md's
  file map are good.
- Stability **A**: unit tests in CI; the e2e journey ran clean twice in a
  row (T-0010).
- Gaps **C**: native crashes on F7 in the vault door / Megan pickup
  cutscenes (T-0058, dismissed 2026-12-13, never reproduced);
  item drift after restores
  (T-0066, causes found, build plan parked for the author); a hang after ~30 Quick loads + a Full load (runner, v0.22.6) did not
  reproduce on v0.24.344 (T-0056), cause unknown; copies that despawned
  since the capture are not re-made (T-0418) and fires started since are
  not put out (T-0419). Rolled copies put back and thrown bombs / flares /
  molotovs removed since T-0416 (v0.24.354). Live animals kept
  since T-0415 (v0.24.351). A Quick load right after a Full load of the
  same capture removed the re-made copies: mended in T-0450, seen in game 2026-12-31.
- Re-graded 2026-11-30 (weekly cleanup): `SavestateModule.cs` now 2,786 and `SavestateBridge.cs` 2,416 lines, `PickupKeeper.cs` 1,186 and `EnemyKeeper.cs` 1,025; since 2026-10-21 only T-0494's golds touched it. New open bugs: the held axe stays lowered after restoring a capture taken mid-blueprint (T-0487, P1) and a checkpoint restart loses a pulled-out blueprint (T-0493, P2). Grades unchanged (C). 2026-12-03: T-0493 closed, not reproduced (author: refile if it recurs); grades unchanged (C).
- Re-graded 2026-12-08 (weekly cleanup): T-0474 moved the teleport, ride, rope and death writes to the practice file, T-0472 the dev keepers to the Dev build, T-0554 greyed Race's reset on death; `SavestateModule.cs` 2,865 and `SavestateBridge.cs` 2,459 lines. Open: the Full load pickups step can remove an untaken pickup (T-0532, P2). Grades unchanged (C).
- Re-graded 2026-12-20 (weekly cleanup): T-0532 (a Full load keeps layer rocks, v0.24.482) and the registry's GAME rows (T-0955, T-0958) since; `SavestateModule.cs` 2,890 and `SavestateBridge.cs` 2,459 lines. Grades unchanged.
- 2026-12-24: T-0532 confirmed and dropped from the row (its fix was in the grade above already); the area was not read again, grades and date stay.
- 2026-12-21: T-1046 / T-1047 (the work after a Quick load moved into the restore, held items equipped at its end). Grades unchanged until the in-game A/B.

### Timed runs

Paths: `src/Data/{ShovedPick,ActorTrack,FlameAge,CaveSide,HungState,SceneSet,LooseSet,LogMatch,PieceLook,SkewedPlace,PropTrack,ActorPlay,PropPlay,ShineHold,SoundGate,SoundTrack,OutCall,BodyTrack,PromptTrack,PromptPicture,MenuTrack,SceneLines}.cs` `src/Game/{ActorReader,HungReader,HungStage,SceneWatch,SceneStage,LooseWatch,LooseStage,AssetIndex,BreakWatch,ActorReplica,ActorCast,PropWatch,ThrowWatch,PropReplica,PropStage,LoosePrefabs,SoundProbe,StandProbe,SoundWatch,SoundStage,BodyWatch,BodyStage,PromptWatch,PromptStage,GameHud,MenuWatch,BookStage}.cs` `src/Modules/PracticeRunModule*.cs` `src/Modules/RunTimerModule*.cs` `src/Modules/RunResultsModule.cs` `src/Core/{IRunTimerListener,SplitStyles,PackPace}.cs` `src/Data/KeptRunner.cs` `src/Modules/{RunUploadModule,RunUploadModule.Kept,TimerModule,CategoryBoardClient,OwnRunsReader}.cs` `src/Game/{ActionRecorder,AnimReader,ArmsReplica,PlayerBodyHide,PlayerLightsHide,GameHudLines,FigureLook,BodyLook,BodyLookCopy,HeldFx,HeldFxCopy,HeldSound,ScreenFx,FigureModel,ReplayBuildings,BuildingPieceReader,SampleHouses,BuildWatch,GameEvents,ItemCounter,ItemCounts,LatePass,PlayerStateReader,ReplayDraw,RibbonMesh,RunnerIdentity,WorldEvents}.cs` `src/Data/{AnimTrack,HeldFxTrack,BodyLookTrack,ScreenFxTrack,BuildingPieces,GhostBody,LaterParts,ArmCause,AttemptFormat,AttemptReader,AttemptStore,RunPack,BusEvents,FrameHold,Parked,ReplayBarTuck,Lifted,ClockText,EndgameEvents,EventNames,FirstInputGate,InputTracks,LineBuffer,LoadTimes,LssAutoSplit,LssFile,ReplayCamera,OrbitView,CheckpointMarks,MarkLabels,ItemSnapshot,ItemWords,ExtraLines,ReplayLabels,ReplayMarks,ReplayActions,ReplayBarLayout,ReplayStats,ReplayValues,RestartHold,RibbonPath,RunHistory,RunLineRules,RunRecorder,RunResults,RunTimer,RunTiming,BoardComparison,CategoryBoard,OwnRunData,RunsBoard,CategoryList,TableColumns,SiteBoard,SiteProtocol,SiteSpots,SpeedGraph,SpeedRamp,SplitSequence,SplitTable,TimerLayout,TimerText,LiveDelta}.cs` `src/Modules/PracticeModule.Replay.cs` `src/Data/ReplayWorld.cs` `src/Data/ReplayPace.cs` `src/Game/WorldPace.cs` `src/Game/{SkyReader,SkyStage}.cs` `src/Data/SkyTrack.cs` `src/Game/ReplayButtons.cs` `src/Data/ReplayBlock.cs` `src/Game/UiSound.cs` `src/Data/SpotSounds.cs` `src/Game/TerrainGround.cs` `tools/RunUnpack/` `src/Data/{WorldSet,WorldPlay,SpotGrid,PartSet}.cs` `src/Game/{WorldWatch,WorldStage,PartTable,PartWatch,PartStage,ShovedThings,SheenHide}.cs` `src/Data/{AttemptLines,LiveRunPack,RunParts,RunText}.cs` `src/Data/BagTrack.cs` `src/Game/{CursorStage,BagTree,BagWatch,BagStage}.cs` `src/Game/{HeldUpgrades,HeldUpgradesCopy}.cs` `src/Data/HeldUpgradeTrack.cs` `src/Data/{UiTrack,ReplayLines}.cs` `src/Game/{UiWatch,UiStage}.cs` `src/Data/StatDial.cs` `src/Game/{NightSwap,DialReader,DialShow}.cs` `src/Game/HeldSounds.cs` `src/Data/HeldViewTrack.cs` `src/Game/{HeldView,HeldViewCopy}.cs` `src/Data/PlayerBody.cs` `src/Game/HandBookCopy.cs` `src/Data/KeyList.cs` `src/Game/FastOut.cs` `src/Data/BodyLagTrack.cs` `src/Game/{ScreenFxShow,RunnerReader}.cs` `src/Data/SignTrack.cs` `src/Game/{PauseShow,SignWatch,SignStage,HudMarks}.cs` `src/Game/HandPointer.cs` `src/Game/SwatchCopy.cs` `src/Data/ZoneLoan.cs` `src/Game/FarViews.cs` `src/Data/EventMarks.cs` `src/Game/EventMarker.cs` `src/Data/LateCalls.cs` `src/Game/{HeldSteps,StandStill}.cs` `src/Data/BushWalk.cs` `src/Game/BushVisitor.cs` `src/Game/{ActorFire,ActorFlames}.cs` `src/Data/{KnownOnes,WakeHooks,SweepTiles}.cs` `src/Game/{WakeNotes,NavGather}.cs` `src/Data/{SortByTime,CellTrail}.cs` `src/Game/{MeatClock,FarCells,SwitchReads,SoundEar}.cs` `src/Data/BurnState.cs` `src/Game/{BurnWatch,BurnStage}.cs` `src/Game/PieceMeshes.cs` `src/Data/BuildingBox.cs` `src/Game/{ReplayAnimals,DeadDrops}.cs` `src/Data/DeadDrop.cs` `src/Data/{BookMoves,DrawTrack}.cs` `src/Game/{BookWatch,MenuTape}.cs` `src/Core/DrawTape.cs`

Segments, checkpoints, splits, ghosts, run lines, replays, results,
LiveSplit, uploads.
- Verification **B** (was A, 2026-11-30): RunCompare (29), LssFile (20), SplitTable,
  Trigger, RunHistory and more; the e2e `timed` journey; results panel,
  ghosts, replay camera, load-removed time confirmed (v0.24.241-249).
- Legibility **B** (C on 2026-12-20, back after T-1023): `RunTimerModule.Splits.cs` cut into `.Panel` / `.Body` / `.EditPage` partials, each under 1,000 lines; `PracticeRunModule.cs` 1,402 lines, the rest split
  into eight partials under 810; plugin.md and plugin-concepts.md cover it.
- Stability **A**.
- Gaps **C** (was B, 2026-11-30: T-0489, T-0502): (another segment's Go clears the red line since v0.24.257,
  T-0049); a deleted attempt leaves the list (T-0144, confirmed in game
  v0.24.262; the light site answer since v0.24.285, T-0266, confirmed in game); cave mouths log their cave
  and rope-grab is ropes only (T-0242, confirmed v0.24.262); replay
  labels done in one spot print over each other (confirmed.md,
  2026-10-04).
  The autosplitter Var Viewer values are all HUD values, dockable
  (Passengers found, Loads: T-0366, confirmed v0.24.352).
- Re-graded 2026-11-30 (weekly cleanup): Verification A -> B and Gaps B -> C: v0.24.407 shipped the practice clock stuck at 0 after every restart (the restart hold's flag never cleared; T-0497's unit test hid it, the e2e `timed` journey did not catch it); the fix (T-0502, v0.24.408) is not yet seen in game, and L1's start never firing after a restart (T-0489, P2) is open. `PracticeRunModule.cs` 1,610 and `.Splits.cs` 1,329 lines. Since 2026-10-21: T-0457 (uploads off until the runner says yes), T-0494, T-0495, T-0497, T-0500, T-0501 - all released, none confirmed yet. Back to B once T-0502 is seen in game and T-0489 is settled.
- Re-graded 2026-12-02: T-0489 closed as not reproducible (author; T-0486's box default is the remedy, the preview default is T-0536). Gaps stays C until T-0502 is seen in game.
- Re-graded 2026-12-08 (weekly cleanup): Gaps C -> B, row C -> B: T-0502's fix is confirmed in game (confirmed.md, v0.24.408) and no P1 / P2 bug is open. `PracticeRunModule.cs` is 849 lines since T-0467 moved the timing half to `RunTimerModule` (`.Splits.cs` 1,276, so Legibility stays B); T-0470, T-0472 touched it, both released. Verification stays B until the e2e `timed` journey covers a restart hold.
- Re-graded 2026-12-20 (weekly cleanup): Legibility B -> C, row B -> C: `RunTimerModule.Splits.cs` grew to 2,275 lines (registry pages T-0957, perf hooks T-0953, linked name T-0750); T-1023 splits it. T-0956 / T-0957 moved Views and the splits options onto the registry (released v0.24.483, the PC tester's before / after match passed). Back to B once T-1023 is done.

### Practice

Paths: `src/Modules/{PracticeModule,PracticeModule.Commands,PracticeModule.CommandsOnline,PracticeModule.CommandsSpots,PracticeModule.Times,PracticeModule.Edit,PracticeModule.Online,DeathModule,DeathReloadModule,PaintModule,ZoneEditorModule}.cs` `src/Game/{PaintDraw,SurfaceProbe}.cs` `src/Data/{PaintSet,DepthMath,CaveRules}.cs` `src/Data/SpotEdits.cs` `src/Modules/CommunityModule*.cs` `src/Core/{PracticeState,ConfirmBox}.cs` `src/Data/{ConfirmAsk,SaveKeyRule,CheckpointOrder,OnlineSpots,OnlineRunFile}.cs` `src/Game/{AreaReport,DeathHooks,DeathTools,FastBuild,ItemCapPatch,LogStore,LogStoreTables,PlayerTeleport,SlotReload,ZonePreview}.cs` `src/Data/{DeathPlan,PracticeTimes,EditDebounce,HeldReport,ItemCaps,SafeFile,SegmentBundle,SegmentFormat,SegmentLibrary,Segments,SpotUploadStatus,StartStrip,TabOrders,ZoneBuilder,ZoneDisplay,ZoneEditorLegend,ZoneSwitch}.cs` `src/Data/TriggerKinds.cs`

Spots and their editor, teleports, Go / Restart, death reload and revive,
sharing and website spots, the gameplay mods ("ON NOW").
- Verification **A**: DeathPlan, SegmentFormat, PolygonZone, ZoneDisplay,
  the e2e `launch` and `restart` journeys; confirmed
  by the author and runners since v0.19.
- Legibility **C**: `PracticeModule.cs` 3,264 lines (the editor, Go,
  Restart, the Import view and the restart flow of savestates in one file;
  +430 since 2026-10-07). The paint tool (T-0219) is its own module.
- Stability **A**.
- Gaps **B**: Megan's health bar vs her death (T-0085); reload-on-death
  parity (T-0041); paint's known limits (gotcha 110: far pool rocks
  fixed in v0.24.376 by T-0352, the 8 % cut band's trade, old strokes on rock spheres vanish,
  +2.2 ms a frame while painting - accepted by the author 2026-10-15);
  the death default (T-0316). Released, not yet confirmed: paint (T-0219), Keep
  loaded (T-0212), the Import view (T-0254, T-0307).
- Re-graded 2026-11-30 (weekly cleanup): `PracticeModule.cs` now 3,495 lines (+231). Since 2026-10-19: shape buttons keep the trigger's place (T-0486), own-spot Share (T-0495), the checkpoint-while-timing throw fixed (T-0501), live-session setup commands (T-0500) - released, not confirmed; the zone editor mode (T-0492) is blocked. Grades unchanged (C).
- Re-graded 2026-12-20 (weekly cleanup): T-0957 drew the Practice EDIT rows from the registry (v0.24.483, matched in game); `PracticeModule.cs` 3,093 lines (was 3,627). Grades unchanged.

### Run mode

Paths: `src/Modules/RunModeModule*.cs` `src/Modules/RunsTabModule*.cs` `src/Modules/RunUploadModule.Attempts.cs` `src/Core/{RunMode,IRunStart}.cs` `src/Game/{AuditWatch,ClipWatch,ExternalModWatch,MoveWatch,RunIntegrity,GameSave,RunReset,RunStartLoad,NewGameStart,LoadingLook,SpeedRead,CoopGame,CoopRunStart}.cs` `src/Data/{SpeedCheck,SpotStart,RunPreset,PlaneSites,CoverInput,LoadingLayout,LoadingSweep,NewGamePick,PresetServe,AttemptChain,AttemptOwners,ExternalMods,MoveDetector,PlatformPatches,RunAudit,RunCategory,RunReport,RunReportFiles,RunStartCheck,SentAttempts,SpawnMap,RunsTabLines,RunMarks,NotValidWords,NestedLoad,CoopRun}.cs` `tools/RedTeamProbe/` `tools/ParitySampler/` `scripts/parity-side.py` `scripts/parity-drive.py` `scripts/parity-compare.py` `docs/run-mode.md` `src/Modules/RunUploadModule.Hold.cs` `src/Modules/SrcSendModule*.cs` `src/Core/IMenuBox.cs` `src/Data/{SrcSend,JsonLite}.cs` `src/Data/{SrcEdit,SrcAlerts}.cs`

- Verification **A**: MoveDetector (36 + 21 physics), RunAudit,
  RunCategory, RunReport, AttemptChain, SpeedCheck; the e2e `runmode`
  journey; confirmed v0.24.241; the run / swim speed flag (T-0413)
  confirmed v0.24.392.
- Legibility **B** (was A, 2026-12-13: `RunsTabModule.Layout.cs` 1,390 lines): docs/run-mode.md;
  its gotchas carry checks.
- Stability **A**.
- Gaps **B**: integrity holes, all P4 and waiting on the author's design
  call (time scale T-0109, hashing the file not the loaded assembly
  T-0111, BepInEx patches skipped by assembly T-0112); the move events
  wait on in-game checks (T-0115..T-0118); the run report misses some
  movement tech (T-0243, P2 - detection not built yet, research first,
  not a broken path); the ModAPI / external-mod flags released in
  v0.24.288 (T-0295, T-0308), not yet confirmed.
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-21 only T-0457 (attempt sending off until the runner says yes) touched it; T-0243 is still the open P2 research. Grades unchanged.
- Re-graded 2026-12-02 (loop R-0041): grades held. T-0535 (HUD line one line, v0.24.430), T-0530 (game clock in the step line, v0.24.431) and T-0537 (its excuse tested, v0.24.432) all confirmed in game. Open: T-0533 (vanilla-parity gate, plan approved, sampler to build) and T-0536 (official runs without zones, author 2026-12-02).
- Re-graded 2026-12-02 (T-0533 rounds 1-2): grades held. The parity tooling (tools/ParitySampler, parity-side / -drive / -compare.py; 7 + 23 script tests, lint guards, checker accept twice) is built and its vanilla pipeline proved live (P1 x3, P2 x3, A/A); no T vs V result yet - the tool side waits on T-0469's start.
- Re-graded 2026-12-03 (T-0533 round 3): grades held. First T vs V: the tool side starts from a preset run spot (P1 x3, P2 x2, P3, P4 x2, P6 vs same-day vanilla); one real difference found (T-0551: an in-game reset keeps the old game's event subscriptions), one to check (T-0550: user id / slot after a run start); random systems wait for the campaign's n.
- Re-graded 2026-12-08 (weekly cleanup): T-0474 (no official run while the practice file is loaded, the report's practicepack line), T-0554 (Race: Reset run on death), T-0551 and T-0552 (in-game reload fixes), T-0469 (run spot through the game's own load, confirmed) and T-0533 round 3's fixtures and parity scripts; `RunModeModule.cs` 548 lines. T-0474 awaits forest-tester. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): T-0947 / T-0949 (the new-game cover), T-0953 / T-0967 (the performance summary a run carries, CPU / graphics split), T-0791 / T-0792 closed (the opening's fast-forward stays); released, the post-release smokes pass. Grades unchanged.
- 2027-01-01 (T-0644 closed, no wide review, so Reviewed stays): run marks seen in game on version 545, by the bridge through a cave and by real keys with the run file alone, the site returning them. Grades unchanged.

### Information tabs

Paths: `src/Modules/{CollectiblesModule,InventoryModule,InventoryToolsModule,MapModule,RunInfoModule}.cs` `src/Game/{AslValues,RestoreClock,DrawingsReader,InventoryReader,MapRelief,NatureGuideReader,PlayerParts,PassengerReader,PlaneSite,SurvivalBookReader}.cs` `src/Data/{BookWords,CollectionList,HudLines,ItemSearch,ItemValues,HundredLayout,HundredFit,HundredPercent,HundredRows,HundredTimerLines,PickupNotice,RollingNumber,MapView,ReliefImage,Watermark,PanelRoom}.cs` `src/Core/RollDraw.cs` `collectibles/` `src/Assets/` `scripts/bake-spawn-map.py`

HUD readouts, inventory, the 100% checklist, nature guide, To Do list,
the Map tab.
- Verification **B**: MapView (19), HudLines, ItemTrack tests; the e2e
  `tabs` journey takes shots but asserts nothing about their content; the
  Map tab and inventory confirmed over the bridge (v0.24.245).
- Legibility **B** (was A, 2026-12-20): in plugin.md's file map; `CollectiblesModule.cs` 1,177 lines, the rest under 910
  (`MapModule.cs` 837 after T-0332).
- Stability **A**.
- Gaps **B**: the in-game map rotated 180 degrees (T-0341, P3); the Map
  tab's slate look (T-0332) released in v0.24.302, not yet confirmed by a
  non-maker; the relief's coast reads faint at map scale. The Map key (T-0255) and the
  Inventory filter (T-0289) released in v0.24.288, not yet confirmed.
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-15: Map tab category colours (T-0364), ASL var viewer (T-0366), checkpoint label names (T-0407) confirmed; the map's 180-degree turn is done (T-0341 confirmed); the held-marks read (T-0398) and the Checkpoints status line (T-0401) released, not confirmed. Grades unchanged.
- Re-graded 2026-12-08 (weekly cleanup): T-0474 moved the inventory tools to the practice file, T-0557 hides the Flight / Boost HUD lines in Release, T-0535's one-line run HUD line confirmed, T-0465 module kinds. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): Legibility A -> B: `CollectiblesModule.cs` is 1,177 lines (533 on 2026-12-13). Row stays B. T-0955 moved GAME's WORLD and ITEM CAPS to the registry.

### Plugin core and UI

Paths: `src/Plugin.cs` `src/CLAUDE.md` `tests/CLAUDE.md` `src/Core/{RanClock,MenuRows,MenuRows.Kit,BepLog,CrispText,CursorController,HotkeyMap,ModeKeys,ModeHud,ModeTitleDetail,KeyRow,KeyHints,OverlayFeatures,ReplayShow,HudBuilder,HudLineTips,HudSettings,HudWidgets,HudWidgets.Items,HudWidgets.Pages,HudWidgets.Profiles,HudWidgets.Snap,EditRows,IHudElement,IRunTimer,Lifecycle,ModuleContext,ModuleHost,ModuleProfile,ModuleServices,SettingsRegistry,NetworkSwitches,Notice,NoticeView,TitleLineView,OverlayModule,IModulePack,PracticePack,UiKit,UiText,UiFont,WinPx,Dropdown,FlatBar,BlockFrame,HoldRing,GameWindow,Chevron,Icons,ItemChoices,HudWidgets.Rows}.cs` `src/Practice/` `src/Data/PracticePackRules.cs` `practice/` `src/Modules/{SettingsModule.Pages,MainWindowModule,MainWindowModule.Focus,MainWindowModule.Menu,MainWindowModule.Features,SettingsModule,InputOverlayModule,GameControlsModule,DisplayModeModule,OptionMenusModule}.cs` `src/Game/{PadInput,CursorShield,FastField,PauseBlur,TitleMenuHide,InputReroute,ExtraBindingMaps,GameActions,GameBridge,GameInput,PauseMenuEntry,MenuShield,PlayerRef,TitleBuildLabel,DisplayModeOption,OptionMenus,OptionMenus.Sensitivity,TintPictures}.cs` `src/Data/{PadNav,FocusLight,CursorHandback,OverlayFeatures,TabLabels,TabKeep,SettingCatalog,BoxLines,CaretEdit,CaretBlink,RemapWords,FreshSlate,PlacedRow,FreeTimer,PauseEndGrace,SettingsPages,IDataLog,FolderStamp,ExtraBindings,KeyText,KeyGroups,HudTrend,HudLayout,EditHudLayout,GreyHint,AskBoxLayout,DropdownMath,InputActions,InputLayout,KeyBlock,HudProfile,HudGate,CutMemo,TitleLine,ProfileUnits,HudSnap,WindowRects,MenuFrame,BlockScroll,ListWindow,ListPick,ReleaseSwallow,PageGrouping,TextMemo,TextOutline,TrailClip,CometPath,UiPalette,UiScale,PauseBack,ModeEsc,OptionsBack,ClickShield,PauseMenuLayout,FuzzyFind,KeyNames,KeyChord,KeyModes,KeyRowLayout,BindMigration,ModeTitleFit,ModeKeyText,HoldGuard,SecondClick,RingPixels,DropdownFilter,HotkeyGate,DisplayModes,OptionRows,GameSliders,MouseSensitivity,ChevronImage,IconImage,TintArtMath,NoticeRules,NoticeStack,NoticePlace,RowLight,SettingText,ColumnSplit,TextContrast}.cs` `ForestOverlay.csproj` `src/Data/ForestOverlay.Data.csproj` `src/Core/LitRow.cs` `src/Core/CommandSet.cs` `src/Modules/{GameConsoleModule,CommandLineModule,CommandLineModule.Own}.cs` `src/Game/{GameConsole,ConsoleCode}.cs` `src/Modules/CommandLineModule.HudKeys.cs` `src/Core/HudWidgets.Typed.cs` `src/Data/{CommandLine,CommandRunner,CommandSession,OwnCommands,ConsoleCommands,LineEdit,SettingNames,KeyActions,RunWords,LineHeldKeys}.cs`

The module host, window and tabs, hotkeys, cursor, input block, HUD
builder, notice, settings, the reflection helpers.
- Verification **B**: PageGrouping, TextMemo tests; `lint.py` label20 and
  alloc; the e2e `tabs` journey's shots are for eyes; the look is the
  author's (author-eyes).
- Legibility **B** (was A, 2026-11-30: `InputOverlayModule.cs` 1,314): plugin.md *UI* and *Where things live*, src/CLAUDE.md;
  `ModuleHost.cs` 557 lines.
- Stability **A**.
- Gaps **B**: the overlay redesign (T-0482, pause entry, three modes (legacy since T-2190),
  search, HUD snaps) confirmed in game on real input 2026-12-09 (v0.24.444;
  not checked: run file alone, gamepad), its window-mode tab bodies still
  open (T-0584, now the follow-up T-0593, closed in game 2027-01-02); grades unchanged. The input
  overlay (T-0302) confirmed by a SendInput hand test 2026-12-12 (v0.24.460);
  overlay allocation in play ~170 KB/s filed as I-0067; grades unchanged. The redesign merged and released in v0.24.288 (T-0025
  confirmed); crisp text at 2560x1440 released in v0.24.289 (T-0333,
  waits on a non-maker check); the cursor re-check (T-0024) confirmed in game 2026-11-30, with the
  settings / Edit HUD / inventory fixes (T-0020, T-0023, T-0259..T-0264,
  T-0289, T-0303, T-0317, T-0398); grades unchanged;
  forest-ux's P3 follow-ups (T-0320..T-0325, T-0335, T-0342). The
  2026-10-14 cleanup's unused members are gone (T-0347..T-0349 in
  v0.24.368..370; T-0346 was stale). Input overlay polish T-0442..T-0446 confirmed
  in game (v0.24.378..379, 2026-10-21), T-0447 and T-0357 (key
  labels 15 pt) in v0.24.380..381; grades unchanged.
- Re-graded 2026-11-30 (weekly cleanup): Legibility A -> B: `InputOverlayModule.cs` is 1,314 lines (over 1,000). Since 2026-10-21: the one-time send question dialog (T-0498), the restart hold (T-0497, T-0502), the live connection's guard (T-0490) - released, not confirmed; the simpler HUD and window are planned (T-0482).
- Re-graded 2026-12-16 (T-0767): the search menu's rows moved to `Data/SearchIndex` (tested) with a module hook (`OverlayModule.AddSearchEntries`, none yet); no change a runner sees. Grades unchanged.
- Re-graded 2026-12-16 (T-0772): the hidden Panels mode keeps its places in `panels.txt` (`Data/PanelLayout`, tested); the default window unchanged. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): The settings registry (T-0954..T-0958, T-0964; SettingCatalog / SettingText tests) now draws every Settings page, Views, Edit HUD and Practice EDIT; box corners (T-0962 / T-0963) and the ESC cap (T-0969). `SettingsRegistry.cs` 1,088 lines. Each rebuilt page still owes the in-game re-match vs its mock (decisions.md *Settings registry*). Grades unchanged.
- Re-graded 2026-12-24 (T-2190): the panels and search modes are gone (1,100 lines); the Runs tab's old layout went after them (T-2193, about 900 lines). Grades unchanged.
- 2026-12-31, for T-0606 only: the tool switch brings back one game with Steam open and with Steam
  closed (released v0.24.542, in game). The grades are left as they are; the rest of the row was not looked at.

### Performance and loads

Paths: `src/Modules/GameFixesModule.cs` `src/Game/{InventoryFrameRate,InventoryCamHold}.cs` `src/Core/{PerfFeed,PerfMonitor,ProcessCores,StallWatch}.cs` `src/Game/{AllocationTracker,FinishFrame,FinishMemory,RunMemory,AllocSeam,CameraTrim,CaveMapFade,LengthCalls,FrameTimer,GameLoading,GarbagePatches,GameProfiler,LeakedThreads,LoadTiming,LoadWaitSpeed,LoadWatcher,MemoryCensus,PathPoolCleanup,PerfPatches,PerfReads,RenderProbe,RestoreGarbage,StaleSubscribers,TitlePrefabs,WatchCost}.cs` `src/Data/{CamHoldRule,CoreMask,FinishFrames,FixRule,FrameTimeline,LoadWait,MeasurePlan,LogFollower,NavBatchRule,OceanKeyMemo,OncePerLoad,PerfSampler,PerfSummary,ProfileTable,SlowFrames,StepBytes,SweepTurn,SweepWindow,TerrainCells}.cs` `scripts/{launch-with-args,native-callers,profile-timeline,sample-stacks,crash-facts,symbolize-crash}.py` `tools/GcHammer/`

- Verification **B**: FrameTimeline, ProfileTable, LoadTimes tests; the
  `Perf` / `Frame` / `Load timing` lines read by hand; idle garbage and the
  load leak confirmed (v0.23.3-7, v0.24.244); the e2e `launch` journey
  loads but measures nothing; the post-load heap A/B (T-0034) confirmed
  live 2026-10-18; T-0203 (four garbage patches) A/B-measured and
  confirmed live 2026-10-19 (T-0198, ParticleCam, is out again: T-2211).
- Legibility **B**: `PerfPatches.cs` 1,056 (2026-12-13; was 1,159) (over 1,000 since T-0072 /
  T-0277), `MemoryCensus.cs` 765; all seven performance gotchas are
  judgement.
- Stability **A**.
- Gaps **B** (2026-12-13, after the v0.24.466 check: T-0702 cut the idle allocation to +1.7-2.4 KB/s, confirmed in game; it was C that day while the overlay allocated ~165-270 KB/s idle in play, most of it the problem
  report module, T-0702 P2; was B since 2026-10-14). Before: (was C; 2026-10-14: no crash of ours is open - both crashes
  are the game's / engine's and closed, Unity's own errors now logged by
  T-0276 - and the hitch tasks T-0202, T-0274, T-0275 and the surface off
  in caves, T-0277, are released). The history: the title-load native
  crash is the game's (T-0143 closed:
  LOD_SimpleToggle, 0 in 26 repeats; e2e watch T-0189); the render-thread
  texture-upload crash is the engine's too (T-0190: font glyph clear on a
  texture whose create failed; its cause unlogged - T-0276 parked); the
  Go / auto-restart hitch fixed (T-0184, v0.24.269), left: a Go inside the
  endgame (T-0274) and the practice-mode toggle (T-0275); garbage in play
  measured (T-0033: 50-150 KB/s, half Unity's; the small game patches
  wait on the author, T-0203; the restart loop's ~40 MB a Quick load, T-0202, and the
  strings' source open); the old world held after a load fixed (T-0034, v0.24.342-343: the A* path
  pool and our drawings view; heap flat over 4 Full loads); the census hitch
  check (T-0048); raw FPS (T-0030 done: no safe camera cut; T-0199 done: no safe main-camera
  draw cut, the in-cave surface parked for the author; T-0031, T-0032).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-19 only the cave-6 surface fix (T-0485, released, not confirmed); `PerfPatches.cs` 1,169 lines; the move of the leak fixes to an always-on module is planned (T-0458). Grades unchanged.
- Re-graded 2026-11-30 (loop R-0034): T-0458 moved the leak fixes and PerfPatches into the always-on `GameFixesModule` (v0.24.409; smoke passed, fix and prune lines confirmed in game by forest-tester)
- Re-graded 2026-11-30 (lane 2 loop R-0036): T-0504 (v0.24.413) closed the restore's asset-sweep race with `Data/SweepWindow` (tested) - confirmed in game (no sweep on warm loads or the 0.38 / 0.6 s race, A/B with the switch off, cave entry still sweeps); follow-up T-0509. Grades unchanged.. Grades unchanged (`PerfPatches.cs` still over 1,000 lines).
- Re-graded 2026-12-08 (weekly cleanup): the experimental patches are gone (T-0473, confirmed), the sweep window closes on a failed restore (T-0509, confirmed), the subscriber prune runs without SavestateModule (T-0471, released), Perf / System / Stall ship in Release (T-0472). Grades unchanged.
- Re-graded 2026-12-12 (open-list review): the census hitch check (T-0048, an old build's check) was dropped; load and gameplay performance is T-0534's (profile, then state-neutral speed-ups). No code changed. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): T-0953 runner performance sampling and T-0967's CPU / graphics split (FrameTimeline, PerfSummary tests); T-0612 arm U ruled the update check out (0/501 vs 1/526). `PerfPatches.cs` 1,089 lines. Grades unchanged.

### TAS and trajectory

Paths: `src/Modules/TasModule.cs` `src/Game/{TasInput,TrajectoryView}.cs` `src/Data/{TasRecording,Trajectory}.cs`

- Verification **B**: TasRecording, Trajectory tests; record / replay and
  the trajectory preview confirmed once (v0.24.241); no e2e journey.
- Legibility **B**: plugin.md's file map and plugin-concepts.md cover TAS
  record / replay and the trajectory preview (T-0145, 2026-10-08).
- Stability **A**.
- Gaps **B**: the preview is off where a jump clips an edge (T-0088); TAS
  is exploratory (T-0038); its key sits away from its switch (T-0322).
  Unchanged since 2026-10-08 but for the checkbox look (T-0021).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-14 only the text crispness (T-0360) and the input overlay's raw-key source (T-0361) touched its files. Grades unchanged.
- Re-graded 2026-12-08 (weekly cleanup): only T-0465's module kind and T-0472 (TAS is Dev-only) touched it. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): Only T-0822's shared edit since. Grades unchanged.

### Dev tools

Paths: `src/Modules/{CaveBlockersModule,DebugViewModule,ViewsPreview,DeveloperModule,DumpModule,ExplorerModule}.cs` `src/{GameDumper,TypeExplorer}.cs` `src/Game/{AerialCapture,AnimProbe,CaveBlockers,DebugDraw,DebugViews,FsmExport,Fullbright,Noclip,PreviewScene,TerrainDump,WorldDump}.cs` `src/Core/PreviewRig.cs` `src/Data/{VolumeFilter,ViewsPages,GoToText,FlySpeed,BrightLevel,LandingSearch,ViewsLayout,ViewsPreviewMath,PreviewRigMath,DumpText}.cs` `tools/ILScan/` `tests/ILScan.Tests/`

Debug views and freecam, the explorer, dumps, the FSM / terrain / world
exports, the offline IL scanner.
- Verification **B**: used in every research session; freecam confirmed
  by the author (v0.17.0); VolumeFilter tested.
- Legibility **B**: `DebugDraw.cs` 1,094 (also draws run lines and
  markers; the GPU mesh-collider wireframes, T-0367); ILScan is documented in game-notes and plugin.md.
- Stability **B**: ILScan's modes, errors and cap run in CI over a
  fixture assembly; the FSM export's value text and the dumps' cleaners
  are `Data/DumpText` with tests (T-0146). The game-walking parts of the
  dumps are proved only by use.
- Gaps **A**. Since 2026-10-09: the Developer tab gathers the dev
  features (T-0226), the stall watch names a hang (T-0284, released); since 2026-10-16 mesh colliders draw as wireframes, confirmed in game v0.24.315 (T-0367).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-16: `DebugDraw.cs` 1,200 lines (run-line labels T-0384, the multi-line run lines T-0374, collision view T-0390, all confirmed); the Dev-only build is planned (T-0472). Grades unchanged.
- Re-graded 2026-12-08 (weekly cleanup): T-0472 builds the dev tooling only in the Dev configuration (released); T-0474 moved the debug drawers, free camera and aerial capture to the practice file; T-0470 reaches them through the context. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): T-0956 moved Views' RUN LINES / REPLAY to the registry; `DebugViews.cs` 1,222 lines. Grades unchanged.

### Bridge, e2e and QA

Paths: `tests/rounds/` `scripts/{all-blueprints,replay-showcase,fake-src}.py` `src/Modules/{BridgeModule,PracticeBridgeModule,LiveLinkModule,ProblemReportModule,QaModule}.cs` `src/Game/{BuildProbe,InputInject,InputSeam,ObjectProbe}.cs` `src/Core/{LogKeeper,ReportFiles,UnityErrorLog}.cs` `src/Data/{BridgeChoice,BridgeCommand,BridgeSetup,CrashFolders,InjectedInputs,LiveGuard,LiveLink,LiveSteps,LogArchive,ProblemReports,ProblemZips,QaList,UnityLogFilter,ZipReader,ZipWriter}.cs` `tools/BridgeMcp/` `tests/e2e/` `scripts/{build-mcp,check-no-bridge,e2e,game-copy,game_root,read-report,sendinput}.py` `scripts/bridge.sh` `qa/` `docs/bridge.md`

- Verification **A**: BridgeCommand, BridgeMcp, GpuFault, InjectedInputs, QaList,
  ZipWriter, LogArchive tests; the bridge drives every in-game test and the
  e2e suite runs it end to end.
- Legibility **B** (was A, against the table: a file over 1,000 lines):
  docs/bridge.md, docs/log-lines.md (generated); `Tools.cs` 1,049 and
  `ObjectProbe.cs` 1,050 lines.
- Stability **B**: every script test runs in CI (T-0147); the e2e suite
  runs only locally (it needs the game): release smokes clean through
  v0.24.289; Unity's errors and crash folders now land in the session
  log (T-0276).
- Gaps **A**.
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-18: the live connection (plugin T-0490, guard T-0496, setup commands T-0500 released; BridgeMcp remote mode T-0491 built), e2e hygiene and sendinput fixes (T-0448, T-0449 confirmed). `Tools.cs` 1,259, `ObjectProbe.cs` 1,177, `BridgeModule.cs` 1,107 lines. The bridge's `press` does not reach Rewired - releasing a hold needs `scripts/sendinput.py`. Grades unchanged.
- 2026-12-04 (T-0472, built): the bridge, live session, probes, dumpers, profilers, census, QA module and the Developer tab (with TAS and the trajectory preview; author, 2026-12-04) are built in the `Dev` configuration only, while the Perf / System / Frame lines and the Stall dumps ship (csproj `DevSources`, a `lint.py` check that every entry exists, CI builds both); e2e and the MCP server need a Dev build, and `status` names a build with no bridge. Grades unchanged until it is released and the smoke runs on a Dev build.
- Re-graded 2026-12-08: BridgeMcp remote mode (T-0491) and the `log` tool's line cap (T-0538) confirmed. Gaps **B** (was A, against the table: an open P4 bug): the e2e restore journey fails before any restore - no cuttable bush at its Slot 1 spot (T-0555, held until after the refactor). `Tools.cs` 1,277, `ObjectProbe.cs` 1,185 lines. Grade unchanged (B).
- Re-graded 2026-12-20 (weekly cleanup): T-0958 added the bridge `setting` command (read / set any declared setting); T-0910 / T-0921 drawing reads. Grades unchanged.
- 2026-12-31, for T-0555 only: the restores journey finds its bush again and passes on a Dev build of
  d8226e1c0 (test copy 2, slot 5). The grades are left as they are; the rest of the row was not looked at.

### Release and updater

Paths: `src/Core/{UpdateChecker,UpdaterInstaller,WebRequest}.cs` `src/Game/{ModApi,SteamState}.cs` `src/Modules/UpdateModule.cs` `src/Data/{ReleaseHashes,ReleaseJson,ProfileSwitch,ShippedData,UpdateStaging,UpdateView,ChangeLines,UpdateUrls,StallTimeout}.cs` `patcher/` `site/ForestSite/wwwroot/install.ps1` `scripts/{bump.py,deploy.ps1,promote.py}` `.github/workflows/build.yml` `CHANGELOG.md` `docs/areas/release.md`

- Verification **A**: ReleaseJson (16), UpdateStaging (8), UpdateUrls (18:
  the GitHub addresses unchanged, the Dev base override), `test_bump.py`;
  `lint.py` versions + the pre-push tag check; CI attaches the DLL; the
  release skill's e2e smoke installs it through the updater.
- Legibility **A**: docs/areas/release.md.
- Stability **A**: `test_bump.py` runs in CI with every script test
  (T-0147, 2026-10-08).
- Gaps **A**: the old-install problems are documented for runners
  (release.md *Known issues*), nothing open (2026-10-14: the changes
  since are release bumps, v0.24.270..289).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-14: release bumps v0.24.289..408 (`CHANGELOG.md` 2,696 lines, a log, not code); no updater bug open; the stable channel and SHA check are planned (T-0475). Grades unchanged.
- Re-graded 2026-12-09 (T-0475, v0.24.441): every tag a pre-release, the stable channel promoted by hand (`scripts/promote.py`), every download hash-checked (`Data/ReleaseHashes`, tested; `test_ci.py` parses the workflows); smoke 2/2. Grades held (A); the in-game hash check first runs on the next release.
- Re-graded 2026-12-20 (weekly cleanup): Only version bumps and shared files since (v0.24.479-483 released with post-release smokes). Grades unchanged.

### Site app

Paths: `site/CLAUDE.md` `site/nuget.config` `site/ForestSite/*` `site/ForestSite/GameCode/` `site/ForestSite/wwwroot/{account.js,admin.js,app.js,attempt.js,category.js,compare.js,home.js,index.html,install.js,items.json,old.css,practice.js,replay.js,replaymap.js,spot.js,style.css}` `site/deploy/` `.github/workflows/site.yml` `scripts/site-smoke.py` `docs/website.md` `docs/areas/site.md`

Spots, runs, attempts, categories, admin, the API, the PB webhook.
- Verification **A**: 180 tests (Api, Attempt, Category, ...); the browser smoke
  in CI before every deploy; deploy-watch's live check.
- Legibility **B** (was A, 2026-11-30: `Attempts.cs` 1,037): docs/areas/site.md -> website.md sections; files
  under 1,000 lines then (`Attempts.cs` 983, `admin.js` 896).
- Stability **A**.
- Gaps **B** (was A): the Discord PB post fixes are built and wait on
  their check (T-0285..T-0288, P3-P4); the security audit's fixes are in
  (T-0084, built) and its open questions are filed as T-0304.
- Re-graded 2026-11-30 (weekly cleanup): Legibility A -> B: `Attempts.cs` is 1,037 lines (over 1,000) and docs/website.md 1,220. Since 2026-10-14: the run bundle cap (T-0399), green-only official boards (T-0456, built), the live relay (T-0488, built), own-spot Share (T-0495); amber approval waits (T-0484). Grade unchanged (B).
- Re-graded 2026-12-02 (loop R-0041): grades held. Attempts.Implausibles gained GameClockAhead and GameClockMissing (T-0530, tested both ways, confirmed on a real log); the deploy was not watched (no VPS key on this machine), the site answers 200.
- Re-graded 2026-12-08 (weekly cleanup): only install.ps1 (the updater carries the practice file, T-0474), website.md and the read-only VPS user's scripts changed. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): T-0953 / T-0967 added the admin Performance tab and the frame-time section (site tests), T-0750 the linked runner name; `Attempts.cs` 1,740 lines. Grades unchanged.

### Site maps and 3D world

Paths: `site/ForestSite/wwwroot/{map.js,map3d.js,world3d.js}` `site/ForestSite/wwwroot/terrain/` `site/ForestSite/wwwroot/vendor/` `scripts/{aerial-bake,aerial-upload,cave-bake,terrain-bake,world-extract,world_pack,world_checks,site-look,site-measure}.py`

The photo map, caves, the 3D world and the export / bake pipeline.
- Verification **C**: checked by eye (gotcha 68: render the page and
  compare with a game shot); the 2026-10-01 map items and the 3D lab /
  Cave 6 / texture packs wait on the author's look (T-0061, T-0062); the
  smoke loads the pages, not the picture.
- Legibility **B**: `map3d.js` 1,216, `world3d.js` 1,067; website.md
  *The photo map* / *The 3D world*; 19 site gotchas, 16 judgement only.
- Stability **C**: the bake / export scripts have not run since their two
  checks went in (duplicate placements, near-black textures:
  `scripts/world_checks.py` + tests); the next real export proves the
  wiring and the near-black threshold (T-0191).
- Gaps **B**: the exact world is planned work (T-0086).
- Re-graded 2026-12-08 (weekly cleanup): since 2026-10-08 only `scripts/aerial-bake.py` (T-0461: the bridge reaches modules by Id) changed. Grades unchanged (C): T-0061, T-0062 still wait on the author's eyes, T-0191 on a real export.
- Re-graded 2026-12-20 (weekly cleanup): Only T-0536's shared edit since. Grades unchanged.

### Bot

Paths: `bot/` `.github/workflows/bot.yml` `docs/knowledge-bot.md` `docs/areas/bot.md`

- Verification **A**: 53 tests; the CI eval on 7 questions after each
  deploy, the full eval by hand (bot.yml dispatch, T-0141); deploy-watch's
  live check; the /admin Bot tab's live settings confirmed (T-0028).
- Legibility **A**: bot/README.md, bot/CLAUDE.md, docs/areas/bot.md;
  files under 320 lines.
- Stability **A**: the tests are deterministic; the eval is warn-only and
  skips busy answers (gotcha 94).
- Gaps **B**: the 2026-10-08 full eval (285/353, 80.7%, 0 busy) proved
  short answers stay short (T-0090: 4 of 5 within their limit); two
  regressions (fall-how, categories-bombs-normal, T-0207) and three
  weak answers (T-0209) are open. A model timeout rests the model like a
  503 (T-0156, confirmed live).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-08 only the pre-commit CI check (T-0427) touched it; the bot is paused (author, 2026-10-10). Grades unchanged.
- Re-graded 2026-12-08 (weekly cleanup): only bot.yml (T-0480: read-only CI builds, pinned actions) and bot.md (the VPS's read-only user) changed; the bot is paused. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): Only T-0536's shared edit since; the bot is paused (decisions.md *Knowledge bot*). Grades unchanged.

### Knowledge

Paths: `knowledge/` `docs/game-notes.md` `docs/fsm/`

The cards, glossary and eval questions; the confirmed game notes and FSM
exports the bot reads.
- Verification **B**: the KnowledgeTests lint over every card; the full
  eval scored 81.5% (260/319, 80 questions, flash-lite on CI, 2026-10-07 -
  docs/bot-reviews/2026-10-07.md) - a model judges, a person has not
  re-checked since.
- Legibility **A**: knowledge/README.md (format, `[runner]` /
  `[inferred]` labels, the research queue).
- Stability **B**: the eval spends the free quota shared with the live
  bot, so CI runs a 7-question subset only.
- Gaps **C**: guesses stated as fact in runner answers (T-0163, P2, from
  the knowledge-testing channel); wrong / missing top-runner facts
  (T-0158, P2) - both built, waiting on a check; low scorers in the full
  eval (T-0168); eleven research items (T-0098..T-0108). All bot work is
  held (bot paused, author 2026-10-10); since 2026-10-07 the changes here
  are game-notes entries from plugin research (now 4,332 lines, a
  reference read by section).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-14 the changes are game-notes entries from plugin research (docs/game-notes.md now 5,401 lines, a reference read by section); the bot is paused, T-0158 / T-0163 still wait on their check. Grades unchanged (C).
- Re-graded 2026-12-08 (weekly cleanup): game-notes gained the plugin research of T-0464, T-0468, T-0469, T-0487, T-0531, T-0533, T-0551, T-0554 and T-0474's moves (all confirmed from IL or live); no card changed, the bot is paused. Grades unchanged (C).
- Re-graded 2026-12-20 (weekly cleanup): game-notes.md gained T-0532, T-0614, T-0791 / T-0792 and T-0949 findings. Grades unchanged.

### Harness

Paths: `scripts/{agent-cost,audit,cleanup,coop-pair,coop_checks,lint,log-catalogue,loop,merge-keepboth,page_measure,play-round,prepush,round_site,runner-file,session-start,tasks,thread-check,unity_prefs,watch-deploy,window-size}.py` `scripts/mock-pages.js` `src/Core/TextProbe.cs` `src/Data/TextInk.cs` `scripts/lint-baseline.txt` `scripts/audit-ignore.txt` `scripts/hooks/` `.claude/` `.githooks/` `.mcp.json` `CLAUDE.md` `docs/harness.md` `docs/quality.md` `docs/areas/workflow.md` `docs/areas/cloud.md` `scripts/play-hands.py` `scripts/slot_look.py` `scripts/keep-saves.py`

The task file, the loop, lints, hooks, skills, agents, session start, cleanup.
- Verification **A**: tasks, loop, lint, hooks, session and log
  catalogue tests in CI; `tasks.py check` in CI.
- Legibility **B**: docs/harness.md is ~960 lines of plan and status
  together; workflow.md is the working copy.
- Stability **A**: every scripts/tests file runs in CI (T-0147); task-file
  writes take a lock and replace the file atomically (T-0197, T-0201;
  200/200 writes kept under 8 writers).
- Gaps **B**: every checkable gotcha has its check (T-0123..T-0135,
  2026-10-08; T-0192, T-0193 confirmed); Stage B not built (T-0016,
  its wait date passed, the loop still changed 10-11 / 10-15 - author's
  call); the first monthly review ran 2026-10-08 (Simplification log),
  the weekly cleanup twice; the cost work is confirmed (T-0113, T-0319:
  main input 9.0M a session from 14.3M, start 65k from 73k; 2026-10-15)
  and the checker brief re-runs every script test (T-0007); the research
  / build split (T-0311) waits on its third researcher run (tail 27% from
  46% so far); the framework benchmark is held until 1-2 reviews after
  them (T-0334).
- Re-graded 2026-11-30 (weekly cleanup): Since 2026-10-19: `scripts/tasks.py` 1,242, `lint.py` 1,065, `loop.py` 1,041 lines; loop chains run (C-0004); BridgeMcp's remote mode (T-0491) built; CI's build / release split planned (T-0480). Grades unchanged.
- Re-graded 2026-12-02 (T-0533 handoff): since 2026-11-30 lint.py gained the ParitySampler guards (no Harmony / Assembly-CSharp under tools/ParitySampler, kept out of the release; test_lint Parity) and Kind baselines (T-0465), watch-deploy.py reads site.yml `paths:` (T-0477); `tasks.py` 1,552, `loop.py` 1,477, `lint.py` 1,192 lines; T-0538 (cap forest `log` lines) filed. Grades unchanged.
- Re-graded 2026-12-08: Stage B confirmed (T-0016: chain C-0001 ran 7 unattended runs and stopped itself; C-0002..C-0006 since), CI's read-only build / tag-checked release jobs confirmed (T-0480, v0.24.439's asset), the forest `log` cap confirmed (T-0538); the second monthly review ran 2026-12-02 (both reviews removed a Stop hook line). The component inventory and the 12d review queue are in docs/harness.md *Component inventory* (T-0559, after the FreeHand paper, arXiv 2612.02442). Two skills' stale rule-2 lines fixed (T-0560). Open: T-0311's third researcher run (measured on the Windows machine). `docs/harness.md` 998 lines. Grades unchanged.
- Re-graded 2026-12-10 (T-0608): the loop counts finished work - a round is finished when its task is confirmed or dropped, built / released is waiting, a run with the game checks its released tasks first, and checker revises, reopens and `--fixes` follow-ups count against a round; `tasks.py stats` and `loop.py report` lead with confirmed vs filed and the released backlog (73, median 60 days). The before numbers are in docs/harness.md *Measuring the harness*; the after waits on three loop runs. `loop.py` 1,585, `tasks.py` 1,617 lines. Grades unchanged.
- Re-graded 2026-12-20 (weekly cleanup): T-0939..T-0941, T-0945, the registry lint (T-0958) and thread-check work; `tasks.py` 1,977 lines, near the 2,000 line for Legibility C. Grades unchanged.

## Cleanup log

The weekly cleanup (docs/harness.md 10e, skill `weekly-cleanup`):
`scripts/audit.py` finds dead paths, stale baseline entries, unused code
and orphan files; each real finding becomes a task, each checked false
positive a line in `scripts/audit-ignore.txt`; the stale rows above are
re-graded. `session-start.py` says it is due 7 days after the last row.

| Date | Findings | Filed | Ignored | Re-graded |
|---|---|---|---|---|
| 2026-12-20 | doc-path 2 (1 real, 1 pattern), cs-unused 57 (55 real or unsure, mostly texts and helpers left behind by the settings registry; 2 xunit theories), quality 16 | I-0293..I-0321 (inbox), T-1023 | 3 lines added | all 16 rows; Timed runs (B -> C, `RunTimerModule.Splits.cs` 2,275 lines), Information tabs Legibility A -> B |
| 2026-12-13 | doc-path 7 (all false positives: build / run outputs, planned save-editor files), cs-unused 4 (MenuTabSize, RunModeOn, PickedIsSpot real; GameSaveSlot still there after T-0567, noted on it), ignore 4 (stale, deleted), quality 11 | T-0731, T-0732, T-0733 | 7 lines added, 4 deleted | Timed runs, Practice, Run mode (legibility A -> B: RunsTabModule.Layout.cs 1,390 lines), Information tabs, Plugin core and UI, Performance and loads (B -> C: open P2 allocation fault T-0702), Bridge e2e and QA, Release and updater, Site app, Knowledge, Harness (PC upkeep thread, T-0717) |
| 2026-12-08 | doc-path 1, cs-unused 4, py-unused 2, orphan 2, ignore 4 (all false positives but cs-unused; the orphan check now skips audit-ignore.txt), quality 11 | T-0564, T-0565, T-0566, T-0567 | 4 lines added, 3 deleted, 1 updated | Timed runs (C -> B), Savestates, Run mode, Information tabs, Performance and loads, TAS and trajectory, Dev tools, Site app, Site maps and 3D world, Bot, Knowledge |
| 2026-11-30 | doc-path 9 (all false positives), cs-unused 4 (3 bridge-called), quality 15 | T-0503 | 11 lines added | Savestates, Timed runs (B -> C), Practice, Run mode, Information tabs, Plugin core and UI, Performance and loads, TAS and trajectory, Dev tools, Bridge e2e and QA, Release and updater, Site app, Bot, Knowledge, Harness |
| 2026-10-14 | doc-path 6 (all false positives), cs-unused 6, quality 13 | T-0346..T-0350 | 6 lines added | Savestates, Practice, Run mode, Information tabs, Plugin core and UI, Performance and loads (C -> B), TAS and trajectory, Dev tools, Bridge e2e and QA, Release and updater, Site app (A -> B), Knowledge, Harness |
| 2026-10-07 | doc-path 7, cs-unused 16, py-unused 1 (first run, T-0014) | T-0170..T-0183 | 3 lines added | Harness (changed by T-0014) |

## Simplification log

The monthly harness review (docs/harness.md 12d, skill `harness-review`).
Since 2026-12-13 (author, T-0716) it is a read: the month's `tasks.py
stats` against the month before, cloud.md's *Every harness system* row
by row, one component named for removal; its row's *Decision* is `read:
parked T-n`, then `read: keep` / `removed` / `changed: ...`. The
switch-off trial, when the author wants a case measured:
one component switched off for the next 5 finished tasks, then
`tasks.py stats --since/--until` before and after (docs/harness.md
*Measuring the harness*); the author decides keep or remove. Never the
safety guards (rules 4, 13, 15, the forced-push refusal and their hooks; rule 2's hand-deploy guard was retired 2026-10-10). *Decision* is `open`
while the component is off; `session-start.py` counts its tasks and says
the next review is due 30 days after the last row.

| Date | Component switched off | How to switch it back | Outcome | Decision |
|---|---|---|---|---|
| 2026-10-08 | Stop hook's "commits not pushed" line | `scripts/hooks/stop.py` `collect()`: delete the `ahead = 0  # harness review` line | off since 2026-10-07, counted from 2026-10-08 (today's tasks finished with it on); no recorded catch, it set off gotcha 97 (an unchecked merge pushed and deployed); the "no accept review" line, the release skill and session-start's ahead line stay. Compared 2026-10-08: 10-07 (on) 49 finished, checker first-time accept 7/13 (54%), 1.8 reviews per task, 4 loop interventions; 10-08 (off) 53 finished, 44/48 (92%), 1.1, 0 - nothing worse, 0 commits left unpushed; the gain is mostly the loop maturing, so it says little for the line itself | **removed** (author, 2026-10-08) |
| 2026-12-02 | Stop hook's "in progress with no running note" line | `scripts/hooks/stop.py` `collect()`: delete the `unnoted = []  # harness review` line | off since 2026-12-02; no task note says it would have caught anything, no failures recorded. Compared 2026-12-03: 11-29..12-01 (on) 25 finished, checker first-time accept 14/25 (56%), 1.6 reviews per task, 3 loop interventions; 12-02..12-03 (off) 13 finished, 6/11 (55%), 1.6, 4 - nothing worse; a small sample, so a weak signal either way | **removed** (author, 2026-12-03) |

## Change history

- 2026-10-07: the *Cleanup log* added and the *Simplification log* given
  its *How to switch it back* column (T-0014); Harness re-graded (still
  B), `scripts/audit.py` + `audit-ignore.txt` in its paths.
- 2026-10-07: first grading (T-0013). Seven areas at C, none at D; new
  tasks for the gaps with none: T-0145 (TAS docs), T-0146 (dev tools
  tests), T-0147 (CI runs every script test).
