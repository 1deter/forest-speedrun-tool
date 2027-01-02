using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Savestates - the engine behind segment start states (Practice:
    // Capture / Restart, F7, a death at a start-state spot) and the test
    // bridge's capture / restore. PRACTICE ONLY. No tab of its own since
    // v0.24.106: its options and the Memory section are drawn in Debug
    // views (DrawOptions). See Game/SavestateBridge.cs and game-notes
    // "Saving and loading".
    //
    //   Quick load - LoadNow into the running scene, no load; deletes what
    //                the save does not know and puts back world pickups
    //                taken since (Game/PickupKeeper), plus the keepers.
    //   Full load  - LoadSavedLevel: one scene load, then the fix-ups.
    //
    // Every action logs one "Savestate ..." line; that line is the test.
    //
    // A segment's start state is savestates/segments/<safe segment id>.fosave
    // - named from the id, so a shared segment and its start state travel
    // together. The Practice module restores it on every restart, in place
    // or with a load per Segment.StartRestoreWithLoad, then teleports to
    // the spawn. No file: the restart keeps the game state, which some
    // routes need (runner request). Named files in savestates/ are the
    // bridge's (capture / restore / savestates).
    // ------------------------------------------------------------------
    public sealed class SavestateModule : OverlayModule, IStartStates
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        private const float LoadTimingTimeout = 180f;

        public override string Id { get { return "savestates"; } }
        public override string DisplayName { get { return "Savestates"; } }
        public override bool IsPracticeOnly { get { return true; } }

        private SavestateBridge _bridge;
        private PickupKeeper _keeper;
        private BookPages _book;
        private PanelKeeper _panels;
        private BossHold _bossHold;
        private SwimTools _swim;
        private SetupHold _setupHold;
        private MeganKeeper _megan;
        private ElevatorKeeper _elevators;
        private SlidingDoorKeeper _slidingDoors;
        private DriftKeeper _drift;
        private WeatherKeeper _weather;
        private KeypadDoorKeeper _doors;
        private AreaKeeper _area;
        private NatureKeeper _nature;
        private FireKeeper _fire;
        private FoodKeeper _food;
        private AnimalKeeper _animals;
        private GreebleKeeper _greebles;
        private BreakableKeeper _breakables;
        private readonly CrateKeeper _crates = new CrateKeeper();
        private EnemyKeeper _enemies;
        private readonly PlayerKeep _player = new PlayerKeep();
        private string _dir;

        // The start state file the last RestoreStartState read, and whose
        // segment: a Keep loaded restart reads its keepers' lines (T-0212).
        private SavestateFile _startFile;
        private string _startFileFor = "";

        /// An in-place or Full restore's areas settled (LogAreas, 2 s on):
        /// true when they are the capture's (or the file names none).
        public Action<bool> OnRestoreSettled;

        private bool _busy;
        private bool _capturing;   // the action is a capture: the player stays where he is
        // EndgameFirst ran for the next RestoreInPlace: never twice.
        private bool _endgameTried;
        private ConfigEntry<bool> _respawnEnemies;
        // Overlay features > Game off: its row is gone, so the default holds (T-1252); the setting stays.
        private bool RespawnEnemies { get { return _respawnEnemies.Value || !Host.FeatureShown(ForestOverlay.Data.Feature.Game); } }
        // AfterInPlace's wreck clears so far; LogNewPickups lists after one.
        private int _planeClears;

        // The newest in-place restore. What an older one still had to do
        // (its hands, wreck, pickups, cannibals) stops when a newer begins:
        // two restarts a second apart ran both, the first one's hands and
        // families landing in the second (T-1046, T-1047).
        private int _inPlaceSeq;

        private Func<bool> OlderThanNewest()
        {
            int mine = _inPlaceSeq;
            return delegate { return mine != _inPlaceSeq; };
        }

        /// Counts the restores begun (a restore going on after its endgame came in is the same one):
        /// a WATCH loading its start tells another restore from its own (I-0379).
        public int RestoresBegun { get; private set; }

        private void RestoreBegins(bool goingOn)
        {
            if (!goingOn) RestoresBegun++;
            ReplayEnemies.StateRestored();   // a replay ends, and its hold on the enemies, before the restore rebuilds them
            HoldUnharmed();
        }

        private DeathModule _deaths;

        /// Nothing hurts the player while a load is on its way (T-2513): what an enemy takes once the state is
        /// in, armour above all, is taken from the state itself. Every frame of it; each way a load can hang
        /// has its own limit (LoadTimingTimeout, HoldUntilLoaded), and it lapses by itself after the last ask.
        private void HoldUnharmed()
        {
            if (_deaths == null) _deaths = Host.Find<DeathModule>();
            if (_deaths != null) _deaths.HoldUnharmedInLoad();
        }

        /// Set by the replay: the start on its way is not wanted any more, and the player's own game is loaded
        /// back as soon as it lands (T-2515).
        public Func<bool> StartUnwanted;

        private int _handsSeq;   // a newer put-back, or a restart that equips its own

        /// What the hands hold and what is worn (the rebreather, the warm suit:
        /// T-1141), before a replay restores a start over them.
        /// Null when that cannot be told, and the hands are then left alone.
        /// The book puts the hands away into the inventory's memory
        /// (`_equipmentSlotsPrevious`), read back as the capture does (step 0:
        /// BookClose.IsOpen + AddPutAway). The inventory view leaves them in the
        /// hands' slots and writes no memory (docs/game-notes.md *The hands
        /// while the inventory is open*; its memory may name an older item), so
        /// with it open the hands are read as with nothing open (T-1140). Empty
        /// hands are an answer (put back empty); empty with the book open too.
        public List<int> HandsNow()
        {
            if (!_bridge.Resolve()) return null;
            List<int> hands = _bridge.HeldAndWorn();
            if (hands == null) return null;
            if (BookClose.IsOpen()) ResetPlan.AddPutAway(hands, _bridge.PreviousHeld());
            // A cave door's walk has put the weapon away the same way (the right hand alone).
            // So have a raft's oar, the crane and the rock thrower.
            else if (CaveDoorWalk.OnFoot || RideTools.WeaponAway()) ResetPlan.AddPutAway(hands, ResetPlan.RightHandOnly(_bridge.PreviousHeld()));
            return hands;
        }

        /// The inventory's memory of what the hands held before a put-away (PreviousHeld entries,
        /// `_equipmentSlotsPrevious`): the weapon carrying logs put away; null when unknown.
        public List<string> RememberedHands() { return _bridge.Resolve() ? _bridge.PreviousHeld() : null; }

        /// Writes RememberedHands() entries back; how many slots were set.
        public int RememberHands(List<string> entries) { return _bridge.Resolve() ? _bridge.SetPreviousHeld(entries) : 0; }

        /// Puts `hands` (HandsNow) back in the hands, what else they hold away.
        /// `beforeEquip`: see SavestateBridge.HandsBack.
        public void PutHandsBack(List<int> hands, Func<bool, string> beforeEquip = null, Func<string> afterEquip = null)
        {
            if (hands == null) return;
            Func<bool> older = OlderThanNewest();
            int seq = ++_handsSeq;
            Func<bool> stale = delegate { return older() || seq != _handsSeq || (_busy && !_capturing) || Ctx.Run.Active; };
            _handsBackStale = stale;
            _handsReturning = hands;
            Ctx.Runner.StartCoroutine(Late(HandsBackUntilDone(stale, _bridge.HandsBack(hands, NameOfItem, stale, delegate(string note)
            {
                Ctx.Log.LogInfo("Replay camera: hands put back - " + note + ".");
            }, beforeEquip, afterEquip))));
        }

        // The put-back under way, by its own "no longer wanted"; null = none.
        private Func<bool> _handsBackStale;
        private List<int> _handsReturning;

        private IEnumerator HandsBackUntilDone(Func<bool> mine, IEnumerator body)
        {
            try
            {
                // A capture under way reads the bag and the hands: it ends first (T-1362).
                while (_busy && _capturing) yield return null;
                while (body.MoveNext()) yield return body.Current;
            }
            finally { if (_handsBackStale == mine) _handsBackStale = null; }
        }

        /// A replay's end is still putting the watcher's bag and hands back.
        public bool PuttingHandsBack { get { return _handsBackStale != null && !_handsBackStale(); } }

        /// What it puts in the hands; null when none is under way.
        public List<int> HandsReturning { get { return PuttingHandsBack ? _handsReturning : null; } }

        /// List what an in-place restore leaves beside the capture: world
        /// pickups not at capture, body candidates, the nearest cave panel.
        /// Log lines only, each a search of the whole world while the runner
        /// plays - off, set over the bridge when a restore is being studied.
        public static bool ListLeftovers;

        /// Seconds the captured families wait after an in-place restore
        /// (0 = the next frame). For the bridge (T-1046).
        public static float FamiliesAfter;
        private string _lastCaptureHash = "";
        private float _busySince;
        private bool _deathEnded;   // the restore under way called a death off

        // The bridge's named files (savestates), rebuilt on each listing.
        private readonly List<string> _files = new List<string>();
        private readonly List<string> _fileLabels = new List<string>();

        // The last action's outcome; callers get it through their callback.
        private string _status = "";

        // Timing a scene-load restore across the load.
        private bool _timingLoad;
        private Action<string> _loadAfter;
        private bool _sawLoading;
        private float _loadStarted;
        // A Full load's "can the player move" line (Game/PlayerHold), due
        // this long after in game; -1 = none due.
        private const float HoldCheckDelay = 3f;
        private float _holdCheckAt = -1f;
        private string _loadWhat;

        // The load leak (CLAUDE.md Next up 1): every load, whoever started
        // it, is seen here, and a memory census runs shortly after.
        private readonly LoadWatcher _loads = new LoadWatcher();
        private GameFixesModule _fixes;
        // The census's label; built in every build, as its LeakedThreads.Summary()
        // also lets finished threads go.
        private string _censusLabel = "";
#if DEV
        // The census is dev tooling: Dev build only (T-0472).
        private MemoryCensus _census;
        private ConfigEntry<bool> _censusOnLoad;
        private float _censusDue;
        private readonly GUIContent _censusText = new GUIContent("");
        private const float CensusDelay = 1.5f;
#endif

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            ctx.StartStates = this;   // T-0470: the upload's start-state resend
            // Settings > GAME's WORLD row (T-0781; T-0955: declared): killed enemies after a restore
            ctx.Settings.Choice(this, SettingGroups.World, 30, "game.enemies", "Killed enemies after a restore",
                                new[] { "RESPAWN", "STAY DEAD" }, EnemiesPicked, SetEnemies);
            _bridge = new SavestateBridge(ctx.Log);
            _gameSave = new GameSave(ctx.Log);
            _keeper = new PickupKeeper(ctx.Log);
            _book = new BookPages(ctx.Log);
            _panels = new PanelKeeper(ctx.Log);
            _enemies = new EnemyKeeper(ctx.Log);
            _keeper.Install(OverlayPlugin.PluginGuid);
            PickupKeeper.NameOf = NameOfItem;
            _panels.Install(OverlayPlugin.PluginGuid);
            _bossHold = new BossHold(ctx.Log, ctx.Runner);
            _bossHold.Install(OverlayPlugin.PluginGuid);
            _swim = new SwimTools(ctx.Log);
            _swim.Install(OverlayPlugin.PluginGuid);
            _setupHold = new SetupHold(ctx.Log);
            _setupHold.Install(OverlayPlugin.PluginGuid);
            LoadStep.Install(ctx.Log, OverlayPlugin.PluginGuid);
            CarriedLogs.Install(ctx.Log, OverlayPlugin.PluginGuid);
            _megan = new MeganKeeper(ctx.Log);
            _elevators = new ElevatorKeeper(ctx.Log);
            _slidingDoors = new SlidingDoorKeeper(ctx.Log);
            _drift = new DriftKeeper(ctx.Log);
            _weather = new WeatherKeeper(ctx.Log);
            _doors = new KeypadDoorKeeper(ctx.Log);
            _area = new AreaKeeper(ctx.Log);
            _nature = new NatureKeeper(ctx.Log);
            _nature.Install(OverlayPlugin.PluginGuid);
            _fire = new FireKeeper(ctx.Log);
            _food = new FoodKeeper(ctx.Log);
            _fire.Install(OverlayPlugin.PluginGuid);
            _animals = new AnimalKeeper(ctx.Log);
            PoolFade.Install(OverlayPlugin.PluginGuid, ctx.Log);
            StreamedZones.Install(OverlayPlugin.PluginGuid, ctx.Log);
            _greebles = new GreebleKeeper(ctx.Log);
            _greebles.Install(OverlayPlugin.PluginGuid);
            _breakables = new BreakableKeeper(ctx.Log);
            _breakables.Install(OverlayPlugin.PluginGuid);
            _crates.Install(OverlayPlugin.PluginGuid, ctx.Log);
            CutsceneAudio.Install(ctx.Log, OverlayPlugin.PluginGuid);
            FullCapacityWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            TitleLoad.Install(ctx.Log, OverlayPlugin.PluginGuid);
            NatureGuideKeeper.Install(ctx.Log, OverlayPlugin.PluginGuid);
            SlotInfoGuard.Install(ctx.Log, OverlayPlugin.PluginGuid);
            LakeBounds.Install(ctx.Log, OverlayPlugin.PluginGuid);
            SaveHold.Install(ctx.Log, OverlayPlugin.PluginGuid);
            PointLists.Install(ctx.Log);
            RackCopies.Install(ctx.Log);
            PathfindingWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            // The keepers' scene searches, kept between restores, and the
            // re-created plane wreck's crash clearing skipped (T-0148).
            SceneCache.Install();
            WreckClearing.Install(ctx.Log, OverlayPlugin.PluginGuid);
            // The elevators that started a ride, so a teleport stops them
            // without a scene search (T-0184).
            ElevatorRides.Install(ctx.Log, OverlayPlugin.PluginGuid);
            _dir = Path.Combine(ctx.ConfigDirectory, "savestates");
            RecoverWrites(_dir);
            RecoverWrites(SegmentsDir);
            RefreshFiles();

#if DEV
            _census = new MemoryCensus(ctx.Log);

            // Off since v0.23.6 (the leak is fixed; the census is the ~0.7 s
            // hitch after a load). A new key, so existing configs turn it off.
            _censusOnLoad = ctx.Config.Bind("Diagnostics", "MemoryCensusAfterEveryLoad", false,
                "After every load, log the Mono heap and which static references hold destroyed objects " +
                "(the load memory leak investigation). Costs a hitch of up to a second or so, just after a load.");
#endif

            _respawnEnemies = ctx.Config.Bind("Savestates", "RespawnEnemiesInPlace", true,
                "After an in-place restore, enemies as after a load: the game's own family setup respawns enemies " +
                "killed since the capture (where the game places them, not exactly where they stood), and dead " +
                "bodies left since the capture are cleared. Nothing is spawned when the game has enemies off.");
        }

        public override void Shutdown()
        {
            PickupKeeper.Armed = false;
            if (_keeper != null) _keeper.Uninstall();
            if (_panels != null) _panels.Uninstall();
            if (_nature != null) _nature.Uninstall();
            if (_fire != null) _fire.Uninstall();
            if (_greebles != null) _greebles.Uninstall();
            if (_breakables != null) _breakables.Uninstall();
            _crates.Uninstall();
            if (_bossHold != null) _bossHold.Uninstall();
            if (_swim != null) _swim.Uninstall();
            if (_setupHold != null) _setupHold.Uninstall();
            LoadStep.Uninstall();
            CarriedLogs.Uninstall();
            CutsceneAudio.Uninstall();
            FullCapacityWatch.Uninstall();
            TitleLoad.Uninstall();
            NatureGuideKeeper.Uninstall();
            SlotInfoGuard.Uninstall();
            LakeBounds.Uninstall();
            SaveHold.Uninstall();
            PoolFade.Uninstall();
            StreamedZones.Uninstall();
            PathfindingWatch.Uninstall();
            WreckClearing.Uninstall();
            ElevatorRides.Uninstall();
            SceneCache.Uninstall();
        }

        // ------------------------------------------------------------------
        public override void Tick()
        {
            RanClock.Tick();
            StreamedZones.Tick();
            if (Busy && !Capturing) HoldUnharmed();
            _enemies.TickPlaces();
            // The restore that ended a death takes frames, the player still where he died (under
            // water, a shark beside him): no new one starts before it is through (T-1606).
            if (_deathEnded)
            {
                if (_busy) DeathHooks.HeldFrame = Time.frameCount;
                else _deathEnded = false;
            }
            // A waiting greeble record never acts in another game.
            if (PlayerRef.AtTitleScreen && _greebles != null) _greebles.Clear();
            if (PlayerRef.AtTitleScreen && _breakables != null) _breakables.Clear();

            // The hold on the game's family setup is for the world it was armed
            // in: over a further load it swallowed the new world's one setup
            // (0.7 s after "in game"), and no cannibals came.
            if (SetupHold.Left() > 0f && !_bridge.GameLoadFinished) SetupHold.Release();

            if (_timingLoad) TimeLoad();
            if (_holdCheckAt > 0f && Time.realtimeSinceStartup >= _holdCheckAt)
            {
                _holdCheckAt = -1f;
                if (Ctx.Player.Found)
                    Ctx.Log.LogInfo("Savestate after the load: player " + HoldCheckDelay.ToString("0") +
                                    " s after in game - " + PlayerHold.Describe() + ".");
            }
            WatchLoads();
            PathfindingWatch.Tick();
            DrainWrites();
            _gameSave.Tick();
            if (_nature != null) _nature.Tick();
            RackCopies.Tick();
            TwinPickups.Tick(Ctx.Log);

            // A reset that closed the book: free a pitch lock it left
            // (Game/BookClose), once no restore is running.
            if (!_busy)
            {
                string book = BookClose.Tick();
                if (book.Length > 0) Ctx.Log.LogInfo("Book after a reset: " + book + ".");
            }

            // A coroutine that dies on an exception never calls back; do not
            // leave every button disabled for the rest of the session.
            if (_busy && Time.realtimeSinceStartup - _busySince > LoadTimingTimeout)
            {
                _busy = false;
                _capturing = false;
                SetStatus("the last action never finished - see LogOutput.log");
                Ctx.Log.LogWarning("Savestate: an action never finished; buttons re-enabled.");
            }
        }

        // A scene-load restore is timed from the click to the game's own
        // FinishGameLoad flag (cleared by LoadSave.Awake, set when the
        // activation sequence ends). The heap figure feeds the load-leak
        // investigation.
        private void TimeLoad()
        {
            float elapsed = Time.realtimeSinceStartup - _loadStarted;
            bool finished = _bridge.GameLoadFinished;

            if (!finished) _sawLoading = true;
            else if (_sawLoading)
            {
                _timingLoad = false;
                // The heap figure now comes from WatchLoads, for every load.
                string line = _loadWhat + ": in game after " + elapsed.ToString("0.0") + " s.";
                Ctx.Log.LogInfo("Savestate " + line);
                _holdCheckAt = Time.realtimeSinceStartup + HoldCheckDelay;
                SetStatus(line);
                Continue(null);
                return;
            }

            if (elapsed > LoadTimingTimeout)
            {
                _timingLoad = false;
                string why = "could not time the load (FinishGameLoad " +
                             (_sawLoading ? "never came back" : "never changed") + ")";
                Ctx.Log.LogWarning("Savestate " + _loadWhat + ": " + why + ".");
                Continue(why);
            }
        }

        private void WatchLoads()
        {
            bool wasLoading = _loads.InLoad;
            bool loaded = _loads.Tick();
            if (!wasLoading && _loads.InLoad) _inPlaceSeq++;   // any load ends what an older restore still had to do in that world
            if (loaded)
            {
                // Before the census, so its heap line shows the result.
                if (_fixes == null) _fixes = Host.Find<GameFixesModule>();
                if (_fixes != null) _fixes.PruneAfterLoad();
                _nature.ForgetWorld();
                FireKeeper.Prune();
                _keeper.PruneDestroyed();
                _panels.PruneDestroyed();
                _crates.Forget();
                DeadDrops.WorldInPlace();
                DeathHooks.ForgetDeath();
                DrawingsReader.ForgetView();
                _censusLabel = "load " + _loads.Loads + (_loads.LastFromOtherScene ? " (from the title screen)" : " (game scene reloaded)") +
                               ", " + LeakedThreads.Summary() + ", stale subscribers removed " + StaleSubscribers.Removed;
#if DEV
                if (_censusOnLoad.Value)
                {
                    // A moment later: the activation sequence's last frames
                    // and the plugin's own rebinding are done by then.
                    _censusDue = Time.unscaledTime + CensusDelay;
                }
                else
#endif
                {
                    // No forced collection: on a 280-560 MB heap that was an
                    // 80-140 ms freeze (bridge) just as the player got control
                    // (v0.24.97). The census (switch) still collects.
                    Ctx.Log.LogInfo("Load " + _loads.Loads + " finished" + (_loads.LastFromOtherScene ? " (from the title screen)" : "") +
                                    ": Mono heap " + (GC.GetTotalMemory(false) / (1024 * 1024)) + " MB (garbage included).");
                }
            }

#if DEV
            if (_censusDue > 0f && Time.unscaledTime >= _censusDue)
            {
                _censusDue = 0f;
                RunCensus(_censusLabel);
            }
#endif
        }

