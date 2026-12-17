# Area: the plugin (`src/`, `patcher/`)

The BepInEx plugin itself: what lives where, the UI, what works, and the
lessons from building it. Read this before plugin work; the rules every
change follows are in [`src/CLAUDE.md`](../../src/CLAUDE.md) (loaded by
itself when you open a file under `src/`). How the features behave:
[`plugin-concepts.md`](plugin-concepts.md). Releasing: [`release.md`](release.md).

Deeper docs, read the section you need:

| Doc | Read it when |
|---|---|
| [`docs/game-notes.md`](../game-notes.md) | You touch a game system - every game name in `src/Game` comes from it or from IL |
| [`docs/savestates.md`](../savestates.md) | Before touching a restore (what each keeper does, by version) |
| [`docs/run-mode.md`](../run-mode.md) | Run mode, anti-cheat, categories (decisions and phases) |
| [`docs/run-audit-and-replays.md`](../run-audit-and-replays.md) | Audit log / replay ideas |
| [`docs/investigations.md`](../investigations.md) | A task's `notes` names a thread there (what was ruled out, test assets) |
| [`docs/backlog.md`](../backlog.md) | A task's `notes` points at deferred runner feedback |
| [`docs/confirmed.md`](../confirmed.md) | Before re-testing something: what was confirmed in game, by version and by whom |
| [`docs/bridge.md`](../bridge.md) | Before driving the game or posting to the QA Discord |

## Build

BepInEx packages are on BepInEx's own feed (`nuget.config`), not nuget.org.
With no local install the build falls back to BepInEx's stubbed UnityEngine —
that is how CI works. The build prints which source it used.

`src/Data` is also its own project, `src/Data/ForestOverlay.Data.csproj`
(netstandard2.0 + the test Unity shim, T-0477): the tests and the site
reference it; the plugin files compile the same sources in (its `obj` /
`bin` excluded) - the run file all but the practice-only ones, which the
practice file compiles (*The practice file* below). No `src/Data` file uses BepInEx: they log through
`Data/IDataLog`, which `Core/BepLog` wraps around the plugin's logger.

