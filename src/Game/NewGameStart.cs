using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A run spot's start as the game's own new game (T-0595; author
    // 2026-12-09, T-0547 option A; game-notes *A new game: the plane crash
    // site, the opening skip and the start values*). Routed here by
    // Game/RunStartLoad for a new-game preset (Data/RunPreset.IsNewGame).
    //
    // WHAT, in order:
    // 1. In game: the pause menu's own exit (MenuMain.OnExitMenu) to the
    //    title; at the title: nothing. Cheat statics off (RunReset.
    //    ModeCheats), game type Standard.
    // 2. The title's own New Game at difficulty D (TitleScreen.
    //    OnSinglePlayer + OnNewGame(D)) - the menu's load from here on.
    // 3. The spawn: a prefix on planeCrashHeight.setPlanePosition sets the
    //    game's own override (overrideCrashSite / setCrashSite) to the
    //    index of marker S in the live PlaneCrashLocations.markers -
    //    resolved by NAME (Data/PlaneSites), so a game update cannot move
    //    it. With the override the method skips its one Random.Range(0,
    //    markers.Length) draw; the postfix makes that draw, so the global
    //    Random stream is exactly vanilla's afterwards, and puts the two
    //    fields back.
    // 4. The skip: from the plane's first frame (Clock.planecrash) the
    //    game's own skip reads a Skip button-down (a postfix on
    //    TheForest.Utils.Input.GetButtonDown, only "Skip", only until the
    //    cutscene took it) - as a runner pressing Skip at once.
    // 5. The way in runs at Time.timeScale FlightRate (1) until the plane
    //    is down (Clock.planecrash false), and FlightExtra game seconds
    //    after (0.5; T-0838, site 5's far greeble zones): the greeble zones the camera
    //    passes spawn from a thread that samples in real time (T-0831, IL;
    //    the trees after a save load are the suspect, T-0832). Then the crash and wake-up run at FastForward (game
    //    time: every timer the game runs keeps its place relative to
    //    control) until control: FpCharacter enabled with the inventory in
    //    World view - the end of TriggerCutScene.startPlayerInPlane.
    //    Time.maximumDeltaTime goes down with it (T-0623): Unity caps a
    //    frame's real length there and scales it after, so at x10 (the rate
    //    before T-0790; x3 since) one long
    //    frame (the crash's and the wake-up's are 0.7-1.0 s) was up to
    //    3.33 s of game time and every pending wait overshot by it - the
    //    game clock at control stood 7.5-11 s ahead of a vanilla start's.
    //    With the cap at ForwardStep / FastForward a frame moves the game
    //    at most ForwardStep (game-notes *The clock at control*); since
    //    T-0790 round 4 ForwardStep is the game's own cap up to 0.3333, so
    //    in a fresh process a long frame moves the game as far as in vanilla
    //    (after a save load less: see ForwardStep).
    // 6. Hidden and silent: a cover (DrawStartCover, the plugin's OnGUI)
    //    from the click to control - over the hop to the title, the title's
    //    own loading screen and the plane - drawn as the game's loading
    //    screen from its own logo texture and font (T-0949, Game/LoadingLook,
    //    Data/LoadingLayout; black if the logo is not found),
    //    FMOD's master channel group muted from the click to control;
    //    sounds started during the fast-forward go where a 1x run has them
    //    at control (Game/CutsceneAudio). Mouse look is held at 0 while
    //    the cover is up (a postfix on TheForest.Utils.Input.GetAxis, only
    //    "Mouse X" / "Mouse Y", Data/CoverInput; T-0947): the camera's
    //    source, so a mouse moved under the cover no longer turns the
    //    view the runner gets at control. Esc's button-down reads false
    //    under the cover too (the same GetButtonDown postfix, T-0949): it
    //    opened the pause menu behind the loading screen and hung the start.
    // 7. At control: timeScale 1, sound back, the cover off, the game's
    //    slot set to none (as a run preset's load does, TitleLoad.Clear: a
    //    New Game keeps the slot the menu last used, and a later save must
    //    ask before it writes any slot), the plane axe given (GiveAxe: what
    //    a category save's load gives, T-1061), one log line, done(null). The run
    //    clock is the spot's own (its start trigger: the first input -
    //    looking around is free).
    //
    // Never touches the game's loading screen object: lb_BirdController and
    // three other readers wait while it is active (IL) - holding it would
    // change the game.
    // ------------------------------------------------------------------
    public sealed class NewGameStart
    {
        /// Time scale of the crash and wake-up (bridge-tunable). 3, not 10
        /// (T-0790, tester 2026-12-17, site 4): at x10 a start had 113 spawned
        /// trees at control against vanilla's 127, CullingGridRenderer 398 / 433,
        /// and the player 0.8 cm off vanilla's place (3.5 cm at site 6) with a
        /// different prevVelocity; x1 matched vanilla on all of those (sites
        /// 4 and 6), x3 on trees, renderers and place (one start, site 4;
        /// the sampler rerun owes the rest), x6 part way (122 trees). Site 8
        /// stayed at 113 / 178 at x3 and at x1.1, x2 and any capture rate,
        /// while plain x1 matched (PR 60 rounds 2-3): see ForwardStep.
        /// Cost: control ~3 s later (9.5 s from the title instead of 6.5).
        public static float FastForward = 3f;

        /// The most game time one frame of the fast-forward may advance,
        /// seconds (bridge-tunable): Time.maximumDeltaTime is this /
        /// FastForward while it runs. The cap before it is read, not assumed
        /// (0.3333 until the first save load, 9 after one; gotcha 131).
        /// 0 (since T-0790 round 4) = that cap, at most Unity's default
        /// 0.3333 (DefaultStep): in a fresh process a long frame moves the
        /// game as far as in vanilla (Unity: deltaTime = min(real,
        /// maximumDeltaTime) x timeScale, so min(real x k, 0.3333) here
        /// against vanilla's min(real, 0.3333)). After a save load the game's
        /// cap is 9 and vanilla's long frame moves the game its full real
        /// length (0.7-1.0 s); no cap at x3 gives that for every frame
        /// length, so the step stays 0.3333 there (the nearer miss: the
        /// game's 9 / 3 would move it 2.1-3.0 s). WHY (suspected, the tester's round 4
        /// decides): at site 8 every forward that shortened the opening's
        /// long frames in game time - x1.1 and up (a 0.1667 step) and any
        /// capture rate (1/N a frame) - left 113 trees against 178, while
        /// x1, which caps nothing, matched; game time against the scene
        /// loads that those frames are made of decides what is in at control.
        /// Before: 0.1667, the smallest Unity takes at x10: it keeps
        /// maximumDeltaTime at or above Time.fixedDeltaTime (1/60 here), so
        /// a smaller step changed nothing there (bridge 2026-12-12, T-0623: 26
        /// starts at 0.1667 reached control 0.1-0.5 s of game time after a
        /// 1x start with the time of day 0.03-0.04 degrees on, 10 starts at
        /// 0.3333 0.2-0.6 s and 0.05-0.09 degrees, for 0.1-0.3 s less real
        /// time).
        public static float ForwardStep = 0f;
        public const float DefaultStep = 1f / 3f;

        /// Time scale from the skip until the plane is down (Clock.planecrash
        /// false, disablePlaneCrash, ~4 s of game time), bridge-tunable; 0 =
        /// FastForward all the way (mechanism 4). 1 since T-0831 / T-0832
        /// (mechanism 5). WHY: the camera crosses the forest on the way in, and
        /// what spawns along that pass is decided by a background thread
        /// (GreebleZone.ThreadedRefresh, IL: nextVisible from the camera's
        /// place, then Spawn on the main thread; the zone keeps its instances
        /// after it despawns) that samples in real time - at x3 it samples a
        /// pass three times as long per look. Tester, PR 60 round 5: at site 5
        /// x1 gave vanilla's 1198 greeble slots and x3 498 (21 fern / bush /
        /// cliff zones 265-492 m along the way in never spawned); after a save
        /// load x3 gave 176 trees at site 8 against vanilla's 179-185. Cost:
        /// ~2.7 s more to control.
        public static float FlightRate = 1f;

        /// Game seconds FlightRate keeps running after the plane is down,
        /// bridge-tunable (T-0838, mechanism 6): at site 5 the x1 flight did
        /// not bring back the 21 far greeble zones (498 slots against 1198,
        /// PR 64 round 6) while x1 to control did. The tester's bisect (round
        /// 8, n 1 each): 0 and 0.1 s gave 498, 0.25 s 1192, 0.5 s and more
        /// 1198 (vanilla 1198-1242), trees unchanged; 0.5 s costs ~0.35 s to
        /// control. 0 = mechanism 5.
        public static float FlightExtra = 0.5f;

        /// Seconds the title screen is left to settle after the hop from in game.
        public static float TitleSettle = 0.5f;

        private const float Timeout = 120f;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private enum Phase { Idle, ToTitle, Title, Loading, Plane, Forward }

        private readonly ManualLogSource _log;
        private readonly string _harmonyId;
        private Harmony _harmony;
        private string _bindError;

        // Game members (IL, bridge 2026-12-09).
        private Type _titleType, _menuMainType, _difficultyType, _gameTypes, _cutsceneType;
        private MethodInfo _onCoOp, _onMpHost;   // co-op's two buttons
        private MethodInfo _onSinglePlayer, _onNewGame, _onExitMenu, _setGameType, _setSlot;
        private PropertyInfo _slotProp;
        private FieldInfo _overrideSite, _setSite, _fpCharacter, _inventory, _atmInstance, _timeOfDay;
        private PropertyInfo _markers, _crashSite, _currentView, _skipOpening;
        private FieldInfo _defaultWeapon;        // PlayerInventory._defaultWeaponItemId (80 = the plane axe)
        private MethodInfo _addItem, _owns;      // PlayerInventory.AddItem(int, int, bool, bool, <properties>), Owns(int, bool)
        private Func<bool> _planecrash;
        private PropertyInfo _fmodInstance;
        private FieldInfo _fmodLowLevel;

        // The start under way.
        private Phase _phase;
        private Action<string> _done;
        private RunPreset _preset;
        private float _since, _phaseSince, _skipAt;
        private int _skipFrames;
        private bool _fromGame, _covering;
        private string _pickNote = "", _pickError;
        private UnityEngine.Object _cutscene;
        private object _masterGroup, _masterSystem;
        private bool _muted;
        /// A new game's start holds the game's sound muted, and gives it back itself.
        public static bool HoldsSound { get; private set; }
        private int _mutedFrames;   // frames of this start with the master group muted (the log's proof)
        private float _keptMaxDelta = -1f;   // Time.maximumDeltaTime before the fast-forward; < 0 = not changed
        private float _forwardCap;           // what the fast-forward holds it at (as Unity read it back)
        private int _forwardFrames;
        private bool _inFlight;              // FlightRate runs: from the skip until Clock.planecrash goes false
        private float _flightReal = -1f;     // real seconds from the skip to the plane down; < 0 = not seen
        private float _downAt = -1f;         // Time.timeSinceLevelLoad at the plane down; < 0 = not yet
        private float _extraRan = -1f;       // game seconds FlightRate ran past the plane down; < 0 = still running
        private string _slotNote = "";

        // Read by the patches (static: Harmony calls static methods).
        private static NewGameStart _armed;
        private static bool _injectSkip;

        public NewGameStart(ManualLogSource log, string harmonyId)
        {
            _log = log;
            _harmonyId = harmonyId;
        }

        public bool Busy { get { return _phase != Phase.Idle; } }

        /// Null when started (done is called later), else why not.
        public string Start(RunPreset p, Action<string> done)
        {
            if (Busy) return "a run start is already loading";
            if (p == null || !p.IsNewGame) return "this spot has no new game start";
            if (PlaneSites.Find(p.NewGameSpawn) == null) return "unknown plane spawn " + p.NewGameSpawn;
            // The runner gets what to do; the log keeps the members or the exception (T-0543).
            string bind = Bind();
            if (bind != null) { _log.LogWarning("Run start error: " + bind); return NotSetUp; }
            string patch = Install();
            if (patch != null) { _log.LogWarning("Run start error: " + patch); return NotSetUp; }
            object difficulty;
            bool creative;
            string load = RunPreset.LoadDifficulty(p.NewGameDifficulty, out creative);   // Creative = Peaceful + the game type (T-0695)
            try { difficulty = Enum.Parse(_difficultyType, load); if (creative) Enum.Parse(_gameTypes, "Creative"); }
            catch (Exception) { return "unknown difficulty " + p.NewGameDifficulty; }
            if (difficulty == null) return "unknown difficulty " + p.NewGameDifficulty;

            string cheats = RunReset.ModeCheats();
            _preset = p;
            _done = done;
            _since = Time.realtimeSinceStartup;
            _loadSince = -1f;
            _restSince = -1f;
            _pickNote = "";
            _pickError = null;
            _mutedFrames = 0;
            _cutscene = null;
            _skipFrames = 0;
            _fromGame = !PlayerRef.AtTitleScreen;
            _armed = this;
            Mute(true);
            if (_fromGame)
            {
                string exit = ExitToTitle();
                if (exit != null) { Disarm(); return exit; }
                Enter(Phase.ToTitle);
            }
            else
            {
                string error = NewGameAtTitle();
                if (error != null) { Disarm(); return error; }
            }
            _covering = true;
            _log.LogInfo("New game start: '" + p.Name + "' (" + p.Describe() + ") - " +
                         (_fromGame ? "to the title through the pause menu's exit, then " : "") + "the title's New Game at " +
                         p.NewGameDifficulty + ", fast-forward x" + FastForward.ToString("0.#") +
                         (cheats.Length > 0 ? "; cheats off first: " + cheats : "") + ".");
            return null;
        }

        private void Enter(Phase p)
        {
            float now = Time.realtimeSinceStartup;
            // The cover's sweep (T-0949): each stage's length, for the next start's bar.
            if (p == Phase.Loading) { _loadSince = now; if (_fromGame) _lastHop = LoadingSweep.Learn(_lastHop, now - _since, LoadingSweep.DefaultHop); }
            if (p == Phase.Plane) { _restSince = now; if (_loadSince > 0f) _lastLoad = LoadingSweep.Learn(_lastLoad, now - _loadSince, LoadingSweep.DefaultLoad); }
            _phase = p;
            _phaseSince = now;
        }

        // The cover's sweep (T-0949, Data/LoadingSweep): stage starts of this
        // start, and the last measured length of each stage (this session).
        private float _loadSince = -1f, _restSince = -1f;
        private static float _lastHop = -1f, _lastLoad = -1f, _lastRest = -1f;

        /// Where the cover's logo bar should be now (0..1): the game's own
        /// LoadingProgress.Progress (Game/LoadingLook, read only while the game
        /// loads) during the load; the hop and the rest go by real time against
        /// their last measured length.
        public float SweepTarget()
        {
            float now = Time.realtimeSinceStartup;
            float hop = _fromGame ? (_lastHop > 0f ? _lastHop : LoadingSweep.DefaultHop) : 0f;
            float load = _lastLoad > 0f ? _lastLoad : LoadingSweep.DefaultLoad;
            float rest = _lastRest > 0f ? _lastRest : LoadingSweep.DefaultRest;
            switch (_phase)
            {
                case Phase.ToTitle:
                case Phase.Title:
                    return LoadingSweep.Target(LoadingSweep.Hop, LoadingSweep.TimeFraction(now - _since, hop), hop, load, rest);
                case Phase.Loading:
                    return LoadingSweep.Target(LoadingSweep.Load, LoadingLook.GameProgress(), hop, load, rest);
                case Phase.Plane:
                case Phase.Forward:
                    return LoadingSweep.Target(LoadingSweep.Rest, LoadingSweep.TimeFraction(now - _restSince, rest), hop, load, rest);
                default:
                    return 0f;
            }
        }

        private string NewGameAtTitle()
        {
            UnityEngine.Object title = TitleLoad.FindTitle(_titleType);
            if (title == null) return "the title screen was not found";
            try
            {
                // The menu's Creative button is SetGameType(Creative) + OnNewGame(Peaceful) (IL, T-0695);
                // the cheats the mode owns come from GameMode_Creative at Activation: nothing clears them after.
                // No AccountInfo.StoryCompleted check: the menu hides Creative until the story is done, the tool
                // does not (author, 2026-12-13, T-0708; decisions.md *Play starts Creative ...*).
                bool creative;
                string load = RunPreset.LoadDifficulty(_preset.NewGameDifficulty, out creative);
                _setGameType.Invoke(null, new[] { Enum.Parse(_gameTypes, creative ? "Creative" : "Standard") });
                TitleLoad.NotePress();
                _onSinglePlayer.Invoke(title, null);
                _onNewGame.Invoke(title, new[] { Enum.Parse(_difficultyType, load) });
            }
            catch (Exception ex)
            {
                _log.LogWarning("Run start error: the title screen refused " + (ex.InnerException ?? ex));   // T-0543
                return "the game could not start this run, try again or tell the author";
            }
            Enter(Phase.Loading);
            return null;
        }

        // ------------------------------------------------------------------
        // What a co-op start shares with this one (Game/CoopRunStart): the
        // title's buttons, the site pick, the control moment and the axe.
        // ArmPick arms the pick alone: no cover, no skip, no held input.

        /// Null when ready. `p` null (a teammate): members only, no site pinned.
        internal string ArmPick(RunPreset p)
        {
            if (Busy) return "a run start is already loading";
            string error = Bind();
            if (error == null && (_onCoOp == null || _onMpHost == null)) error = "TitleScreen.OnCoOp / OnMpHost not found";
            if (error == null && p != null) error = Install();
            if (error == null) HideAxeLine();
            if (error != null) { _log.LogWarning("Run start error: " + error); return NotSetUp; }
            if (p == null) return null;
            if (PlaneSites.Find(p.NewGameSpawn) == null) return "unknown plane spawn " + p.NewGameSpawn;
            _preset = p;
            _pickNote = "(the site pick was not seen)";
            _pickError = null;
            _armed = this;
            return null;
        }

        internal void DisarmPick() { if (!Busy) _armed = null; }
        internal string PickNote { get { return _pickNote; } }
        internal string PickError { get { return _pickError; } }
        internal bool InPlane { get { return Planecrash(); } }
        internal bool HasControl { get { return AtControl(); } }
        internal bool PlayerHasControl { get { return Bind() == null && AtControl(); } }   // asked without a start too
        internal bool TitleReady { get { return PlayerRef.AtTitleScreen && TitleLoad.FindTitle(_titleType) != null; } }
        internal string SlotNone() { return SlotToNone(); }
        internal string Axe() { return GiveAxe(); }

        // In a hosted or joined game OnExitMenu runs its shutdown as a coroutine on the menu's own panel. Unity
        // refuses that while the menu is closed, after half of the exit is done, and a menu closed before Bolt
        // has stopped ends it there (T-2806, the first seen in game). So the menu is opened first, as for a
        // player's click, and pressed again if it closes before the title is there (OnEnable resets
        // MenuMain.selected, IL). ExitSettle: a menu or window just closed is over for PauseMenuEntry
        // first, which would close the new one with it.
        private const float ExitSettle = 0.3f;
        private const int ExitFrames = 10;   // the same in frames: a long one can be the whole of it
        private Component _exitMenu;
        private float _exitAt = -1f;   // when to press; -1: pressed at once, nothing to watch
        private int _exitPresses, _exitFrame;

        /// The pause menu's own exit. Null when it was pressed, or will be by TickExit (a co-op game).
        internal string ExitToTitle()
        {
            _exitMenu = FindMenuMain() as Component;
            _exitAt = -1f;
            _exitPresses = 0;
            if (_exitMenu == null) return "the pause menu's exit was not found";
            if (!MenuClose.Multiplayer()) return PressExit();
            _exitAt = Time.realtimeSinceStartup + ExitSettle;
            _exitFrame = Time.frameCount + ExitFrames;
            return null;
        }

        /// Each frame until the title is there. Null while all is well.
        internal string TickExit(float now)
        {
            if (_exitAt < 0f || now < _exitAt || Time.frameCount < _exitFrame || _exitMenu == null) return null;   // null too once its scene is gone
            if (_exitPresses > 0 && _exitMenu.gameObject.activeInHierarchy) return null;
            _exitAt = now + ExitSettle;
            _exitPresses++;
            if (_exitPresses > 1) _log.LogInfo("Run start: the pause menu closed before the title came - its exit is pressed again.");
            return OpenForExit(_exitMenu) ? PressExit() : "the pause menu did not open, try again";
        }

        private string PressExit()
        {
            try { _onExitMenu.Invoke(_exitMenu, null); return null; }
            catch (Exception ex)
            {
                _log.LogWarning("Run start error: the pause menu's exit refused " + (ex.InnerException ?? ex));   // T-0543
                return "the game could not start this run, try again or tell the author";
            }
        }

        // The game's own way to open it; the panel is still off when the menu reopens on its Options
        // page or something above it is hidden (the end's cutscene), so what is off up to the root goes on.
        private bool OpenForExit(Component menu)
        {
            if (!menu.gameObject.activeInHierarchy && !MenuClose.PauseMenuOpen()) MenuClose.TogglePause();
            string forced = "";
            for (Transform t = menu.transform; t != null && !menu.gameObject.activeInHierarchy; t = t.parent)
            {
                if (t.gameObject.activeSelf) continue;
                t.gameObject.SetActive(true);
                forced += (forced.Length > 0 ? ", " : "") + t.name;
            }
            bool open = menu.gameObject.activeInHierarchy;
            _log.LogInfo("Run start: the pause menu " + (open ? "opened" : "did NOT open") + " for the exit from a co-op game" +
                         (forced.Length > 0 ? " (switched on: " + forced + ")" : "") + ".");
            return open;
        }

        /// The title's MULTIPLAYER, HOST, New Game at `difficulty`: the game's HOST GAME screen comes.
        internal string HostAtTitle(string difficulty)
        {
            UnityEngine.Object title = TitleLoad.FindTitle(_titleType);
            if (title == null) return "the title screen was not found";
            try
            {
                bool creative;
                string load = RunPreset.LoadDifficulty(difficulty, out creative);
                TitleLoad.NotePress();
                _onCoOp.Invoke(title, null);
                _onMpHost.Invoke(title, null);
                _setGameType.Invoke(null, new[] { Enum.Parse(_gameTypes, creative ? "Creative" : "Standard") });
                _onNewGame.Invoke(title, new[] { Enum.Parse(_difficultyType, load) });
                return null;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Run start error: the title screen refused " + (ex.InnerException ?? ex));
                return "the game could not start this run, try again or tell the author";
            }
        }

        /// Once a frame (RunStartLoad.Tick).
        public void Tick()
        {
            if (_phase == Phase.Idle) return;
            float now = Time.realtimeSinceStartup;
            if (now - _since > Timeout)
            {
                Finish("the new game did not reach control within " + Timeout.ToString("0") + " s (" + _phase + ")");
                return;
            }
            if (_muted) Mute(true);   // FMOD's system can be a new one after a scene load
            if (_muted) _mutedFrames++;
            // Back at the title after the plane began (the pause menu's exit
            // under the cover, a scene load): control never comes. Before
            // T-0623 the start then held the fast-forward, the cover and
            // the mute at the title until the timeout (bridge 2026-12-12).
            if ((_phase == Phase.Plane || _phase == Phase.Forward) && PlayerRef.AtTitleScreen)
            {
                Finish("the game went back to the title before control");
                return;
            }

            switch (_phase)
            {
                case Phase.ToTitle:
                    if (TitleReady) { Enter(Phase.Title); return; }
                    string exit = TickExit(now);
                    if (exit != null) Finish(exit);
                    return;
                case Phase.Title:
                    if (now - _phaseSince < TitleSettle) return;
                    string error = NewGameAtTitle();
                    if (error != null) Finish(error);
                    return;
                case Phase.Loading:
                    if (PlayerRef.AtTitleScreen || !Planecrash()) return;
                    // The plane's first frame: the skip is read from here.
                    Enter(Phase.Plane);
                    _injectSkip = true;
                    _skipFrames = 0;
                    _cutscene = _cutsceneType != null ? UnityEngine.Object.FindObjectOfType(_cutsceneType) : null;
                    _log.LogInfo("New game start: the plane after " + (now - _since).ToString("0.0") + " s - " +
                                 (_pickNote.Length > 0 ? _pickNote : "the site pick was not seen") + "; the skip pressed.");
                    return;
                case Phase.Plane:
                    _skipFrames++;
                    if (SkipTaken())
                    {
                        _injectSkip = false;
                        _skipAt = now;
                        StartForward();
                        return;
                    }
                    if (_skipFrames > 600) Finish("the plane's skip was not taken");
                    return;
                case Phase.Forward:
                    _forwardFrames++;
                    if (_inFlight && _downAt < 0f && !Planecrash())
                    {
                        _downAt = Time.timeSinceLevelLoad;
                        _flightReal = now - _skipAt;
                    }
                    if (_inFlight && _downAt >= 0f && Time.timeSinceLevelLoad - _downAt >= FlightExtra)
                    {
                        _inFlight = false;
                        _extraRan = Time.timeSinceLevelLoad - _downAt;
                        CapFrames(FastForward);
                    }
                    float rate = Rate();
                    if (Time.timeScale > 0f && Time.timeScale != rate) Time.timeScale = rate;   // 0 = paused, left so
                    if (_keptMaxDelta >= 0f && Time.maximumDeltaTime != _forwardCap) Time.maximumDeltaTime = _forwardCap;
                    if (AtControl()) Control(now);
                    return;
            }
        }

        // The rate now: FlightRate while the plane is in the air, then
        // FastForward.
        private float Rate()
        {
            return _inFlight && FlightRate > 0f ? FlightRate : FastForward;   // 0 set mid-flight = x3 from here
        }

        private void StartForward()
        {
            CutsceneAudio.Begin();
            _inFlight = FlightRate > 0f && Planecrash();
            _flightReal = -1f;
            _downAt = -1f;
            _extraRan = -1f;
            Time.timeScale = Rate();
            CapFrames(Rate());
            _forwardFrames = 0;
            Enter(Phase.Forward);
        }

        // The fast-forward's frame cap: a frame moves the game at most
        // ForwardStep, or with ForwardStep 0 the game's cap up to
        // DefaultStep (Unity caps the real length, then scales). Unity keeps
        // the value at or above Time.fixedDeltaTime, so what it took is read
        // back for the guard in Tick. The value before is kept and put back
        // (UncapFrames), never assumed: 0.3333 in a fresh process, 9 once a
        // save was loaded (the game's loader, game-notes *The clock at
        // control*). Called at the skip with the first rate and again when
        // the plane is down with FastForward; the value before the first
        // call is the one kept.
        private void CapFrames(float rate)
        {
            if (rate <= 1f) return;
            float was = _keptMaxDelta >= 0f ? _keptMaxDelta : Time.maximumDeltaTime;
            float cap = (ForwardStep > 0f ? ForwardStep : Mathf.Min(was, DefaultStep)) / rate;
            if (cap >= was) return;
            if (_keptMaxDelta < 0f) _keptMaxDelta = was;
            Time.maximumDeltaTime = cap;
            _forwardCap = Time.maximumDeltaTime;
        }

        private void UncapFrames()
        {
            if (_keptMaxDelta < 0f) return;
            Time.maximumDeltaTime = _keptMaxDelta;
            _keptMaxDelta = -1f;
        }

        private void Control(float now)
        {
            float clock = Time.timeSinceLevelLoad;
            Time.timeScale = 1f;
            UncapFrames();
            string sounds = CutsceneAudio.End();
            float health = -1f, energy = -1f;
            Vector3 at = Vector3.zero;
            try
            {
                Type lp = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                FieldInfo statsField = lp != null ? lp.GetField("Stats", Stat) : null;
                object stats = statsField != null ? statsField.GetValue(null) : null;
                health = ReadFloat(stats, "Health");
                energy = ReadFloat(stats, "Energy");
                Component fp = _fpCharacter.GetValue(null) as Component;
                if (fp != null) at = fp.transform.position;
            }
            catch (Exception) { }
            string error = null;
            if (_pickError != null)
            {
                _log.LogWarning("Run start error: " + _pickError);
                error = PickFailed;
            }
            _slotNote = SlotToNone();
            string axe = GiveAxe();
            if (_restSince > 0f) _lastRest = LoadingSweep.Learn(_lastRest, now - _restSince, LoadingSweep.DefaultRest);   // the next start's sweep (T-0949)
            float day = TimeOfDay();
            _log.LogInfo("New game start: " + _preset.NewGameDifficulty + ", site " + _preset.NewGameSpawn + " " + _pickNote +
                         ", control after " + (now - _since).ToString("0.0") + " s (fast-forward " + (now - _skipAt).ToString("0.0") +
                         " s real time, " + _forwardFrames + " frames" +
                         "); clock " + clock.ToString("0.00") + " s, time of day " +
                         (day >= 0f ? day.ToString("0.00") : "?") +
                         "; Health " + health.ToString("0.#") + ", Energy " + energy.ToString("0.#") +
                         ", at " + at.x.ToString("0.0") + ", " + at.y.ToString("0.0") + ", " + at.z.ToString("0.0") +
                         "; " + (_flightReal >= 0f ? "x" + FlightRate.ToString("0.##") + " until the plane was down (" + _flightReal.ToString("0.0") + " s real)" +
                                               (FlightExtra > 0f ? " and " + (_extraRan >= 0f ? _extraRan : clock - _downAt).ToString("0.0") + " s of game time after" : "") + "; " : "") +
                         (_mutedFrames > 0 ? "muted " + _mutedFrames + " frames" : "NOT muted (FMOD's master group not found)") +
                         "; " + _slotNote + "; " + axe +
                         (sounds.Length > 0 ? "; " + ShortSounds(sounds) : "") + ".");
            Finish(error);
        }

        private void Finish(string error)
        {
            // Once the game's New Game ran, whatever the outcome.
            if (_phase != Phase.ToTitle && _phase != Phase.Title) _slotNote = SlotToNone();
            if (_phase == Phase.Forward || _phase == Phase.Plane) Time.timeScale = 1f;
            UncapFrames();
            if (_phase == Phase.Forward) CutsceneAudio.End();
            Action<string> done = _done;
            string name = _preset != null ? _preset.Name : "";
            Disarm();
            if (error != null) _log.LogWarning("New game start: '" + name + "' failed - " + error + ".");
            if (done == null) return;
            try { done(error); }
            catch (Exception ex) { _log.LogWarning("New game start: continuation failed: " + ex.Message); }
        }

        private void Disarm()
        {
            _phase = Phase.Idle;
            _done = null;
            _armed = null;
            _injectSkip = false;
            _covering = false;
            _cutscene = null;
            UncapFrames();   // no path out leaves the fast-forward's frame cap
            Mute(false);
            HoldsSound = false;   // also where FMOD was not there to be told
        }

        // ------------------------------------------------------------------
        // The patches: installed on the first new-game start, never before.

        // Runner lines (T-0543): what happened and what to do, never a member name or an exception.
        private const string NotSetUp = "run starts did not set up in this game - restart the game; if it stays, tell the author";
        internal const string PickFailed = "the start spot could not be set, so the game picked its own - restart the spot; if it keeps happening, tell the author";

        private string Install()
        {
            if (_harmony != null) return null;
            try
            {
                Type height = GameBridge.FindGameType("planeCrashHeight");
                MethodInfo set = height != null ? height.GetMethod("setPlanePosition", Inst, null, Type.EmptyTypes, null) : null;
                Type input = GameBridge.FindGameType("TheForest.Utils.Input");
                MethodInfo down = input != null ? input.GetMethod("GetButtonDown", Stat, null, new[] { typeof(string) }, null) : null;
                MethodInfo axis = input != null ? input.GetMethod("GetAxis", Stat, null, new[] { typeof(string) }, null) : null;
                if (set == null || down == null || down.ReturnType != typeof(bool))
                    return "the game's plane pick or skip input was not found";
                CutsceneAudio.Install(_log, _harmonyId);
                Harmony h = new Harmony(_harmonyId + ".newgame");
                h.Patch(set, prefix: new HarmonyMethod(typeof(NewGameStart).GetMethod("PickPrefix", Stat)),
                        postfix: new HarmonyMethod(typeof(NewGameStart).GetMethod("PickPostfix", Stat)));
                h.Patch(down, postfix: new HarmonyMethod(typeof(NewGameStart).GetMethod("SkipPostfix", Stat)));
                // Mouse look under the cover (T-0947): last, so it holds over any other postfix (the bridge's injection).
                bool look = axis != null && axis.ReturnType == typeof(float);
                if (look)
                {
                    HarmonyMethod post = new HarmonyMethod(typeof(NewGameStart).GetMethod("LookPostfix", Stat));
                    post.priority = Priority.Last;
                    h.Patch(axis, postfix: post);
                }
                HideAxeLine();
                _harmony = h;
                _log.LogInfo("New game start: the plane pick and the skip input patched" +
                             (look ? ", mouse look held under the cover" : "; mouse look under the cover NOT held (Input.GetAxis not found)") +
                             (_gotItemPatched ? "." : "; the game's collected line for the given axe is NOT hidden (HudGui.ToggleGotItemHud not found)."));
                return null;
            }
            catch (Exception ex)
            {
                _log.LogWarning("New game start: could not patch: " + ex);
                return "the game's plane pick could not be patched: " + ex.Message;
            }
        }

        // The game's "<item> collected" line for the axe given at control (T-1061): see GiveAxe. Apart
        // from the rest: a co-op teammate gets the axe with no site pinned and no skip. A line on
        // screen never stops a start.
        private Harmony _axeHarmony;

        private void HideAxeLine()
        {
            if (_axeHarmony != null) return;
            try
            {
                _axeHarmony = new Harmony(_harmonyId + ".newgame-axe");
                Type hud = GameBridge.FindGameType("HudGui");
                MethodInfo[] hudAll = hud != null ? hud.GetMethods(Inst) : new MethodInfo[0];
                HarmonyMethod got = new HarmonyMethod(typeof(NewGameStart).GetMethod("GotItemPrefix", Stat));
                for (int i = 0; i < hudAll.Length; i++)
                    if (hudAll[i].Name == "ToggleGotItemHud" && hudAll[i].DeclaringType == hud) { _axeHarmony.Patch(hudAll[i], prefix: got); _gotItemPatched = true; }
            }
            catch (Exception ex) { _log.LogWarning("New game start: the game's collected line could not be patched: " + ex.Message); }
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            try { if (_axeHarmony != null) _axeHarmony.UnpatchSelf(); }
            catch (Exception) { }
            _axeHarmony = null;
            _gotItemPatched = false;
        }

        // What the prefix changed, for the postfix to put back.
        private static bool _pickedOverride, _wasOverride;
        private static int _wasSite;

        private static void PickPrefix(object __instance)
        {
            _pickedOverride = false;
            NewGameStart s = _armed;
            if (s == null || __instance == null) return;
            try { s.Pick(__instance); }
            catch (Exception ex) { s._pickError = "the site pick failed: " + ex.Message; }
        }

        private void Pick(object height)
        {
            GameObject[] markers = _markers.GetValue(null, null) as GameObject[];
            string[] names = new string[markers != null ? markers.Length : 0];
            for (int i = 0; i < names.Length; i++) names[i] = markers[i] != null ? markers[i].name : "";
            int index = PlaneSites.IndexIn(names, _preset.NewGameSpawn);
            if (index < 0)
            {
                _pickError = "the plane spawn " + _preset.NewGameSpawn + " is not one of this game's " + names.Length +
                             " crash sites - the game drew its own";
                _pickNote = "(not found: the game drew its own)";
                return;
            }
            _wasOverride = (bool)_overrideSite.GetValue(height);
            _wasSite = (int)_setSite.GetValue(height);
            _overrideSite.SetValue(height, true);
            _setSite.SetValue(height, index);
            _pickedOverride = true;
            _pickNote = "(index " + index + " of " + names.Length + ")";
        }

        private static void PickPostfix(object __instance)
        {
            if (!_pickedOverride) return;
            _pickedOverride = false;
            NewGameStart s = _armed;
            if (s == null) return;
            try
            {
                // The draw the override skipped (IL: Random.Range(0,
                // markers.Length) right after the seed, nothing else drawn
                // in the method): the stream goes on as vanilla's.
                GameObject[] markers = s._markers.GetValue(null, null) as GameObject[];
                UnityEngine.Random.Range(0, markers != null ? markers.Length : 0);
                s._overrideSite.SetValue(__instance, _wasOverride);
                s._setSite.SetValue(__instance, _wasSite);
                int site = (int)s._crashSite.GetValue(null, null);
                s._pickNote += ", crashSite " + site + ", the skipped draw made";
            }
            catch (Exception ex) { s._pickError = "the site pick's postfix failed: " + ex.Message; }
        }

        private static void SkipPostfix(string button, ref bool __result)
        {
            // Esc under the cover (T-0949): the pause menu would open behind the
            // loading screen and hang the start on a still screen (vanilla's
            // own hole during its loading screen, research 2026-12-19).
            if (__result)
            {
                NewGameStart s = _armed;
                if (s != null && s._covering && CoverInput.BlocksDown(button)) __result = false;
                return;
            }
            if (!_injectSkip) return;
            if (string.Equals(button, "Skip", StringComparison.Ordinal)) __result = true;
        }

        // The game's pickup line, only while GiveAxe's one call runs: a
        // category save's load gives the axe with no "plane axe collected"
        // line (tester, PR 104, 2026-12-21), so the start shows none either.
        private static bool _givingAxe, _gotItemPatched;
        private static int _gotItemHidden;

        private static bool GotItemPrefix()
        {
            if (!_givingAxe) return true;
            _gotItemHidden++;
            return false;
        }

        private static void LookPostfix(string axis, ref float __result)
        {
            NewGameStart s = _armed;
            if (s == null || !s._covering) return;
            __result = CoverInput.Read(axis, __result, true);
        }

        // ------------------------------------------------------------------
        // Reads.

        private bool Planecrash()
        {
            try { return _planecrash != null && _planecrash(); }
            catch (Exception) { return false; }
        }

        private bool SkipTaken()
        {
            try
            {
                if (_cutscene == null && _cutsceneType != null) _cutscene = UnityEngine.Object.FindObjectOfType(_cutsceneType);
                return _cutscene != null && (bool)_skipOpening.GetValue(_cutscene, null);
            }
            catch (Exception) { return false; }
        }

        // The end of startPlayerInPlane (IL): FpCharacter on, the inventory in World view.
        private bool AtControl()
        {
            try
            {
                Behaviour fp = _fpCharacter.GetValue(null) as Behaviour;
                if (fp == null || !fp.enabled) return false;
                object inv = _inventory.GetValue(null);
                if (inv == null) return false;
                return _currentView.GetValue(inv, null).ToString() == "World";
            }
            catch (Exception) { return false; }
        }

        // TheForestAtmosphere.Instance.TimeOfDay (degrees; the wake-up sets
        // it to 302), for the control line; < 0 when it cannot be read.
        private float TimeOfDay()
        {
            try
            {
                object atm = _atmInstance != null ? _atmInstance.GetValue(null) : null;
                return atm != null && _timeOfDay != null ? Convert.ToSingle(_timeOfDay.GetValue(atm)) : -1f;
            }
            catch (Exception) { return -1f; }
        }

        // GameSetup.Slot = 0 ("none", as on a fresh launch) through the
        // property's own setter - SetSlot clamps to 1-5 (TitleLoad.Clear).
        private string SlotToNone()
        {
            try
            {
                if (_setSlot == null) return "slot left as it was (GameSetup.Slot's setter not found)";
                object was = _slotProp.GetValue(null, null);
                _setSlot.Invoke(null, new[] { Enum.ToObject(_slotProp.PropertyType, 0) });
                return "slot " + was + " -> none (a save asks for a slot)";
            }
            catch (Exception ex) { return "slot not set to none: " + (ex.InnerException ?? ex).Message; }
        }

        // ------------------------------------------------------------------
        // The plane axe at control (T-1061; author with the speedrun.com
        // admin, 2026-12-21; decisions.md *A new-game start gives the plane
        // axe*).
        //
        // WHY: runs have for years started from the category's save, and
        // the game's load gives a save with no plane axe one
        // (PlayerInventory.OnDeserialized, IL + bridge 2026-12-11: when the
        // default weapon is not possessed, AddItem(_defaultWeaponItemId, 1,
        // true, false, null); live it came back x1, in a quick-select
        // slot). A new game at control has none - the runner had to take it
        // in the plane. So a new-game start makes the load's own call, with
        // the load's arguments and the game's own item id, once, at
        // control: the same call, so the same quick-select slot and count.
        // The axe in the plane stays where it is, as after a save load
        // (world pickups come back on every load).
        //
        // Quiet, as the load is (tester, PR 104): the game's own "plane axe
        // collected" line is skipped for this one call (GotItemPrefix), and
        // the 100% list's pick-up notice takes the axe as its baseline, as
        // after a restore (RestoreClock: the inventory changed with no
        // pick-up). That quiet lasts PickupGate.RestoreQuiet (5 s): a real
        // find in a start's first 5 s counts but shows no notice.
        //
        // This is the one item call in the run file (router rule 12): no id
        // or amount comes from outside - only the game's default weapon,
        // only when not owned, only here.
        // ------------------------------------------------------------------
        private void BindAxe(Type inv)
        {
            _defaultWeapon = inv.GetField("_defaultWeaponItemId", Inst);
            if (_defaultWeapon != null && _defaultWeapon.FieldType != typeof(int)) _defaultWeapon = null;
            _owns = inv.GetMethod("Owns", Inst, null, new[] { typeof(int), typeof(bool) }, null);
            if (_owns != null && _owns.ReturnType != typeof(bool)) _owns = null;
            _addItem = null;
            MethodInfo[] all = inv.GetMethods(Inst);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != "AddItem") continue;
                ParameterInfo[] ps = all[i].GetParameters();
                if (ps.Length != 5 || ps[0].ParameterType != typeof(int) || ps[1].ParameterType != typeof(int) ||
                    ps[2].ParameterType != typeof(bool) || ps[3].ParameterType != typeof(bool) || ps[4].ParameterType.IsValueType) continue;
                _addItem = all[i];
                break;
            }
        }

        // The note for the control line. Never throws: a start without the
        // axe is still a start (the runner takes it in the plane, as before).
        private string GiveAxe()
        {
            try
            {
                if (_defaultWeapon == null || _owns == null || _addItem == null)
                {
                    _log.LogWarning("New game start: the plane axe was not given - the game's inventory calls were not found (take it in the plane).");
                    return "plane axe NOT given (inventory calls not found)";
                }
                object inv = _inventory.GetValue(null);
                int id = inv != null ? (int)_defaultWeapon.GetValue(inv) : 0;
                if (inv == null || id <= 0)
                {
                    _log.LogWarning("New game start: the plane axe was not given - " + (inv == null ? "no inventory" : "the game names no default weapon") + " (take it in the plane).");
                    return inv == null ? "plane axe NOT given (no inventory)" : "plane axe NOT given (the game names no default weapon)";
                }
                if ((bool)_owns.Invoke(inv, new object[] { id, true })) return "plane axe already owned (item " + id + ")";
                object added;
                _gotItemHidden = 0;
                _givingAxe = true;
                try { added = _addItem.Invoke(inv, new object[] { id, 1, true, false, null }); }
                finally { _givingAxe = false; }
                RestoreClock.Ended();   // the 100% notice: a baseline, not a find
                bool ok = !(added is bool) || (bool)added;
                if (!ok) _log.LogWarning("New game start: the game refused the plane axe (item " + id + ") - take it in the plane.");
                return ok ? "plane axe given (item " + id + ", as a save's load gives it; the game's collected line " +
                            (_gotItemHidden > 0 ? "hidden" : _gotItemPatched ? "not raised in the call" : "NOT hidden") + ")"
                          : "plane axe NOT given (the game refused item " + id + ")";
            }
            catch (Exception ex)
            {
                _log.LogWarning("New game start: the plane axe was not given: " + (ex.InnerException ?? ex).Message);
                return "plane axe NOT given (" + (ex.InnerException ?? ex).GetType().Name + ")";
            }
        }

        // CutsceneAudio's note without the list of names: the counts.
        private static string ShortSounds(string note)
        {
            int open = note.IndexOf(" (", StringComparison.Ordinal);
            int close = open >= 0 ? note.IndexOf("), ", open, StringComparison.Ordinal) : -1;
            return open >= 0 && close > open ? note.Substring(0, open) + note.Substring(close + 1) : note;
        }

        private static float ReadFloat(object o, string name)
        {
            if (o == null) return -1f;
            FieldInfo f = o.GetType().GetField(name, Inst);
            if (f != null) return Convert.ToSingle(f.GetValue(o));
            PropertyInfo p = o.GetType().GetProperty(name, Inst);
            return p != null ? Convert.ToSingle(p.GetValue(o, null)) : -1f;
        }

        // The pause menu's MenuMain (HudGui/PauseMenu/Panel - Main), through
        // the game's own handle: Scene.HudGui.PauseMenu (IL, TriggerCutScene.Update).
        private UnityEngine.Object FindMenuMain()
        {
            try
            {
                Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
                FieldInfo hudField = scene != null ? scene.GetField("HudGui", Stat) : null;
                object hud = hudField != null ? hudField.GetValue(null) : null;
                FieldInfo pauseField = hud != null ? hud.GetType().GetField("PauseMenu", Inst) : null;
                GameObject pause = pauseField != null ? pauseField.GetValue(hud) as GameObject : null;
                if (pause == null) return null;
                Component[] found = pause.GetComponentsInChildren(_menuMainType, true);
                return found != null && found.Length > 0 ? found[0] : null;
            }
            catch (Exception) { return null; }
        }

        // FMOD's master channel group (FMOD_StudioSystem.instance.
        // LowLevelSystem.getMasterChannelGroup): muted from the click to
        // control. The game never mutes it (it fades buses), so nothing
        // fights it; the system can be a new one after a scene load.
        private void Mute(bool on)
        {
            try
            {
                if (_fmodInstance == null || _fmodLowLevel == null) return;
                object inst = _fmodInstance.GetValue(null, null);
                object sys = inst != null ? _fmodLowLevel.GetValue(inst) : null;
                if (sys == null) return;
                if (!ReferenceEquals(sys, _masterSystem) || _masterGroup == null)
                {
                    MethodInfo get = sys.GetType().GetMethod("getMasterChannelGroup");
                    if (get == null) return;
                    object[] a = { null };
                    get.Invoke(sys, a);
                    _masterGroup = a[0];
                    _masterSystem = sys;
                }
                if (_masterGroup == null) return;
                if (!on && !_muted) return;
                MethodInfo set = _masterGroup.GetType().GetMethod("setMute", new[] { typeof(bool) });
                if (set != null) set.Invoke(_masterGroup, new object[] { on });
                _muted = HoldsSound = on;
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------
        // The cover over the start (Plugin.OnGUI, before the HUD; drawn as
        // the game's loading screen, T-0949). Over the hop to the title and
        // from the plane's first frame to control; over the title's own
        // loading screen between only when Plugin found the game's logo.

        public bool CoverNow
        {
            get
            {
                if (!_covering) return false;
                if (_phase == Phase.Loading && PlayerRef.AtTitleScreen) return false;
                return true;
            }
        }

        /// The title's own loading screen is on screen under this start:
        /// Plugin covers it too when it has the game's logo (T-0949).
        public bool GameLoadingShown
        {
            get { return _covering && _phase == Phase.Loading && PlayerRef.AtTitleScreen; }
        }

        // ------------------------------------------------------------------

        private string Bind()
        {
            if (_bindError != null) return _bindError;
            if (_titleType != null) return null;
            try
            {
                _titleType = GameBridge.FindGameType("TitleScreen");
                _menuMainType = GameBridge.FindGameType("MenuMain");
                _cutsceneType = GameBridge.FindGameType("TriggerCutScene");
                Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
                Type height = GameBridge.FindGameType("planeCrashHeight");
                Type locs = GameBridge.FindGameType("PlaneCrashLocations");
                Type clock = GameBridge.FindGameType("Clock");
                Type lp = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                Type fmod = GameBridge.FindGameType("FMOD_StudioSystem");
                Type atm = GameBridge.FindGameType("TheForestAtmosphere");
                if (atm != null)   // for the log only: not in the missing list
                {
                    _atmInstance = atm.GetField("Instance", Stat);
                    _timeOfDay = atm.GetField("TimeOfDay", Inst);
                }

                if (_titleType != null)
                {
                    _onSinglePlayer = _titleType.GetMethod("OnSinglePlayer", Inst, null, Type.EmptyTypes, null);
                    _onCoOp = _titleType.GetMethod("OnCoOp", Inst, null, Type.EmptyTypes, null);
                    _onMpHost = _titleType.GetMethod("OnMpHost", Inst, null, Type.EmptyTypes, null);
                    // OnNewGame(DifficultyModes): the enum lives in TheForest.Commons.
                    foreach (MethodInfo m in _titleType.GetMethods(Inst))
                    {
                        ParameterInfo[] ps = m.Name == "OnNewGame" ? m.GetParameters() : null;
                        if (ps == null || ps.Length != 1 || !ps[0].ParameterType.IsEnum) continue;
                        _onNewGame = m;
                        _difficultyType = ps[0].ParameterType;
                    }
                }
                if (_menuMainType != null) _onExitMenu = _menuMainType.GetMethod("OnExitMenu", Inst, null, Type.EmptyTypes, null);
                if (setup != null)
                {
                    PropertyInfo game = setup.GetProperty("Game", Stat);
                    _gameTypes = game != null ? game.PropertyType : null;
                    if (_gameTypes != null) _setGameType = setup.GetMethod("SetGameType", Stat, null, new[] { _gameTypes }, null);
                    _slotProp = setup.GetProperty("Slot", Stat);
                    _setSlot = _slotProp != null ? _slotProp.GetSetMethod(true) : null;
                }
                if (height != null)
                {
                    _overrideSite = height.GetField("overrideCrashSite", Inst);
                    _setSite = height.GetField("setCrashSite", Inst);
                }
                if (locs != null)
                {
                    _markers = locs.GetProperty("markers", Stat);
                    _crashSite = locs.GetProperty("crashSite", Stat);
                }
                if (clock != null) _planecrash = FastField.Static<bool>(clock.GetField("planecrash", Stat));
                if (_cutsceneType != null) _skipOpening = _cutsceneType.GetProperty("skipOpening", Inst);
                if (lp != null)
                {
                    _fpCharacter = lp.GetField("FpCharacter", Stat);
                    _inventory = lp.GetField("Inventory", Stat);
                    if (_inventory != null) _currentView = _inventory.FieldType.GetProperty("CurrentView", Inst);
                    if (_inventory != null) BindAxe(_inventory.FieldType);
                }
                if (fmod != null)
                {
                    _fmodInstance = fmod.GetProperty("instance", Stat);
                    _fmodLowLevel = fmod.GetField("LowLevelSystem", Inst);
                }

                string missing = "";
                if (_onSinglePlayer == null || _onNewGame == null) missing += " TitleScreen.OnNewGame";
                if (_onExitMenu == null) missing += " MenuMain.OnExitMenu";
                if (_setGameType == null) missing += " GameSetup.SetGameType";
                if (_setSlot == null) missing += " GameSetup.Slot";
                if (_overrideSite == null || _setSite == null || _overrideSite.FieldType != typeof(bool) || _setSite.FieldType != typeof(int)) missing += " planeCrashHeight.overrideCrashSite/setCrashSite";
                if (_markers == null || _crashSite == null) missing += " PlaneCrashLocations";
                if (_planecrash == null) missing += " Clock.planecrash";
                if (_skipOpening == null) missing += " TriggerCutScene.skipOpening";
                if (_fpCharacter == null || _currentView == null) missing += " LocalPlayer.FpCharacter/Inventory";
                if (missing.Length > 0)
                {
                    _bindError = "the game's new-game members were not found (" + missing.Trim() + ")";
                    _log.LogWarning("New game start: " + _bindError + " - new-game run spots cannot start.");
                    return _bindError;
                }
                if (_fmodInstance == null || _fmodLowLevel == null)
                    _log.LogWarning("New game start: FMOD_StudioSystem.instance / LowLevelSystem not found - the start is not muted.");
                return null;
            }
            catch (Exception ex)
            {
                _bindError = "the game's new-game members could not be read: " + ex.Message;
                _log.LogWarning("New game start: " + _bindError);
                return _bindError;
            }
        }
    }
}