#if DEV
        private void RunCensus(string label)
        {
            try { _censusText.text = _census.Run(label); }
            catch (Exception ex)
            {
                _censusText.text = "memory census failed: " + ex.Message;
                Ctx.Log.LogWarning("Memory census failed: " + ex);
            }
        }
#endif

        private void Continue(string error)
        {
            TitleLoad.Clear();
            if (error != null) CarriedLogs.Disarm();
            Action<string> after = _loadAfter;
            _loadAfter = null;
            if (after == null) return;
            try { after(error); }
            catch (Exception ex)
            {
                CarriedLogs.Disarm();
                Ctx.Log.LogWarning("Savestate: continuation failed: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // Actions

        /// `path` null: a new file in the savestates folder, never
        /// overwriting. `after` gets null on success or the reason.
        private void CaptureTo(string name, string path, Action<string> after)
        {
            CaptureTo(name, path, null, after);
        }

        private void CaptureTo(string name, string path, CaptureOptions opts, Action<string> after)
        {
            if (RefusedInRun("capture", after)) return;
            if (_busy) { if (after != null) after("a savestate action is still running"); return; }
            // A replay just ended and the bag is still the replayed start's: a capture now would save
            // that one, and it used to stop the put-back, so his own things were lost (T-1362).
            if (PuttingHandsBack)
            {
                SetStatus("not captured: your items are still coming back from the replay, try again");
                if (after != null) after("your items are still coming back from the replay, try again");
                return;
            }
            if (PlayerRef.AtTitleScreen)
            {
                SetStatus("capture unavailable: no player (load a game first)");
                if (after != null) after("capture unavailable: no player (load a game first)");
                return;
            }
            // A cave door is walking the player through: they are its child, held, their colliders off and
            // mostly under the floor, and the save keeps all of it (T-2330). A checkpoint's caller waits.
            if (CaveDoorWalk.On)
            {
                SetStatus("not captured: " + NoticeRules.InADoor);
                if (after != null) after(NoticeRules.InADoor);
                return;
            }
            if (!_bridge.Resolve())
            {
                SetStatus("capture unavailable: " + _bridge.Status);
                if (after != null) after("capture unavailable: " + _bridge.Status);
                return;
            }

            // The game saves with its inventory and pause menu closed (its
            // save routine closes them): the crafting cog is not in the save,
            // so items on it would be lost, and an open one stops game time,
            // which the capture's frames need (it sat until the inventory
            // closed - audit, v0.24.203).
            // A checkpoint capture mid-run skips instead: closing the
            // runner's menu would be the overlay playing the game.
            if (opts != null && opts.Background && MenuClose.AnyOpen())
            {
                if (after != null) after("the pause menu or the inventory is open");
                return;
            }
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Savestate capture: " + menu + " first, as the game's save does.");

            _busy = true;
            _capturing = true;
            _busySince = Time.realtimeSinceStartup;
            Ctx.Practice.Mark("savestate capture");
            PickupKeeper.Armed = true;
            SetStatus("capturing...");

            CaptureParts p = new CaptureParts();
            p.Name = name;
            p.Path = path;
            p.Opts = opts;
            p.After = after;
            p.Pos = Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero;
            // The view (T-0571): the game's save holds none a restore in
            // place puts back (bridge 2026-12-09: yaw and pitch stayed as
            // before the restore).
            p.HasLook = Ctx.Player.Found;
            p.Yaw = p.HasLook ? Ctx.Player.Transform.eulerAngles.y : 0f;
            p.Pitch = p.HasLook ? Ctx.Bridge.GetLookPitch() : 0f;
            p.InCave = Ctx.Bridge.IsInCaves();

            // A checkpoint state mid-run (T-0072, PerfPatches 22): the
            // snapshots spread over frames, a few ms of them each.
            if (opts != null && opts.Background && PerfPatches.CheckpointCaptureSpread)
            {
                Ctx.Runner.StartCoroutine(SnapshotsSpread(p));
                return;
            }
            // One frame, in the order captures always used: pickups first.
            RunSnapshotStep(PickupsStep, p);
            for (int i = 0; i < PickupsStep; i++) RunSnapshotStep(i, p);
            p.Frames = 1;
            p.MaxFrameMs = p.PreMs;
            StartSerialize(p);
        }

        // ------------------------------------------------------------------
        // A capture's snapshots: what the keepers note before the level is
        // serialized (all outside the save). In one frame: pickups first, then
        // in this order (as before T-0072). A checkpoint state's over several
        // frames (SnapshotsSpread): in this order, the world pickups last, so
        // they are listed in the frame before the serialize's, as when
        // everything ran in one frame (a pickup taken in between would be
        // both in the bag and on the ground).

        private sealed class CaptureParts
        {
            public string Name, Path;
            public CaptureOptions Opts;
            public Action<string> After;
            public Vector3 Pos;
            public bool HasLook;
            public float Yaw, Pitch;
            public bool InCave;
            public List<string> Pickups = new List<string>();
            public string Book = "", BookNote = "";
            public List<int> Held = new List<int>();
            public List<string> HeldBefore = new List<string>();
            public string Ride = "", Blueprints = "";
            public string Cutscene;
            public float CutsceneAt = -1f;
            public string Megan = "", Elevators = "", SlidingDoors = "", Rafts = "", Weather = "", KeypadDoor = "";
            public string ActiveArea = "", AreaWarning = "";
            public string Blueprint = "", Stance = "", Rope = "";
            public int Logs;
            public string Bushes = "", Spawned = "", Dropped = "";
            // Null until its step ran: no line rather than "none lit".
            public string Fires;
            public string Food;
            public string Animals = "";
            public string AnimalPoses = "", AnimalZones = "", AnimalCounts = "";
            public List<string> CutBushes, Chopped, Greebles, Broken;
            public string Areas = "", EnemyNote = "";
            public List<string> Enemies = new List<string>();
            public List<string> Families = new List<string>();
            public List<string> Panels = new List<string>();
            // The snapshots' cost: all steps, the steps of a ms or more, the
            // frames they took and the largest frame's share.
            public long PreTicks;
            public readonly StringBuilder Laps = new StringBuilder();
            public int Frames;
            public long MaxFrameMs;
            public long PreMs { get { return PreTicks * 1000 / System.Diagnostics.Stopwatch.Frequency; } }
        }

        private const int SnapshotSteps = 15;
        private const int PickupsStep = 14;
        /// A spread capture's snapshot work a frame: steps run until it is
        /// used (at least one a frame).
        private const double SpreadBudgetMs = 4.0;

        private static readonly string[] SnapshotStepNames =
        {
            "book, held, ride, blueprints", "megan", "elevators", "doors", "weather", "area",
            "build, stance, logs, rope", "bushes", "greebles", "stalagmites", "areas", "enemies", "panels",
            "nearest panel", "pickups",
        };

        /// One step, timed; a step that throws is logged and the capture
        /// goes on (its part stays empty).
        private double RunSnapshotStep(int i, CaptureParts p)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try { SnapshotStep(i, p); }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: capture step '" + SnapshotStepNames[i] + "' failed: " + ex.Message); }
            long dt = System.Diagnostics.Stopwatch.GetTimestamp() - t0;
            p.PreTicks += dt;
            double ms = dt * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            if (ms >= 1.0) p.Laps.Append(p.Laps.Length > 0 ? ", " : "").Append(SnapshotStepNames[i]).Append(' ').Append(ms.ToString("0"));
            return ms;
        }

        private void SnapshotStep(int i, CaptureParts p)
        {
            switch (i)
            {
                case 0:
                {
                    p.Book = _book.Capture(out p.BookNote);
                    p.Held = _bridge.HeldIds();
                    p.HeldBefore = _bridge.PreviousHeld();
                    // A ride / climb is outside the save: noted here, before the
                    // capture's frames move the player on (RideModes).
                    p.Ride = RideTools.Capture(p.Pos);
                    p.Blueprints = BlueprintKeeper.Capture(Ctx.Player.Found ? Ctx.Player.Transform.root : null);
                    if (p.Ride.Length > 0)
                        Ctx.Log.LogInfo("Savestate capture: on a " + RideModes.Current() + " (" + p.Ride + ") - a restore puts you back on it.");
                    // The book stows the hands: the save then says nothing is held,
                    // and what closing the book would take back out is the
                    // inventory's "previously equipped" memory. A capture with the
                    // book open restored with empty hands (Quick load audit,
                    // 2026-10-01) - so those are the held items.
                    List<int> held = p.Held;
                    List<string> heldBefore = p.HeldBefore;
                    // Hand slots only, whatever the clothing slots hold (T-0487).
                    if (heldBefore.Count > 0 && BookClose.IsOpen() && ResetPlan.AddPutAway(held, heldBefore) > 0)
                        Ctx.Log.LogInfo("Savestate capture: the book is open - held items taken from what it put away (" + HeldNames(held) + ").");
                    // At a raft's oar, the crane or the rock thrower: what the game takes out again once they let go (T-2889).
                    else if (heldBefore.Count > 0 && !BookClose.IsOpen() && RideTools.WeaponAway() && ResetPlan.AddPutAway(held, ResetPlan.RightHandOnly(heldBefore)) > 0)
                        Ctx.Log.LogInfo("Savestate capture: at an oar, a crane or a rock thrower - held items taken from what it put away (" + HeldNames(held) + ").");
                    break;
                }
                case 1:
                    // Captured during an endgame cutscene: note which and how far in,
                    // so a restore can fast-forward the replay to this moment.
                    p.Cutscene = Ctx.Events != null ? Ctx.Events.CutsceneRunning : null;
                    p.CutsceneAt = p.Cutscene != null ? Time.time - Ctx.Events.CutsceneStartedAt : -1f;
                    p.Megan = _megan.Capture();
                    break;
                case 2:
                {
                    float rideAge = Ctx.Events != null && Ctx.Events.RedElevatorAt >= 0f ? Time.time - Ctx.Events.RedElevatorAt : -1f;
                    p.Elevators = _elevators.Capture(rideAge);
                    break;
                }
                case 3: p.SlidingDoors = _slidingDoors.Capture(); break;
                case 4:
                    p.Weather = _weather.Capture();
                    p.Rafts = _drift.Capture();
                    break;
                case 5:
                    p.KeypadDoor = p.Cutscene == GameEvents.KeycardDoor ? _doors.Capture(GameEvents.LastDoorPos) : "";
                    p.ActiveArea = _area.Capture();
                    p.AreaWarning = p.ActiveArea == AreaKeeper.None ? _area.UnenteredSection(p.Pos) : "";
                    break;
                case 6:
                    p.Blueprint = BuildMode.Capture();
                    p.Stance = Stance.Capture();
                    p.Logs = LogStore.Stored();
                    p.Rope = RopeTools.Capture();
                    break;
                case 7:
                    p.Bushes = _nature.CaptureMark();
                    p.Spawned = CaptureSpawnMark();
                    _crates.Captured(TakenSpans.OfInstanceId(SpawnMark.Threshold(p.Spawned, NatureKeeper.WorldKey())));
                    p.Dropped = PickupKeeper.CaptureDropped(Ctx.Player.Found ? Ctx.Player.Transform : null);
                    p.CutBushes = _nature.CaptureCuts();
                    p.Chopped = _nature.CaptureChopped();
                    p.Fires = _fire.Capture();
                    p.Food = _food.Capture();
                    p.Animals = _animals.Capture();
                    _animals.CaptureSpawns(out p.AnimalPoses, out p.AnimalZones, out p.AnimalCounts);
                    break;
                case 8: p.Greebles = _greebles.Capture(); break;
                case 9: p.Broken = _breakables.Capture(); break;
                // Before the capture force-unloads streaming: what is loaded as
                // the player sees it.
                case 10: p.Areas = AreaReport.Describe(); break;
                case 11: _enemies.Capture(p.Enemies, p.Families, out p.EnemyNote); break;
                case 12: _panels.Snapshot(p.Panels); break;
                case 13:
                {
                    string near = Ctx.Player.Found ? _panels.DescribeNearest(Ctx.Player.Transform.position) : null;
                    if (near != null) Ctx.Log.LogInfo("Savestate: nearest cave panel at capture: " + near);
                    break;
                }
                // Before the capture unloads streaming, while every pickup here is
                // still loaded.
                case 14: _keeper.Snapshot(p.Pickups); break;
            }
        }

        private IEnumerator SnapshotsSpread(CaptureParts p)
        {
            int i = 0;
            while (i < SnapshotSteps)
            {
                double frame = 0.0;
                do frame += RunSnapshotStep(i++, p);
                while (i < SnapshotSteps && frame < SpreadBudgetMs);
                p.Frames++;
                if ((long)frame > p.MaxFrameMs) p.MaxFrameMs = (long)frame;
                yield return null;
            }
            StartSerialize(p);
        }

        private void StartSerialize(CaptureParts p)
        {
            CaptureOptions opts = p.Opts;
            bool light = opts != null && opts.Light;
            if (opts != null)
            {
                opts.PreMs = p.PreMs;
                opts.PreParts = p.Laps.ToString() + (p.Frames > 1 ? (p.Laps.Length > 0 ? "; " : "") + "over " + p.Frames + " frames, " + p.MaxFrameMs + " ms the most in one" : "");
            }
            Ctx.Runner.StartCoroutine(_bridge.Capture(light, delegate(SavestateBridge.Result r)
            {
                string error = OnCaptured(r, p);
                // The streaming reload brought back story-spot pickups taken before (T-0066).
                if (error == null && r.StreamingUnloaded)
                    Ctx.Runner.StartCoroutine(StoryPickupsAfterReload(p.Pickups, p.Areas, "capture '" + p.Name + "'", OlderThanNewest(), false));
                // Written on a worker thread: `after` runs once the file is
                // on disk (DrainWrites, main thread).
                if (error == null && opts != null && opts.Queued) { opts.After = p.After; return; }
                if (error == null && p.AreaWarning.Length > 0)
                {
                    Ctx.Log.LogWarning("Savestate captured '" + p.Name + "': " + p.AreaWarning + ".");
                    Ctx.Notice.Show(NoticeKind.Happened, "CAPTURED", NoticeRules.Grey(p.AreaWarning), 10f);
                }
                if (p.After != null) p.After(error);
            }));
        }

        private string OnCaptured(SavestateBridge.Result r, CaptureParts p)
        {
            string name = p.Name, path = p.Path;
            Vector3 pos = p.Pos;
            bool inCave = p.InCave;
            List<string> pickups = p.Pickups, heldBefore = p.HeldBefore, panels = p.Panels;
            List<int> held = p.Held;
            string book = p.Book, bookNote = p.BookNote, cutscene = p.Cutscene, megan = p.Megan, elevators = p.Elevators;
            string slidingDoors = p.SlidingDoors, rafts = p.Rafts, activeArea = p.ActiveArea, keypadDoor = p.KeypadDoor, blueprint = p.Blueprint;
            string areas = p.Areas, enemyNote = p.EnemyNote ?? "", bushes = p.Bushes, spawned = p.Spawned, dropped = p.Dropped, stance = p.Stance, rope = p.Rope, ride = p.Ride;
            string blueprints = p.Blueprints, weather = p.Weather;
            float cutsceneAt = p.CutsceneAt;
            List<string> enemies = p.Enemies, families = p.Families, cutBushes = p.CutBushes, chopped = p.Chopped, greebles = p.Greebles, broken = p.Broken;
            int logs = p.Logs;
            CaptureOptions opts = p.Opts;
            _busy = false;
            _capturing = false;
            if (!r.Ok)
            {
                Ctx.Log.LogWarning("Savestate capture failed: " + r.Message);
                SetStatus("capture failed: " + r.Message);
                return r.Message;
            }

            try
            {
                SavestateFile f = new SavestateFile();
                f.Name = name;
                f.Level = r.Level;
                f.Difficulty = r.Difficulty;
                f.BaseDifficulty = r.BaseDifficulty;
                f.Created = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                f.PluginVersion = OverlayPlugin.PluginVersion;
                f.X = pos.x; f.Y = pos.y; f.Z = pos.z;
                f.HasLook = p.HasLook; f.Yaw = p.Yaw; f.Pitch = p.Pitch;
                f.InCave = inCave;
                f.StreamingUnloaded = r.StreamingUnloaded;
                f.Pickups = pickups;
                f.Book = book;
                f.Held = held;
                f.HeldBefore = heldBefore;
                f.Panels = panels;
                if (cutscene != null) { f.Cutscene = cutscene; f.CutsceneAt = cutsceneAt; }
                f.Megan = megan;
                f.Elevators = elevators;
                f.SlidingDoors = slidingDoors;
                f.Rafts = rafts;
                f.ActiveArea = activeArea;
                f.KeypadDoor = keypadDoor;
                f.Blueprint = blueprint;
                f.Stance = stance;
                f.Logs = logs;
                f.Rope = rope;
                f.Ride = ride;
                f.Blueprints = blueprints;
                f.Weather = weather;
                f.Bushes = bushes;
                f.Spawned = spawned;
                f.Dropped = dropped;
                f.CutBushes = cutBushes;
                f.Fires = p.Fires;
                f.Food = p.Food;
                f.Animals = p.Animals;
                f.AnimalPoses = p.AnimalPoses; f.AnimalZones = p.AnimalZones; f.AnimalCounts = p.AnimalCounts;
                f.Chopped = chopped;
                f.Greebles = greebles;
                f.CampZones = r.CampZones;
                f.Broken = broken;
                f.Areas = areas;
                f.Enemies = enemies;
                f.Families = families;
                // A lean capture's text is built by the write's worker.
                if (r.Data == null && r.Bytes != null && (opts == null || !opts.Background || opts.Keep != null)) r.Data = SavestateBridge.DataText(r.Bytes);
                f.Data = r.Data;
                if (opts != null && opts.Keep != null)
                {
                    opts.Keep(f);
                    Ctx.Log.LogInfo("Savestate captured in memory, " + name + ": " + r.Message + ", snapshots " + opts.PreMs + " ms, " + SavestateBridge.Kb(f.Data.Length) + ", held " + HeldNames(held) + ".");
                    return null;
                }

                if (path == null)
                {
                    Directory.CreateDirectory(_dir);
                    path = UniquePath(SavestateFile.SafeFileName(name));
                }
                else Directory.CreateDirectory(Path.GetDirectoryName(path));
                if (opts != null && opts.Background)
                {
                    // Serialized here, on the main thread (the game's
                    // serializer is Unity's); building the text and the
                    // disk write go to a worker thread.
                    QueueWrite(f, path, opts, r);
                }
                else
                {
                    SafeFile.WriteAllText(path, f.Write(), new UTF8Encoding(false));   // a failed write keeps the old start
                    _lastCaptureHash = Segment.StateHash(f.Data);   // SHA-256 (T-0414 D4)
                }

                string line = "captured '" + name + "' -> " + Path.GetFileName(path) + ": " + r.Message +
                              ", " + pickups.Count + " world pickups listed, " + bookNote +
                              ", held " + HeldNames(held) +
                              (heldBefore != null && heldBefore.Count > 0 ? " (before that: " + HeldBeforeNames(heldBefore) + ")" : "") +
                              (panels.Count > 0 ? ", " + panels.Count + " cave panels" : "") +
                              (cutscene != null ? ", during cutscene '" + cutscene + "' at " + cutsceneAt.ToString("0.0") + " s" : "") +
                              (megan.Length > 0 ? ", Megan " + megan : "") +
                              (blueprint.Length > 0 ? ", blueprint " + blueprint + " out" : "") +
                              (stance == Stance.Crouched ? ", crouched" : "") +
                              (rope.Length > 0 ? ", on a rope" : "") +
                              (weather.Length > 0 ? ", weather " + DescribeWeather(weather) : "") +
                              (enemyNote.Length > 0 ? ", " + enemyNote : "");
                Ctx.Log.LogInfo("Savestate " + line);
                Ctx.Log.LogInfo("Savestate areas at capture: " + areas);
                SetStatus(line);

                return null;
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Savestate capture: could not write the file: " + ex.Message);
                SetStatus("capture failed writing the file: " + ex.Message);
                return "could not write the file: " + ex.Message;
            }
        }

        /// `done` gets null on success or the reason (not called for an
        /// unreadable file - LoadSelected has said why).
        private void RestoreFile(SavestateFile f, bool load, Action<string> done)
        {
            if (f == null) { if (done != null) done("could not read the file - " + _status); return; }
            if (_busy) { if (done != null) done("a savestate action is still running"); return; }
            if (RefusedInRun("restore", done)) return;
            if (!load && MustLoad(f, "'" + f.Name + "'")) load = true;

            if (!load)
            {
                HashSet<string> present = f.Pickups != null ? new HashSet<string>(f.Pickups) : null;
                RestoreInPlace(f.Data, f.StreamingUnloaded, present, "'" + f.Name + "'", f.InCave ? 1 : 0, f, done);
                return;
            }

            FullLoad(f, "restore '" + f.Name + "' with load", done);
        }

        private void FullLoad(SavestateFile f, string what, Action<string> done)
        {
            Ctx.Practice.Mark("savestate restore (load)");
            RestoreBegins(false);
            PickupKeeper.Armed = true;
            CloseMenuBeforeLoad();
            _greebles.Restore(f.Greebles, false);
            StreamedZones.BeforeLoad(f.CampZones);
            _breakables.Restore(f.Broken, false);
            string err = _bridge.RestoreWithLoad(f.Data, f.Difficulty, f.BaseDifficulty);
            StartLoad(what, err, AfterLoad(f, done));
        }

        // ------------------------------------------------------------------
        // The test bridge (Modules/BridgeModule).

        /// "name  (size, date)" per savestate file (not the segment ones).
        public void ListFiles(List<string> into)
        {
            RefreshFiles();
            into.AddRange(_fileLabels);
        }

        public void CaptureNamed(string name, Action<string> done)
        {
            CaptureTo(name, null, done);
        }

        /// The game as it is now, kept in memory, spread over frames as a checkpoint's (T-2511): `done`
        /// gets the state, or null and why not.
        public void CaptureOwn(string name, Action<SavestateFile, string> done)
        {
            SavestateFile kept = null;
            CaptureOptions opts = new CaptureOptions();
            opts.Light = true;
            opts.Background = true;
            opts.Keep = delegate(SavestateFile f) { kept = f; };
            opts.What = name;
            CaptureTo(name, null, opts, delegate(string error) { done(error == null ? kept : null, error); });
        }

        /// A CaptureOwn back: a Quick load, or a Full load where that cannot do it (another difficulty since).
        public void RestoreOwn(SavestateFile f, Action<string> done)
        {
            RestoreGarbage.Begin();
            SavestateFile own = f.Copy();
            own.OwnGame = true;
            RestoreFile(own, false, done);
        }

        /// By file name without the extension, case-insensitive.
        public void RestoreNamed(string name, bool load, Action<string> done)
        {
            RestoreGarbage.Begin();
            RefreshFiles();
            int found = -1;
            for (int i = 0; i < _files.Count; i++)
                if (string.Equals(Path.GetFileNameWithoutExtension(_files[i]), name, StringComparison.OrdinalIgnoreCase)) found = i;
            if (found < 0) { done("no savestate '" + name + "' (savestates lists them)"); return; }

            RestoreFile(LoadFile(_files[found]), load, done);
        }

        // ------------------------------------------------------------------
        // A death's Reload in place (Modules/DeathReloadModule via DeathModule, the author's idea;
        // a "Quick load the slot's save" button did it until v0.24.106):
        // the slot's own save, the data LevelSerializer.Resume would load,
        // restored like a savestate's Quick load - no scene load. Not the
        // game's load, so never in run mode and it marks practice
        // (RestoreInPlace). No file: nothing outside the game's data is put
        // back (held items, Megan, elevators, weather) - the save's own
        // state is what LoadNow gives; every pickup taken since comes back,
        // as a load would bring it. The cave state is sent from the save's
        // own flag (Data/SlotSaveFlags).

        /// Null when the restore started (`done` then gets null, or why it
        /// failed), else why it cannot be done in place.
        public string ReloadSlotInPlace(int slot, Action<string> done)
        {
            RestoreGarbage.Begin();
            InPlaceCheck c = new InPlaceCheck();
            c.RunActive = Ctx.Run.Active;
            c.AtTitle = PlayerRef.AtTitleScreen;
            c.Busy = Busy;
            string error = null, mode = null;
            string data = c.RunActive || c.AtTitle || c.Busy ? null : _bridge.ReadSlotData(out mode, out error);
            c.SlotRead = data != null;
            c.ReadError = error;
            c.SaveMode = mode;
            c.LiveMode = _bridge.CurrentDifficulty;
            c.LiveBase = _bridge.CurrentBaseDifficulty;
            bool inEndgame = false, inCaves = false;
            if (data != null) c.FlagsKnown = _bridge.ReadAreaFlags(data, out inEndgame, out inCaves);
            c.SaveInEndgame = inEndgame;
            c.LiveInEndgame = AreaReport.InEndgame();
            c.EndgameLoaded = EndgameLoader.LabLoaded();

            string refusal = DeathPlan.InPlaceRefusal(c);
            if (refusal != null) return refusal;

            RestoreInPlace(data, _bridge.MemorySafeSaveMode, null, "slot " + slot + "'s save",
                           inCaves ? 1 : 0, null, done);
            return null;
        }

        /// A restore at the title screen deserialized the save into the
        /// menu scene (bridge, v0.24.72: `identifiers 0 -> 105`, no
        /// player); capture already refused there (v0.24.59).
        // Run mode: no capture or restore during a run.
        private bool RefusedInRun(string what, Action<string> done)
        {
            if (!Ctx.Run.Refuse("savestates", "savestate " + what)) return false;
            string why = Ctx.Run.RefusedText("Savestate " + what);
            SetStatus(why);
            if (done != null) done(why);
            return true;
        }

        private bool RefusedAtTitle(string what, Action<string> done)
        {
            if (!PlayerRef.AtTitleScreen) return false;
            string why = what + " unavailable: no player (load a game first)";
            SetStatus(why);
            Ctx.Log.LogInfo("Savestate: " + why + ".");
            if (done != null) done(why);
            return true;
        }

        // The inventory / pause menu stop game time; a Full load is the
        // game's own load, which starts from the game running.
        private void CloseMenuBeforeLoad()
        {
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Savestate restore with load: " + menu + " first.");
        }

        private void RestoreInPlace(string data, bool unloadStreaming, HashSet<string> presentPickups, string what,
                                    int savedInCave, SavestateFile file, Action<string> after)
        {
            if (_busy) { if (after != null) after("a savestate action is still running"); return; }
            if (RefusedAtTitle("restore", after)) return;
            // A cave door walking the player through carried on after it and threw them out (I-1170).
            string door = CaveDoorWalk.End(Ctx.Bridge);
            if (door.Length > 0) Ctx.Log.LogInfo("Savestate restore " + what + ": " + door + ".");
            // The game's own death in progress: its timers and cutscenes
            // carried on through the restore - the menu, the capture, the
            // hanging rope (runner maks, T-0248). Ended first; one that
            // cannot be ended in place gets a Full load, which builds a new
            // player (author, 2026-10-09).
            string death = DeathSequence.End();
            if (DeathSequence.Failed(death) && file != null)
            {
                Ctx.Log.LogWarning("Savestate restore " + what + ": " + death + " - a Full load instead.");
                FullLoad(file, what + " with load", after);
                return;
            }
            if (death.Length > 0)
            {
                Ctx.Log.LogInfo("Savestate restore " + what + ": " + death + ".");
                _deathEnded = true;
                DeathHooks.HeldFrame = Time.frameCount;
            }
            // A spot past the vault door on a save that has not opened it:
            // the endgame first, as a Full load does (EndgameLoader).
            bool tried = _endgameTried;
            _endgameTried = false;
            if (!tried && file != null && EndgameLoader.Needed(file.Areas))
            {
                _busy = true;
                _busySince = Time.realtimeSinceStartup;
                // The restore begins here, not when the endgame is in (1 to 30 s later): a
                // replay ends now, before its caves switch or Esc moves the runner (T-1172).
                RestoreBegins(false);
                string up = RideTools.LeaveSeat();      // it holds them in place from here on
                if (up.Length > 0) Ctx.Log.LogInfo("Savestate restore " + what + ": " + up + ".");
                Ctx.Runner.StartCoroutine(EndgameFirst(data, unloadStreaming, presentPickups, what, savedInCave, file, after));
                return;
            }
            _busy = true;
            _busySince = Time.realtimeSinceStartup;
            int cutsceneStarts = Ctx.Events != null ? Ctx.Events.CutsceneStarts : 0;
            bool transformRunning = Ctx.Events != null && Ctx.Events.CutsceneRunning == MeganKeeper.TransformEvent;
            bool meganSeated = file != null && _megan.LiveSeated();
            Ctx.Practice.Mark("savestate restore (in place)");
            RestoreBegins(tried);
            PickupKeeper.Armed = true;
            BossHold.Arm();
            CaveMapRedraw.Arm();
            // In a swim: its exit, when the restore takes the player out of
            // the water, ends without its re-equips (SwimTools, T-0572).
            SwimTools.Arm();
            SetStatus("restoring " + what + " in place...");
            Ctx.Log.LogInfo("Savestate restore " + what + " in place: starting.");
            FullCapacityWatch.RestoreStarted();
            PathfindingWatch.RestoreStarted();
            TodoListKeeper.BeforeRestore(Ctx.Log);
            int cannibalsBefore, familiesBefore;
            _bridge.CountEnemies(out cannibalsBefore, out familiesBefore);

            // Before as well as after: a physics step during the restore
            // could land the old fall at the restored spot.
            string fall = Ctx.Bridge.EndFall();
            // A landing that has already begun is not the next one: its
            // stagger and the last hit's blood carried over (user, T-1063).
            string stagger = StaggerReset.End(Ctx.Bridge.Fpc);
            if (stagger.Length > 0) fall += (fall.Length > 0 ? ", " : "") + stagger;
            string blood = DeathTools.BloodAsLoad();
            if (blood.Length > 0) fall += (fall.Length > 0 ? ", " : "") + blood;
            // A game menu (F7 closed it already; the bridge's restore and
            // the rest come here open), the book (runner sxczurass), then a
            // swing / action in progress is cut (runner maks).
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) fall += (fall.Length > 0 ? ", " : "") + menu;
            string book = BookClose.IfOpen();
            if (book.Length > 0) fall += (fall.Length > 0 ? ", " : "") + book;
            // At an oar, a crane, a rock thrower or in a chair: held there every frame (T-2889, T-2890). Once a replay has let go of them (RestoreBegins).
            string seat = RideTools.LeaveSeat();
            if (seat.Length == 0 && Ctx.Player.Found) seat = RideTools.FreeFromRaft(Ctx.Player.Transform, Ctx.Bridge.Fpc);   // a load that failed
            if (seat.Length > 0) fall += (fall.Length > 0 ? ", " : "") + seat;
            // The death count the save does not hold - a load gives 0
            // (runner maks, T-0248: the death after a capture was a real one).
            string deaths = DeathSequence.ForgetDeaths();
            if (deaths.Length > 0) fall += (fall.Length > 0 ? ", " : "") + deaths;
            // The cold is not in the save either - a load gives a warm
            // player (T-0269: frozen since the capture stayed frozen).
            string cold = ColdReset.AsLoad();
            if (cold.Length > 0) fall += (fall.Length > 0 ? ", " : "") + cold;
            string anim = AnimReset.Cancel();
            if (anim.Length > 0) fall += (fall.Length > 0 ? ", " : "") + anim;
            // A blueprint in the hands is outside the save (runner
            // sxczurass: it stayed out); the captured one comes back last.
            string blueprint = BuildMode.PutAway();
            if (blueprint.Length > 0) fall += (fall.Length > 0 ? ", " : "") + blueprint;
            // The climb is outside the save; a free body at a rope spot is
            // thrown out of the rock (runner maks, cave 4). On the rope
            // before the restore, a restore keeps the player on it; its
            // height is set again once the climb idles (HoldHeight, T-0065).
            string rope = RopeTools.Prepare(file != null ? file.Rope : "",
                                            file != null ? new Vector3(file.X, file.Y, file.Z) : Vector3.zero);
            if (rope.Length > 0) fall += (fall.Length > 0 ? ", " : "") + rope;
            // A cliff climb, sled, glider or zipline in flight holds the body
            // too: ended the game's way before the restore moves it.
            // A glider in the hands goes into the world, so the restore
            // gives back the capture's (its own, if it had one).
            string ride = RideTools.Leave(true);
            if (ride.Length > 0) fall += (fall.Length > 0 ? ", " : "") + ride;

            Transform keep = Ctx.Player.Found ? Ctx.Player.Transform.root : null;
            // Outside a cutscene replay (its hands are the replay's).
            _bridge.KeepHandsIfHeld = file != null && file.CutsceneAt < 0f ? file.Held : null;
            _bridge.BlueprintsAtCapture = file != null ? file.Blueprints : null;
            _bridge.SpawnedThreshold = file != null ? SpawnMark.Threshold(file.Spawned, NatureKeeper.WorldKey()) : SpawnMark.Unknown;
            _bridge.SpawnedWorld = file != null ? SpawnMark.WorldOf(file.Spawned) : "";
            _bridge.DroppedAtCapture = file != null ? file.Dropped : "";
            FoodKeeper.AtCapture = file != null ? file.Food : null;
            _bridge.CampZonesAtCapture = file != null ? file.CampZones : null;
            // Not before: a refused restore must leave the last one's work alone.
            _bridge.GoingThrough = delegate
            {
                _inPlaceSeq++;
                SetupHold.Release();
                _keeper.ForgetSearch();
            };
            bool outOfCave = savedInCave == 0 && Ctx.Bridge.IsInCaves(), solid = false;
            _bridge.BeforeLoad = savedInCave != 0 ? (Action)null : delegate { solid = Ctx.Bridge.GroundForLoad(); };
            RestoreGarbage.Mark("before the restore");
            Ctx.Runner.StartCoroutine(_bridge.RestoreInPlace(data, unloadStreaming, keep, delegate(SavestateBridge.Result r)
            {
                // The steps below share one frame (T-0148: theirs was the
                // first hitch after a restart) - the line says what it took.
                System.Diagnostics.Stopwatch steps = System.Diagnostics.Stopwatch.StartNew();
                string slowBefore = RestoreGarbage.SlowSteps();
                RestoreGarbage.StepFrom();
                int searchesBefore = SceneCache.Searches, keptBefore = SceneCache.Hits;
                _busy = false;
                FullCapacityWatch.RestoreEnded();
                RestoreClock.Ended();
                PathfindingWatch.RestoreEnded();

                // The restore can bring the saved body's speed back, and a
                // fall in progress keeps its air time (runner: restoring in
                // mid-air dealt landing damage).
                string after2 = Ctx.Bridge.EndFall();
                if (fall.Length == 0) fall = after2;
                string off = r.Ok && Ctx.Player.Found ? RideTools.FreeFromRaft(Ctx.Player.Transform, Ctx.Bridge.Fpc) : "";
                if (off.Length > 0) fall += (fall.Length > 0 ? ", " : "") + off;
                // One captured mid-stagger too: its values come back with
                // the save, what would end them does not.
                string stagger2 = StaggerReset.End(Ctx.Bridge.Fpc);
                if (stagger2.Length > 0) fall += (fall.Length > 0 ? ", " : "") + stagger2 + " after the load";

                // A capture with the book open saved the hands as stowed;
                // 1.5 s after the load the game reads those slots and hides
                // whatever is held. Its slots get the items the book put
                // away, so the game equips them itself (v0.24.189).
                string slotNote = r.Ok && file != null ? UnstowSavedSlots(file) : "";
                if (slotNote.Length > 0) Ctx.Log.LogInfo("Savestate restore " + what + ": " + slotNote + ".");

                int pickups = 0;
                if (r.Ok)
                {
                    try { if (file != null) _crates.LayLoot(PickupKeeper.RestoringMark); }
                    catch (Exception ex) { Ctx.Log.LogWarning("Savestate: the loot of heads on stakes was not laid by: " + ex.Message); }
                    try { pickups = _keeper.Restore(presentPickups, file != null ? new Vector3(file.X, file.Y, file.Z) : Vector3.zero); }
                    catch (Exception ex) { Ctx.Log.LogWarning("Savestate: pickup restore failed: " + ex.Message); }
                }
                // T-0418: after the pickups step (put-back copies shown again),
                // each recorded copy's despawn timer as it stood at the capture.
                int timers = PickupKeeper.ResumeTimers(r.Ok);
                RestoreGarbage.Mark("pickups");

                // The serializer restores the IsInCaves flag but not what
                // the cave doors did (terrain collision, lighting,
                // streaming), so a flag test sees nothing to change. The
                // file knows where it was captured: send that state outright.
                string cave = "";
                bool surfaceSent = false;
                // The captured surface families are set up once, next frame:
                // the setup NotInACave starts below would roll others first,
                // which the rebuild threw away 1.5 s on (T-1046).
                bool familiesNow = PerfPatches.RestoreLessLateWork && r.Ok && RespawnEnemies && SurfaceFamilies(file) &&
                                   _enemies.CannotRebuild() == null;
                // Before the surface state is sent: that starts a setup of its own (T-2518).
                if (r.Ok && RespawnEnemies && savedInCave == 0) SetupHold.DropWaiting();
                if (familiesNow) SetupHold.Arm();
                if (r.Ok && Ctx.Player.Found)
                {
                    try
                    {
                        cave = savedInCave >= 0 ? Ctx.Bridge.ForceCaveState(savedInCave == 1)
                                                : Ctx.Bridge.SyncCaveState(Ctx.Player.Transform.position);
                        // NotInACave (sent for a surface state) restarts the
                        // enemy families itself - see RespawnEnemies.
                        surfaceSent = savedInCave == 0 && cave == "surface state set";
                        if (outOfCave) cave += solid ? ", the ground solid before the load" : ", the ground NOT solid before the load";
                    }
                    catch (Exception) { }
                }

                RestoreGarbage.Mark("cave state");
                string overlookNote = r.Ok ? AreaReport.LeaveOverlook() : "";
                // The endgame flag is not in the save either: restored from
                // the lab, a cave capture kept it, and the game then keeps
                // every cave's props scene unloaded - Cave 6's body piles,
                // ropes and planks were missing (T-0075). Left the game's
                // way, as walking out does. The other way round the lab's
                // load sets it (EndgameFirst).
                string endgameNote = r.Ok && file != null && CapturedAreas.ShouldLeaveEndgame(file.Areas, AreaReport.InEndgame())
                    ? AreaReport.LeaveEndgame() : "";
                if (endgameNote.Length > 0)
                    overlookNote += (overlookNote.Length > 0 ? ", " : "") + endgameNote + " (captured outside it)";
                string bookNote = r.Ok && file != null ? _book.Apply(file.Book) : "";
                // Blood on the player's body and weapon is not in the save.
                string washNote = r.Ok ? _bridge.Wash() : "";
                string typedNote = r.Ok ? GameConsole.LeftByCommands() : "";

                // A slot reload in place too: every in-place restore.
                // A cave capture's cannibals are kept and put back
                // (AfterInPlace): the game's setup would despawn every cave
                // cannibal and respawn them seconds later (author: the
                // armsy popped back in).
                bool caveFamilies = r.Ok && CaveFamilies(file);
                string enemyNote = !(r.Ok && RespawnEnemies) ? ""
                                 : caveFamilies ? "enemies: cave capture - the live ones kept"
                                 : familiesNow ? "enemies: the captured families next (the game's own setup held)"
                                 : _bridge.RespawnEnemies(surfaceSent);
                if (r.Ok && RespawnEnemies) enemyNote += " | " + _bridge.ClearCorpses();
                RestoreGarbage.Mark("enemies");

                string panelNote = "";
                if (r.Ok && file != null)
                {
                    try { panelNote = _panels.Restore(file.Panels, true); }
                    catch (Exception ex) { panelNote = "panels: restore failed (" + ex.Message + ")"; }
                    if (ListLeftovers) try
                    {
                        string near = Ctx.Player.Found ? _panels.DescribeNearest(Ctx.Player.Transform.position) : null;
                        if (near != null) Ctx.Log.LogInfo("Savestate: nearest cave panel after the restore: " + near);
                    }
                    catch (Exception) { }
                }
                RestoreGarbage.Mark("panels");

                // Megan and her trigger are outside the save (MeganKeeper);
                // before the fast-forward, which waits for her cutscene.
                // Files from before v0.24.35 have no megan line: a capture
                // during her transformation had her seated.
                string meganNote = "";
                if (r.Ok && file != null)
                {
                    string megan = file.Megan.Length > 0 ? file.Megan
                                 : file.Cutscene == MeganKeeper.TransformEvent ? MeganKeeper.Seated : "";
                    meganNote = _megan.Restore(megan, transformRunning, meganSeated);
                }
                RestoreGarbage.Mark("Megan");

                // The elevators are outside the save too (ElevatorKeeper).
                // A ride under way at capture is replayed once the player
                // is placed (after `after`: a restart's teleport cuts
                // player actions).
                List<Component> rides = new List<Component>();
                string elevatorNote = r.Ok && file != null
                    ? _elevators.Restore(file.Elevators, RideCutsceneAt(file), false, rides) : "";
                RestoreGarbage.Mark("elevators");
                // And the endgame's sliding doors (the car door: open after
                // a ride, it stayed open through the next one).
                string slidingNote = r.Ok && file != null ? _slidingDoors.Restore(file.SlidingDoors) : "";
                RestoreGarbage.Mark("sliding doors");
                // A raft rowed or a sled pushed since the capture.
                string raftNote = r.Ok && file != null ? _drift.Restore(file.Rafts) : "";
                RestoreGarbage.Mark("rafts");
                // Rain, clouds and fog are not in the save: the live
                // weather stayed (maks's fog after a Quick load).
                string weatherNote = r.Ok && file != null ? _weather.Restore(file.Weather) : "";
                RestoreGarbage.Mark("weather");
                // So is the endgame's active area, which switches the
                // sections' renderers (AreaKeeper).
                string areaNote = r.Ok && file != null ? _area.Restore(file.ActiveArea) : "";
                RestoreGarbage.Mark("area");
                // Fire lit since the capture (FireKeeper, T-0419): before the
                // bushes come back, so a copy never meets a live fire.
                string fireNote = r.Ok ? _fire.Restore(file != null ? file.Bushes : "", file != null ? file.Fires : null) : "";
                // How long the food on them had cooked is not in the save.
                if (r.Ok && file != null) Ctx.Runner.StartCoroutine(Late(_food.Restore(file.Food, what)));
                Ctx.Runner.StartCoroutine(_food.SweepLate());
                RestoreGarbage.Mark("fire");
                // A kept animal's health, hurt skin and poison (T-0425);
                // after the fire put-out, same world and launch only.
                string animalNote = "";
                if (r.Ok && file != null)
                {
                    bool sameWorld = SpawnMark.IsSameWorld(SpawnMark.Threshold(file.Spawned, NatureKeeper.WorldKey()));
                    animalNote = _animals.Restore(file.Animals, file.AnimalPoses, file.AnimalZones, file.AnimalCounts, sameWorld);
                }
                RestoreGarbage.Mark("animals");
                // Trees chopped and bushes cut since are outside what an
                // in-place LoadNow puts back (NatureKeeper); a slot's too.
                string natureNote = r.Ok ? _nature.Restore(file != null ? file.Bushes : "", file != null ? file.CutBushes : null, file != null ? file.Chopped : null) : "";
                if (r.Ok) PickupKeeper.RenewHung();   // the ones a cut sapling got back too
                RestoreGarbage.Mark("nature");
                // The nature guide's ticks: the save's list is back, the
                // entries are not (NatureGuideKeeper).
                string guideNote = "";
                if (r.Ok)
                {
                    try { guideNote = NatureGuideKeeper.Restore(); }
                    catch (Exception ex) { guideNote = "nature guide: failed (" + ex.Message + ")"; }
                    string todo;
                    try { todo = TodoListKeeper.AfterRestore(); }
                    catch (Exception ex) { todo = "to-do list: failed (" + ex.Message + ")"; }
                    if (todo.Length > 0) guideNote += (guideNote.Length > 0 ? " | " : "") + todo;
                }
                RestoreGarbage.Mark("guide + to-do list");
                // The sticks / rocks around trees come from pool objects
                // that carry their own seed (GreebleKeeper).
                string greebleNote = "";
                if (r.Ok && file != null)
                {
                    try { greebleNote = _greebles.Restore(file.Greebles, true); }
                    catch (Exception ex) { greebleNote = "greebles: failed (" + ex.Message + ")"; }
                    // Stalagmites broken since are whole again, the ones
                    // broken at capture broken (BreakableKeeper).
                    string brokenNote;
                    try { brokenNote = _breakables.Restore(file.Broken, true); }
                    catch (Exception ex) { brokenNote = "stalagmites: failed (" + ex.Message + ")"; }
                    if (brokenNote.Length > 0) greebleNote += (greebleNote.Length > 0 ? " | " : "") + brokenNote;
                    string crateNote;
                    try { crateNote = _crates.Restore(); }
                    catch (Exception ex) { crateNote = "crates: failed (" + ex.Message + ")"; }
                    if (crateNote.Length > 0) greebleNote += (greebleNote.Length > 0 ? " | " : "") + crateNote;
                }
                RestoreGarbage.Mark("greebles");

                // Saved relative to a parent (a keycard cutscene holds the
                // player under the card reader): the restore put the
                // player at those numbers in the world.
                string placeNote = r.Ok && file != null ? PutPlayerBack(file, false, outOfCave) : "";
                // A restore from the water: the game's swim exit re-equips
                // what swimming put away beside the restored hands (T-0572:
                // the axe beside the blueprint). Quiet since Arm; a swim
                // still on ends here, the same way.
                string swimNote = SwimTools.Disarm(r.Ok);
                if (swimNote.Length > 0) placeNote += (placeNote.Length > 0 ? ", " : "") + swimNote;
                string lookNote = r.Ok && file != null ? PutLookBack(file) : "";
                if (lookNote.Length > 0) placeNote += (placeNote.Length > 0 ? ", " : "") + lookNote;
                // Toggle crouch outlives the restore (runner sxczurass).
                string stanceNote = r.Ok && file != null ? Stance.Apply(file.Stance) : "";
                if (r.Ok && file != null) LogStore.Apply(file.Logs, "Savestate restore " + what);

                RestoreGarbage.Mark("the player's place");
                // The hands were emptied for the restore; put back what they
                // held at capture (runner maks: the lighter came back away,
                // and unlit). Its own log line, a moment later.
                if (r.Ok && file != null && rides.Count > 0)
                    Ctx.Runner.StartCoroutine(Late(ReplayRides(file, rides, what)));
                else if (r.Ok && DoorCutscene(file))
                    Ctx.Runner.StartCoroutine(Late(ReplayDoor(file, what)));
                else if (r.Ok && file != null && file.CutsceneAt >= 0f)
                    Ctx.Runner.StartCoroutine(FastForwardCutscene(file, cutsceneStarts, what));

                // The captured blueprint after the hands (runner maks): the
                // game's CreateBuilding picks the utility to hold beside it.
                string pullOut = r.Ok && file != null && file.CutsceneAt < 0f ? file.Blueprint : "";
                // The captured ride after the hands: a cliff climb needs
                // the climbing axe held, a zipline / sled grab stows it.
                string rideBack = r.Ok && file != null ? file.Ride : "";
                List<int> captured = file != null ? file.Held : null;
                Action<string> handsBack = delegate(string note)
                {
                    if (note.Length > 0) Ctx.Log.LogInfo("Savestate restore " + what + ": " + note + ".");
                    PullOutBlueprint(pullOut, "Savestate restore " + what, file != null ? file.HeldBefore : null);
                    PutRideBack(file, rideBack, "Savestate restore " + what);
                };
                // A cutscene's hands are its own replay's: the game's step
                // brings the items, 1.5 s on, as before.
                bool cutscene = file != null && file.CutsceneAt >= 0f;
                if (r.Ok && !cutscene)
                    Ctx.Runner.StartCoroutine(Late(_bridge.EquipCaptured(captured, NameOfItem, OlderThanNewest(), handsBack)));
                else if (r.Ok && captured != null && captured.Count > 0)
                    Ctx.Runner.StartCoroutine(Late(_bridge.ReEquip(captured, NameOfItem, OlderThanNewest(), handsBack)));
                else handsBack("");
                RestoreGarbage.Mark("the held items");
                // The new plane wreck in this frame, not half a second on.
                string planeNote = PerfPatches.RestoreLessLateWork && r.Ok ? _bridge.MakePlaneNow() : "";
                RestoreGarbage.Mark("the plane wreck");
                if (r.Ok && file != null) HoldRopeHeight(file, "Savestate restore " + what);

                RestoreGarbage.Mark("the rope");
                string slowAfter = RestoreGarbage.SlowSteps();
                string line = "restore " + what + " in place: " + r.Message +
                              ", pickups put back " + pickups +
                              (presentPickups == null ? " (all kept)" : "") +
                              (timers > 0 ? ", despawn timers set as at the capture " + timers : "") +
                              (string.IsNullOrEmpty(cave) ? "" : " | cave: " + cave) +
                              (fall.Length == 0 ? "" : " | " + fall) +
                              (placeNote.Length == 0 ? "" : " | " + placeNote) +
                              (stanceNote.Length == 0 ? "" : " | " + stanceNote) +
                              (overlookNote.Length == 0 ? "" : " | " + overlookNote) +
                              (bookNote.Length == 0 ? "" : " | " + bookNote) +
                              (washNote.Length == 0 ? "" : " | " + washNote) +
                              (typedNote.Length == 0 ? "" : " | " + typedNote) +
                              (panelNote.Length == 0 ? "" : " | " + panelNote) +
                              (meganNote.Length == 0 ? "" : " | " + meganNote) +
                              (elevatorNote.Length == 0 ? "" : " | " + elevatorNote) +
                              (slidingNote.Length == 0 ? "" : " | " + slidingNote) +
                              (raftNote.Length == 0 ? "" : " | " + raftNote) +
                              (weatherNote.Length == 0 ? "" : " | " + weatherNote) +
                              (areaNote.Length == 0 ? "" : " | " + areaNote) +
                              (fireNote.Length == 0 ? "" : " | " + fireNote) +
                              (animalNote.Length == 0 ? "" : " | " + animalNote) +
                              (natureNote.Length == 0 ? "" : " | " + natureNote) +
                              (guideNote.Length == 0 ? "" : " | " + guideNote) +
                              (greebleNote.Length == 0 ? "" : " | " + greebleNote) +
                              (enemyNote.Length == 0 ? "" : " | " + enemyNote) +
                              (planeNote.Length == 0 ? "" : " | " + planeNote) +
                              " | after the load: " + steps.ElapsedMilliseconds + " ms" +
                              (slowAfter.Length == 0 ? "" : " (" + slowAfter + ")") + ", " +
                              (SceneCache.Searches - searchesBefore) + " scene search(es), " + (SceneCache.Hits - keptBefore) + " kept" +
                              (slowBefore.Length == 0 ? "" : " | the load's steps, ms: " + slowBefore);
                RestoreGarbage.Mark("the rest");
                string garbage = RestoreGarbage.Describe();
                if (garbage.Length > 0) line += " | " + garbage;
                if (r.Ok) Ctx.Log.LogInfo("Savestate " + line);
                else Ctx.Log.LogWarning("Savestate " + line);
                if (r.Ok) Ctx.Runner.StartCoroutine(LogAreas(file));
                if (r.Ok) Ctx.Runner.StartCoroutine(SyncSun("restore " + what));
                if (r.Ok) Ctx.Runner.StartCoroutine(Placing(AfterInPlace(what, RespawnEnemies, familiesBefore, file, familiesNow, OlderThanNewest())));
                // A file from another world: the scene load re-created every
                // placed pickup taken before the capture, as in a Full load (T-0066).
                SavestateFile otherWorld = r.Ok && file != null && file.Pickups != null && file.Pickups.Count > 0 &&
                                           !LitFires.SameWorld(file.Bushes, NatureKeeper.WorldKey()) ? file : null;
                // Saplings cut again drop their sticks again (NatureKeeper.ApplyCuts):
                // the ones taken before the capture go once the new ones have settled.
                int droppedSticks = _nature.TakeDropped();   // read on every restore, so it never carries over
                if (r.Ok && presentPickups != null) Ctx.Runner.StartCoroutine(LogNewPickups(presentPickups, what, OlderThanNewest(), otherWorld, droppedSticks > 0));
                // Our streaming force-unload re-creates the story spots' pickups (T-0066).
                if (r.Ok && file != null && unloadStreaming)
                    Ctx.Runner.StartCoroutine(StoryPickupsAfterReload(file.Pickups, file.Areas, "restore " + what, OlderThanNewest(), true));
                if (r.Ok && presentPickups != null && droppedSticks > 0)
                    Ctx.Runner.StartCoroutine(StickPassLater(presentPickups, "restore " + what, OlderThanNewest()));
                SetStatus(line);

                if (after != null)
                {
                    try { after(r.Ok ? null : r.Message); }
                    catch (Exception ex) { Ctx.Log.LogWarning("Savestate: continuation failed: " + ex.Message); }
                }
            }));
        }

        // A savestate taken during an endgame cutscene restores to its start:
        // the cutscene is a coroutine and animator states the serializer
        // does not keep, and the game starts it over (runner maks, Megan's
        // transformation - he wants the last seconds kept as the reference
        // for the boss kill, "always same variables"). So once the same
        // cutscene begins again, replay it faster to the captured moment:
        // the game's own script, only sooner, identical every time.
        // timeScale is safe here: InventoryItemView.Update writes it only
        // when an item is equipped from the open inventory (game-notes
        // *timeScale*). Near the mark it slows so it lands on it.
        // 6x took ~10 s for Megan's 60 s (runner maks: "within ~1 second").
        private const float CutsceneSpeed = 25f;
        private const float CutsceneWait = 20f;

        /// The cutscene time to replay a red elevator ride to, or -1.
        private static float RideCutsceneAt(SavestateFile f)
        {
            return f != null && f.CutsceneAt >= 0f && f.Cutscene == GameEvents.RedElevator ? f.CutsceneAt : -1f;
        }

        // Found live (maks's "elev boost", v0.24.79): the keycard cutscene
        // parents the player to the card reader's `playerPos`, so the save
        // holds the player's LOCAL position - a Quick load dropped the
        // player near the world's origin, a Full load put them on the
        // surface. The header's position is the world one. More than a few
        // metres off = moved there; after a Full load the cave state from
        // the file too (the load decided it from the wrong spot).
        private const float MisplacedDistance = 3f;

        /// The view at capture (T-0571): a restore in place keeps the
        /// player object, so the save never turned it back. A restart to a
        /// start points it at the spot's spawn look afterwards (Teleport).
        private string PutLookBack(SavestateFile f)
        {
            if (!f.HasLook || !Ctx.Player.Found) return "";
            Ctx.Bridge.ApplyLook(Ctx.Player.Transform, f.Yaw, f.Pitch);
            return "view put back (yaw " + f.Yaw.ToString("F0") + ", pitch " + f.Pitch.ToString("F0") + ")";
        }

        private string PutPlayerBack(SavestateFile f, bool caveToo) { return PutPlayerBack(f, caveToo, false); }

        /// `outOfCave`: a surface state loaded in a cave, whose ground may have been open for a moment all the same.
        private string PutPlayerBack(SavestateFile f, bool caveToo, bool outOfCave)
        {
            if (!Ctx.Player.Found) return "";
            Vector3 at = new Vector3(f.X, f.Y, f.Z);
            if (at == Vector3.zero) return "";
            Vector3 was = Ctx.Player.Transform.position;
            bool dropped = outOfCave && CaveRules.Dropped(at, was);
            if (!dropped && (was - at).sqrMagnitude < MisplacedDistance * MisplacedDistance) return "";
            string cave = "";
            if (caveToo)
            {
                try { cave = Ctx.Bridge.ForceCaveState(f.InCave); }
                catch (Exception) { }
            }
            Ctx.Player.MoveTo(at, Ctx.Player.Transform.rotation);
            Ctx.Bridge.EndFall();
            if (dropped) return "player put back at the captured spot (dropped " + (at.y - was.y).ToString("F1") + " m into the open ground)";
            return "player put back at the captured spot (restored " + (was - at).magnitude.ToString("F0") +
                   " m away - saved relative to a parent)" + (cave.Length > 0 ? ", " + cave : "");
        }

        // A cutscene the player starts (a ride, a keypad door) is replayed a
        // frame after the restore's continuation (the restart's teleport and
        // action cut), with the player where it starts - the elevator's
        // stage starts nothing from afar, and the game's trigger needs a
        // physics step to see them - then the usual fast-forward.
        private delegate string Starter();

        /// Loads the endgame the capture had, holds the player where they
        /// stand until it is in, then runs the Quick load.
        private IEnumerator EndgameFirst(string data, bool unloadStreaming, HashSet<string> presentPickups, string what,
                                         int savedInCave, SavestateFile file, Action<string> after)
        {
            float start = Time.realtimeSinceStartup;
            SetStatus("restoring " + what + ": loading the endgame area first...");
            string note = EndgameLoader.EnsureLoaded(file.Areas);
            Vector3 at = Ctx.Player.Found ? Ctx.Player.Transform.position : Vector3.zero;
            // The trigger starts its load 0.5 s after ForceLoad (HoldUntilLoaded).
            while (Time.realtimeSinceStartup - start < 30f &&
                   (Time.realtimeSinceStartup - start < 1f || !EndgameLoader.Settled()))
            {
                if (LeftGame) { _busy = false; GaveUp("restore " + what + " in place", after); yield break; }
                if (Ctx.Player.Found && at != Vector3.zero) Ctx.Player.MoveTo(at, Ctx.Player.Transform.rotation);
                yield return null;
            }
            // The new scene's objects wake over the next frames.
            yield return null;
            yield return null;
            if (LeftGame) { _busy = false; GaveUp("restore " + what + " in place", after); yield break; }
            bool loaded = EndgameLoader.Settled();
            Ctx.Log.LogInfo("Savestate restore " + what + " in place: " + note + " - " +
                            (loaded ? "loaded" : "still not loaded, restoring anyway") + " after " +
                            (Time.realtimeSinceStartup - start).ToString("F1") + " s.");
            _busy = false;
            _endgameTried = true;
            RestoreInPlace(data, unloadStreaming, presentPickups, what, savedInCave, file, after);
            _endgameTried = false;   // this restore's alone: one refused before it read this left it to the next
        }

        /// What `done` gets when the game the restore was for was left (the title, or another load) before it
        /// was through: nothing of it may touch the next game, a teleport to the spot included.
        public const string GameLeft = "the game was left before the restore was through";

        // The flag goes down as the title or a level starts (docs/game-notes.md, Scene.FinishGameLoad).
        private bool LeftGame { get { return PlayerRef.AtTitleScreen || !_bridge.GameLoadFinished; } }

        private void GaveUp(string what, Action<string> after)
        {
            Ctx.Log.LogInfo("Savestate " + what + ": given up - " + GameLeft + ".");
            if (after != null) after(GameLeft);
        }

        private IEnumerator ReplayCutscene(SavestateFile f, bool stand, Vector3 at, Starter start, string what, string of)
        {
            Func<bool> stale = OlderThanNewest();
            yield return null;
            if (stale()) yield break;   // another restore began: its world, not this ride's or door's
            if (stand && Ctx.Player.Found)
            {
                Ctx.Player.MoveTo(at, Ctx.Player.Transform.rotation);
                Ctx.Bridge.EndFall();
            }
            float wait = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - wait < 0.2f) yield return null;
            if (stale()) yield break;
            int starts = Ctx.Events != null ? Ctx.Events.CutsceneStarts : 0;
            string note = start();
            Ctx.Log.LogInfo("Savestate " + what + ": captured " + f.CutsceneAt.ToString("0.0") +
                            " s into " + of + " - " + note + ".");
            yield return Ctx.Runner.StartCoroutine(FastForwardCutscene(f, starts, what));
        }

        private IEnumerator ReplayRides(SavestateFile f, List<Component> rides, string what)
        {
            Vector3 at;
            bool stand = _elevators.RideStart(rides[0], out at);
            return ReplayCutscene(f, stand, at, delegate { return _elevators.Replay(rides); }, what, "the red elevator's ride");
        }

        private static bool DoorCutscene(SavestateFile f)
        {
            return f != null && f.CutsceneAt >= 0f && f.KeypadDoor.Length > 0;
        }

        private IEnumerator ReplayDoor(SavestateFile f, string what)
        {
            Component door = _doors.Find(f.KeypadDoor);
            Vector3 at;
            bool stand = _doors.Stand(door, out at);
            return ReplayCutscene(f, stand, at, delegate { return _doors.Replay(door); }, what, "a keypad door's cutscene");
        }

        private IEnumerator FastForwardCutscene(SavestateFile f, int startsBefore, string what)
        {
            return Late(FastForwardCutsceneBody(f, startsBefore, what, OlderThanNewest()));
        }

        /// A job of a restore that goes on after Busy and needs game time to
        /// pass (held items, the rope grab, a ride, a door, a cutscene's
        /// fast-forward): counted while it runs, so who stops time (the
        /// first-move hold, T-1179) waits for it. Counted from the
        /// StartCoroutine call itself, and down again if it throws.
        private IEnumerator Late(IEnumerator body)
        {
            _settling++;
            while (true)
            {
                bool more;
                try { more = body.MoveNext(); }
                catch { _settling--; throw; }
                if (!more) break;
                yield return body.Current;
            }
            _settling--;
        }

        /// Seconds of real time that passed while time ran (scale above 0).
        /// The pickup watchers' windows: real time, as they were (a load
        /// runs at scale 0.1), but not running out while time stands
        /// (T-1179; the pause menu too).
        private static float _ran { get { return RanClock.Now; } }

        private IEnumerator WaitRan(float seconds)
        {
            float until = _ran + seconds;
            while (_ran < until) yield return null;
        }

        private IEnumerator FastForwardCutsceneBody(SavestateFile f, int startsBefore, string what, Func<bool> stale)
        {
            GameEvents ev = Ctx.Events;
            if (ev == null) yield break;

            float waitStart = Time.realtimeSinceStartup;
            while (ev.CutsceneStarts <= startsBefore)
            {
                if (stale()) yield break;   // a cutscene of the next spot is not this one's to skip
                if (Time.realtimeSinceStartup - waitStart > CutsceneWait)
                {
                    Ctx.Log.LogInfo("Savestate " + what + ": captured " + f.CutsceneAt.ToString("0.0") + " s into cutscene '" +
                                    f.Cutscene + "', but no cutscene began within " + CutsceneWait + " s of the restore - nothing fast-forwarded.");
                    yield break;
                }
                yield return null;
            }

            string running = ev.CutsceneRunning;
            if (running != null && running != f.Cutscene && running != GameEvents.AnyCutscene && f.Cutscene != GameEvents.AnyCutscene)
            {
                Ctx.Log.LogInfo("Savestate " + what + ": cutscene '" + running + "' began, not the captured '" + f.Cutscene +
                                "' - left at normal speed.");
                yield break;
            }

            float realStart = Time.realtimeSinceStartup;
            int prevSet = 0;
            // Its sounds play in real time: muted while it runs, then put
            // where a normal run would have them (maks: they ran on late).
            CutsceneAudio.Begin();
            while (ev.CutsceneRunning != null && !stale())
            {
                // The replay memorized empty hands at its start; put back
                // what the captured one memorized, so its end re-equips it
                // (every frame: its start runs a frame or two after the event).
                if (f.HeldBefore != null && f.HeldBefore.Count > 0) prevSet = _bridge.SetPreviousHeld(f.HeldBefore);

                float remaining = f.CutsceneAt - (Time.time - ev.CutsceneStartedAt);
                if (remaining <= 0f) break;

                // Paused (the ESC menu sets 0) stays paused.
                if (Time.timeScale > 0f)
                {
                    float dt = Time.unscaledDeltaTime > 0.0001f ? Time.unscaledDeltaTime : 0.016f;
                    // Half the remaining time per frame near the mark: one
                    // slow frame then lands short, not past it (a Full load
                    // overshot 1.61 s to 2.12 s, v0.24.79).
                    Time.timeScale = Mathf.Clamp(remaining / (2f * dt), 1f, CutsceneSpeed);
                }
                yield return null;
            }
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            string sounds = CutsceneAudio.End();

            float reached = ev.CutsceneRunning != null ? Time.time - ev.CutsceneStartedAt : -1f;
            Ctx.Log.LogInfo("Savestate " + what + ": cutscene '" + (running ?? f.Cutscene) + "' " +
                            (reached >= 0f
                                ? "fast-forwarded to " + reached.ToString("0.00") + " s (captured at " + f.CutsceneAt.ToString("0.00") + " s)"
                                : "ended before the captured " + f.CutsceneAt.ToString("0.00") + " s") +
                            " in " + (Time.realtimeSinceStartup - realStart).ToString("0.0") + " s real time" +
                            (f.HeldBefore == null ? "" : f.HeldBefore.Count == 0 ? ", nothing held before it"
                                : ", held before it: " + prevSet + " of " + f.HeldBefore.Count + " slot(s) set back for its end") +
                            (sounds.Length > 0 ? "; " + sounds : "") + ".");
        }

        // The lab / hellcave report (Next up 3): what was loaded at capture
        // beside what is loaded now, once the restore has finished - the
        // difference is what a fix has to put back. Two seconds later:
        // streamed sections load asynchronously after a restore.
        // What settles after an in-place restore, found live through the
        // test bridge (2026-09-24): the plane wreck the game re-creates 0.3 s
        // after deserializing (the old one stays - fix list 4), and the
        // enemy setup that dies partway and leaves no cannibals at all (fix
        // list 2). One log line when it is done.
        private const float EnemyCheckDelay = 6f;

        /// Runs a restore's enemy steps with EnemyKeeper.Restoring up from this call (the
        /// restore's own frame, before its continuation) until they are through, however
        /// they end (T-1152: a replay freezes the live enemies only after it).
        private IEnumerator Placing(IEnumerator run)
        {
            int token = EnemyKeeper.PlacingBegin();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception) { EnemyKeeper.PlacingEnd(token); throw; }
                if (!more) break;
                yield return run.Current;
            }
            EnemyKeeper.PlacingEnd(token);
        }

        // T-1046: the captured surface families start at once (`familiesNow`,
        // the game's own setup held meanwhile), so the cannibals stand where
        // they were when the runner moves off; `stale` = a newer restore.
        private IEnumerator AfterInPlace(string what, bool enemies, int familiesBefore, SavestateFile file, bool familiesNow,
                                         Func<bool> stale)
        {
            // A cave capture (v0.24.17 files): its cave families put back at
            // once - the live ones kept, no setup run (RestoreCave).
            float start = Time.realtimeSinceStartup;
            RestoreGarbage.Start garbage = RestoreGarbage.Current();
            string cave = null;
            string rebuilt = null;
            if (familiesNow)
            {
                yield return null;
                if (FamiliesAfter > 0f) yield return new WaitForSecondsRealtime(FamiliesAfter);
                if (stale()) yield break;
                Ctx.Runner.StartCoroutine(_enemies.Rebuild(file.Families, file.Enemies ?? new List<string>(),
                                                           delegate(string note) { rebuilt = note; }, stale));
            }
            if (enemies && CaveFamilies(file))
            {
                // The restore's InACave starts updateCaveSpawns, which
                // enables the spawners over the next fixed updates.
                yield return new WaitForSecondsRealtime(0.1f);
                if (stale()) yield break;
                yield return Ctx.Runner.StartCoroutine(SetupFirst(stale));
                if (stale()) yield break;
                if (file.OwnGame) Ctx.Runner.StartCoroutine(Placing(OwnSurface(file, stale)));
                yield return Ctx.Runner.StartCoroutine(_enemies.RestoreCave(file.Families ?? new List<string>(), file.Enemies ?? new List<string>(), 3f,
                                                                            delegate(string note) { cave = note; }, stale));
                if (stale()) yield break;
            }
            // 1.5 s since the start, of which what is left counts only while time runs (T-1179).
            float left = 1.5f - (Time.realtimeSinceStartup - start);
            if (left > 0f) yield return Ctx.Runner.StartCoroutine(Late(WaitRan(left)));   // Late: the old plane hull goes before time may stop
            if (stale()) yield break;
            string plane = _bridge.ClearOldPlaneHulls();
            _planeClears++;
            if (!enemies || cave != null)
            {
                Ctx.Log.LogInfo("Savestate after restoring " + what + " in place: " + plane + (cave != null ? " | " + cave : "") + Since(garbage) + ".");
                yield break;
            }

            // v0.24.17 files on the surface: the captured families rebuilt
            // as they were (kind, members, places, health), ~2 s after the
            // restore - the game's own setup lock clears after 1 s. In a
            // cave the game's setup waits 3 s first; the older path below.
            if (SurfaceFamilies(file))
            {
                if (familiesNow)
                {
                    // The hold until here: a setup of the game's in between
                    // would throw the rebuilt families away.
                    SetupHold.Release();
                    while (rebuilt == null)
                    {
                        yield return null;
                        if (stale()) yield break;
                    }
                }
                else
                {
                    yield return Ctx.Runner.StartCoroutine(_enemies.Rebuild(file.Families, file.Enemies ?? new List<string>(),
                                                                            delegate(string note) { rebuilt = note; }, stale));
                    if (stale()) yield break;
                }
                Ctx.Log.LogInfo("Savestate after restoring " + what + " in place: " + plane + " | " + rebuilt + Since(garbage) + ".");
                yield break;
            }

            yield return new WaitForSecondsRealtime(EnemyCheckDelay - 1.5f);
            if (stale()) yield break;
            string check = _bridge.EnsureEnemies(familiesBefore);
            bool rerun = check.IndexOf("run again", StringComparison.Ordinal) >= 0;
            if (rerun)
            {
                yield return new WaitForSecondsRealtime(6f);
                if (stale()) yield break;
                int cannibals, families;
                _bridge.CountEnemies(out cannibals, out families);
                check += " -> " + cannibals + " active, " + families + " famil" + (families == 1 ? "y" : "ies") + " 6 s later";
            }
            // Once the families are back: the captured cannibals' places
            // (fix list 2 - author: "ideally in the same position").
            string positions = file != null && file.Enemies != null ? _enemies.RestoreByType(file.Enemies) : "";
            Ctx.Log.LogInfo("Savestate after restoring " + what + " in place: " + plane + " | " + check +
                            (positions.Length > 0 ? " | " + positions : "") + Since(garbage) + ".");
        }

        /// A cave state whose cannibals are put back one by one, no setup run. The player's own game after a
        /// replay also with none alive in it: the start's surface families have to go (OwnSurface).
        private static bool CaveFamilies(SavestateFile f)
        {
            return f != null && f.InCave && (f.OwnGame || (f.Families != null && f.Families.Count > 0));
        }

        /// A cave start's family setup that still waits, or is at it (T-2603), would send the cannibals put back here away seconds
        /// later (T-2518). It has to run once in a new world (it switches the cave spawners), so it runs first.
        private IEnumerator SetupFirst(Func<bool> stale)
        {
            float from = Time.realtimeSinceStartup;
            _setups.Clear();
            SetupHold.Unfinished(_setups);
            if (_setups.Count == 0) yield break;
            // One that spawns while the setup sends the others away would keep it waiting.
            while (_enemies.SwitchingCavesOn() && Time.realtimeSinceStartup - from < 0.5f)
            {
                yield return null;
                if (stale()) yield break;
            }
            for (int i = 0; i < _setups.Count; i++) _setups[i].Hurry();
            bool all = false;
            while (!all && Time.realtimeSinceStartup - from < 5f)
            {
                yield return null;
                if (stale()) yield break;
                all = true;
                for (int i = 0; i < _setups.Count; i++) if (!_setups[i].Through) all = false;
            }
            // It sent everyone away; the game now goes through the cave again, over some 3 s.
            int again = all ? _enemies.LetCavesSpawnAgain() : 0;
            Ctx.Log.LogInfo("Savestate: the family setup that was not through in the cave ran first, " +
                            (Time.realtimeSinceStartup - from).ToString("0.0") + " s" + (all ? "" : ", not finished") +
                            (again > 0 ? ", " + again + " cave famil" + (again == 1 ? "y" : "ies") + " may come again" : "") + ".");
        }

        private readonly List<SetupWait> _setups = new List<SetupWait>();

        private IEnumerator OwnSurface(SavestateFile f, Func<bool> stale)
        {
            bool theirs = EnemyKeeper.AnySurface(f.Families) && _bridge.SurfaceStillKept;
            _bridge.SurfaceKeptInCave(false);   // out of the cave from here on: the game starts new families
            string note = null;
            yield return Ctx.Runner.StartCoroutine(_enemies.SurfaceFamiliesInCave(
                theirs ? f.Families : new List<string>(), f.Enemies ?? new List<string>(), Ctx.Bridge.IsInCaves,
                delegate { _bridge.SurfaceKeptInCave(true); }, delegate(string n) { note = n; }, stale));
            if (stale()) yield break;
            Ctx.Log.LogInfo("Savestate: the player's own game in a cave - " + note + ".");
        }

        internal static bool SurfaceFamilies(SavestateFile f)
        {
            return f != null && f.Families != null && f.Families.Count > 0 && !f.InCave;
        }

        private static string Since(RestoreGarbage.Start start)
        {
            string g = RestoreGarbage.Since(start);
            return g.Length > 0 ? " | " + g : "";
        }

        private static string DescribeWeather(string value)
        {
            WeatherState s;
            return WeatherState.TryParse(value, out s) ? s.Describe() : "?";
        }

        // Half a second on, once the game's own snap (inventory off during
        // the restore) has had its frames; one line only when it acts.
        private IEnumerator SyncSun(string what)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            string note = SunSync.Check();
            if (note.Length > 0) Ctx.Log.LogInfo("Savestate " + what + ": " + note + ".");
        }

        private IEnumerator LogAreas(SavestateFile f)
        {
            yield return new WaitForSecondsRealtime(2f);
            string now = AreaReport.Describe();
            if (f == null || f.Areas.Length == 0) Ctx.Log.LogInfo("Savestate areas after the restore: " + now);
            else Ctx.Log.LogInfo("Savestate areas after the restore: " +
                                 (now == f.Areas ? "same as at capture (" + now + ")" : now + " || at capture: " + f.Areas));
            if (OnRestoreSettled != null) OnRestoreSettled(f == null || f.Areas.Length == 0 || now == f.Areas);
        }

        // World pickups there now that the capture did not list (keyed by
        // item and position). Diagnostic for what an in-place restore leaves
        // behind - severed limbs (author, v0.24.7), and greeble sticks and
        // rocks that came back elsewhere (fix list 4). The removals 0.5 s
        // after the restore, when the bodies it cleared are gone; the
        // listing once the plane wreck has settled.
        //
        // T-1046: two frames after the restore (Destroy has landed, the hitch
        // of the restore is not over), and every removal reads one search of
        // the world instead of making its own; the listing only on request.
        private void SearchPickups(bool sleepersToo)
        {
            try { if (sleepersToo) _keeper.SearchAll(); else _keeper.Search(); }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: searching the world's pickups failed: " + ex.Message); }
        }

        private IEnumerator LogNewPickups(HashSet<string> present, string what, Func<bool> stale, SavestateFile otherWorld = null, bool sticksLater = false)
        {
            bool early = PerfPatches.RestoreLessLateWork;
            int cleared = _planeClears;
            if (early) { yield return null; yield return null; }
            else yield return Ctx.Runner.StartCoroutine(WaitRan(0.5f));
            if (stale()) yield break;

            if (early || otherWorld != null) SearchPickups(otherWorld != null);
            if (otherWorld != null)
            {
                RemoveTakenPickups(otherWorld, false, "Savestate restore " + what);
                Ctx.Runner.StartCoroutine(RemoveLatePickups(otherWorld, stale));
                yield return null;   // let Destroy land before the listing below
                if (stale()) yield break;
            }

            // Spears thrown or dropped since the capture (author, 2026-09-24:
            // Megan's fight left them on the floor while the restored
            // inventory had them back). Never a greeble, so a new one is
            // always a leftover.
            int spears = 0;
            try { spears = _keeper.Shared(delegate { return _keeper.RemoveNew(present, IsSpearItem); }); }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing thrown spears failed: " + ex.Message); }
            if (spears > 0) Ctx.Log.LogInfo("Savestate restore " + what + ": removed " + spears + " spear(s) thrown or dropped since the capture.");

            // Limbs and heads from kills since the capture (author: clear
            // what the kills left). By item name - Arm / Leg / Head.
            int limbs = 0;
            if (RespawnEnemies)
            {
                try { limbs = _keeper.Shared(delegate { return _keeper.RemoveNew(present, IsBodyPartItem); }); }
                catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing limbs failed: " + ex.Message); }
                if (limbs > 0) Ctx.Log.LogInfo("Savestate restore " + what + ": removed " + limbs + " limb / head pickup(s) left since the capture.");
                if (ListLeftovers) try
                {
                    string bodies = _bridge.DescribeBodyCandidates();
                    if (bodies != null) Ctx.Log.LogInfo("Savestate restore " + what + ": body candidates after the restore: " + bodies);
                }
                catch (Exception) { }
            }
            // Logs from trees and sticks from saplings cut since the capture
            // (fix list 1): the trees and saplings are back (NatureKeeper).
            // A log rolls, so by item and nearest place, not exact key;
            // sticks only under a sapling's cut - greeble sticks move
            // (fix list 3) and are not ours to remove.
            int logs = 0, sticks = 0;
            try { logs = _keeper.Shared(delegate { return _keeper.RemoveExtra(present, IsLogItem, delegate(GameObject g) { return true; }, true); }); }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing new logs failed: " + ex.Message); }
            // Sticks still falling from a sapling cut again would be taken for new ones: StickPassLater has them.
            if (!sticksLater) try { sticks = _keeper.Shared(delegate { return _keeper.RemoveExtra(present, IsStickItem, NatureKeeper.UnderACut, false); }); }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing sapling sticks failed: " + ex.Message); }
            if (logs > 0 || sticks > 0)
                Ctx.Log.LogInfo("Savestate restore " + what + ": removed " + logs + " log(s) and " + sticks +
                                " sapling stick(s) from cuts since the capture.");

            // The listing waits for the plane wreck to settle (AfterInPlace):
            // until the old wreck is cleared, both wrecks' pickups are active
            // - the plane axe taken before the capture read as "Axe Plane x2"
            // not at capture (bridge, 2026-09-25), and was gone a second later.
            if (!early) cleared = _planeClears;
            float waitFrom = _ran;
            while (_planeClears == cleared && _ran - waitFrom < 10f)
            {
                yield return null;
                if (stale()) yield break;
            }
            yield return null;   // let Destroy land before the listing below
            if (stale()) yield break;

            // The wreck the restore re-created comes with every pickup of a
            // fresh wreck: ones taken before the capture were back - the
            // plane axe, `Axe Plane x1` not at capture after every Quick
            // load, and picking it up gave nothing at its max of 1 (bridge,
            // 2026-09-25).
            GameObject hull = _bridge.CurrentPlaneHull();
            if (hull != null)
            {
                Dictionary<int, int> taken = new Dictionary<int, int>();
                int wreck = 0;
                Transform root = hull.transform;
                // The search knows every pickup but those the wreck switched on since.
                _keeper.AddToSearch(hull);
                try
                {
                    wreck = _keeper.Shared(delegate
                    {
                        return _keeper.RemoveExtra(present, delegate(int id) { return true; },
                                                   delegate(GameObject g) { return g.transform.IsChildOf(root); }, false, taken);
                    });
                }
                catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing wreck pickups failed: " + ex.Message); }
                if (wreck > 0)
                {
                    StringBuilder wsb = new StringBuilder();
                    foreach (KeyValuePair<int, int> kv in taken)
                        wsb.Append(wsb.Length == 0 ? "" : ", ").Append(NameOfItem(kv.Key)).Append(" x").Append(kv.Value);
                    Ctx.Log.LogInfo("Savestate restore " + what + ": removed " + wreck + " plane wreck pickup(s) taken before the capture (" +
                                    wsb + ").");
                    yield return null;
                }
            }

            if (!ListLeftovers) yield break;
            List<string> now = new List<string>();
            try { _keeper.Snapshot(now); }
            catch (Exception) { yield break; }

            Dictionary<int, int> byItem = new Dictionary<int, int>();
            int n = 0;
            for (int i = 0; i < now.Count; i++)
            {
                if (present.Contains(now[i])) continue;
                n++;
                int at = now[i].IndexOf('@');
                int id;
                if (at > 0 && int.TryParse(now[i].Substring(0, at), out id))
                {
                    int c;
                    byItem.TryGetValue(id, out c);
                    byItem[id] = c + 1;
                }
            }
            if (n == 0) { Ctx.Log.LogInfo("Savestate restore " + what + ": every world pickup matches the capture."); yield break; }

            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<int, int> kv in byItem)
                sb.Append(sb.Length == 0 ? "" : ", ").Append(NameOfItem(kv.Key)).Append(" x").Append(kv.Value);
            Ctx.Log.LogInfo("Savestate restore " + what + ": " + n + " world pickup(s) not at capture (" + sb +
                            ") - moved, or new since the capture.");
        }

        // Our streaming force-unload (capture and Quick load) makes the game
        // load MainSceneWorldStorySpots again, and a reload re-creates its
        // placed pickups: ones taken before are back (T-0066, the film crew
        // tape). Once it is loaded again, placed pickups there the list does
        // not account for go. Placed only: clones (greeble rocks, zone
        // sticks) re-roll and are not ours.
        private const string StorySpots = "MainSceneWorldStorySpots";

        // Its handle, a new one at every load; 0 = not loaded.
        private static int StoryLoaded()
        {
            try
            {
                UnityEngine.SceneManagement.Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(StorySpots);
                return s.isLoaded ? s.GetHashCode() : 0;
            }
            catch (Exception) { return 0; }
        }

        private IEnumerator StoryPickupsAfterReload(List<string> list, string areas, string prefix, Func<bool> stale, bool restored)
        {
            if (list == null || list.Count == 0 || string.IsNullOrEmpty(areas)) yield break;
            if (!ScenesIn(areas).Contains(StorySpots)) yield break;
            // It can go a second time: a cave door's own unload lands after ours (T-2299).
            SceneReturn wait = new SceneReturn(_ran);
            SceneReturn.Is now;
            while ((now = wait.Step(_ran, StoryLoaded())) == SceneReturn.Is.Waiting)
            {
                yield return null;
                if (stale()) yield break;
            }
            if (now == SceneReturn.Is.NotBack)
            {
                // In the caves the game keeps it unloaded, and makes its pickups anew at every way out.
                if (Ctx.Bridge.IsInCaves()) Ctx.Log.LogInfo("Savestate " + prefix + ": story-spot scene stays unloaded in the caves - no pickups of it to check.");
                else Ctx.Log.LogWarning("Savestate " + prefix + ": story-spot scene not loaded again within 10 s - its pickups were not checked.");
                yield break;
            }
            if (!wait.SawUnload)
                Ctx.Log.LogInfo("Savestate " + prefix + ": story-spot scene never showed as unloaded in 3 s - it may have reloaded already, checking anyway.");
            if (stale()) yield break;
            try
            {
                HashSet<string> scenes = new HashSet<string>();
                scenes.Add(StorySpots);
                Dictionary<int, int> counts = new Dictionary<int, int>();
                int[] skipped = new int[3];
                // The restore's search plus the scene that came back since:
                // no second walk of the world (T-1046).
                GameObject[] roots = restored && _keeper.HasSearch
                    ? UnityEngine.SceneManagement.SceneManager.GetSceneByName(StorySpots).GetRootGameObjects() : new GameObject[0];
                for (int i = 0; i < roots.Length; i++) _keeper.AddToSearch(roots[i]);
                Func<int> remove = delegate
                {
                    return _keeper.RemoveTakenAfterLoad(new HashSet<string>(list), scenes, counts, skipped, Vector3.zero, true);
                };
                int n = restored ? _keeper.Shared(remove) : remove();
                if (n == 0) yield break;
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<int, int> kv in counts)
                    sb.Append(sb.Length == 0 ? "" : ", ").Append(NameOfItem(kv.Key)).Append(" x").Append(kv.Value);
                Ctx.Log.LogInfo("Savestate " + prefix + ": removed " + n + " story-spot pickup(s) the scene reload brought back (taken before the capture: " + sb + ").");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing story-spot pickups failed: " + ex.Message); }
        }

        // The sticks a re-cut sapling dropped fall 3.3 m first; once they lie,
        // the ones taken before the capture are removed (T-0067). `prefix`:
        // "restore <what>" or "after the load" (log: Savestate restore, Savestate after the load).
        private IEnumerator StickPassLater(HashSet<string> present, string prefix, Func<bool> stale)
        {
            yield return Ctx.Runner.StartCoroutine(WaitRan(3.5f));
            if (stale()) yield break;
            int sticks = 0;
            try { sticks = _keeper.RemoveExtra(present, IsStickItem, NatureKeeper.UnderACut, false); }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: removing sapling sticks failed: " + ex.Message); }
            Ctx.Log.LogInfo("Savestate " + prefix + ": removed " + sticks +
                            " sapling stick(s) taken before the capture (saplings cut again).");
        }

        private bool IsSpearItem(int id)
        {
            string n = Ctx.Inventory != null ? Ctx.Inventory.NameForId(id) : null;
            return n == "Spear";
        }

        private bool IsLogItem(int id)
        {
            string n = Ctx.Inventory != null ? Ctx.Inventory.NameForId(id) : null;
            return n == "Log";
        }

        private bool IsStickItem(int id)
        {
            string n = Ctx.Inventory != null ? Ctx.Inventory.NameForId(id) : null;
            return n == "Stick";
        }

        private bool IsBodyPartItem(int id)
        {
            string n = Ctx.Inventory != null ? Ctx.Inventory.NameForId(id) : null;
            return n == "Arm" || n == "Leg" || n == "Head";
        }

        // T-0411: the engine's next instance id, as the "made since" mark.
        private static string CaptureSpawnMark()
        {
            try
            {
                string world = NatureKeeper.WorldKey();
                if (world.Length == 0) return "";
                GameObject probe = new GameObject("ForestOverlay spawn mark");
                int id = probe.GetInstanceID();
                UnityEngine.Object.DestroyImmediate(probe);
                return SpawnMark.Format(world, id);
            }
            catch (Exception) { return ""; }
        }

        private string NameOfItem(int id)
        {
            string n = Ctx.Inventory != null ? Ctx.Inventory.NameForId(id) : null;
            return string.IsNullOrEmpty(n) ? "item " + id : n;
        }

        private string HeldBeforeNames(List<string> entries)
        {
            string[] names = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                int at = entries[i].IndexOf(':');
                int id;
                names[i] = at > 0 && int.TryParse(entries[i].Substring(at + 1), out id) ? NameOfItem(id) : entries[i];
            }
            return string.Join(", ", names);
        }

        private string HeldNames(List<int> held)
        {
            if (held == null || held.Count == 0) return "nothing";
            string[] names = new string[held.Count];
            for (int i = 0; i < held.Count; i++) names[i] = NameOfItem(held[i]);
            return string.Join(", ", names);
        }

        /// A load rebuilds the book on its default page and the panels at
        /// their scene health; once in game, put back the captured page
        /// (author: a savestate keeps its page) and panel health.
        private Action<string> AfterLoad(SavestateFile f, Action<string> after)
        {
            int cutsceneStarts = Ctx.Events != null ? Ctx.Events.CutsceneStarts : 0;
            BossHold.Arm();
            return delegate(string error)
            {
                BossHold.Arm();
                if (error == null) StreamedZones.Landed();
                else StreamedZones.Forget();
                if (error == null)
                {
                    string placed = PutPlayerBack(f, true);
                    string look = PutLookBack(f);
                    if (look.Length > 0) placed += (placed.Length > 0 ? ", " : "") + look;
                    if (placed.Length > 0) Ctx.Log.LogInfo("Savestate after the load: " + placed + ".");
                    string panels = "";
                    try { panels = _panels.Restore(f.Panels, false); }
                    catch (Exception ex) { panels = "panels: restore failed (" + ex.Message + ")"; }
                    string endgame = EndgameLoader.EnsureLoaded(f.Areas);
                    string stance = Stance.Apply(f.Stance);
                    LogStore.Apply(f.Logs, "Savestate after the load");
                    Ctx.Log.LogInfo("Savestate after the load: " + _book.Apply(f.Book) +
                                    (panels.Length > 0 ? " | " + panels : "") +
                                    (stance.Length > 0 ? " | " + stance : "") +
                                    (endgame.Length > 0 ? " | " + endgame : "") + ".");
                    Ctx.Runner.StartCoroutine(LogAreas(f));
                    // A ride under way at capture is replayed after the
                    // hold (HoldUntilLoaded), which pins the player.
                    if (f.CutsceneAt >= 0f && RideCutsceneAt(f) < 0f && !DoorCutscene(f))
                        Ctx.Runner.StartCoroutine(FastForwardCutscene(f, cutsceneStarts, "'" + f.Name + "'"));
                    _setupAsked = false;
                    if (RespawnEnemies && f.Families != null && f.Families.Count > 0 && !f.InCave)
                        Ctx.Runner.StartCoroutine(Placing(EnemiesAfterLoad(f)));
                    if (RespawnEnemies && f.Families != null && f.Families.Count > 0 && f.InCave)
                        Ctx.Runner.StartCoroutine(Placing(CaveEnemiesAfterLoad(f)));
                    Ctx.Runner.StartCoroutine(Holding(HoldUntilLoaded(f, after)));
                    return;
                }
                if (after != null) after(error);
            };
        }

        /// A load rolls the world families afresh: at other spawners, none
        /// near the player (bridge, 2026-09-24: 16 cannibals 10 s after the
        /// load, our captured family gone; maks: "with load they don't even
        /// spawn"). The captured families are rebuilt as after an in-place
        /// restore - as soon as the game asks for its own setup, which is
        /// held meanwhile (Game/SetupHold, v0.24.45; waiting for the game's
        /// families and its lock took ~5 s more - maks). If the game's setup
        /// slipped through, the old way: its families, its 1 s lock, then
        /// the rebuild (two setups at once break each other).
        /// A Full load in a cave: the game's setup (doStart 2 s after its
        /// Start, then 3 s in a cave) despawns every cannibal, and the cave
        /// families come back from their spawners after it (bridge,
        /// v0.24.49: the cave males appeared ~6 s after the load and stayed).
        /// Then the captured ones are put back as after a Quick load.
        private IEnumerator CaveEnemiesAfterLoad(SavestateFile f)
        {
            Func<bool> stale = OlderThanNewest();
            float start = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(6f);
            if (stale()) yield break;
            // Later than usual (a slow load): it would send away the ones put back here (T-2603).
            yield return Ctx.Runner.StartCoroutine(SetupFirst(stale));
            if (stale()) yield break;
            string note = null;
            yield return Ctx.Runner.StartCoroutine(_enemies.RestoreCave(f.Families, f.Enemies ?? new List<string>(), 6f,
                                                                        delegate(string n) { note = n; }, stale));
            if (stale()) yield break;
            Ctx.Log.LogInfo("Savestate after the load: enemies (cave) " +
                            (Time.realtimeSinceStartup - start).ToString("F1") +
                            " s after in game | " + note + ".");
        }

        private bool _setupAsked;   // the game asked for its families after this Full load, and was refused (SetupHold)

        private IEnumerator EnemiesAfterLoad(SavestateFile f)
        {
            // A restore begun since has enemies of its own: this capture's do not come into its world
            // (a replay left while its start loaded, T-2515).
            Func<bool> stale = OlderThanNewest();
            float start = Time.realtimeSinceStartup;
            bool held = _enemies.CannotRebuild() == null;
            if (held) SetupHold.Arm();
            int cannibals = -1, families = -1;
            while (Time.realtimeSinceStartup - start < 30f)
            {
                if (!_bridge.GameLoadFinished || stale()) yield break;   // another load began: not this world's families
                if (held && SetupHold.Requested) break;
                _bridge.CountEnemies(out cannibals, out families);
                if (families > 0) break;
                yield return null;
            }
            bool asked = held && SetupHold.Requested;
            _setupAsked = asked;
            float waited = Time.realtimeSinceStartup - start;
            // Left at once (T-2515): the player's own game is next and sets its own families up. One that could
            // not be loaded back leaves the player here: then these come after all.
            if (asked && StartUnwanted != null && StartUnwanted())
            {
                float left = Time.realtimeSinceStartup;
                while (!stale() && Time.realtimeSinceStartup - left < 3f) yield return null;
                if (stale())
                {
                    Ctx.Log.LogInfo("Savestate after the load: enemies - the start's left out, the player's own game came back.");
                    yield break;
                }
            }
            if (!asked && families <= 0)
            {
                SetupHold.Release();
                Ctx.Log.LogInfo("Savestate after the load: enemies - the game made no families within 30 s; captured ones not rebuilt.");
                yield break;
            }
            if (!asked)
            {
                SetupHold.Release();
                yield return new WaitForSecondsRealtime(1.5f);
                if (stale()) yield break;
            }
            // The rebuild's own setup run passes the hold.
            string rebuilt = null;
            yield return Ctx.Runner.StartCoroutine(_enemies.Rebuild(f.Families, f.Enemies ?? new List<string>(),
                                                                    delegate(string note) { rebuilt = note; }, stale));
            if (stale()) yield break;
            float total = _enemies.PlacedAt - start;
            int skippedAtRebuild = SetupHold.Skipped;
            Ctx.Log.LogInfo("Savestate after the load: enemies - " +
                            (asked ? "the game's setup held (asked " + waited.ToString("0.0") + " s after in game)"
                                   : "the game rolled " + families + " famil" + (families == 1 ? "y" : "ies") + " (" + cannibals +
                                     " cannibals) after " + waited.ToString("0.0") + " s" + (held ? ", its setup not held" : "")) +
                            "; the captured ones placed " + total.ToString("0.0") + " s after in game | " + rebuilt + ".");

            // The hold stays on a few seconds more: a later setup call of
            // the game's would throw the rebuilt families away. Said once
            // the window closes, if any came (the proof it is needed).
            if (!asked) yield break;
            while (SetupHold.Left() > 0f)   // counts while time runs (RanClock)
            {
                yield return null;
                if (stale()) yield break;
            }
            if (SetupHold.Skipped > skippedAtRebuild)
                Ctx.Log.LogInfo("Savestate after the load: enemies - the game's setup was skipped " + SetupHold.Skips() +
                                " after in game, " + (SetupHold.Skipped - skippedAtRebuild) + " of them after the rebuild.");
            SetupHold.Release();
        }

        /// T-0422: a Full load clears the dropped copies with the scene; make
        /// the captured ones again at their poses, timers resumed a frame on.
        private void RemakeDropped(SavestateFile f)
        {
            if (f == null || string.IsNullOrEmpty(f.Dropped)) return;
            try
            {
                PickupKeeper.MirrorResult m = PickupKeeper.RemakeAfterLoad(f.Dropped, SpawnMark.WorldOf(f.Spawned));
                DeadDrops.WorldInPlace();   // now: a WATCH can begin in this very frame, and the copies are the start's
                if (m.Remade <= 0) return;
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<int, int> kv in m.RemadeCounts)
                    sb.Append(sb.Length == 0 ? "" : ", ").Append(NameOfItem(kv.Key)).Append(" x").Append(kv.Value);
                Ctx.Log.LogInfo("Savestate after the load: re-made " + m.Remade + " copy(ies) the load cleared (" + sb + ").");
                Ctx.Runner.StartCoroutine(ResumeDroppedTimers());
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate after the load: re-making dropped copies failed: " + ex.Message); }
        }

        private IEnumerator ResumeDroppedTimers()
        {
            yield return null; // the copies' own Start schedules its 60 s first
            int n = 0;
            try { n = PickupKeeper.ResumeTimers(true); } catch (Exception) { }
            if (n > 0) Ctx.Log.LogInfo("Savestate after the load: despawn timers set as at the capture " + n + ".");
        }

        /// "In game" comes before the world has finished loading: the
        /// streamed cave props and a force-loaded endgame load for seconds
        /// more, and the restart's teleport dropped the runner into the lab
        /// floor before it existed (maks, v0.24.25: "I land inside the
        /// textures"). Keep the player where the save put him until no
        /// scene is still loading (at most 20 s), then carry on.
        private IEnumerator HoldUntilLoaded(SavestateFile f, Action<string> after)
        {
            _holdingLoaded = true;   // Holding ends it, however this ends
            int logs = CarriedLogs.Take();
            // v0.24.26 held only while a scene was mid-load, at wherever the
            // player was: the endgame's own trigger starts its load 0.5 s
            // after ForceLoad, so nothing was loading yet, the hold let go
            // at once and maks still fell through (v0.24.26, "the player
            // still moves / falls during the loading"). Now: held at the
            // captured spot until every scene loaded at capture is loaded
            // again, and at least 1 s (ReplayWorld.StartHold: less for a
            // start that is left at once).
            float start = Time.realtimeSinceStartup;
            Vector3 at = new Vector3(f.X, f.Y, f.Z);
            bool pin = Ctx.Player.Found && at != Vector3.zero;
            string off = Ctx.Player.Found ? RideTools.FreeFromRaft(Ctx.Player.Transform, Ctx.Bridge.Fpc) : "";
            if (off.Length > 0) Ctx.Log.LogInfo("Savestate after the load: " + off + ".");
            // The endgame's scenes only when the capture had the lab
            // (Data/CapturedAreas): a lingering endgame_animPrefabs is not
            // loaded again and would hold the player the full 30 s.
            HashSet<string> needed = CapturedAreas.ScenesToWaitFor(f.Areas);
            bool lab = CapturedAreas.HadEndgame(f.Areas);
            string missing = "";
            while (Time.realtimeSinceStartup - start < 30f)
            {
                if (LeftGame)
                {
                    FullCapacityWatch.RestoreEnded();
                    RestoreClock.Ended();
                    _holdingLoaded = false;
                    GaveUp("after the load", after);
                    yield break;
                }
                missing = "";
                int loading = 0;
                try
                {
                    foreach (string name in needed)
                        if (!UnityEngine.SceneManagement.SceneManager.GetSceneByName(name).isLoaded)
                            missing += (missing.Length == 0 ? "" : ", ") + name;
                    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                        if (!UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isLoaded) loading++;
                }
                catch (Exception) { }
                bool unwanted = StartUnwanted != null && StartUnwanted();
                bool minimum = Time.realtimeSinceStartup - start >= ReplayWorld.StartHold(unwanted, lab, _setupAsked);
                if (minimum && missing.Length == 0 && loading == 0) break;
                if (pin && Ctx.Player.Found) Ctx.Player.MoveTo(at, Ctx.Player.Transform.rotation);
                yield return null;
            }
            if (pin && Ctx.Player.Found) { Ctx.Player.MoveTo(at, Ctx.Player.Transform.rotation); Ctx.Bridge.EndFall(); }
            // A load rebuilds the player off any rope (RopeClimb); after
            // the pin, which undid a climb entered before it (bridge).
            string rope = f.Rope.Length > 0 ? RopeTools.Prepare(f.Rope, at) : "";
            HoldRopeHeight(f, "Savestate after the load");
            PutRideBack(f, f.Ride, "Savestate after the load");
            Ctx.Log.LogInfo("Savestate after the load: held the player at the captured spot for " +
                            (Time.realtimeSinceStartup - start).ToString("F1") + " s" +
                            (missing.Length > 0 ? " - gave up waiting for " + missing : " until the captured scenes were loaded") +
                            (rope.Length > 0 ? " | " + rope : "") + ".");
            // A state saved while a Quick load let the buildings' lists grow (T-2648).
            PointLists.Mend(true, "after the load");
            SearchPickups(true);
            RemoveTakenPickups(f, false);
            RemakeDropped(f);
            Ctx.Runner.StartCoroutine(RemoveLatePickups(f, OlderThanNewest()));
            // A load regrows every bush; the ones cut at capture go again.
            string again = f != null ? _nature.ApplyCuts(f.CutBushes) : "";
            if (again.Length > 0) Ctx.Log.LogInfo("Savestate after the load: " + again + ".");
            int droppedSticks = _nature.TakeDropped();
            if (f != null && f.Pickups != null && droppedSticks > 0)
                Ctx.Runner.StartCoroutine(StickPassLater(new HashSet<string>(f.Pickups), "after the load", OlderThanNewest()));
            // Trees half-chopped at capture are chopped again once their view is up.
            try
            {
                _nature.LookAtTrees();
                string chopped = _nature.ChopAgain(f != null ? f.Chopped : null);
                if (chopped.Length > 0) Ctx.Log.LogInfo("Savestate after the load: " + chopped + ".");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate after the load: chopping trees again failed: " + ex.Message); }
            // Zones that spawned during the load took their records in
            // GreebleKeeper's prefix; the live pass says how many.
            if (f.Greebles != null)
            {
                int late = GreebleKeeper.Late;
                string greebles;
                try { greebles = _greebles.Restore(f.Greebles, true); }
                catch (Exception ex) { greebles = "greebles: failed (" + ex.Message + ")"; }
                Ctx.Log.LogInfo("Savestate after the load: " + greebles + " (" + late + " set as they spawned in the load).");
            }
            // Spots broken at capture broke as their zones spawned in the
            // load; the live pass breaks any standing whole since.
            if (f.Broken != null)
            {
                int late = BreakableKeeper.Late;
                string stalagmites;
                try { stalagmites = _breakables.Restore(f.Broken, true); }
                catch (Exception ex) { stalagmites = "stalagmites: failed (" + ex.Message + ")"; }
                Ctx.Log.LogInfo("Savestate after the load: " + (stalagmites.Length > 0 ? stalagmites : "stalagmites: nothing to do") + " (" + late + " broken as they spawned in the load).");
            }
            // The save has none of the food on fires (FoodKeeper).
            FoodKeeper.NoPots();
            Ctx.Runner.StartCoroutine(Late(_food.Restore(f.Food, "after the load")));
            // A load builds the weather afresh (clear); the capture's back.
            string weatherNote = _weather.Restore(f.Weather);
            if (weatherNote.Length > 0) Ctx.Log.LogInfo("Savestate after the load: " + weatherNote + ".");
            Ctx.Runner.StartCoroutine(SyncSun("after the load"));
            FullCapacityWatch.RestoreEnded();
            RestoreClock.Ended();
            // A cutscene capture's hands are the fast-forward's business.
            string pullOut = f.CutsceneAt < 0f ? f.Blueprint : "";
            if (logs > 0 && f.CutsceneAt >= 0f)
                Ctx.Log.LogInfo("Savestate after the load: " + logs + " carried log(s) left out, the hands are the cutscene's.");
            // Once a replay's put-back has the hands, the logs are its watcher's, not this start's.
            int handsSeq = _handsSeq;
            Func<int> logsToLift = delegate { return handsSeq == _handsSeq ? logs : 0; };
            if (((f.Held != null && f.Held.Count > 0) || logs > 0) && f.CutsceneAt < 0f)
                Ctx.Runner.StartCoroutine(Late(_bridge.RefreshHeld(f.Held ?? new List<int>(), logsToLift, NameOfItem, OlderThanNewest(),
                    delegate(string note)
                    {
                        Ctx.Log.LogInfo("Savestate after the load: " + note + ".");
                        PullOutBlueprint(pullOut, "Savestate after the load", f.HeldBefore);
                    })));
            else PullOutBlueprint(pullOut, "Savestate after the load", f.HeldBefore);

            // The red elevator's ride under way at capture (ElevatorKeeper):
            // the load built the elevator fresh; set it up, place the
            // player (`after`), then start it.
            List<Component> rides = new List<Component>();
            if (RideCutsceneAt(f) >= 0f)
            {
                string note = _elevators.Restore(f.Elevators, RideCutsceneAt(f), true, rides);
                if (note.Length > 0) Ctx.Log.LogInfo("Savestate after the load: " + note + ".");
            }
            _holdingLoaded = false;   // the load is through: what `after` starts may restore again
            if (after != null) after(null);
            if (rides.Count > 0) Ctx.Runner.StartCoroutine(Late(ReplayRides(f, rides, "'" + f.Name + "'")));
            else if (DoorCutscene(f)) Ctx.Runner.StartCoroutine(Late(ReplayDoor(f, "'" + f.Name + "'")));
        }

        // A Full load is not over until HoldUntilLoaded is: another restart
        // meanwhile was pinned to this load's spot, then moved to its start.
        private bool _holdingLoaded;

        private IEnumerator Holding(IEnumerator hold)
        {
            try { while (hold.MoveNext()) yield return hold.Current; }
            finally { _holdingLoaded = false; }
        }

        /// The captured blueprint back in the hands (Game/BuildMode), with
        /// its own log line; nothing when none was out. A moment later, as
        /// the hands are: after a restart's teleport, which cuts actions.
        /// The restored inventory's saved hand slots, when they hold no item
        /// but the file says what was held: the "previously equipped" slots
        /// the book put away. "" when nothing was changed.
        private string UnstowSavedSlots(SavestateFile file)
        {
            if (file.Held == null || file.Held.Count == 0 || file.HeldBefore == null || file.HeldBefore.Count == 0) return "";
            try
            {
                object inv = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory");
                if (inv == null) return "";
                System.Reflection.FieldInfo f = inv.GetType().GetField("_equipmentSlotsIds",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                int[] slots = f != null ? f.GetValue(inv) as int[] : null;
                if (slots == null) return "";
                // The save has the hands (clothes in slots 2-4 do not count).
                for (int i = 0; i < slots.Length && i < 2; i++) if (slots[i] > 0) return "";

                // The book put the hand items in the bag, where they count
                // against the cap: the game's Equip(id, true) then refuses
                // and the hands end empty. So the game's re-equip is
                // skipped and ReEquip equips them from the bag (T-0487). IL:
                // with _equipmentSlotsIds null, PlayerInventory.OnDeserialized
                // skips its whole hide / lock / Equip block (brfalse), so it
                // touches neither the hands nor the previously-equipped memory.
                List<int> hands = ResetPlan.HandIds(file.HeldBefore);
                bool any = false;
                for (int i = 0; i < hands.Count; i++) if (file.Held.Contains(hands[i])) any = true;
                if (any)
                {
                    f.SetValue(inv, null);
                    return "the save had the hands stowed (book open at capture) - the game's re-equip skipped, the items are equipped from the bag";
                }

                return "";
            }
            catch (Exception ex) { return "giving the stowed hands back failed: " + ex.Message; }
        }

        private void PullOutBlueprint(string type, string prefix, List<string> heldBefore)
        {
            if (string.IsNullOrEmpty(type)) return;
            Ctx.Runner.StartCoroutine(Late(PullOutLater(type, prefix, heldBefore)));
        }

        /// The capture's zipline / sled / glider / cliff climb, put back
        /// (RideModes); its own log line when it is done.
        private void PutRideBack(SavestateFile f, string ride, string prefix)
        {
            if (string.IsNullOrEmpty(ride)) return;
            Ctx.Runner.StartCoroutine(Late(RideTools.PutBack(ride, new Vector3(f.X, f.Y, f.Z), delegate(string note)
            {
                if (note.Length > 0) Ctx.Log.LogInfo(prefix + ": " + note + ".");   // log: Savestate restore, Savestate after the load
            })));
        }

        /// The captured rope climb's height, set again once the grab is
        /// over (RopeTools.HoldHeight); its own log line.
        private void HoldRopeHeight(SavestateFile f, string prefix)
        {
            if (string.IsNullOrEmpty(f.Rope) || (f.X == 0f && f.Y == 0f && f.Z == 0f)) return;
            Ctx.Runner.StartCoroutine(Late(RopeTools.HoldHeight(f.Rope, new Vector3(f.X, f.Y, f.Z), delegate(string note)
            {
                if (note.Length > 0) Ctx.Log.LogInfo(prefix + ": " + note + ".");   // log: Savestate restore, Savestate after the load
            })));
        }

        private IEnumerator PullOutLater(string type, string prefix, List<string> heldBefore)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            string pulled = BuildMode.PullOut(type);
            // The load left the "previously equipped" memory empty: the game's
            // end of placement then brings nothing back (T-0487). Set again
            // once PlayerInventory.OnDeserialized (1.5 s after the load) has
            // run: its HideAllEquiped memorizes whatever is held (IL).
            string before = "";
            if (heldBefore != null && heldBefore.Count > 0)
            {
                int n = _bridge.SetPreviousHeld(heldBefore);
                before = ", held before it: " + n + " of " + heldBefore.Count + " slot(s) set back for its end";
            }
            Ctx.Log.LogInfo(prefix + ": " + pulled + before + ".");   // log: Savestate restore, Savestate after the load
            if (heldBefore != null && heldBefore.Count > 0)
            {
                yield return new WaitForSecondsRealtime(2f);
                _bridge.SetPreviousHeld(heldBefore);
            }
        }

        // A cave's pickups can switch on after the first pass (maks: cave 5's
        // coins came back while bones and booze were removed). They used to
        // be looked for with ten walks of the world, one a second: a ~30 ms
        // hitch each, after every restart of a spot captured in an earlier
        // session (T-1046). SearchAll already knows the ones switched off,
        // so only those are watched, and a pass runs once some came on.
        private IEnumerator RemoveLatePickups(SavestateFile f, Func<bool> stale)
        {
            if (f == null || f.Pickups == null || f.Pickups.Count == 0 || f.Areas.Length == 0) yield break;
            // Game time (T-1179): its waits and the pickups' switching on are game
            // time, so the window must not run out while time stands (the
            // first-move hold, the pause menu).
            float from = Time.time;
            float seen = -1f;
            while (Time.time - from < 10f)
            {
                yield return new WaitForSeconds(0.5f);
                if (stale()) yield break;
                int n = 0;
                try { n = _keeper.SeenLate(); }
                catch (Exception ex) { Ctx.Log.LogWarning("Savestate: watching for late pickups failed: " + ex.Message); yield break; }
                // One pass for all that come on together, 1 s after the
                // first at most: sticks and rocks keep coming on around a
                // runner who moves.
                if (n > 0 && seen < 0f) seen = Time.realtimeSinceStartup;
                if (seen < 0f || (n > 0 && Time.realtimeSinceStartup - seen < 0.9f)) continue;
                RemoveTakenPickups(f, true);
                seen = -1f;
            }
            if (seen >= 0f) RemoveTakenPickups(f, true);
        }

        // Reads the restore's search when there is one (PickupKeeper.Search).
        private void RemoveTakenPickups(SavestateFile f, bool late, string restorePrefix = null)
        {
            if (f == null || f.Pickups == null || f.Pickups.Count == 0 || f.Areas.Length == 0) return;
            try
            {
                HashSet<string> scenes = ScenesIn(f.Areas);
                if (scenes.Count == 0) return;
                Dictionary<int, int> counts = new Dictionary<int, int>();
                int[] skipped = new int[3];
                int n = _keeper.Shared(delegate
                {
                    return _keeper.RemoveTakenAfterLoad(new HashSet<string>(f.Pickups), scenes, counts, skipped, new Vector3(f.X, f.Y, f.Z));
                });
                string kept = skipped[0] + skipped[1] + skipped[2] == 0 ? "" :
                    " Not at capture but kept: " + skipped[0] + " with an identifier, " + skipped[1] +
                    " clone(s), " + skipped[2] + " in scenes not loaded at capture.";
                if (n == 0)
                {
                    if (!late && restorePrefix == null) Ctx.Log.LogInfo("Savestate after the load: pickups - none back that were taken before the capture." + kept);
                    return;
                }
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<int, int> kv in counts)
                    sb.Append(sb.Length == 0 ? "" : ", ").Append(NameOfItem(kv.Key)).Append(" x").Append(kv.Value);
                string head = restorePrefix != null ? restorePrefix + ": pickups - removed " : "Savestate after the load: pickups - removed ";
                Ctx.Log.LogInfo(head + n + (late ? " that appeared late" : "") +   // log: Savestate restore, Savestate after the load
                                " the scene load since the capture brought back (taken before the capture: " + sb + ")." + (late ? "" : kept));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate after the load: removing taken pickups failed: " + ex.Message); }
        }

        /// The loaded scenes in an area line ("... | scenes: a, b (loading), c | ...").
        private static HashSet<string> ScenesIn(string areas)
        {
            return CapturedAreas.Scenes(areas, false);
        }

        private void StartLoad(string what, string error, Action<string> after)
        {
            if (error != null)
            {
                CarriedLogs.Disarm();
                Ctx.Log.LogWarning("Savestate " + what + " failed: " + error);
                SetStatus(what + " failed: " + error);
                if (after != null) after(error);
                return;
            }

            _loadAfter = after;
            Ctx.Log.LogInfo("Savestate " + what + ": scene load started.");
            FullCapacityWatch.RestoreStarted();
            SetStatus(what + ": loading...");
            _timingLoad = true;
            _sawLoading = false;
            _loadStarted = Time.realtimeSinceStartup;
            _loadWhat = what;
        }

        // ------------------------------------------------------------------
        // Segment start states - called by the Practice module.

        /// A restore's work that goes on after Busy and needs game time to
        /// pass (the rope grab, a cutscene's fast-forward): who stops time
        /// (the first-move hold, T-1179) waits for it.
        public bool Settling { get { return _settling > 0; } }
        private int _settling;

        /// A Full load's hold counts too, except at the title screen: a runner
        /// who quit during it loads from there at once.
        public bool Busy { get { return _busy || _timingLoad || (_holdingLoaded && !PlayerRef.AtTitleScreen) || (_gameSave != null && _gameSave.Busy); } }

        /// Busy only reading the player (a capture, a game save), not moving him: noclip waits in place.
        public bool Capturing { get { return !_timingLoad && ((_busy && _capturing) || (!_busy && _gameSave != null && _gameSave.Busy)); } }

        private GameSave _gameSave;
        private readonly Dictionary<string, bool> _gameSaveKnown = new Dictionary<string, bool>();

        /// The spot's start state is the game's own save (a `resume` line),
        /// not a capture - what makes a spot with a Run category a run spot
        /// (Data/RunPreset.IsRunSpot). Cached by id + start-state hash
        /// (every start-state change renames the hash), so a per-frame
        /// caller reads the file once. A missing or unreadable file is not
        /// kept: a website spot's start can come after the spot, same hash.
        public bool HasGameSave(Segment s)
        {
            if (s == null || string.IsNullOrEmpty(s.Id)) return false;
            string path;
            string key;
            try
            {
                path = StartStatePath(s);
                // A spot with no `startstate` line (hand-written, the e2e
                // suite's) is keyed by the file's time instead: one stat.
                if (!string.IsNullOrEmpty(s.StartState)) key = s.Id + "|" + s.StartState;
                else if (File.Exists(path)) key = s.Id + "|@" + File.GetLastWriteTimeUtc(path).Ticks;
                else return false;
            }
            catch (Exception) { return false; }
            bool known;
            if (_gameSaveKnown.TryGetValue(key, out known)) return known;
            try
            {
                if (!File.Exists(path)) return false;
                using (StreamReader r = new StreamReader(path, Encoding.UTF8)) known = SavestateFile.HeaderIsPreset(r);
            }
            catch (Exception) { return false; }
            _gameSaveKnown[key] = known;
            return known;
        }

        /// The game's current slot ("Slot 3"), "" with none.
        public string GameSaveSlot { get { return _gameSave != null ? _gameSave.SlotName() : ""; } }

        /// The spot editor's "Save game here" (T-0469, author 2026-12-02):
        /// the game saves into its current slot its own way (Game/GameSave),
        /// then that slot's fresh __RESUME__, unchanged, becomes the spot's
        /// start state (StartStateFromSlot). Null = started (`done` gets
        /// null or why not), else why it cannot start.
        public string SaveGameAsStartState(Segment s, Action<string> done)
        {
            if (Busy) return "a savestate action is still running";
            if (Ctx.Run.Refuse("savestates", "start state from a game save")) return Ctx.Run.RefusedText("Saving the game for a spot");
            string held = SaveHold.Why();
            if (held != null) return held;
            return _gameSave.Start(delegate(string error)
            {
                if (error == null) error = CaveDoorWalk.On ? NoticeRules.InADoor : StartStateFromSlot(s);
                if (done != null) done(error);
            });
        }

        public string StartStatePath(Segment s)
        {
            if (s != null && ReferenceEquals(s, _lentTo)) return LentPath;
            return Path.Combine(Path.Combine(_dir, "segments"), SavestateFile.SafeFileName(s.Id) + SavestateFile.Extension);
        }

        /// The start state file's text, for a segment export; null when
        /// there is none.
        public string ReadStartStateText(Segment s)
        {
            if (!HasStartState(s)) return null;
            return File.ReadAllText(StartStatePath(s), Encoding.UTF8);
        }

        // The start of an online run whose spot, or that version of it, is not here (T-2663): one file of
        // its own, so the start kept here under the same id is never written over. `_lentTo` is the
        // website's copy of the spot, an object no list holds.
        private Segment _lentTo;
        private string _lentHash = "";
        private string LentPath { get { return Path.Combine(Path.Combine(_dir, "replay"), "start" + SavestateFile.Extension); } }

        /// The start `s` names is the one lent last: `s` has it from now on.
        public bool LentStartFits(Segment s)
        {
            if (s == null || s.StartState.Length == 0 || _lentHash != s.StartState || !File.Exists(LentPath)) return false;
            _lentTo = s;
            return true;
        }

        /// `text` (a .fosave from the website) as the start of `s` for a replay. Null, or why not.
        public string LendStart(Segment s, string text)
        {
            if (string.IsNullOrEmpty(text)) return "the website has none";
            if (!SegmentBundle.StateIsTheRoutes(s, text)) return "it is not the one the run was made from";
            _lentTo = null;
            _lentHash = "";
            try
            {
                string dir = Path.GetDirectoryName(LentPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                SafeFile.WriteAllText(LentPath, text, Encoding.UTF8);
            }
            catch (Exception ex) { return "not written: " + ex.Message; }
            _lentTo = s;
            _lentHash = s.StartState;
            return null;
        }

        /// Writes an imported start state as the segment's own. Returns
        /// null, or why it was refused (not a savestate this version reads).
        public string WriteStartStateText(Segment s, string text)
        {
            string error;
            if (SavestateFile.Parse(text, out error) == null) return error;
            string path = StartStatePath(s);
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            SafeFile.WriteAllText(path, text, Encoding.UTF8);
            return null;
        }

        public bool HasStartState(Segment s)
        {
            if (s == null || string.IsNullOrEmpty(s.Id)) return false;
            try { return File.Exists(StartStatePath(s)); }
            catch (Exception) { return false; }
        }

        /// One line for the segment editor; built on demand, not per frame.
        public string DescribeStartState(Segment s)
        {
            if (!HasStartState(s)) return "none - a restart keeps the game as it is";
            try
            {
                FileInfo fi = new FileInfo(StartStatePath(s));
                return "saved " + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm") + ", " +
                       SavestateBridge.Kb((int)Math.Min(fi.Length, int.MaxValue));
            }
            catch (Exception ex) { return "unreadable: " + ex.Message; }
        }

        /// On success the segment names the new state (`StartState`), which
        /// changes its route fingerprint; saving the segment is the caller's.
        public void CaptureStartState(Segment s, Action<string> done)
        {
            CaptureTo("start of " + s.Name + " (" + s.Id + ")", StartStatePath(s), delegate(string error)
            {
                if (error == null)
                {
                    s.StartState = _lastCaptureHash;
                    Ctx.Log.LogInfo("Savestate: start state of '" + s.Id + "' is now " + s.StartState +
                                    " - route " + s.RouteFingerprint() + ".");
                }
                done(error);
            });
        }

        /// A run preset as the spot's start state (T-0469): the current
        /// slot's own save, verbatim (the `resume` line), with its level
        /// data copied into `data` for the practice restore and older
        /// versions. Load the preset from the title screen first (that sets
        /// the slot). The spot then names the save's hash; saving the
        /// segment is the caller's. Null when written, else why not.
        public string StartStateFromSlot(Segment s)
        {
            if (Busy) return "a savestate action is still running";
            if (Ctx.Run.Refuse("savestates", "start state from the slot")) return Ctx.Run.RefusedText("Start state from the slot");
            if (PlayerRef.AtTitleScreen) return "load the save from the title screen first";
            string name, level, data, error;
            string save = _bridge.ReadSlotSave(out name, out level, out data, out error);
            if (save == null) return error;

            bool creative;
            SavestateFile f = new SavestateFile();
            f.Name = s.Name;
            f.Level = level;
            f.Difficulty = name;
            f.BaseDifficulty = RunPreset.LoadDifficulty(name, out creative);
            f.Created = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            f.PluginVersion = OverlayPlugin.PluginVersion;
            bool inEndgame, inCaves;
            if (_bridge.ReadAreaFlags(data, out inEndgame, out inCaves)) f.InCave = inCaves;
            f.StreamingUnloaded = _bridge.MemorySafeSaveMode;   // a slot save unloads streaming only in this mode
            if (Ctx.Player.Found)
            {
                Vector3 at = Ctx.Player.Transform.position;   // the save's place when nothing moved since its load
                f.X = at.x; f.Y = at.y; f.Z = at.z;
            }
            f.Resume = save;
            f.Data = data;
            try
            {
                string path = StartStatePath(s);
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                SafeFile.WriteAllText(path, f.Write(), new UTF8Encoding(false));
            }
            catch (Exception ex) { return "not written: " + ex.Message; }
            s.StartState = f.StateHash();
            Ctx.Log.LogInfo("Savestate: start state of '" + s.Id + "' is now the slot's own save (a run preset, " + name + ", " +
                            SavestateBridge.Kb(save.Length) + ") - " + s.StartState + ".");
            return null;
        }

        public string DeleteStartState(Segment s)
        {
            try
            {
                SafeFile.Delete(StartStatePath(s));
                s.StartState = "";
                Ctx.Log.LogInfo("Savestate: start state of '" + s.Id + "' deleted.");
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        // ------------------------------------------------------------------
        // Checkpoint states (Data/CheckpointStates): one Quick-load state
        // per checkpoint of a timed segment, captured as a practice run
        // fires it (Modules/PracticeRunModule.Checkpoints) - newest wins.

        private sealed class CaptureOptions
        {
            /// No memory clean-up frames (SavestateBridge.Capture light).
            public bool Light;
            /// The file's text built and written on a worker thread.
            public bool Background;
            /// Written after the savestate, by the same worker; built on the
            /// main thread from the capture's result.
            public string MetaPath;
            public Func<SavestateBridge.Result, string> Meta;
            /// The state in memory, no file (T-2511): the watcher's own game, for a replay's end.
            public Action<SavestateFile> Keep;
            /// For the one log line.
            public string What = "";
            /// The keepers' snapshots before the serialize, ms (same frame),
            /// and the ones of a ms or more ("pickups 12, panels 80").
            internal long PreMs;
            internal string PreParts = "";
            internal bool Queued;
            internal Action<string> After;
        }

        private sealed class PendingWrite
        {
            public string Path, MetaPath, MetaText, Error;
            public SavestateFile File;
            public CaptureOptions Opts;
            public long SerializeMs, FramesMs, WriteMs, PreMs;
            public int Chars;
            /// A lean capture's level bytes: the worker builds File.Data.
            public byte[] Bytes;
            public string Parts = "";
            public int Gcs;
            public bool Lean;
            public string PreParts = "";
        }

        // Paths a worker is writing (main thread only), and the finished
        // writes for DrainWrites (shared with the workers: locked).
        private readonly HashSet<string> _writing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<PendingWrite> _written = new List<PendingWrite>();

        private string SegmentsDir { get { return Path.Combine(_dir, "segments"); } }

        public string CheckpointStatePath(Segment s, int index)
        {
            return Path.Combine(SegmentsDir, CheckpointFiles.BaseName(SavestateFile.SafeFileName(s.Id), index) + SavestateFile.Extension);
        }

        private string CheckpointMetaPath(Segment s, int index)
        {
            return Path.Combine(SegmentsDir, CheckpointFiles.BaseName(SavestateFile.SafeFileName(s.Id), index) + CheckpointState.Extension);
        }

        /// The checkpoints (0-based) with a complete state on disk, not
        /// being written now. A folder listing: call on a change, not per
        /// frame.
        public List<int> CheckpointStatesOf(Segment s)
        {
            List<int> none = new List<int>();
            if (s == null || string.IsNullOrEmpty(s.Id)) return none;
            try
            {
                if (!Directory.Exists(SegmentsDir)) return none;
                string safe = SavestateFile.SafeFileName(s.Id);
                string[] paths = Directory.GetFiles(SegmentsDir, safe + ".cp*");
                List<string> names = new List<string>(paths.Length);
                for (int i = 0; i < paths.Length; i++)
                    if (!_writing.Contains(paths[i])) names.Add(Path.GetFileName(paths[i]));
                return CheckpointFiles.Complete(names, safe, SavestateFile.Extension);
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Checkpoint states of '" + s.Id + "': could not list them: " + ex.Message);
                return none;
            }
        }

        /// The checkpoint's meta, or null and why.
        public CheckpointState ReadCheckpointState(Segment s, int index, out string error)
        {
            try
            {
                string path = CheckpointMetaPath(s, index);
                if (_writing.Contains(CheckpointStatePath(s, index))) { error = "still being written"; return null; }
                if (!File.Exists(path)) { error = "no state captured"; return null; }
                CheckpointState st = CheckpointState.Parse(File.ReadAllText(path, Encoding.UTF8), out error);
                if (st != null && st.Index != index) { error = "the file is for checkpoint " + (st.Index + 1); return null; }
                return st;
            }
            catch (Exception ex) { error = ex.Message; return null; }
        }

        /// Captures checkpoint `index`'s state for `s` without disturbing the
        /// run more than it must: never in run mode, skipped with a menu
        /// open or another savestate action running, no memory clean-up,
        /// and the file written on a worker thread. `meta` builds the
        /// sidecar from the capture's result (main thread). `done` gets null
        /// once both files are on disk, or why not - on the main thread.
        public void CaptureCheckpointState(Segment s, int index, Func<SavestateBridge.Result, string> meta, Action<string> done)
        {
            // Run mode never captures (the caller checks too): quietly.
            if (Ctx.Run.Active) { done("run mode is on"); return; }
            if (Busy) { done("another savestate action is still running"); return; }
            string path = CheckpointStatePath(s, index);
            if (_writing.Contains(path)) { done("its last capture is still being written"); return; }

            CaptureOptions opts = new CaptureOptions();
            opts.Light = true;
            opts.Background = true;
            opts.MetaPath = CheckpointMetaPath(s, index);
            opts.Meta = meta;
            opts.What = "checkpoint " + (index + 1) + "/" + s.Checkpoints.Count + " of '" + s.Id + "'";
            CaptureTo("checkpoint " + (index + 1) + " of " + s.Name + " (" + s.Id + ")", path, opts, done);
        }

        public int DeleteCheckpointStates(Segment s)
        {
            int n = 0;
            if (s == null) return 0;
            try
            {
                if (!Directory.Exists(SegmentsDir)) return 0;
                string safe = SavestateFile.SafeFileName(s.Id);
                string[] paths = Directory.GetFiles(SegmentsDir, safe + ".cp*");
                for (int i = 0; i < paths.Length; i++)
                {
                    string name = Path.GetFileName(paths[i]);
                    if (_writing.Contains(paths[i])) continue;
                    if (CheckpointFiles.IndexOf(name, safe, SavestateFile.Extension) < 0 &&
                        CheckpointFiles.IndexOf(name, safe, CheckpointState.Extension) < 0) continue;
                    File.Delete(paths[i]);
                    n++;
                }
                Ctx.Log.LogInfo("Checkpoint states of '" + s.Id + "': " + n + " file(s) deleted.");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Checkpoint states of '" + s.Id + "': delete failed: " + ex.Message); }
            return n;
        }

        /// Restores checkpoint `index`'s state: a Quick load, or a Full load
        /// where a Quick load cannot (MustLoad). `done` as RestoreStartState.
        public void RestoreCheckpointState(Segment s, int index, Action<string> done)
        {
            if (Busy) { done("a savestate action is still running"); return; }
            if (RefusedInRun("restore", done)) return;
            string path = CheckpointStatePath(s, index);
            if (_writing.Contains(path)) { done("its capture is still being written"); return; }

            SavestateFile f;
            try
            {
                string error;
                f = ReadState(path, out error);
                if (f == null) { done("checkpoint state unreadable: " + error); return; }
            }
            catch (Exception ex) { done("checkpoint state unreadable: " + ex.Message); return; }

            string what = "checkpoint " + (index + 1) + " of '" + s.Name + "'";
            if (MustLoad(f, what))
            {
                Ctx.Practice.Mark("savestate restore (load)");
                RestoreBegins(false);   // as FullLoad: before the load spawns anything
                PickupKeeper.Armed = true;
                CloseMenuBeforeLoad();
                _greebles.Restore(f.Greebles, false);
                StreamedZones.BeforeLoad(f.CampZones);
                _breakables.Restore(f.Broken, false);
                StartLoad(what + " with load", _bridge.RestoreWithLoad(f.Data, f.Difficulty, f.BaseDifficulty), AfterLoad(f, done));
                return;
            }
            HashSet<string> present = f.Pickups != null ? new HashSet<string>(f.Pickups) : null;
            RestoreInPlace(f.Data, f.StreamingUnloaded, present, what, f.InCave ? 1 : 0, f, done);
        }

        // The worker: the old meta goes first, so a write cut short (the
        // game closed) leaves a state with no meta - never offered - rather
        // than a new meta beside an old state.
        private void QueueWrite(SavestateFile f, string path, CaptureOptions opts, SavestateBridge.Result r)
        {
            PendingWrite w = new PendingWrite();
            w.Path = path;
            w.MetaPath = opts.MetaPath;
            w.File = f;
            w.Opts = opts;
            w.SerializeMs = r.SerializeMs;
            w.FramesMs = r.TotalMs;
            w.Chars = SavestateBridge.DataChars(r);
            w.Bytes = r.Bytes;
            w.Lean = r.Bytes != null;
            w.Parts = r.SerializeParts;
            w.Gcs = r.SerializeGcs;
            w.PreMs = opts.PreMs;
            w.PreParts = opts.PreParts;
            try { w.MetaText = opts.Meta != null ? opts.Meta(r) : null; }
            catch (Exception ex) { w.Error = "could not build its meta: " + ex.Message; }
            opts.Queued = true;
            _writing.Add(path);

            if (w.Error != null) { lock (_written) _written.Add(w); return; }
            ThreadPool.QueueUserWorkItem(WriteOnWorker, w);
        }

        private void WriteOnWorker(object state)
        {
            PendingWrite w = (PendingWrite)state;
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                if (w.MetaPath != null && File.Exists(w.MetaPath)) File.Delete(w.MetaPath);
                if (w.Bytes != null) { w.File.Data = SavestateBridge.DataText(w.Bytes); w.Bytes = null; }
                string tmp = w.Path + ".tmp";
                File.WriteAllText(tmp, w.File.Write(), new UTF8Encoding(false));
                if (File.Exists(w.Path)) File.Delete(w.Path);
                File.Move(tmp, w.Path);
                if (w.MetaPath != null && w.MetaText != null) File.WriteAllText(w.MetaPath, w.MetaText, new UTF8Encoding(false));
            }
            catch (Exception ex) { w.Error = "could not write the file: " + ex.Message; }
            sw.Stop();
            w.WriteMs = sw.ElapsedMilliseconds;
            lock (_written) _written.Add(w);
        }

        // Main thread: one log line per capture with its cost, then the
        // caller's continuation.
        private void DrainWrites()
        {
            if (_writing.Count == 0) return;
            PendingWrite[] done;
            lock (_written)
            {
                if (_written.Count == 0) return;
                done = _written.ToArray();
                _written.Clear();
            }
            for (int i = 0; i < done.Length; i++)
            {
                PendingWrite w = done[i];
                _writing.Remove(w.Path);
                if (w.Error == null)
                    Ctx.Log.LogInfo("Checkpoint state " + w.Opts.What + " captured: " + (w.PreMs + w.FramesMs) + " ms of frame work on the main thread (" +
                                    "snapshots " + w.PreMs + " ms" + (w.PreParts.Length > 0 ? " (" + w.PreParts + ")" : "") + ", serialize " + w.SerializeMs + " ms" +
                                    (w.Parts.Length > 0 ? " - " + w.Parts : "") + (w.Gcs > 0 ? ", GC x" + w.Gcs : "") +
                                    (w.Lean ? ", no memory clean-up, no asset sweep" : ", no memory clean-up") + "), " +
                                    SavestateBridge.Kb(w.Chars) + " written in " +
                                    w.WriteMs + " ms on a worker thread -> " + Path.GetFileName(w.Path) + ".");
                else
                    Ctx.Log.LogWarning("Checkpoint state " + w.Opts.What + " not saved: " + w.Error + ".");
                Action<string> after = w.Opts.After;
                w.Opts.After = null;
                if (after == null) continue;
                try { after(w.Error); }
                catch (Exception ex) { Ctx.Log.LogWarning("Checkpoint state: continuation failed: " + ex.Message); }
            }
        }

        /// Restores the segment's start state the segment's way; `done` gets
        /// null once the game is back in play (after the load, for a load),
        /// or the reason it could not. Practice only: a run spot's Restart
        /// starts through the game's own load instead (Core/IRunStart,
        /// T-0469).
        public void RestoreStartState(Segment s, Action<string> done)
        {
            if (Busy) { done("a savestate action is still running"); return; }
            if (RefusedInRun("restore", done)) return;

            RestoreGarbage.Begin();
            SavestateFile f;
            try
            {
                string error;
                f = ReadState(StartStatePath(s), out error);
                if (f == null) { done("start state unreadable: " + error); return; }
            }
            catch (Exception ex) { done("start state unreadable: " + ex.Message); return; }
            RestoreGarbage.Mark("file read");

            // A shared segment names the state it was timed from; a file
            // that is not that state still restores, but its times will not
            // compare fairly - say so.
            if (s.StartState.Length > 0 && !f.StateMatches(s.StartState))
                Ctx.Log.LogWarning("Savestate: the start state file of '" + s.Id + "' is not the one the segment expects (" +
                                   s.StartState + ") - recapture it to make it so.");
            RestoreGarbage.Mark("start state hash");

            _startFile = f;
            _startFileFor = ReferenceEquals(s, _lentTo) ? "" : s.Id;   // a lent start is not that spot's own
            string what = "start state of '" + s.Name + "'";
            if (s.StartRestoreWithLoad || MustLoad(f, what))
            {
                Ctx.Practice.Mark("savestate restore (load)");
                RestoreBegins(false);   // as FullLoad: before the load spawns anything
                PickupKeeper.Armed = true;
                CloseMenuBeforeLoad();
                _greebles.Restore(f.Greebles, false);
                StreamedZones.BeforeLoad(f.CampZones);
                _breakables.Restore(f.Broken, false);
                string err = _bridge.RestoreWithLoad(f.Data, f.Difficulty, f.BaseDifficulty);
                StartLoad(what + " with load", err, AfterLoad(f, done));
            }
            else
            {
                HashSet<string> present = f.Pickups != null ? new HashSet<string>(f.Pickups) : null;
                RestoreInPlace(f.Data, f.StreamingUnloaded, present, what, f.InCave ? 1 : 0, f, done);
            }
        }

        /// Keep loaded (T-0212): right after the segment's start state was
        /// restored - the player's state as the restore left it. "" or why not.
        public string TakePlayer() { return _player.Take(); }

        /// A Keep loaded restart without the restore (T-0212; author,
        /// 2026-10-10: "Player + endgame movers"): the endgame elevators,
        /// sliding doors and active area from the start state file, the
        /// player's state as the last restore left it, the held items and
        /// stored logs from the file. The caller teleports after. Returns
        /// null and the note, or why it cannot (then the caller restores).
        public string RestartKept(Segment s, out string note)
        {
            note = "";
            if (_busy) return "a savestate action is still running";
            if (RefusedInRun("restore", null)) return "run mode";
            SavestateFile f = _startFileFor == s.Id ? _startFile : null;
            if (f == null) return "its start state file is not read yet";
            // A capture inside a cutscene (a red elevator ride, a keycard
            // door) is replayed by the restore; a teleport cannot.
            if (f.CutsceneAt >= 0f) return "its start state was captured in a cutscene";
            if (!_player.Has) return "the player's state was not taken";
            // The door has already told the game another cave, which the start state's file puts right.
            if (CaveDoorWalk.On) return "a cave door was walking the player through";

            // A replay ends before this touches the world, as for a restore: it puts back the lifts it moved (T-1368).
            ReplayEnemies.StateRestored();
            _handsSeq++;
            Ctx.Practice.Mark("keep loaded restart");
            string fall = Ctx.Bridge.EndFall();
            string stagger = StaggerReset.End(Ctx.Bridge.Fpc);
            if (stagger.Length > 0) fall += (fall.Length > 0 ? ", " : "") + stagger;
            string blood = DeathTools.BloodAsLoad();
            if (blood.Length > 0) fall += (fall.Length > 0 ? ", " : "") + blood;
            string menu = BookClose.IfOpen();
            if (menu.Length > 0) fall += (fall.Length > 0 ? ", " : "") + menu;
            string typed = GameConsole.LeftByCommands();
            if (typed.Length > 0) fall += (fall.Length > 0 ? ", " : "") + typed;
            string seat = RideTools.LeaveSeat();
            if (seat.Length > 0) fall += (fall.Length > 0 ? ", " : "") + seat;
            string anim = AnimReset.Cancel();
            if (anim.Length > 0) fall += (fall.Length > 0 ? ", " : "") + anim;
            string ride = RideTools.Leave(true);
            if (ride.Length > 0) fall += (fall.Length > 0 ? ", " : "") + ride;
            // As a Quick load: a start saved with empty hands has them empty again.
            string hands = f.Held != null ? _bridge.EmptyChangedHands(f.Held) : "";
            if (hands.Length > 0) fall += (fall.Length > 0 ? ", " : "") + hands;

            string elevators = _elevators.Restore(f.Elevators, -1f, false, new List<Component>());
            string doors = _slidingDoors.Restore(f.SlidingDoors);
            string area = _area.Restore(f.ActiveArea);
            string player = _player.Restore();
            LogStore.Apply(f.Logs, "Restart '" + s.Id + "' (kept)");
            if (f.Held != null && f.Held.Count > 0)
                Ctx.Runner.StartCoroutine(Late(_bridge.ReEquip(f.Held, NameOfItem, OlderThanNewest(), delegate(string held)
                {
                    Ctx.Log.LogInfo("Restart '" + s.Id + "' (kept): " + held + ".");
                })));

            note = player +
                   (elevators.Length > 0 ? " | " + elevators : "") +
                   (doors.Length > 0 ? " | " + doors : "") +
                   (area.Length > 0 ? " | " + area : "") +
                   (fall.Length > 0 ? " | " + fall : "");
            return null;
        }

        // A Quick load needs a game to restore into, and the game's mode:
        // Creative and the difficulty are set up as the game loads and are
        // not in the save. So from the title screen, or into another mode
        // (Creative <-> survival, author 2026-10-02) or difficulty (Normal /
        // Hard / Peaceful ...: a Quick load kept the live game's enemies and
        // settings - bridge, 2026-10-04), the restore is a Full load,
        // whatever the setting - the load switches them.
        private bool MustLoad(SavestateFile f, string what)
        {
            string why = null;
            if (PlayerRef.AtTitleScreen) why = "from the title screen";
            else if (_bridge.Resolve())
                why = f.ModeMismatch(_bridge.CurrentDifficulty, _bridge.CurrentBaseDifficulty);
            if (why == null) return false;
            Ctx.Log.LogInfo("Savestate: " + what + " restores with a Full load - " + why + ".");
            return true;
        }

        // ------------------------------------------------------------------
        // The last state file read, kept parsed (T-0202): a restart loop on
        // one spot read and parsed the same ~0.3 MB file every time - ~3.6 MB
        // of garbage a restore (the text, the line split, the data line's
        // copies). Kept by path, size and write time, so a capture over it
        // (or any write) reads the new file; each caller gets its own Copy()
        // (no list shared between restores). Data/KeptRead decides; behind
        // the `[Performance]` switch RestoreKeepLastRead (PerfPatches 17).
        private readonly KeptRead _kept = new KeptRead();
        private SavestateFile _keptFile;

        private SavestateFile ReadState(string path, out string error)
        {
            error = null;
            FileInfo fi = new FileInfo(path);
            long length = fi.Length;   // throws for a missing file, as ReadAllText did
            long ticks = fi.LastWriteTimeUtc.Ticks;
            bool keep = PerfPatches.RestoreKeepLastRead;
            if (keep && _keptFile != null && _kept.Matches(path, length, ticks))
                return _keptFile.Copy();

            _keptFile = null;
            _kept.Forget();
            SavestateFile f = SavestateFile.Parse(File.ReadAllText(path, Encoding.UTF8), out error);
            if (f == null || !keep) return f;
            _kept.Remember(path, length, ticks);
            _keptFile = f;
            return f.Copy();
        }

        private SavestateFile LoadFile(string path)
        {
            try
            {
                string error;
                SavestateFile f = ReadState(path, out error);
                if (f == null)
                {
                    SetStatus(Path.GetFileName(path) + ": " + error);
                    Ctx.Log.LogWarning("Savestate " + Path.GetFileName(path) + ": " + error);
                }
                return f;
            }
            catch (Exception ex)
            {
                SetStatus("could not read " + Path.GetFileName(path) + ": " + ex.Message);
                return null;
            }
        }

        /// A write cut short by the game closing (Data/SafeFile): the newest
        /// whole copy of each savestate goes back in its place.
        private void RecoverWrites(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                string[] left = Directory.GetFiles(dir, "*" + SavestateFile.Extension + ".*");
                for (int i = 0; i < left.Length; i++)
                {
                    string path = SafeFile.TargetOf(left[i], SavestateFile.Extension);
                    if (path == null) continue;
                    string done = SafeFile.Recover(path);
                    if (done.Length > 0) Ctx.Log.LogInfo("Savestate: " + Path.GetFileName(path) + " - " + done + ".");
                }
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Savestate: could not tidy '" + dir + "': " + ex.Message); }
        }

        private void RefreshFiles()
        {
            _files.Clear();
            _fileLabels.Clear();

            try
            {
                if (Directory.Exists(_dir))
                {
                    string[] found = Directory.GetFiles(_dir, "*" + SavestateFile.Extension);
                    Array.Sort(found, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < found.Length; i++)
                    {
                        FileInfo fi = new FileInfo(found[i]);
                        _files.Add(found[i]);
                        _fileLabels.Add(Path.GetFileNameWithoutExtension(found[i]) + "   (" +
                            SavestateBridge.Kb((int)Math.Min(fi.Length, int.MaxValue)) + ", " +
                            fi.LastWriteTime.ToString("MM-dd HH:mm") + ")");
                    }
                }
            }
            catch (Exception ex) { SetStatus("could not list savestates: " + ex.Message); }
        }

        private string UniquePath(string baseName)
        {
            string path = Path.Combine(_dir, baseName + SavestateFile.Extension);
            for (int n = 2; File.Exists(path); n++)
                path = Path.Combine(_dir, baseName + "-" + n + SavestateFile.Extension);
            return path;
        }

        private void SetStatus(string s)
        {
            _status = s;
        }


        // ------------------------------------------------------------------
        // Settings > GAME, WORLD (T-0781, mock T-0712-practice-settings GAME): what the
        // setting does - killed enemies come back after an in-place restore, or stay dead.
        private int EnemiesPicked() { return _respawnEnemies.Value ? 0 : 1; }

        private void SetEnemies(int a)
        {
            _respawnEnemies.Value = a == 0;
            Ctx.Log.LogInfo("Settings: killed enemies after a restore " + (a == 0 ? "respawn" : "stay dead") + " (GAME).");
        }

#if DEV
        // Drawn by the Developer tab (T-0226): the memory census.
        public float DrawCensus(float x, float y, float w)
        {
            bool census = UiKit.Toggle(new Rect(x, y, w, 22), _censusOnLoad.Value,
                                     " Memory census after every load (log; a short hitch after the load)");
            if (census != _censusOnLoad.Value) _censusOnLoad.Value = census;
            y += 26f;
            // Run from Tick, never inside OnGUI.
            if (WinPx.Button(new Rect(x, y, 200, 22), "Memory census now"))
            {
                _censusLabel = "a click (" + _loads.Loads + " loads so far)";
                _censusDue = Time.unscaledTime;
                _censusText.text = "running...";
            }
            y += 26f;
            y += UiText.Draw(x, y, w, _censusText);
            return y;
        }
#endif
    }
}