**Two configurations** (T-0472; decisions.md *Refactor and race build*:
dev tooling is in no release file). `Release` is the DLL runners install
and the release publishes; `Dev` (`dotnet build -c Dev`) is the same plus
the dev tooling, defines `DEV`, is optimised like Release and embeds the
Release patcher. The dev files are the csproj's `<DevSources>` list
(Release and Debug `Compile Remove` it; `lint.py` fails on an entry that
no longer exists): the bridge (`BridgeModule`, `ObjectProbe`, `AnimProbe`,
`RenderProbe`, `BridgeCommand`), the live session (`LiveLinkModule`,
`LiveLink`, `LiveSteps`, `LiveGuard`), the dumpers and explorer
(`GameDumper`, `TypeExplorer`, `DumpModule`, `ExplorerModule`, `WorldDump`,
`TerrainDump`, `AerialCapture`, `FsmExport`, `DumpText`), the dev profilers
and census (`AllocationTracker`, `GameProfiler`, `ProfileTable`,
`LoadTiming`, `MemoryCensus`), QA (`QaModule`, `QaList`, `ZipWriter`, the
embedded `qa/` lists) and the Developer tab (`DeveloperModule`) with TAS
(`TasModule`) - the trajectory preview and TAS live there, Dev build only,
until rebuilt (author, 2026-12-04). **Shipped code never names a dev type
outside `#if DEV`** (the Release build fails if it does; CI builds both):
their hooks in `Plugin`, `ModuleHost`, `DebugViewModule` (the trajectory
switch and key), `SettingsModule` (the Developer keys), `PracticeRunModule`
(a TAS replay), `SavestateModule`, `CollectiblesModule`, `PracticeModule`
and `NatureGuideReader` sit in `#if DEV` blocks, and the allocation
tracker's exact counts are read through `Game/AllocSeam` (never counting in
Release); the HUD lines only dev code writes (Flight, Boost, Dump) are
not listed in Release's Settings > HUD or Edit HUD (`HudLines.Offered`,
T-0557). What shipped code needed from a dev file moved out:
`Game/TransformPath` (the keepers' scene paths, ObjectProbe.PathOf's text),
`AnimReader.PlayerAnimator`, `Data/VectorText` (EnemyRecord's numbers).
Shipped on purpose (author, 2026-12-04): `PrefabList` (restores, run
starts), `SurfaceProbe` (Paint), and the runner's log - `PerfMonitor`
(`System:`, `Perf (30 s)`, Frame lines), `FrameTimer` + `FrameTimeline` and
`StallWatch` (`Stall:`), their cost unchanged. A release has no Developer
tab: `[Diagnostics] MeasureModules` (the Perf line's `most:`, `Slow tick:`)
is set in the config file there. `scripts/deploy.ps1` deploys Dev
(`-Release` the runners' build); the bridge, e2e and the agents need Dev
(docs/bridge.md). The Data project and the tests compile every `src/Data`
file, dev ones included. The bridge itself
(`BridgeModule`, input injection) is in the run file's Dev build, so e2e
can drive an official run with the run file alone (T-0693); the practice
file's Dev build subclasses it as `PracticeBridgeModule` with the spot and
savestate commands, and `Data/BridgeChoice` keeps exactly one bridge. The
other dev files that drive practice code - the live session, QA, the
Developer tab with TAS, `AnimProbe`, `AerialCapture` - are built into the
practice file's Dev build (`practice/Sources.props` `PracticeDevSources`);
the rest of `DevSources` (dumpers, explorer, profilers, `ObjectProbe`,
`FsmExport`) stays in the Dev run file. `scripts/check-no-bridge.py` proves
the Release DLLs hold none of it.

**The practice file** (T-0474; decisions.md *Refactor and race build*):
`ForestOverlay.dll` is the run file, `ForestOverlay.Practice.dll` the
optional practice tools. One codebase: `practice/Sources.props` lists the
files that leave the run file (`ForestOverlay.csproj` imports it and
removes them) and that `practice/ForestOverlay.Practice.csproj` compiles,
against the run file just built; the csproj's `BuildPracticeFile` target
builds it after the run file, same configuration and version, into the
same `bin/<Config>/net35/` (a second project in the root would break a
plain `dotnet build`, MSB1011). The practice file is a plain library, not
a BepInEx plugin (author, 2026-12-08): `Core/PracticePack` loads it in
the run file's Awake, before `BuildModules`, only in the Practice profile
and only at the run file's version and build (Dev / Release, its
`AssemblyConfiguration`); otherwise it stays unloaded with a log line
(`Practice pack:`) and, for another version, a notice. Its entry
`src/Practice/Pack.cs` (`Core/IModulePack`) registers its modules at five
`PackSlot`s inside `Plugin.BuildModules`, so the module order is the one
before the split. `lint.py`'s `runfile` rule fails if a run-file source
declares a Practice module or names a type only the practice file
declares, or if a `Sources.props` entry matches no file. Kept in the run
file on purpose: `PlayerRef.MoveTo` (`Game/EndgameLoader`'s hold pins the
player with it), `Game/TransformPath` (the Dev run file's `ObjectProbe`),
the read halves of the moved classes (`GameBridge` look pitch / cave
state / current cave, `RideModes.Current`, `RopeClimb.IsOnRope` /
`IsEnteringCave`, `DeathHooks` with the death patch, `DebugDraw.DrawTarget`,
`InputReroute`) and the shared data formats (`SavestateFile`,
`RunCategory`, `ItemCaps`...). The run report's `practicepack` line and
official runs: *Run mode* below.

**A second plugin file** (live, 2026-12-08, BepInEx 5.4.23.5 on the
game's Mono; T-0474's notes): BepInEx never loads a plugins-folder DLL
with no `BepInPlugin` type; a library the plugin `Assembly.LoadFile`s
during the chainloader binds its `ForestOverlay` reference to the copy
already loaded (one copy, shared statics), and a second `LoadFile` /
`LoadFrom` of that path returns the same Assembly. A dependent plugin's
Awake runs after ours built the host; every Start comes one frame and
~4 s later, after the title scene loaded. `ExternalModWatch` flags any
such file as foreign code unless it is listed as ours, and
`UpdateStaging.IsStalePending` matches `ForestOverlay.<anything>.dll.pending`.

Commands (build with the path, tests): the router's *Commands*. Tests and
the Unity shim: [`tests/CLAUDE.md`](../../tests/CLAUDE.md).

## Where things live

Every module declares a `Kind` (Core / Practice / Dev, decisions.md
*Module kinds*); `lint.py`'s `kind` rule refuses a Core -> Practice/Dev
`Find<T>()` (T-0465; none left since T-0470): a Core module reaches one through
`Core/ModuleServices` on the context - `Ctx.DeathReload`, `Ctx.StartStates`,
`Ctx.TestBridge`, `Ctx.DeathTools`, `Ctx.InventoryTools` (the Logs HUD
value, T-0474), and `Ctx.SettingsParts` for the practice file's Settings
pages GAME (`settings.game`, with SavestateModule's `settings.enemies` row),
PAINT, PERFORMANCE and LOADS - which the Practice /
Dev module sets in `Initialise` (null without it: always so in the run
file alone or the Race profile, where the practice file is not loaded). Run mode reads the run
timer only through `Core/IRunTimer` (`Ctx.Timer`, provided by
`Modules/RunTimerModule`, T-0466 / T-0467). `RunTimerModule` (Core, Id
`runtimer`, registered before PracticeRunModule) is the timer of record: the
attempts, the splits panel, the HUD's Run / Delta / LRT / Next / Last values,
F12 (refused in an official run - armed by run mode with the practice file
not loaded, where the clock starts and ends by the category's rule:
`RunTiming.Official`, `RunTimer.Advance`, T-0536) and abort (in an official run an abort ends the timed run: it is
not armed again, `RunTiming.RearmAfterAbort`); it never names
a practice type. `ArmRunStart(segment, cause, startNow)` arms a new-game run
in the control frame (`RunTimer.ArmedAtControl`). `PracticeRunModule` is its
listener (`Core/IRunTimerListener`, every call behind try / catch in
`SafeRunTimerListener`: a throwing practice feature is logged (once a minute)
and answers its default, the clock goes on). The state machine is `Data/RunTimer` (tested).

| Feature | Files |
|---|---|
| Window, tabs, player lock (always on while the overlay is open, every mode; the Settings switch is gone), cursor, **game input block** | `Core/ModuleHost`, `Modules/MainWindowModule`, `Core/CursorController`, `Game/GameInput` |
| **The fullscreen menu** (T-0622; mock `docs/mocks/T-0622.html` rev 10; decisions.md *The fullscreen menu as built*): Window mode draws opaque black in the game's menu units (800 high), title row, tab row (steps down a size when it does not fit: 30 / 26 / 22 / 19 / 17 / 15, the last two for the Dev tabs at 4:3, T-0755), BACK + ESC, the tab's footer on BACK's line; F2 pauses the game first (`PlayerInventory.TogglePauseMenu`), BACK / Esc / F2 unpause; an in-world mode started from the window (the zone editor) closes the pause menu too, opened from its entry or by F2 (`ModuleHost.CloseAllToGame`, `PauseBack.ToGame`, T-0809); a tab's `MenuInset` pulls it onto the one 72-unit edge; flat square scroll bars (`UiKit` skin, `Core/FlatBar`); every frame taller than its space scrolls by whole rows (T-0775: one row per wheel step, no half row at either edge, a group's band sticks at the top of its column while its group is in view, the 8 px bar at the frame's right, never sideways: Settings pages, the changelog, the 100% tab, the practice spot list and attempts, Views, Edit HUD pages (when the window is short), the practice editor / community spot / import list / Runs page and its items list; the finish panel's bar) - `Data/BlockScroll` for rows of differing heights or drawn as they go, `RowScroll` for one row height, `FlatBar.DrawBlocks` / `Draw`; `Core/BlockFrame` in place of an IMGUI scroll view: the rows are what the frame draws (WinPx / CrispText note each control's rect, overlapping rects are one block, a nested group one block, an open in-place list's rows counted as rows (the game's option rows' list lies over the game's rows and moves nothing), a row culled out of view noted by hand), `EditRows.Heading` and Settings' headings are bands that stick, the wheel read after the frame so a list inside it scrolls first; `Data/ListWindow` (tested) is the scroll of an in-place list of 8 rows (T-0774's list form, `Data/ListPick`); a press a frame swallowed is forgotten once the frame is not drawn or another press comes (`Data/ReleaseSwallow`, tested, T-0774); the Runs tab's legacy layout (Panels / Search) and the Dev QA / Developer tabs keep IMGUI scroll views; sliders with a visible track | `Modules/MainWindowModule.Menu` (the frame, `F2Pressed`, `OpenWindow`; `EscGoesBack`: Esc where the game reads none - the title screen - read in the window's function and in the `OnGUI` that declares it, gotcha 128), `Game/MenuClose` (`CanPause`, `TogglePause`, `Multiplayer`), `Game/MenuShield` + `Data/ClickShield` (tested; the game's NGUI menus read no input while any overlay window is open and until the click that closed it is over, gotcha 129), `Game/PauseMenuEntry` (`OpenByHotkey`, `BackClicked`, the slide out / back; the pause menu going off is acted on only after 10 frames and 2 s past a resolution change, `Data/PauseEndGrace`, tested, T-0755; F2's pause still on with the menu gone is ended as BACK ends it), `Data/PauseBack` (`PausedByUs`), `Data/MenuFrame` (units, `MenuTabs`, `RowScroll` incl. the sticky YOU row, with `Data/BlockScroll` (tested), `TableLines`, `MenuColumns`, `TextCut`, `CategoryRowLayout` (the Runs tab's categories step 18 / 16 / 14 beside START RUN, then wrap at 18; the gap below the last line equals the gap under the tabs; decisions.md *The category row when the categories do not fit*); tested), `Core/FlatBar`, `Core/OverlayModule` (`DrawMenuFooter`, `MenuInset`). Panels / Search modes, the HUD editor and the one-time question keep the old window look |
| **The game's option menus as dropdowns** (T-0588, T-0780; mock `docs/mocks/T-0588.html` rev 6; decisions.md *Game menu < > settings become dropdowns*): every < > row of the game's own Options pages is drawn in the overlay's form, FOREST OVERLAY and the version top left (T-0780): the game's box, value text and arrows are switched off while ours draws (`Behaviour.enabled`, put back when it stops; not yet proved live), the value and its thin chevron 8 units off the row's right edge; a two-choice row is its two words in the arrows' order, the pick underlined in yellow, flipped by one click; a click anywhere on the lit row acts (`RowOf`, from the name to the right edge); a press where a switched-off arrow is does nothing; the row the keys / pad are on is lit in the hover yellow (I-0208); a longer list opens in place under its row (`Core/Dropdown.Draw`: typing on the value, 8 rows, one row per wheel step, the flat bar) over the game's rows on black, upward when it would run off the screen (I-0207); keyboard Left / Right do nothing on it; the slider rows stay the game's (no `UISlider` member confirmed: tasks/notes/T-0780.md); the display row is WINDOW MODE with FULLSCREEN / WINDOWED / BORDERLESS by index; LANGUAGE's own NGUI list is switched off; the GHOST BUILDING TINT row keeps the game's swatch cubes, their menu-only `_TintColor` raised x`OptionRows.SwatchBoost` while ours draws (put back after), its list draws each tint as the game's flat tilted cube, drawn by us (`Core/CubeIcon` + `Data/CubeImage`, colours from `PlayerPreferences...GhostTints` at the closed row's brightness, `CubeImage.RowShade`, T-0735), TINT n when unread (T-0710); free HUD widgets are not drawn while a game Options page is open (T-0711)); the click shield holds while a list is open, Esc / the pad's Back close the list first; a module that stops drawing gives every press back to the game (`Heartbeat`) | `Game/OptionMenus` (the NGUI rows by reflection, the `UICamera.Update` prefix that takes the press, `UIPopupList.value` set from `items`), `Modules/OptionMenusModule` (draws the title, with PRACTICE in the practice file, and the HUD title line stands down meanwhile, `OptionRows.MenuOwnsTitle`, T-0801; the values, words and chevrons, and the open row through `Core/Dropdown.Draw`), `Data/OptionRows` (tested), `Core/Chevron` + `Data/ChevronImage` (the UI's one anti-aliased chevron: dropdown carets, section folds, option rows), `Core/Icons` + `Data/IconImage` (the close X and link arrow, rasterised at the screen's pixel size, T-0593), `Game/MenuShield`, `Game/PauseMenuEntry` (Esc closes the list first) |
| **Pause entry and UI modes** (T-0482): OVERLAY under OPTIONS, Esc one level back (a focused box first), `[UI] Mode` one window / panels / search menu, `/` search | `Game/PauseMenuEntry` (NGUI by reflection, the Esc patch; it also hides Esc / Back from the game while an in-world mode is on and 2 frames after, so ESC DONE never opens the pause menu, `Data/ModeEsc`, T-0817), `Data/PauseMenuLayout` + `Data/PauseBack` (tested), `Modules/MainWindowModule.Modes`, `Data/FuzzyFind` + `SearchRank` + `SearchLabels` + `SearchIndex` (the rows, T-0767; a module adds its own through `OverlayModule.AddSearchEntries`, none yet; after-v1 notes in `docs/post-v1/`) (tested; row tags TAB / KEY / HUD / SETTING / ACTION, `?` or the Help row lists every command with one line, T-0582), `Core/KeyList` + `Data/KeyListLayout` (a mode's compact key list: search; Edit HUD's is a `Core/KeyRow` since T-0813; T-0582, T-0586), `Data/KeyNames` (keys as runners say them, T-0582), `Data/PanelPlace` (a new panel hides no open one nor the list, on screen, right of the list then left; a closed panel is placed afresh when opened again; T-0580), `Data/PanelLayout` (the launcher and the open panels' places in `config/ForestOverlay/panels.txt`, written when a change ends, put back at the session's first draw, a place off the screen placed afresh; T-0772, tested), the Runs tab's spawn map beside the open plane spawn list (`Modules/RunsTabModule.SpawnMap`, `Data/SpawnMap` tested, `src/Assets/island-map.jpg` from `scripts/bake-spawn-map.py`; T-0605), `Core/UiFont` (Montserrat by name, sizes pinned: gotcha 107), `Data/HudSnap` |
| Module kinds and the profile | `Core/ModuleProfile` (`ModuleKind`; `[General] Profile` = Practice, the default, builds every module, Race only the Core kind - Practice / Dev modules never constructed, their patches never installed, the practice file never loaded; tested), `Plugin.BuildModules` (each line names its kind), `ModuleHost.Register(kind, make)`; the `Profile:` startup line (T-0471); the one-click switch between the two (Updates tab: `Data/ProfileSwitch` + `Modules/UpdateModule`, writes `ModuleHost.ProfileEntry`, downloads the practice file first when missing, relaunches through Steam; the Tool row's RUN / PRACTICE asks once in a box, *The run ends* in red while a run or the timer is going, T-0760; `Profile switch` log lines, T-0562; the tab names the tool running - the Practice profile without the practice file loaded is the run tool, `ProfileSwitch.RunToolRunning`, T-0637) |
| Fresh slate on upgrade (T-0756; decisions.md *HUD profiles*): once per install, `[General] FreshSlate` below `FreshSlate.Current`, an install from before gets the default HUD profile (old profiles moved to `config/ForestOverlay/hud-before-fresh-slate`) and `[Hotkeys]` / `[Game controls]` back to their defaults, bound or not (keys bound after `InitialiseAll` such as F5, or the practice file's under Race, are BepInEx orphans: dropped by reflection on `ConfigFile.OrphanedEntries`, a warning if it is gone); a Default that cannot be written resets nothing and leaves the stamp for the next launch; a new install only gets the stamp | `Data/FreshSlate` (tested), `Core/ModuleHost.StartFresh` (before `LoadProfiles`), `Core/HudWidgets.StartFresh` |
| Placed values' look (T-0757, mock `docs/mocks/T-0712-hud.html` PLACED VALUES): a value on its own draws its text before it as a small dim heading in capitals over the number (and the text after it), centred, at least `PlacedRow.MinWidthRatio` x its size wide; no text before it: the number alone; the live delta in the timer's ahead / behind colour (`HudBuilder.Pair(.., Color)`), Next split as the comparison's time at the next split (`PlacedRow.NextCompare`; hidden where the comparison has no time there, author I-0128); a run value (not the Run timer) ticked on from the column lands in a centred row at bottom centre at 2x (`HudWidgets.PlaceNewRunValue` via `HudSettings.TurnedOn`) | `Core/HudWidgets` (`DrawWidget`, heading in the values' own font), `Core/HudBuilder` (`BareAt`, `TintAt`), `Data/PlacedRow` (tested) |
| The practice file (T-0474) | `Core/PracticePack` (load, version / build check, `IsOurs` for `RunIntegrity` and `ExternalModWatch`), `Data/PracticePackRules` (states, report words, log line, `ShouldFetch`; tested), `Core/IModulePack` + `PackSlot`, `ModuleHost.RegisterPack`, `src/Practice/Pack.cs` (the entry), `practice/` (project + `Sources.props`); *The practice file* above No Bridge in Race, so a Race session is driven by hand or `scripts/sendinput.py` |
| Variable text in panels, on-screen notice, hover hints | `Core/UiText` (wraps, returns height), `Core/UiKit.Hint` / `DrawTip` (a hint after 0.35 s near the mouse, in the kit's look: near-black box, 1 px grey edge, `MenuRows.TextWrapped` at 13, T-0814), `Core/Notice` (`Ctx.Notice`: one line, a kind edge, up to three, T-0761; runner-facing notices use the typed form, capitals + grey why, T-0815; the restart hold pinned line too (yellow edge); `Show(text, seconds)` sentences are left for timing results, the replay bar, recordings and Dev-only notices; rules + stack `Data/NoticeRules`, `Data/NoticeStack`, tested; drawn by `Core/NoticeView` from `Plugin.OnGUI`; a key cap = the window key, which opens the notice's tab while it shows; a notice about a setting names its page and row, and the key opens Settings there with the row lit about a second, `Data/RowLight` + `Core/LitRow`, T-0784; the same light marks a KEYS row opened from a key cap) |
| Savestates, segment start states | `Modules/SavestateModule` (no tab since v0.24.106; its load options drawn on the Developer tab (Load fixes, Dev build; no LOADS page since T-0807), the memory census in Developer via `DrawCensus`, T-0226, Dev build only), `Game/SavestateBridge` (incl. cross-save `AdoptPlayer`), `Game/PickupKeeper`, `Game/PanelKeeper` (cave panels; matched by `Data/PositionKey`), `Game/Stance` (crouched / standing, `stance` header), `Game/RopeTools` (a cave rope climb, `rope` header; Go / tp let go; the reads are the run file's `Game/RopeClimb`), `Game/RideTools` + `Data/RideState` (zipline, sled, glider, cliff climb: ended on Go / tp / restore, put back from the `ride` header, v0.24.201; `Game/RideModes.Current` is the run file's read), `Game/BlueprintKeeper` + `Data/BlueprintState` (placed blueprints filled since rebuilt from the save, build HUD recounted, `blueprints` header, v0.24.203), `Game/NatureKeeper` (trees, bushes, saplings), `Game/FireKeeper` + `Data/LitFires` + `Data/KeptBush` (a burning bush counts as gone only once the game deletes it; fire lit since the capture put out on a Quick load: trees, bushes, built / cave fires, effigies, cave cannibals, animals; `fires` line, T-0419), `Game/GreebleKeeper` + `Data/GreebleRecord` (sticks / rocks around pooled trees), `Game/BreakableKeeper` (cave stalagmites broken since / at capture + their debris, `broken` header, T-0273), `Game/BookPages` + `Data/BookPageState` (book page), `Game/BossHold` + `Game/MeganKeeper` (boss Megan), `Game/SwimTools` (a restore from the water: the swim exit without its re-equips, T-0572), `Game/ElevatorKeeper` (endgame elevators; the red elevator's ride replayed; a ride stopped on Go / tp), `Game/SlidingDoorKeeper` (the endgame's sliding doors incl. the elevator car door, `doors` header, v0.24.226), `Game/EndgameLoader` (the endgame after a restore, loaded in the background - a transpiler on the game's trigger), `Game/FullCapacityWatch` (logs "can't carry any more"; hides the post-restore re-equip's one, v0.24.129), `Game/KeypadDoorKeeper` (a keypad door's cutscene replayed), `Game/AreaKeeper` (endgame active area; also on Go), `Game/CutsceneAudio` (fast-forward sounds), `Game/SunSync` (sun after a restore), `Game/SceneCache` (the keepers' scene searches kept between restores, T-0148), `Game/WreckClearing` (the re-created plane wreck skips the crash clearing, T-0148), `Data/SavestateFile`; restart flow in `Modules/PracticeModule` (`Restart`; `Teleport` is Go); retire warning via `Data/AttemptStore.CountOnRoute` |
| Practice spots / segments, teleport, cave switch (the editor makes box zones only; an existing sphere / polygon keeps its choice and fields, `Data/ZoneShapes`; a spot's Notes are kept in the file, the field Dev build only - T-0782) | `Modules/PracticeModule` (the tab's frame, T-0762 stage 1: LOCAL / ONLINE page row, *Find or create* by `Data/SpotFind`, a group *Full runs* on top, a timed spot's best time in its row) + `PracticeModule.Edit` (the EDIT frame, T-0762 stage 2: kit rows; Compare to / Auto-restart / checkpoint states drawn by `PracticeRunModule.Edit`; checkpoint order `Data/CheckpointOrder`; ENTER in Find makes a spot here, TAB completes its group via `ListPick`; every removal asks in the shared `Core/ConfirmBox` + `Data/ConfirmAsk`, which Settings uses too; modal, its `TakeMouse` takes every press over the tab first, T-0848; MORE holds what the mock has no row for and no decision cuts: spawn coordinates, cave, delete the start, quick / full load, keep loaded, Open on the website, Dev notes) + `PracticeModule.Online` (the ONLINE page, T-0762 stage 3: the website's shared spots by name with their best times, the picked one's splits and top times from `CommunityModule.Detail` (its .foseg for the route, then board.txt), `Data/OnlineSpots` (action word, order, best splits; tested); ENTER DOWNLOAD / UPDATE / REPLACE is the existing `WebAdd`, a downloaded read-only copy gets DUPLICATE / REMOVE and RESTART and becomes the pick once its fetch ends (`OnlineSpots.FollowsCopy`, T-0833); loading / offline / empty / no-match / CHECK NOW states; `DrawMenuFooter` is the bottom line's action for both pages: RESTART with its key, ENTER + the word) + `PracticeModule.Times` (the TIMES frame beside EDIT: splits BEST / LAST / DELTA, attempts under day bands `Data/AttemptDays`, CLEAR TIMES asks and takes the golds and unfinished runs too, `AttemptStore.ClearGolds`, T-0840 (DELETE on a spot takes its saved folder, `DeleteFolder`); live on golds alone, T-0843; with no attempts the SPLITS table shows the golds in one GOLD column and ATTEMPTS reads "No attempts", `SpotBest.Golds`, re-read on `AttemptStore.GoldsStamp`, T-0844; best / before / split helpers `Data/SpotBest`, columns `Data/PracticeLayout`, all in `Data/PracticeTimes`; `PracticeRunModule.OwnAttempts` / `ClearSavedTimes`), `Data/Segments`, `Data/SegmentLibrary` (autosave: `Data/EditDebounce`, `Data/SafeFile`), `Game/PlayerTeleport` (practice file: `EndFall`, `ApplyLook`, `SyncCaveState` / `ForceCaveState`, `SetCurrentCave` - extension methods on `Game/GameBridge`, which keeps the reads) |
| Sharing, website spots | `Data/SegmentBundle` (`.foseg`: segment + start state + attempts), Practice's On the site row (upload saved runs / take it off the website, a status line from `Data/SpotUploadStatus`) and MORE's Open on the website; no file export / import and no LiveSplit import in the UI since T-0762 stage 3 (`Data/SegmentBundle` stays: the website's download reads it), `Modules/CommunityModule` (website spots only since T-0563; the repo packs are gone) |
| 2D map caves (site) | `scripts/cave-bake.py` -> `site/ForestSite/wwwroot/terrain/caves.webp` + `caves.json`, drawn by `wwwroot/map.js` underground |
| Run uploads to the website | `Modules/RunUploadModule` (queue in `config/ForestOverlay/uploads/pending`, refused files + reason in `uploads/refused`; `[Site]` config; hold back (T-0292: `RunUploadModule.Hold`, the bundle's `hold` line, release once the queue is clear); its rows are Settings > GENERAL's SENDS TO THE WEBSITE: Runs, Hold back runs while it is on (off on a second click), Delete the runs from the website, T-0748 / T-0773), `Core/WebRequest` (POST by reflection), `Data/SiteProtocol` (answers, tested) |
| **Automatic problem reports** (T-0549; decisions.md *Automatic problem reports*) | `Modules/ProblemReportModule` (catches our ERROR lines, `Unity:` errors and failure warnings, a crash folder at the next launch; collects problems into a bundle (T-0619: sent 10 min after the first, at 30, or at game close via `Plugin.OnApplicationQuit` -> `CloseForQuit`; the open bundle kept in `problems/open.txt`, the rest sent at the next launch) and builds one zip per bundle on a worker (`bundle.txt`, `problems/<n>-<fp8>/problem.txt`, the logs once; split over 8 MB into `_p<k>of<n>` zips, a launch redoing a bundle whose parts are not all in pending; more than 30 put back or recovered go in batches of 30 (T-0621); `X-Problems` header under 7 KB); queue `config/ForestOverlay/problems/pending`, `refused`, `held`; consent `[Site] SendProblems` asked beside send-runs in `MainWindowModule`; switch on Settings > GENERAL; the held reports (T-0782): one notice *N PROBLEM REPORTS WAITING* [F2] SETTINGS, Settings opening on GENERAL once a launch while they wait, one row there with SEND / DELETE (`DrawOffer`), ignored ones expiring as before; bridge `problems` / `problemtest` / `problemcounts` / `problemsend`), `Data/ProblemReports` (fingerprint, which lines count incl. the failure-warning prefix list, 3 per problem, held rules 20 / 30 days, headers; tested), `Data/ZipWriter` (shipped since), `site/ForestSite/ProblemReports` (`POST /api/problems` -> the admin-set Problems webhook; caps, tested) |
| Timed runs, ghosts, lines | `Modules/RunTimerModule` (the timer of record), `Data/RunTimer` (its state machine, tested), `Modules/PracticeRunModule` (lines, replay, checkpoint states, the listener; no tab since T-0762 stage 3: Compare to / Auto-restart / checkpoint states / CHECK NOW are EDIT rows (`.Edit`), the run's state is the Practice status line, the Dev build's graph and recordings are the Developer tab's `DrawDevSections`), `Modules/RunResultsModule` (Core, id `runresults`: the results panel / finish screen after a finished run, in practice and the run file; in Edit HUD a sample with every ticked column, Delta too, at the Decimals choice, `TimerLayout.SampleDecimals`, T-0836; `RunTimerModule` shows / closes it, T-0526; since T-0742 the header names the comparison, every column and line is a `[Splits] Results*` setting (split time and delta, best possible time and attempts by default), at most `ResultsRows` (10) splits scrolled on `run.resultsUp` / `run.resultsDown` (Up / Down, held to repeat, `Data/HoldRepeat`) with a position bar, `run.resultsToggle` (F3) hides / shows it until the next run, `run.resultsWebsite` (F4) opens the attempt's page, the keys are buttons while the cursor is free), `Data/RunRecorder` (`RunCompare`; `ItemChange` track), `Data/AttemptFormat` (`.run` text, tested), `Data/LineBuffer`, `Game/DebugViews` (`RunLineBehaviour`: ribbons of constant pixel width, `Data/RibbonPath` clip / cull / fade / sides, tested, `Game/RibbonMesh` the meshes, T-0368), `Game/PlayerStateReader` (5 Hz stats), `Game/ItemCounter` (carried items, event-driven) |
| Gameplay recorder, replay keys and values (T-0344; free recordings, their list and the values chooser cut from the 1.0 UI, T-0782: the sections drawn in the Dev build only, `rec.toggle` has a Settings > KEYS row only while bound - `KeyPage.IsCut`; the speed graph (`PracticeRunModule.Graph`) later, Dev build only) | `Modules/PracticeRunModule.Recordings` (Runs tab Recorder: Record / Done with no spot, hotkey `rec.toggle` (no default key), refused in run mode; list in `runs/recordings/`, Watch / Remove), `Game/ActionRecorder` (the game's actions held each frame through `GameActions.HeldAll`; the 1-4 quick slots at 5 Hz via `InventoryReader.QuickSlotIds`, also on timed runs), `Data/InputTracks` (`keys` header + `kc|` / `qs|` lines, tested), `Data/ReplayValues` (the value pick, default the site's preset + Speed + quick slots, stored `[Runs] ReplayValues`; chooser Dev build only since T-0782; no longer drawn in the replay (T-0819: the mock has none; the data is still built); tested); the replay bar and its keys: `Modules/PracticeRunModule.ReplayBar` (T-0783, mock `docs/mocks/T-0712-modes.html` rp-rn), `Data/ReplayActions` (merged action marks, tested), `Core/ReplayShow` (SPLITS / INPUTS / ACTIONS for the timer and the input overlay, `[Runs] ReplaySplits` / `ReplayInputs` / `ReplayActions`), `GameActions.ReplayPressed` |
| **Edit HUD** (T-0743, mock `docs/mocks/T-0712-edithud.html` rev 1b): the F2 window becomes a narrow list at the left (no title bar, the game not darkened nor blurred - `Game/PauseBlur` switches the pause blur off while it shows, T-0818 -, placed every frame, to the right while the picked element is under it; the bottom key row likewise lifts just above a picked element that reaches into it, `EditHudLayout.KeyRowBottom`, T-0862): Timer, Finish screen, Values, Inputs with their ticks, the profile (practice file: its name at the right of the ESC DONE / BACK line; clicked, the profile row opens above the footer with its list open, NEW / DUPLICATE / RENAME / RESET / DELETE apart under it as bare capitals, T-0774; RENAME types on the row's value; ESC closes it first), ESC DONE at the bottom left (ESC BACK on a nested page; Esc steps out one level - a typed value, the rename, an open list, a page - `HudWidgets.LevelOpen` / `LeaveLevel` through `MainWindowModule.TabLevelOpen`, T-0773); the list a plain translucent panel with no edge, stopping above its keys - DRAG / DRAG AN EDGE / DRAG THE GRIP / RIGHT-CLICK / ALT as one row along the screen's bottom left in the modes' form (`Core/KeyRow`, `EditHudLayout.ListHeight`, T-0813); a row opens one flat page of options while the element is live, in a dashed accent frame sized from any edge or corner (`EditRows.DashedFrame` / `FrameEdges`; the others no frame, no resize square: mock rev 3b), drawn with SAMPLE numbers when it has nothing to show; a value's page: Show, Place (column / free / in the timer), size when free, text before / after (typed on the value, no box: `Data/CaretEdit`), trend; the rows are the kit's (T-0773): band headings, plain ticks at the right, a tick at the left only on a row that opens a page or has a handle, choices as underlined words, a slider's number typed in place with no unit; Values lists the runner's values as plain rows, no bands (T-0806: the update check, freecam and the dev previews / dumps listed in the Dev build only, the hold warning drawn but never a row; `HudLines.Offered`); THE COLUMN's Text size is S / M / L (`HudLines.ChoiceSizes` 11 / skin 13 / 16, a saved size lights the nearest, `SizeChoice`, T-0846); the Values tick turns all off and back on (the set kept in the profile, `[HUD] ValuesTurnedOff`); under the clock a value's tick hides it, keeping its place in the timer | `Core/HudWidgets.Pages` (the pages, `OrderList` for grip-ordered rows), `Core/IHudElement` (a module's element: `HudWidgets.AddElement`), `Core/EditRows` (the kit's rows at the side list's size, `Core/MenuRows.Kit`), `Data/EditHudLayout` (layout option use, the order under the clock, the list's side; tested), `Modules/MainWindowModule.PlaceEditList` |
| **Tracked items as Edit HUD values** (T-0752; mock `docs/mocks/T-0712-lists.html` rev 10; ui-pass.md 5.1): no Inventory tab in either file (the practice file's `InventoryToolsModule` rows are Settings > GAME, T-0781). Values > a tick row per item (name, › its page: Place, Text before (default the name), Text after (dash when empty), Hide at 0, x to remove), under them a `+` row that becomes a text field: letters in order, matches yellow, Up / Down / Enter / Esc. The count shows 0 and rolls on change. The rows exist only while Edit HUD is open; the old pin list was never saved, so nothing migrated | `Data/ItemSearch` (match, positions, rank; spread-letter matches only while no name holds the letters together, T-0863; tested), `Data/ItemWords` (runner words for every item: the 100% list's names, a table for word order, else the code name split into words; Values +, Item caps, a checkpoint's item, item values and labels; display only, saved names stay the game's; T-0863, tested), `Data/ItemValues` (twelve slots, the slot text `Name` or `Name\|0`, the value's text; tested), `HudLines` (twelve `ShowItemN` lines after Logs, never listed as values: `IsItemSlot`), `Core/HudSettings` (`[HUD] ItemValueN`, in the profile; `ItemName`, `SetItem`, `ClearItem`), `Core/HudWidgets.Items` (the rows, the + field, the item page's extras), `Core/HudBuilder.PairRoll` + `Core/RollDraw.DrawLine` (the count rolls in the column, a placed value and the timer's rows), `Modules/InventoryModule` (counts at 4 Hz; the Items and Logs values), `Data/HudLayout.Remove` |
| **100% tab, held-key list, pick-up notice, 100% timer lines** (T-0752; mock `docs/mocks/T-0712-lists.html` rev 10; ui-pass.md 5.2; decisions.md *100% is speedrun.com's category rules*): six blocks (UNIQUES, STORY ITEMS, INVENTORY STORY ITEMS, NATURE GUIDE, PASSENGERS, TO DO LIST), ALL / MISSING; a held key shows the missing list; a pick-up shows one notice (name, green +N, the total rolling); any block or group can be a line under the clock | `Data/HundredLayout` (blocks, counts, columns, `BuildPeek`; blocks in `collectibles/100-percent.txt`), `Data/RollingNumber` + `Core/RollDraw` (the digits' roll), `Data/PickupNotice` (name, +N, fade timing), `Data/PickupGate` + `Game/RestoreClock` (quiet 5 s after a load or a savestate restore), `Data/HundredTimerLines` (the lines under the clock, Edit HUD Timer > 100% LINES), `Modules/CollectiblesModule` |
| Splits panel / timer (on screen; the free timer in untimed play: `Data/FreeTimer`, `RunTimerModule.Free`, T-0749; set up, moved and resized in Edit HUD (T-0257; its Timer page, `IHudElement.DrawElementPage`, T-0743); T-0742, mock `docs/mocks/T-0712-timer.html` rev 3c: the category as title with `TimerLayout.VsLine` under it, four looks `[Splits] Look` Panel / Transparent / Compact / ClockOnly, `PanelRows` splits shown (8) following the current split with the last pinned (`Data/TimerLayout` tested), `ColumnHeadings` (the possible time save column gone, T-0782: `TimerLayout.ColumnOffered`, the stored `ColumnTimeSave` kept and never drawn; the line stays), the live delta in the current split's cell (`LiveDelta`, `Data/LiveDelta` tested, T-0745; its tick under COLUMNS after Delta, T-0845); Edit HUD's Timer and Finish pages as the mock, what it lacks switched off in `Data/TimerLayout` (`ColumnOffered`, `ClockOnItsOwnOffered`, `ClockColouredOffered`, `DeltaDecimalsOffered` with `DeltaPlaces`, `ResultLineOffered`; code and settings kept, T-0849, decisions.md 2026-12-17), the three colours `ColourAhead` / `ColourBehind` / `ColourGold` (`Data/SplitColours` -> `SplitStyles.SetColours`), lean defaults (delta and split time, no summary line, 62% backdrop), after an abort ABORTED in red and a grey stopped clock until the next run starts (`MarkAborted`), the clock's digits kept in the font (`CrispText.Keep`, gotcha 107); the mock's sizes at the 1080 reference (430 px at top 40, 40 from the right; finish screen 640 at top 150, black .86, widened to hold its ticked columns and a 180 px name room, `TimerLayout.ResultWidth`, T-0861), scaled with the HUD at other screens, columns sharing a panel only the screen keeps narrow; its run timer in the panel (popping it out as the HUD's Run timer value, T-0336, and `[Splits] ClockColoured`'s ahead / behind colour are cut to the mock, T-0849), `Data/TimerText`; white since T-0742); HUD values docked into it as LiveSplit-style rows (T-0338; a value's page, Place IN THE TIMER; `LeavesColumn` falls back to the column while the panel is not on screen; `DrawDockedRow`), drawn with the summary lines as one list in the runner's order (`[Splits] UnderTheClock`, `Data/EditHudLayout.ClockOrder` tested, T-0743), runner identity (Runs tab > Upload) | `Modules/RunTimerModule.Splits.cs` (the styles shared with the results panel: `Core/SplitStyles`), `Data/SplitTable` (tested), `Data/RunHistory` (PB chance, total playtime, `runs/<id>/unfinished.txt`; tested), `Data/LssFile` (LiveSplit `.lss` parse / match / links, tested), `Modules/PracticeRunModule.LiveSplit.cs` (Runs tab: file per segment, match, Compare to -> LiveSplit), `Game/RunnerIdentity` (Steam name, hashed id), `OverlayModule.DrawScreen` |
| Endgame split events | `Game/GameEvents` (Harmony postfixes + `endGameCutScene` poll; `end-button` at the end routines' call, T-0536), `Data/EndgameEvents` (names, route order, labels; tested), `Data/EventNames` (every recorded event name, `IsKnown`; tested) |
| The autosplitter's other splits (caves, clothing, passengers, starts) | `Game/WorldEvents` (polls the ASL's fields; events via `GameEvents.RecordWorld`; `first-input`'s edge logic and run mode's rearm at control in `Data/FirstInputGate`, tested, T-0536), editor picker groups in `Modules/PracticeModule` |
| Reload on death / practice revive | `Modules/DeathReloadModule` (Core: Settings > DEATHS since T-0759 - 44 px kit rows with the answer as underlined words at the right, `MenuRows.Choice`, `Data/DeathRows` greys what the answer does not use; no Deaths tab, no category lock / force, the hooks line on the Developer tab, a failed reload a notice - the hooks, the reload; one choice, the fallback is always a reload - T-0226; Race profile: Automatically restart attempt on death, T-0554 - a new-game run restarts through its new game, `DeathOutcome.RestartRun` + `Core/IRunRestart` from run mode, T-0617), `Modules/DeathModule` (Practice, module Id `deathtools` since T-0554 - the tab's Id `deaths` is DeathReloadModule's: Reload spot on death (T-0558) / Revive at the spot, Reload in place drawn on DEATHS through `Core/IDeathTools`; no blood / stagger, god mode on Settings > GAME's PLAYER, T-0781), `Game/DeathHooks` (run file: the death patch's Harmony prefixes, `Decide`; the revive is a delegate the practice file sets), `Game/DeathTools` (practice file: revive, no stagger, god mode, blood; `HandleLanded` prefix/postfix for the fall revive and the landing cancel), `Game/DeathSequence` (practice file) |
| Views (was Debug views), freecam, volume filters (on the kit, T-0773: plain ticks at the right, the colour square before Colliders / Triggers, BEHIND SCENERY as HIDDEN / SHOWN, draw distance and skip bigger than as slider numbers; LARGEST DRAWN with HIDE and HIDDEN with an x per name, in a second 640 px column; Zones ALL / NEXT ONLY / OFF (`PracticeModule.DrawZoneDisplayRow`, T-0782); the typed + row (layer:, path, +name) on the Developer tab only, Dev build (`DrawTypedFilter`, T-0782); three pages since T-0763 stage 1: WORLD, RUN LINES, REPLAY as a page row (`Data/ViewsPages`, tested: the page list and the reason line an empty LARGEST DRAWN / HIDDEN band shows); RUN LINES and REPLAY are `SettingsParts` pages (`views.runlines` + `views.runlines.b` for its second column, `views.replay`) registered by `PracticeRunModule.ViewsPages` (moved from its Runs tab; band headings, tick rows, hairline sliders, underlined words, the LINES tick greying the rest in place; stage 2); every page has a PREVIEW frame in the right column (`Data/ViewsLayout` picks columns and frame by width: two columns + frame, else one stacked column + frame down to 250 units, else no frame; `Modules/ViewsPreview`; stage 3: the PREVIEW is the real drawing code rendered by our own disabled camera into a RenderTexture the size of the frame - `Core/PreviewRig` (camera, layer 31, texture once per size, `Camera.Render` on demand, released when the page closes), `Game/PreviewScene` (the sample: ground, a depth-writing scenery block, real Box / Sphere colliders and second `Target` instances of `DebugDrawBehaviour`, `RunLineBehaviour`, `ReplayBehaviour`, rendered from `Update` when the settings' signature changed or once a second; the ghost is the game's wire figure), layout, texture size, render decision and signature in `Data/PreviewRigMath` (tested); one `Preview:` log line when it is made, on the first render and when it fails, and a failure leaves the flat 2D sample (`ViewsPreviewMath`, the colours and ramp of the world drawing) as the fallback; the player-model figure stays a seam, rule 7); hairline between the columns; Triggers drawn and swatched orange) | `Modules/DebugViewModule` (also draws the Developer tab's Performance fixes (no Settings page since T-0807), Benchmarks and Experimental folds), `Game/DebugViews` (practice file; colliders as GL lines; mesh colliders as GPU wireframes, `GL.wireframe` + `DrawMeshNow`, 600k-vertex frame budget, T-0367; gathered around the view - `DrawTarget.FreeCam` when the freecam or the replay camera flies it, else the player, T-0389; the camera they draw into is the run file's `Game/DebugDraw.DrawTarget`), `Data/VolumeFilter` |
| TAS input record / replay (experimental, practice only; Dev build only, author 2026-12-04) | `Modules/TasModule` (no tab: the Developer tab draws its section; `[TAS]` config; hotkeys `tas.stop` = `]`, `tas.record`, `tas.replayLatest`), `Game/TasInput` (Harmony postfixes on `TheForest.Utils.Input` via `Game/InputInject`, practice file Dev build, `Priority.First`; the run file's `Game/InputReroute` transpiler is installed by both; `GameActions` reads injected / replayed input through `GameActions.Other`, set by `Game/InputSeam`: records what the game read each frame, replays by replacing the results; frame-rate lock with `Time.captureFramerate`), `Data/TasRecording` (`.tas` text in `runs/<id>/inputs/`, changes only; tested) |
| Extra game bindings (any game action on an extra key / mouse button / wheel; allowed in runs, T-0343) | `Modules/GameControlsModule` (Settings > KEY REMAPS page), `Game/ExtraBindingMaps` (added to the player's live Rewired maps, taken out around the game's hint / reload / save calls, re-applied when the maps change; game-notes *Adding a binding at runtime*), `Data/ExtraBindings` (the saved list, tested) |
| Paint (practice file only, T-0219) | `Modules/PaintModule` (hold keys `paint.paint` Mouse 4 / `paint.erase` Mouse 5, `paint.undo` X; the crosshair a dot in the paint colour while held (`Core/ModeHud.Dot`, T-0783); PAINT FULL a notice whose key opens Settings > PAINT on the MARKS row (T-0784); per-spot files `config/ForestOverlay/paint/<spot id>.txt`; Settings > PAINT page, T-0781: IN THE WORLD's three key caps (open KEYS), BRUSH's eight colours and size slider (cm, typed in place; stored in metres), MARKS: the picked spot's paint with its dots and CLEAR, asking in Settings' removal box (`SettingsModule.Ask`), a PREVIEW at the right when it fits), `Game/PaintDraw` (aims at the drawn surface: `Game/SurfaceProbe` reads the depth texture under the crosshair, snapped to a terrain collider that agrees, or a mesh collider from 10 m; discs + ribbons as chunked meshes drawn then clipped in a depth band in the late pass (hidden 2 % behind the scene, cut 8 % in front), palette made linear), `Game/SurfaceProbe` (7x7 depth patch through a GL quad, no allocation), `Data/DepthMath` (depth value -> distance, normal; tested), `Data/PaintSet` (dots, strokes, erase, undo, file; tested) |
| The in-world modes' one form (T-0783, mock `docs/mocks/T-0712-modes.html`; zone editor, replay, freecam): the mode title top centre on the tool title's line, the key row 28 px (1080 p) from the bottom (ESC DONE, then the bound keys: dark caps, outlined words, evenly spaced, wrapping upward), no background blocks; the HUD column hides but its title line (`OverlayModule.ModeOn`, `ModuleHost.AnyModeOn`), and in the zone editor and freecam the timer panel and the other screen pieces too, the run code staying (`HudGate.Shows` inMode, `OverlayModule.ModeHidesHud`, T-0810; the replay keeps its timer and input overlay, mock rp; paint is a held key, not a mode, mock pt); KEY HINTS on Settings > GENERAL, one tick per mode (`[Modes] KeyHintsZoneEditor` / `KeyHintsReplay` / `KeyHintsFreecam`); the hide key hides a mode's pieces | `Core/ModeHud` (sizes, outlined words, caps, the title, the crosshair dot), `Core/KeyRow`, `Data/KeyRowLayout` + `Data/ModeKeyText` (tested), `Core/KeyHints`, `SettingsModule.Pages` (`HintRow`), `DebugViewModule.DrawScreenAlways` (freecam) |
| Trajectory preview (experimental, practice only; Dev build only, author 2026-12-04: switch and key compiled out of Release, the view itself stays compiled in, idle) | `Modules/DebugViewModule` (switch in Developer > Experimental, hotkey `debug.trajectory`, HUD `Flight` / `Boost` lines), `Game/TrajectoryView` (10 Hz, reads the player's flight numbers, capsule sweeps, GL lines), `Data/Trajectory` (the physics step and knockback maths; tested) |
| Input overlay (T-0302; a replay with INPUTS on draws it even when Show is off, `InputOverlayModule.ReplayAsks`, T-0820; since T-0746, mock `docs/mocks/T-0712-edithud.html` rev 3b: one keyboard-shaped block of the runner's raw keys (`Input.GetKey`), each at its place on an ANSI keyboard, M1 / M3 / M2 stacked flush at its right, faint until held, the game's action in small text under each key when Action names is on (the mock's 10 px, white .57, fitted to the tile, 8 px at least, T-0862); moved and sized as one piece in Edit HUD (the dashed frame while picked); Edit HUD > Inputs: Size, Opacity (80 on a fresh config, T-0835), Pressed colour, Action names, Mouse buttons, Only while pressed, ADD KEY (one press, Esc cancels; bare capitals as the mock, `EditRows.Word`, T-0835) and DEFAULT KEYS; while the page is open each key tile has an x that removes it at once (`KeyBlock.CrossRect`, T-0841, forest-ux I-0253; at the tile's top-right corner, inside it sideways and raised into the gap above, taken before the frame grab; while the x's show, the key's words sit below them, their fonts held to the room left, `KeyBlock.LabelBands`, T-0847; the mouse tiles have none); saved in the HUD profile as `@Inputs.On` / `Keys` / `MouseButtons` / `ActionNames` / `KeySize` / `Opacity` / `PressedColour` / `X` / `Y` / `OnlyPressed`; an old `@Inputs.Layout`'s keys move into the list once. Dropped: lighting by game action, per-tile placing, the mouse-movement box) | `Modules/InputOverlayModule` (Tick samples `Input.GetKey` per key, no allocation; draws in `DrawScreen`; hidden while a cursor shows, shown in Edit HUD), `Data/KeyBlock` (`KeyboardGrid`, `KeyBlock`, `InputKeyList`; tested), `Data/InputLayout` (the old line's parse and conversion, for the move), `Game/GameActions` + `Data/InputActions` (`InputActionTable.KeysOf`: the default keys and the action names); game-notes *Mouse and keys as Unity sees them* |
| The practice label and why a run is not valid (T-0739, T-0740; the bottom-left ON NOW / marker / NOT VALID lines are gone, decisions.md *A lean HUD by default*) | PRACTICE in the title line, in the menu's yellow (T-0779): `Plugin.DrawTitleLine` / `DrawTitleAlone` (also with the HUD hidden, and the title over a load in a run), `Data/HudLines.Title`; the NOT VALID lines: `Modules/RunModeModule.Codes` (under the code - no run number there, T-0779 - or the lines alone), `Data/NotValidWords` (tested); the attempts count as an Edit HUD value (`Attempts`, off by default): `Modules/RunTimerModule` `HudAttempts`, `Data/TimerLayout.AttemptsText`; a split name too long for its column ends in "..." in the timer and the finish panel: `Data/CutMemo` (tested), `RunTimerModule.Splits.RowName`, `RunResultsModule.ResName`; the PLAY warning box: `Modules/RunsTabModule.Quick` `DrawWarnPanel`; the results' reasons: `Modules/RunResultsModule` |
| The HUD's top-left title line (T-0602, T-0709): a fixed element, no tick hides it (T-0782: `HudLines.IsTitle`, not offered in Edit HUD; a stored `ShowTitle = false` is kept and not read); FOREST OVERLAY + version, a fixed look (no palette, theme or HUD text size), the fullscreen menu title's pixel size, drawn at identity on whole pixels with an opaque whole-pixel black ring (the HUD's other lines keep `Core/CrispText`) | `Data/Watermark` (word, sizes, ring step, snap; tested), `Plugin.MeasureTitle` / `DrawTitleLine` (own styles, Montserrat via `Core/UiFont`) |
| The HUD hides while the world is not on screen (a load, the new-game cover, the whole title screen; T-0604), but while a run's attempt is open a load keeps the title, the run code and the timer and the title screen the code and the timer (T-0779); the title screen keeps the version line beside the game's build number | `Data/HudGate` (`ScreenOf` / `Shows` by piece, tested), `Plugin.OnGUI` -> `ModuleHost.SetHudGate` / `Shows(HudPiece)` / `WorldHidden`, `OverlayModule.ScreenPiece` (the timer's is Timer), `Data/TitleLine` (text, the side anchors; tested), `Core/TitleLineView` (drives it from `Plugin.Update`: shown / hidden, the log lines), `Game/TitleBuildLabel` (the line itself: a copy of the game's "BUILD ID:" label, drawn by the game's menu); plugin-concepts *The HUD hides while the world is not on screen*; game-notes *The title screen's build number* |
| Perf log line, game profiler (the profilers, census and probes Dev build only, T-0472; `PerfMonitor`, `FrameTimer`, `StallWatch`, `PerfPatches`, `CameraTrim`, `RestoreGarbage` ship) | `Core/PerfMonitor` (fed by `ModuleHost`, `Plugin.OnGUI`, `DrawTarget`; GC frame lengths), `Game/GameProfiler` + `Data/ProfileTable` (tested; Developer > Benchmarks), `Game/AllocationTracker` (Mono allocation profiler: exact bytes by type, by method with the profiler; Developer > Benchmarks), `Game/RestoreGarbage` + `Data/StepBytes` (a Quick load's garbage per step in its log line while the tracker counts, T-0202), `Game/PerfPatches` (behaviour-preserving allocation patches, created by the always-on `Modules/GameFixesModule` (T-0458); `[Performance]` switches drawn by `Modules/DebugViewModule` on the Developer tab, Dev build, T-0807), `Game/LoadTiming` (`Load timing:` lines: asset unloads, forced GCs, the game's own load timers, scenes, hitches), `Core/ProcessCores` + `Data/CoreMask` (the runner's opt-in core limit, Settings > GENERAL > PERFORMANCE, `[Performance] LimitCores`, off; T-0797), `Game/LoadWaitSpeed` + `Data/LoadWait` (Dev build, off: a save load's 0.5 s wait at timeScale 1, not 0.1, until the parity sampler passes; T-0793), `Game/TitlePrefabs` (Dev build, off: the title's 1.8 s prefab request made while the title idles; T-0795), `Game/MemoryCensus.RunScene` (scene census, bridge only), `Game/FrameTimer` + `Data/FrameTimeline` (`Frame (30 s):` line: waiting vs scripts vs each camera; tested), `Game/RenderProbe` (bridge: what a camera draws, who reads a texture), `Game/CameraTrim` (cameras that drew for nothing), `Core/StallWatch` (`Stall:` lines: a background thread names the hook / module / tab the main thread was in when it stopped for 10 s, also into `logs/stall.log` during the hang; T-0284) |
| Inventory at the runner's frame rate (T-0517; run file, always on, no switch) | `Game/InventoryFrameRate` (installed by `Plugin.Awake`): a postfix on `PlayerInventory.PauseTimeInInventory` calls the game's own `PlayerPreferences.ApplyMaxFrameRate`, so the game's 60 fps inventory cap gives way to the runner's Max FPS (docs/game-notes.md *frame cap*; the moderators' row in tasks/notes/T-0517.md for T-0483) |
| Updates, changelog | `Core/UpdateChecker` (incl. `TidyPluginFolder`), `Modules/UpdateModule`, `Data/ReleaseJson` (`ExtractNotes`), `Data/UpdateView` (the tab's version line: one tag, one action, the grey reason, T-0760; the right column says *No changelog for this version* once a release was read and it has no line for this version (nothing while not read: the left column says why), T-0811) + `Data/ChangeLines` (the notes as New / Changed / Fixed lines); RESTART TO INSTALL asks in the switch's box while a run or the timer is going, `Data/UpdateStaging` (staging under any file name), `Data/ReleaseHashes` (every download's SHA-256, T-0475), `Core/UpdaterInstaller`, `patcher/` (+ the practice file's staged removal), `CHANGELOG.md`; the stable channel: docs/areas/release.md |
| Network switches (what is asked online by itself) | `Core/NetworkSwitches` (`Network.CheckAtStartup`, `Network.RefreshAutomatically`; T-0326; `Network.TestVersions`, the update channel, T-0475), Settings > GENERAL, UPDATES; every automatic request checks one, each list has a Check now when refresh is off |
| Borderless windowed (T-0587; decisions.md *Borderless windowed*) | `Modules/DisplayModeModule` (Core, both files: `[Display] BorderlessWindowed`, applied again each launch and whenever Unity puts the frame back; Alt+Enter to fullscreen ends it), `Game/DisplayModeOption` (a third item in the game's Options DISPLAY row `MenuOptions.Fullscreen`, postfixes on `Awake` / `OnChangePreset`, a prefix on `CopySettingsFromGUI`; game-notes *The Options display mode row*), `Core/GameWindow` (Win32: the Unity window of this process, its style, its monitor), `Data/DisplayModes` (style bits, row index, next step; tested) |
| Load leak diagnostics and fix | `Game/LoadWatcher` (every load), `Game/MemoryCensus` (static + DontDestroyOnLoad roots, sizes, threads, Unity objects by type), `Game/LeakedThreads` (stops the two threads a load leaves), `Game/StaleSubscribers` (drops dead event subscribers), `Game/PathPoolCleanup`; owned by the always-on `Modules/GameFixesModule` (T-0458; `[Fixes]` keys, toggles on the Developer tab's Load fixes, Dev build, T-0807), the prune run once per load (`Data/OncePerLoad`, tested: re-armed when a load starts) by its own `LoadWatcher` (so it runs in the Race profile too, T-0471), or earlier by `Modules/SavestateModule`'s load handler before its census |
| Logs in the inventory (gameplay mod) | `Game/LogStore` (patches + transpiled holder / repair reads; `logs` savestate header), Settings > GAME (`Modules/InventoryToolsModule`, practice file, T-0474 / T-0781: PLAYER - god mode, no blood, no stagger through `Ctx.DeathTools`; WORLD - fast building, logs as a tick + a number typed in place (`MenuRows.TypedValue`, `Data/GameNumbers`: out of range red and not kept), killed enemies after a restore RESPAWN / STAY DEAD; ITEM CAPS under a ticked band (off: rows grey in place), `+ Item` opens the list form's Adding row, the new row arrives with its number picked; in a run the category's say is one band note; HUD `Logs n / cap`; no tab; `Modules/InventoryModule` shows the Logs value through `Core/IInventoryTools`); game-notes *Logs* |
| Timed run split order | `Data/SplitSequence` (pure, tested) |
| QA team tooling (`QaModule`, `QaList`, `ZipWriter`, `qa/`: Dev build only, T-0472) | `Modules/QaModule` (QA tab: list, answers, log-line evidence, Mark, report zip), `Data/QaList` (list / answers format, tested), `Data/ZipWriter` (stored zip, tested), `qa/*.txt` (shipped lists), `Core/LogKeeper` + `Data/LogArchive` (last 3 sessions' logs in `config/ForestOverlay/logs`; at startup a Unity crash folder gets its session's log + `unity.log`, `Data/CrashFolders`, tested), `Core/UnityErrorLog` + `Data/UnityLogFilter` (`Unity:` lines: Unity's own errors / asserts / exceptions, render thread included, also into `logs/unity.log` at once; repeats counted, 30 a minute; tested; T-0276) |
| **Live test bridge** (Dev build only, T-0472) | `Modules/BridgeModule` (file polling, queue, commands, `mark` / `shot` / `anim`), `Game/ObjectProbe` (generic reflection: find / inspect / get / set / call), `Game/AnimProbe` (player animator readout), `Game/DebugViews` (`MarkerBehaviour`), `Game/InputInject` + `Data/InjectedInputs` (press / hold the game's controls, tested), `Game/FsmExport` (`fsm`; its value text in `Data/DumpText`, tested), `Data/BridgeCommand` (parsing, tested), `scripts/bridge.sh` (this end), `tools/BridgeMcp` (the MCP server over it, incl. the QA Discord bot) |
| **Live session** (T-0490; Dev build only, T-0472) | `Modules/LiveLinkModule` (button, code, banner, the steps panel under it with answer buttons and a reply box, clicked while `live.click` (Left Alt) is held - T-0499, `Data/LiveSteps` tested; the 0.5 s relay to forest.deter.cloud), `Data/LiveLink` (the site contract, tested), `Data/LiveGuard` (what a remote session may touch, tested; applied by `Game/ObjectProbe.Guarded`), `BridgeModule.RemoteEnqueue` / `TakeRemoteOutput` / `TakeReadyShot`, the `log` command; docs/bridge.md *Live sessions* |
| **The run file's Runs tab** (T-0545 slice 2, redrawn in T-0622 to `docs/mocks/T-0622.html`; quick run start T-0594: it opens on a **category list** (groups, RECORD / BY / PB / RUNS, Up / Down / Enter) and a click opens the **category page**: crumb, name + RULES panel + PLAY, the setup row, then the board; Esc / Backspace step back, `MenuLevelOpen`): two-row run setup, the board (sticky YOU row, DELTA from the runner's side), the picked run (Compare to drives a board run's comparison too); the runner name and the send switches live in Settings > GENERAL (T-0748) | `Modules/RunsTabModule.Quick` (the list, the page's top, RULES, keys), `Data/CategoryList` (groups, not-runnable reasons, rules text, list height / focus scroll, `RunsPageNav`), `Data/TableColumns` (column widths), `Modules/RunsTabModule.Menu` (the fullscreen tab; no status lines under the setup, the divider meets its line as a T), `Modules/RunsTabModule.Layout` (`DrawTabLegacy`, the old window's side by side / stacked layout for the Panels and Search modes; the shared helpers), `Modules/RunsTabModule` (the practice file's sections, `TabShown`), `Core/Dropdown` + `Data/ListPick` (one list form, T-0774; ui-pass.md *The closing review* rounds 6-12: the value with one thin chevron 8 units off the row's right edge; a click opens the row in place into its choices, flush left, no box, 36 / 44 of the row high, the page below moves down by `Height`; the lit row a faint band, the label the menu's yellow (`LabelTint`); the pick grey with a yellow caret, typed letters replace it and narrow the list best first with matched letters yellow, `Data/DropdownFilter`; the pick and `SetTaken` items not offered; arrows + Enter or a click choose; Esc (the window's path, `CloseAll`) keeps the pick; at most 8 rows, the wheel one row, the flat bar; `Adding`: a row being added is the typing line; SUGGESTED / time marks grey at the right, group rows; the page scrolls so an open list shows whole, the wheel moves the list over a list that scrolls and the page elsewhere; a list with nothing to offer has no chevron and does not open; tested) - the Runs tab's difficulty / plane spawn / compare to, the run file's category, Settings > DEATHS *On death* (practice file; `MenuRows.ListRow`), Practice group (the spots' groups; `FreeText`: Enter keeps the typed letters - an exact name reuses that group, else a new one - unless arrows or the mouse lit a row, Tab completes to the lit match, letters cleared + Enter moves the spot to the default group, `SegmentFormat.DefaultGroup`), cave / event / checkpoint item (`Core/ItemChoices`: the game's items), the practice Runs tab's Compare to (best / last / average / best segments, then the site's runners), LiveSplit comparison / file / rows, the item caps' add row (capped items and logs not offered), Edit HUD's profile row, the QA list; the game's option rows draw their closed value themselves (`ChevronFor`) and open the same list through `Draw` with `CoverBottom` set: it lies over the rows below and opens upward when it would run off the screen (`DropdownMath.CoverTop`, T-0780), `Modules/CategoryBoardClient` (`board.txt` per category / difficulty / view with `speedrun=1`; a speedrun.com-linked category reads its whole board, as speedrun.com splits it, `RunsBoard.BoardDifficulty`, T-0738, ETag, worker, cache) + `Data/CategoryBoard` (format, tested; speedrun.com rows T-0639: `Src`, `Tool`, `SrcUrl`, `IsSpeedrunCom`; drawn by the `RunsTabModule.Layout` helpers at its end - the grey SRC tag after the name, the picked row's FINAL TIME ONLY / BEST WITH THE TOOL / OPEN ON SPEEDRUN.COM / SHOW TOOL RUN, `_showTool` - in the menu `DrawMenuSrcPicked`), `Data/RunsBoard` (times, deltas, cumulative splits, bars, pinned row, difficulties without Hard Survival; tested), `Modules/OwnRunsReader` + `Data/OwnRunData` (own best / last / average / best segments of `newgame-<id>` on a worker), `Data/BoardComparison` + `RunTimerModule.Splits` (`Reference.Board`: compare against a board run, never saved; `Runs/CompareTo` keeps the own pick), strip API in `Modules/RunModeModule.Categories` / `.NewGame` (`NewGamePick` opens on the category's suggested spawn), PLAY on a run-spot category `Modules/RunModeModule.SpotStart` + `Data/SpotStart` (the official save from the site's spot, kept in `run-starts/`, hash-checked; tested; T-0638) |
| **Run mode** (a run spot's Restart = a run, practice locked, integrity report, codes + receipts, categories) | `Core/RunMode` (`Ctx.Run`: `Refuse(feature, what)` at every practice entry point, `Locks` / `Forces` for gameplay switches, flags, `Use`), `Data/RunCategory` (the categories' text + features, tested, linked by the site), `Modules/RunModeModule.Categories` (fetch, cache, Runs tab pick), `site/ForestSite/Categories` (versions, speedrun.com sync, judging, tested), `Modules/RunModeModule` (attempts from a run spot or a new game, never by hand since T-0574; section at the top of the Runs tab), the run spot's start through the game's own load `Core/IRunStart` + `Game/RunStartLoad` (+ `Game/TitleLoad`'s preset read, `Game/RunReset`; started by `Modules/PracticeModule.StartRun`, the preset made over the bridge (`BridgePresetFromSlot`, no editor button since T-0544): `Game/GameSave` (the game's own save into its slot) + `SavestateModule.SaveGameAsStartState` / `StartStateFromSlot`) and `Data/RunPreset` (Resume's difficulty rule, the hash, the run-spot rule; tested), a new-game run spot's start (`newgame =` line, T-0595) `Game/NewGameStart` (the title's New Game, the spawn pinned by the game's override, the skip, x1 until the plane is down then x3 (T-0831 / T-0832; x10 until T-0790 cost spawned trees) under a black cover drawn by `Plugin.OnGUI`, muted) + `Data/PlaneSites` (the 12 markers, name -> index; tested), `Modules/RunModeModule.Codes` (the hash chain, the on-screen code, the log), `Modules/RunUploadModule.Attempts` (nonce, checkpoints, outbox, links; attempts deleted on the site leave the list: `Data/SentAttempts`, tested), `Data/AttemptChain` (log + chain, tested, linked by the site; `move` lines), `site/ForestSite/Attempts` (endpoints' logic + `Judge` + `MoveNotes`, tested), banned-move detection `Data/MoveDetector` (tested) + `Game/MoveWatch` + `Game/ClipWatch` (clips, lifts) + `Modules/RunModeModule.Moves`, `Game/RunIntegrity` (game hash, other plugins / patchers / code, foreign Harmony patches, `Cheats` statics), `Data/RunReport` (findings in plain words, tested; `practicepack` = not installed / installed, not loaded, T-0474), `run-reports/`; **no official run while the practice file is loaded** (author, 2026-12-08, T-0474: `RunModeModule.OfficialRunsAllowed`; START RUN hidden / blocked with a one-line reason, a run spot loads as practice); design and phases: [`docs/run-mode.md`](../run-mode.md) |
| Cutting a player action on a reset | `Game/MenuClose` (the pause menu / inventory, before anything - they stop game time), `Game/BookClose` (the survival book, first), `Game/BuildMode` (a blueprint out: put away, the captured one back - `blueprint` header), `Game/AnimReset` (rest learned in `PracticeModule.Tick`; called after in-place restores and teleports; switches no held-item bool off when the hands changed since its rest - `Data/ResetPlan`, T-0487), `Game/DeathSequence` (the game's own death in progress ended on an in-place restore / Go; the death count reset as a load does, T-0248) |

## Harmony

Prefer read-only Harmony `Postfix` observers — for update resilience and plugin
interop, not legality. Harmony is HarmonyX 2.7, via `BepInEx.Core`; no extra
package. The one place that **replaces** game behaviour is `Game/DeathHooks`
(prefixes on `PlayerStats.CheckDeath` / `Fell` that skip the original only when
quick-load or revive acts), plus the practice file's restore-window patches
that act only while a restore armed them (`Game/BossHold`: Megan's trigger
held; `Game/SwimTools`: `disableSwimming` with `onRope` held true, T-0572).
Patches take `__instance`, `__args` and
`__originalMethod`; key lookups on `Type::Method` strings, not `MethodBase`
identity.

## UI

**`F2` opens one window; everything is a tab.** A hotkey per panel does not
scale. Per-feature keys still exist and are rebindable, but they open the
window on that tab and are **unbound by default**.

**One kit for every frame** (T-0773, the closing review; `Core/MenuRows.Kit`,
`Data/CaretEdit`): a heading is a band (#262626, white capitals; a heading
tick sits in the band and, off, greys its rows in place); 44 px rows (36 in
lists and KEYS); labels sentence case, values and actions capitals; a plain
tick at the right (at the left only with an arrow or a handle); a choose-one
as underlined words; a typed value with no box (a yellow caret; Esc puts it
back, Enter keeps it); a number as a hairline slider and a typed number, no
unit; an action as bare capitals; ESC + its word at the bottom left; one
yellow, `MenuRows.Yellow` (227, 195, 0; the palette's accent and every copy
read it). Stage 1 moved Settings and Edit HUD onto it; stage 2 Views, Updates'
Tool row, the first-start box, the Edit HUD footer (the profile at the right of
ESC DONE, opening in place above it), add-item field and the timer's colours
(a row each, the presets in place under it), Practice's spot list and the row
over it, the not-valid box's PLAY ANYWAY, and no your / my on the timer, the
finish panel and the Runs tab (VS PB). A tab types through the kit's one
typed value (`MenuRows.SliderRow` / `TextRow` / `FieldRow`); `MainWindowModule`
asks the tab's own level, then `MenuRows.KitTyping`, before ESC leaves the tab.
Still on the old look: Practice's spot page (T-0762 rebuilds it), the Runs
tab's legacy Panels / Search layout.

Tabs, in order: Practice, Runs, 100%, Views, Settings,
QA, Updates, Developer (QA and Developer: Dev build only, T-0472). **Developer** (`Modules/DeveloperModule`, last) holds
what a run never needs - test bridge, benchmarks, experimental features,
TAS, memory census, dumps, and the developer-only keys (dumps, type
explorer, TAS, QA; drawn by Settings, T-0263) - each fold drawn by the
module that owns it (T-0226). **Settings is pages** (T-0748, mock
`docs/mocks/T-0712-settings.html`, the closing review's form; `Modules/SettingsModule.Pages`,
`Core/MenuRows.Kit`, `Data/SettingsPages`): KEYS (two 640 px columns of groups, 36 px rows,
`KeyPage`: a changed key yellow with a reset mark, a waiting row yellow,
clashing rows red; a key held while the next is pressed binds the pair,
`Shift + \`, the row showing `Shift + ...` while it waits, T-0777; HOLD TO RESTART OR ABORT as a hairline slider + a number typed in place,
`HoldNumbers`; with the practice file it sits under PRACTICE AND RUNS so it is on
screen, and the right column holds the modes' keys PAINT, ZONE EDITOR, REPLAY,
FLY, T-0776; the page scrolls by whole rows, a group's band one row that sticks at the top of its column, T-0775), KEY REMAPS (the extra bindings in the remap look: INPUT -> ACTION
rows with an x, a + row; the action list is typed to narrow, in place;
T-0589's key-to-key remaps later), GENERAL (name typed in place; SENDS TO THE WEBSITE: one switch for
runs and attempts, `SendSwitch` merges the two old keys once; Hold back runs under it; problem
reports, with the held reports' SEND / DELETE row (T-0782); PBs to Discord; Delete the runs behind the typed phrase `delete runs`, DELETE
/api/runner/data; UPDATES; 44 px rows), and the practice file's GAME / PAINT (T-0781, mock `docs/mocks/T-0712-practice-settings.html`; kit rows too; a removal asks in one box, `SettingsModule.Ask`; no PERFORMANCE / LOADS page since T-0807). Typing is in place (no text box, `Data/CaretEdit`: Esc puts the
value back, Enter keeps it; the page's). No HUD page and no theme (decisions.md *No themes in 1.0*); a new
install answers one first-start box (`MainWindowModule.DrawSendQuestion`). With the practice file, GENERAL opens on OVERLAY FEATURES and KEY HINTS: the
feature ticks Timing, Views, 100%, Paint, Game, Online (Spots always on; T-0786, mock
`docs/mocks/T-0712-first-open.html`), first offered once in the practice file's first-open
box (all off, an older install too, author 2026-12-17; A = all / none,
Enter continues; modal, the page under it drawn dimmed on a repaint only, 563 units wide with a 1 px edge, `FeatureBox.Width` / `DrawPageUnder`, T-0812; `MainWindowModule.Features`). A feature off has
no tab, page, keys or HUD piece (`OverlayModule.Feature` / `TabFeature` / `TabAlsoFeature`, `ModuleHost`,
`HotkeyMap.Registering`; the Runs tab is Timing's (and Views' in the Dev build, for its speed graph and recordings, T-0763); no Map tab in 1.0, `MapModule.HasTab` false; KEY HINTS list only modes of ticked features); its settings stay as left (`Core/OverlayFeatures`, `Data/OverlayFeatures`, tested).
The HUD-wide options sit in Edit HUD; Sizes follow the screen and the trend
colours are config-only until T-0743 places them
(T-0018: no info box - a column of values, placed values, orange flags); Views > RUN LINES holds the run lines' options (T-0763; shown
only while on; your own line is hidden while a run is going unless
`[Runs] RunLineOwnLive` is on, T-0393) and Views > REPLAY the ghost's look + an opacity for the ghost and replay (the ghost's switch is on RUN LINES); the results panel has its own load-time choice. The QA tab goes at the public release. The type explorer keeps its own window (`F10`) — it needs the
space and is a dev tool, not runner-facing.

**The window scales with the screen's height** (T-0324, author 2026-10-15):
it is laid out in pixels of a 768-high screen and drawn x`Screen.height / 768`
above that (x1.41 at 1080p, `Data/UiScale.WindowFactor`), so body text is
~17 px at 1080p (XAG 101: 18); hints, tips and fold summaries are body size.
`MainWindowModule.ScreenRect` stays in screen pixels for the HUD pieces.

While the window is open the player is held (`LockView`) and the game's key
map is switched to `Menu` (`Game/GameInput`), so clicks never reach the game.
The overlay's own hotkeys are held too (`Data/HotkeyGate`, T-0512): only the
window's keys (`panel.*`, `tab.*`, `ui.*`) and QA mark / dump fire, and while
text goes into a box or a filter line no key that types fires at all; the
live session's reply box holds them the same way with the window closed
(`HotkeyMap.HoldTyping`).

| Default | Action |
|---|---|
| `F2` | Open Forest Overlay |
| `F3` | Hide / show the finish screen (until the next run) |
| `F4` | Finish screen: open the run's page on the website |
| `F5` | Show / hide **all** overlay UI |
| `F6` | Save spot here |
| `F7` | Restart the selected spot (restores its start state, if it has one; a timed segment arms its run). Run file alone: start / restart a new-game run |
| `F10` | Type explorer |
| `F11` | Write dumps |
| `F12` | Manual split / finish (never starts or finishes an official run) |
| `[` | Abort run (in an official run it ends the timed run; the next starts with a new game) |
| `Keypad *` | Freecam (Esc leaves it too) |
| `Mouse 4` / `Mouse 5` (hold) | Paint / erase paint (practice file loaded) |
| `X` | Undo the last paint stroke (practice file loaded) |
| `Up` / `Down` (hold to repeat) | Scroll the finish screen (the game binds no arrow key, docs/game-notes.md *The default bindings*) |
| *(unbound)* | HUD values only; each tab |

Hold to restart (T-0516): past 30 s into a timed attempt, F7 (both uses) and `[` fire only when held 0.5 s; a ring round the key at the screen centre fills (red for `[`), letting go early does nothing; under 30 s, or with no timed attempt, a tap fires. Restart from checkpoint (unbound by default) is held the same way, counted from the checkpoint's time instead of the run's start (author 2026-12-12); still short of the checkpoint it counts the run's own clock, and with no usable checkpoint state a tap fires (it does nothing then). Both numbers are settings (Settings > Keys; `Hotkeys` `holdAfterSeconds` / `holdSeconds`, 0 s hold = off). Code: `Data/HoldGuard`, `Data/RingPixels`, `Core/HoldRing`, `HotkeyMap.AddHeld`.

`F1` is deliberately free — the game's own dev console uses it.
All keys are rebindable in **Settings** (the developer keys in
**Developer > Keys**, Dev build), or in
`BepInEx/config/com.deter.forestoverlay.cfg`.

A bind may carry a held key (T-0777): any key held while another is pressed
binds the pair (`Shift + \`; Shift, Ctrl, Alt, Cmd, Windows match either
side). A pair fires only while its held key is down, and a single key on the
same key does not fire then (the pair wins). The `[Hotkeys]` entries are text
since T-0777: `F2` or `LeftShift + Backslash` (the KeyCode values written
before read as single keys; text that is not a key falls back to the
default). A key a module reads itself goes through `HotkeyMap.IsHeld` /
`IsPressed`, its label through `Binding.Name`. Code: `Data/KeyChord` (the
text, the name, the match; `KeyCapture`, the rebind's first key waits until a
second comes or it is let go; tested), `Core/HotkeyMap`,
`Modules/SettingsModule` (`CaptureKey`).

Every key the tool reads is a bind (T-0776, ui-pass round 5; T-0783's defaults,
a runner's stored binds keep loading): the zone
editor's (`zone.*`: click place, right click undo click, the turn binds R / Shift+R beside the wheel (T-0523)
(the mouse wheel turns the grid), Tab / Shift + Tab next / previous zone, G grid
size, Backspace remove), the
replay's (`replay.*`: Space, Left / Right 5 s and Shift + Left / Right 1 s, `,` / `.` a
frame (pausing), Down / Up speed, V the next view, 1 / 2 / 3 SPLITS / INPUTS /
ACTIONS, right click the cursor, R from the start; the per-view keys went) and
flying's (`fly.*`: W A S D, Q / E, Shift fast, Ctrl slow;
freecam, the zone editor and the replay's free view; `fly.look` went in T-0783);
Esc is the one fixed key (Enter leaving the zone editor is ZONE EDITOR Done). **A mode owns its
keys while it is open** (`Data/KeyModes`): its binds are never dispatched, its
module reads them (`Core/ModeKeys`, `HotkeyMap.HoldMode` each frame it reads),
and a global bind on the same key does not fire meanwhile (Up / Down rewind
speed, not the finish screen's scroll, in a replay). KEYS marks a clash only
between binds read together (the same mode, or FLY with the zone editor or the
replay); a mode row also takes a left / right click. The modes' key rows
(`Core/KeyRow`, T-0783), the replay bar's caps and Views' freecam line name the
bound keys, rebuilt when one changes. Keys are rebound only on KEYS: the PAINT page and Views'
Freecam row show theirs as caps (`SettingsModule.DrawKeyCap`) that open KEYS at
the row, scrolled into view and lit (`ShowKey`). The Developer tab's keys and
the trajectory preview's row beside its switch (Dev build) still rebind there.

## What works

Module host with tabbed UI, rebindable hotkeys, HUD, velocity, per-item
inventory, 100% checklist + nature guide + To Do list, type explorer, dumps,
unified practice spots/segments with an in-game editor and zone preview,
segment-driven timed runs with **ordered checkpoints**, ghosts, live deltas
and run lines, full player-state capture, **separate endgame split events**,
**quick-load on death (no menu)**, **practice revive** (no hard-landing
aftermath), cave-aware teleports, **savestates** (capture / restore in place
/ restore with load, no save slot used, **across saves**), **segment start
states** (in the route fingerprint), **sharing** (one `.foseg` file per
segment, Export / Import) and **website spots** shared by runners,
turned box zones, coordinates as text fields, debug views (freecam / colliders /
triggers / wireframe, with size and name filters), game input blocked while
the window is open, an on-screen notice, a 30 s perf log line,
self-installing updates **with a changelog in the Updates tab**, a
**memory census on every load**, offline IL
scanner, the live test bridge with its **MCP server** (drive the game,
screenshots, logs, restart / update the game) and the **QA Discord bot**;
a **LiveSplit-style splits panel** on screen (every column toggleable, set
up and sized in Edit HUD mode; Compare to:
PB / best segments / another runner / a LiveSplit file), the autosplitter's
events, one-click `.lss` import, run uploads to **forest.deter.cloud**
(spots, runs, comparisons, photo map, 3D world), gameplay mods (god mode,
item caps, logs in the inventory, fast building), each named by an "ON NOW"
line among the game's own bottom-left messages.

## Performance reports

- **Performance reports**: another runner's slowdown with ghost lines /
  recording (not reproducible here, 4080 Super / 7800X3D), maks's
  background performance - read their `Perf (30 s):` / `Slow tick:` lines
  before changing anything (`Slow tick:` and the Perf line's `most:` need
  Diagnostics.MeasureModules on since v0.24.411, T-0460 - a release has no Developer tab: ask them to set `MeasureModules = true` under `[Diagnostics]` in the config file). Author's own: overlay tick <= 0.02 ms, GC 0-1
  per 30 s; one-off `Slow tick:` lines for `collectibles` / `inventory`
  (15-100 ms) while the player binds during a load, and `deaths` /
  `savestates` (~100-490 ms) while a load starts, are the load itself -
  left alone.

## Gotchas

One line each, numbered as in [`docs/gotchas.md`](../gotchas.md) (full story, version and fix - read the entry before working near it). A new lesson gets the next number there and its one line here, in the area it belongs to, ending with its marker: `[check: <lint / test>]`, `[check: T-n]` (the task building it) or `[judgement]` (`lint.py` checks it; T-0009).

### Game and engine

1. **The game re-asserts state every frame** - set its own flag (`IsMouseLocked`, `LockView`), never "win the frame". [judgement]
2. **`OnGUI` runs several times per frame** - never allocate in it. [check: lint.py alloc]
3. **A throwing `Awake` silently kills the plugin** - try/catch every lifecycle method. [check: lint.py check_lifecycle]
4. **Don't trust assumed names** - everything in `src/Game/` comes from a dump or IL. [judgement]
5. **The F11 dump is metadata only** - behaviour questions go to `tools/ILScan` (`strings` finds `SendMessage` callers). [judgement]
6. **Cached component references go stale across a load** - re-resolve; prefer the game's statics; a stale one holds the old world in memory (T-0056). [judgement]
7. **Edge semantics** - a start zone fires on crossing, checkpoints / ends on entry. [check: CrossingTests]
12. **`OnRenderObject` runs once per camera** - GL overlays check `DrawTarget.ShouldDraw()`. [check: lint.py check_render]
13. **Search `strings` for every method of an action** - cutscenes start by `SendMessage`, invisible to `refs`. [judgement]
14. **Labels from memory are guesses** - confirm runner-visible names against a log. [judgement]
16. **The log and the bridge are the test harness** - every mechanism logs one line saying what it acted on; every prefix and its meaning: `docs/log-lines.md`. [check: lint.py log catalogue]
17. **A library method may do X in one mode only** - read the whole body (`ilscan body`). [judgement]
18. **Static or instance: check before binding** - `ilscan type` marks statics. [judgement]
22. **A hook runs mid-method; the caller carries on** - read the caller past the call; apply a sequence's end state. [judgement]
23. **Whose lock is it?** - note what the game already held; hand back only what you took. [judgement]
24. **A static walk cannot see every root** - count threads, read `OnDestroy`, ask what the title screen clears. [judgement]
25. **A theory from IL alone is a guess** - ship the log line that proves it first. [judgement]
27. **Read the whole "removed" line** - check every item a removal names was really taken. [judgement]
29. **A value the game fills in later reads as a default** - wait for the value, not a count; test several kinds. [judgement]
30. **Check when a file is created before planning to copy it** - BepInEx truncates the log first. [judgement]
32. **Look for the game's reverse operation first** - `Regrow` / `Respawn` / `Reset` / `Restore`. [judgement]
33. **Copying a scene object** - copy under an inactive holder, local values, reset runtime flags. [judgement]
39. **A pool object carries its first user's state** - compare handles / clone names across visits. [judgement]
41. **Where in the frame a call runs matters** - look for one-frame guards (`LockPlace`); bridge `call` runs in `Update`. [judgement]
43. **A switch can be latched off before you arrive** - ship a "did it see anything" count with a runtime hook. [judgement]
46. **A symptom that appears later can be a coroutine finishing** - look again after every pending timer. [judgement]
52. **A hook can run twice before the Destroy lands** - key "do once" on the instance; pairs of identical log lines are the tell. [judgement]
53. **A game's own database can be wrong** - spot-check it against live objects before building on it. [judgement]
54. **Drive a UI the way the game does** - `SetActive` pokes skip the game's teardown; show things through its own click path. [judgement]
55. **Read what the fallback changes, not only why it fires** - a harmless fallback's message can be the whole symptom. [judgement]
56. **`Camera.CopyFrom` copies the Camera only** - a game camera's look lives in its sibling components; move the real one. [judgement]
57. **The player's things are not all under the player** - the inventory's views are their own root (`INVENTORY`); list the player's roots before deleting "outside the player". [judgement]
58. **Switching a camera off changes Unity's "current" camera** - the last one drawn; `targetTexture` set on it outside rendering is a native crash. Native crash dumps are readable with Unity's player PDB. [judgement]
62. **Record what changed, when the game changes it** - not a fixed list per sample: `ilscan writes` finds every writer to hook (v0.24.161 items). [judgement]
100. **A dump's function name can be one of several folded functions** - check the PDB for others at the address; Mono JIT frames are read from the rbp chain, and a Vector3 left in a frame can name the object (T-0143). [judgement]
102. **List a flag's writers before reading it as one event** - `onRope` is also every cave-mouth crawl and four cutscenes; a game snap (a cave mouth, 9 m) is not a teleport (T-0242). [judgement]
103. **A restore in place keeps everything outside the save, running Invokes and coroutines too** - diff the player's fields after a Full load vs in place, then check `IsInvoking` (T-0248). [judgement]
104. **A render-thread crash names the command, not who queued it** - find a native call's senders by its vtable slot in the exe; Unity's own errors (the d3d11 line) are in no kept log (T-0190). [judgement]
110. **A collider is not the drawn shape** - a pool rock's collider is a sphere (Rock05, r ~2.6 m), far off the game may draw a coarser cave mesh (+-17 cm), and a cave's mesh collider is itself up to 10 cm off its near mesh; aim at what is drawn (the depth texture), snap to a mesh collider only from 10 m, and let paint show further in front of the scene (8 %) than behind it (2 %) (T-0296); known limits shipped: far pool rocks (trigger sphere only, T-0352), the 8 % band's trade, old strokes on rock spheres vanish, +2.2 ms a frame while painting. [judgement]
116. **A view gathered around the player goes stale under a flown camera** - the replay camera is a second freecam; place it around `DrawTarget.FreeCam`, else the player; a version named in a report is a guess until the session log agrees (`Replay camera: on`, a constant verts/frame) (T-0389). [judgement]
119. **A real mouse does not report every frame** - a per-frame raw delta is zero on many frames while the mouse moves; gate on a hold-off or smoothed velocity, never "moved this frame" (T-0383). [check: in game]
122. **A prefix on a tiny getter misses callers compiled before the patch** - Mono inlines it at the caller's JIT; transpile the readers that must see it, and test with a caller the game already ran, not by reflection (T-0431). [check: in game]
127. **A process the game starts is still the game to Steam and to Doorstop** - it inherits `DOORSTOP_DISABLE=TRUE` (a game it starts has no BepInEx) and Steam ignores `steam://rungameid` while it lives; hand it to `explorer.exe` (T-0606). [check: ProfileSwitchTests]

### Restores (savestates)

20. **A restore can bring back a flag without its effects** - send the game's message for the state (`InACave`). [judgement]
21. **Ids are per game, not per scene** - cross-save work maps ids (`AdoptPlayer`). [judgement]
26. **A restore runs frames** - judge the "before" state when the restore starts. [judgement]
34. **One teleport, many callers** - `grep MoveTo(` and cover every caller. [check: lint.py moveto baseline]
35. **Parity with Full load stops where the save stops** - decide against the capture. [judgement]
36. **A diagnostic read mid-rebuild reports the rebuild** - re-read a few seconds later. [judgement]
37. **"Left alone" is not "stopped"** - stop an action in flight, apply its end state, then restore. [judgement]
38. **Bookkeeping must survive the restores it serves** - test the chain, not one restore. [check: e2e restores]
96. **An absence check needs a presence control** - assert the object is there before the cut; `find all` also sees the keepers' inactive copies (NatureKeeper's cut bushes): look for the live object at its scene path. [check: e2e restores]
40. **A cutscene can parent the player** - test via `restore` (no teleport); set tests up the way a run reaches them. [check: e2e restores]
47. **A restore that throws the player: ask what held the body** - kinematic modes (rope, zipline, sled, climb, glider). [judgement]
48. **A frozen frame can count as game time** - `maximumDeltaTime` is 9 once a save was loaded; time the event, not the freeze. [judgement]
131. **A time-scale fast-forward multiplies the frame cap, and the cap is not a constant** - Unity caps a frame at `maximumDeltaTime`, then scales: set it to step / `timeScale` for as long and put back what was read (0.3333, or 9 after the process's first save load); the floor is `fixedDeltaTime`. [judgement]
79. **A component that sets itself up once misses an in-place load** - `_initialized` + `DelayedAwake` (nature guide, to-do list); a save field back is not the state back. [judgement]
80. **Serializing has side effects** - `OnSerializing` writes live fields (the book open: hands recorded as stowed); decide what a capture records from live objects. [judgement]
81. **A carried object is saved where its parent puts it** - a pushed sled is the player's child (restored near the origin); read what an action parents / destroys and look at the object after a restore. [judgement]
84. **The same game call can need setup only one entry path does** - `LoadSavedLevel` from the title screen hung (no prefab list); drive the menu's own path (`Game/TitleLoad`). [judgement]
87. **An exit is an event, not a flag** - our tp out of the endgame cleared `IsInEndgame` only; the game's `ExitEndgame` event also turns the sun back on. Invoke the trigger's UnityEvents; test from a save loaded inside. [judgement]

### Performance and rendering

11. **`Resources.FindObjectsOfTypeAll` is a stutter** (and `FindObjectOfType`: 22-25 ms in ForestMain) - prefer the game's static handle, else find once, keep (`Game/SceneCache`) or note them as they start (`Game/ElevatorRides`), rate-limit re-searches; check `Slow tick:` lines first. [check: lint.py findall baseline]
42. **Measure the measurement** - ask what the instrument adds; baselines on a fresh launch (the profiler's hooks leave garbage until a restart). [judgement]
45. **Load waits are not their stated time, and diagnostics can be the hitch** - time in real seconds; cost every on-event diagnostic. [judgement]
49. **One heap reading after a load is not a trend** - read `GetTotalMemory(true)` over a minute, with a control, and twice in a row each time (the first forced GC after a load keeps the old world for its finalizers). [judgement]
50. **A camera costs its culling whatever it draws** - count cameras (`Frame` line) before optimising what they draw. [judgement]
51. **The picture needs eyes** - a render change that measures right can still freeze the screen; ask the author to look before a release. [judgement]
59. **Log the work, not the queue** - a queue shows what waits; hook the enqueue (bounds + caller). Check a merged game list is ever cleared. [judgement]
101. **A swallowed exception is garbage nobody sees** - binding by shape, check the member's type too; an exception type in an allocation report is a bug looking for its catch. [judgement]
105. **A forced collection can be in the right place** - the collector's own trigger may be a couple of restores away; skipping the game's `GC.Collect` moved the pause into play (T-0202). Measure the trigger and where the pause lands; cut garbage instead. [judgement]
108. **A stopwatch around a call misses the frames it sets off** - `UnloadUnusedAssets` and a queued `Invoke` land frames later; time an action by its frames (`FrameTimer.Spikes`), then split the long ones (T-0072). [judgement]
111. **D3D11 flips textures under you** - `Graphics.DrawTexture` target to screen drew mirrored (use `Blit`); `Blit` ignores the material's texture scale / offset (draw a GL quad); a GL quad over a depth texture needs v flipped when `graphicsUVStartsAtTop` (T-0296). [judgement]
133. **A load measured on one game mode says nothing about another** - the Standard game's save load takes `WaitPointFiveSeconds` at `timeScale` 0.1 (5 s real); a Creative save skips it, and the notes had said "not hit". Measure on a Standard save, read `timeScale` during a timed wait (T-0534). [judgement]
113. **Per-point maths every frame is slow on the game's Mono** - Vector3 operators, lists and per-frame index lists cost 3x floats into arrays with a fixed index pattern (1.02 vs 0.30 ms, 1,491 points); time each phase live (T-0368). [judgement]

### UI

31. **UiText covers the HUD and fixed labels too** - after UI work, sweep tabs with `shot` and push a long value through. [check: lint.py label20, e2e tabs (shots, for eyes)]
60. **A config write saves the whole file** (86 ms) - sliders / text fields keep the value and write once it settles; drags write on release. [check: lint.py cfgwrite baseline]
61. **A sentinel inside the value's range is reachable** - `PanelX = -1` ("right edge") was hit by a drag past the left edge; clamp live input, apply the sentinel only to the saved setting. [judgement]
107. **A dynamic font forgets glyphs not asked for lately** - a large font size whose characters change (Speed 0.00 <-> digits) rebuilt its texture, ~20 ms a time; keep the glyph set requested every repaint (`HudWidgets.KeptGlyphs`). [judgement]
109. **A scaled `GUI.matrix` stretches text** - glyphs are rasterised at the font size and blurred by the scale (x1.88 at 2560x1440, T-0333); text in the scaled HUD goes through `Core/CrispText` (draw and measure). [judgement]
112. **In a scaled window, offsets and clips ignore the matrix** - `GUIToScreenPoint` leaves window / group offsets unscaled (use `UiKit.Unclip`) and groups clip before the scale, so no clip escape exists: the F2 window draws at identity in screen pixels and window code calls `Core/WinPx` (sizes x scale, never raw `GUI.*`; lint enforces it) (T-0360). [judgement]
114. **GL inside OnGUI is not in GUI space** - `GL.MultMatrix(GUI.matrix)` drew nothing and rotated `DrawTexture` quads scattered outside their box; on Repaint only, `GL.LoadPixelMatrix()`, each point through `GUI.matrix` with y flipped to `Screen.height - y` (as MapModule) (T-0363). [check: in game]
128. **A `GUI.Window`'s function gets key events only while the window has focus** - a click gives it, opening does not: a key a window answers from its first frame (Esc) is read in the `OnGUI` that declares it too, the event `Use`d by whichever sees it (T-0633: F2, Esc did nothing at the title screen). [judgement]
129. **An IMGUI window does not cover the game's menus** - NGUI's `UICamera.Update` reads the mouse itself, before the frame's IMGUI events: a click in an open overlay window is also a click on the title / pause button under it (BACK quit the game). `Game/MenuShield` skips it while a window is open and until the closing click is over; check a new window at the title screen, over a title button. [check: ClickShieldTests]
132. **A colour texture for IMGUI is created linear** - the game renders in linear space, so a plain (sRGB) `Texture2D` shows its colours squared (180 -> 118): `new Texture2D(w, h, fmt, false, true)` (`UiKit`, `Core/CubeIcon`, T-0735); white alpha masks tinted by `GUI.color` are fine. [check: in game]
130. **Overlay text never looks like the game's menu text** - NGUI text through the perspective UI camera is soft and heavy, an IMGUI label in the same font, size and colour crisp and thin (bold does not fix it): text that must match is a copy of the game's own label with its text and anchors changed (`Game/TitleBuildLabel`, T-0604). [judgement]

### Run mode and detectors

82. **An integrity check must know what the platform and the game do themselves** - BepInEx patches .NET methods, Creative turns on GodMode / InfiniteEnergy / NoSurvival; run it on a clean install and every game mode before trusting a "NOT OK". [check: e2e runmode]
89. **Before calling something new tech, read what the runners already know** - QA history, report folders, speedrun.com guides; a code branch is not a mechanic until a real input reaches it (the "water wall jump"). Bridge `tp` stops elevator rides; spawn tests clear of steep slopes. [judgement]
90. **A speed and a distance in the same window can belong to different things** - a tp landing while the body held 300 m/s read as huge speed; a step longer than the speed allows is a teleport. Test detectors with tp / set mixed in. [check: MoveDetectorTests teleport cases]
91. **A world object can be a mover, and a teleport lands inside things** - the yacht's hull bobs on a kinematic body (a "clip" + "lift" while walking on it); every tp is pushed out of what is there. Check a collider's pose twice; settle after teleports. [check: MoveDetectorPhysicsTests teleport cases]
125. **A practice-looking member can be the run file's** - `PlayerRef.MoveTo` (EndgameLoader's hold) and `TransformPath` (the Dev run file's ObjectProbe) stayed in the run file; split by every caller in Release and Dev, not by purpose. [check: lint.py runfile]
