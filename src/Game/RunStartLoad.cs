using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A run spot's start through the game's own load (Core/IRunStart,
    // T-0469) - not the savestate restore: no AfterLoad, no fix-ups.
    //
    // WHY (T-0468, bridge 2026-12-02): a preset save loaded the menu's way
    // (title -> Continue) gives every saved component exactly as saved, on
    // every load; the savestate path (a capture of it + Full load + the
    // after-pass) gives other bytes and rebuilds captured families, which
    // vanilla never does. Runs are 1:1 with vanilla (author, 2026-12-02).
    //
    // WHAT, in order:
    // 1. The cheat statics off (Game/RunReset.ModeCheats) - they survive
    //    the game's own load (T-0468: GodMode survived title -> Continue);
    //    a Creative save's mode turns its own back on as it loads.
    // 2. GameSetup: Standard game type (what the title screen's Awake and
    //    the pause menu's exit leave; Resume sets Creative itself for a
    //    Creative save) and InitType Continue (TitleScreen.OnLoad's one
    //    write, IL). The difficulty is Resume's own, from the save's name.
    //    Only the game's own save loads (a capture never starts a run:
    //    Data/RunPreset.IsRunSpot).
    // 3. At the title screen: the menu's own load (Game/TitleLoad.Start:
    //    OnSinglePlayer + OnSlotSelection; its loader fills the prefab
    //    list). In game: T-0531's in-game reload - the prefab list
    //    (Game/PrefabList), the title scene's one clear (RunReset.
    //    TitleOnlyClears), then LevelSerializer.Resume. A preset's text is
    //    handed to the game's own Resume in place of the slot's file
    //    (TitleLoad's GetString prefix): nothing is written to any slot.
    // 4. Done once Scene.FinishGameLoad went false and came back true, two
    //    frames on: every module has seen the load first (run mode's "a
    //    game was loaded" edge came after the start on the same frame and
    //    ended the run - bridge, 2026-12-02). TitleLoad.Clear then sets the
    //    slot to none (a later in-game save asks before overwriting any slot).
    //
    // 0. While another load runs (a death's reload, the menu's Continue)
    //    the start waits for its end (T-1560, Data/NestedLoad): a load begun
    //    inside another left Time.fixedDeltaTime at the load's 9, and the
    //    player could not walk until the game was restarted. Not a co-op
    //    teammate's: it loads nothing. In the game's co-op lobby any other
    //    start is refused (its load would begin as the lobby's game does).
    //
    // A NEW-GAME preset (T-0595, Data/RunPreset.IsNewGame) is not a load:
    // it goes to Game/NewGameStart (the game's own New Game, the spawn
    // pinned, the opening fast-forwarded under a cover). A co-op one goes to
    // Game/CoopRunStart (the game's own lobby). Busy and Tick cover all.
    // ------------------------------------------------------------------
    public sealed class RunStartLoad : IRunStart
    {
        private const float Timeout = 180f;
        private const int InGameFrames = 2;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ManualLogSource _log;
        private MethodInfo _resume;
        private PropertyInfo _isDeserializing;
        private FieldInfo _finishGameLoad;
        private MethodInfo _setGameType, _setInitType;
        private Type _gameTypes;
        private object _initContinue;
        private bool _bound;

        private Action<string> _done;
        private bool _busy, _sawLoading;
        private int _inGameFrame = -1;   // the frame the load was first seen finished
        private float _since;
        private string _what = "";
        private readonly NewGameStart _newGame;
        private readonly CoopRunStart _coop;
        private readonly NestedLoad _step = new NestedLoad();
        private RunPreset _waiting;   // asked while another load runs: starts after it
        private float _waitSince;

        public RunStartLoad(ManualLogSource log, string harmonyId)
        {
            _log = log;
            _newGame = new NewGameStart(log, harmonyId);
            _coop = new CoopRunStart(log, _newGame);
            try
            {
                TitleLoad.Install(log, harmonyId);
                Bind();
            }
            catch (Exception ex) { _log.LogWarning("Run start: " + ex.Message); }
        }

        public bool Busy { get { return _busy || _waiting != null || _newGame.Busy || _coop.Busy; } }

        public bool PlayerHasControl { get { return _newGame.PlayerHasControl; } }

        /// A new-game start's cover is up: Plugin.OnGUI draws it first.
        public bool CoverNow { get { return _newGame.CoverNow; } }

        /// The title's loading screen shows under a new-game start (T-0949).
        public bool GameLoadingShown { get { return _newGame.GameLoadingShown; } }

        /// The cover's logo bar target (0..1, T-0949).
        public float SweepTarget() { return _newGame.SweepTarget(); }

        public void Uninstall() { _newGame.Uninstall(); }

        // LevelSerializer.Resume / IsDeserializing, GameSetup.SetGameType /
        // SetInitType, Scene.FinishGameLoad (IL, ilscan type).
        private void Bind()
        {
            Type ls = GameBridge.FindGameType("LevelSerializer");
            if (ls != null)
            {
                _resume = ls.GetMethod("Resume", Stat, null, Type.EmptyTypes, null);
                _isDeserializing = ls.GetProperty("IsDeserializing", Stat);
            }
            Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
            if (setup != null)
            {
                PropertyInfo game = setup.GetProperty("Game", Stat);
                PropertyInfo init = setup.GetProperty("Init", Stat);
                _gameTypes = game != null ? game.PropertyType : null;
                if (_gameTypes != null) _setGameType = setup.GetMethod("SetGameType", Stat, null, new[] { _gameTypes }, null);
                if (init != null)
                {
                    _setInitType = setup.GetMethod("SetInitType", Stat, null, new[] { init.PropertyType }, null);
                    try { _initContinue = Enum.Parse(init.PropertyType, "Continue"); }
                    catch (Exception) { _initContinue = null; }
                }
            }
            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
            if (scene != null) _finishGameLoad = scene.GetField("FinishGameLoad", Stat);
            if (_finishGameLoad != null && _finishGameLoad.FieldType != typeof(bool)) _finishGameLoad = null;

            _bound = _resume != null && _finishGameLoad != null && _setGameType != null &&
                     _setInitType != null && _initContinue != null;
            if (!_bound)
                _log.LogWarning("Run start: the game's load members were not all found (Resume " + (_resume != null) +
                                ", FinishGameLoad " + (_finishGameLoad != null) + ", GameSetup " +
                                (_setGameType != null && _setInitType != null && _initContinue != null) +
                                ") - run spots cannot start.");
        }

        public void Start(RunPreset preset, Action<string> done)
        {
            // A co-op teammate's start presses and loads nothing, and the lobby itself reads as a load
            // (Scene.FinishGameLoad is false there): waiting for it lost the run after 180 s (T-2806).
            if (preset != null && preset.Joined && !Busy) { StartNow(preset, done); return; }
            if (preset != null && !Busy && CoopGame.AtLobbyScene)
            {
                _log.LogInfo("Run start: '" + preset.Name + "' did not start - " + CoopRun.InALobby + ".");
                if (done != null) done(CoopRun.InALobby);
                return;
            }
            if (preset != null && !Busy && (GameLoading.UnderWay || IsDeserializing()))
            {
                _waiting = preset;
                _done = done;
                _waitSince = Time.realtimeSinceStartup;
                _step.Wait();
                _log.LogInfo("Run start: '" + preset.Name + "' waits for the load under way.");
                return;
            }
            StartNow(preset, done);
        }

        // Each frame while a start waits: go once the load before it is over.
        private void TickWaiting()
        {
            float waited = Time.realtimeSinceStartup - _waitSince;
            bool go = _step.MayStart(GameLoading.UnderWay || IsDeserializing());
            if (!go && waited <= Timeout) return;
            RunPreset preset = _waiting;
            Action<string> done = _done;
            _waiting = null;
            _done = null;
            if (go)
            {
                _log.LogInfo("Run start: '" + preset.Name + "' waited " + waited.ToString("0.0") + " s for the load before it.");
                StartNow(preset, done);
                return;
            }
            string error = "the load before it did not finish within " + Timeout.ToString("0") + " s";
            _log.LogWarning("Run start: '" + preset.Name + "' did not start - " + error + ".");
            if (done != null) done(error);
        }

        // No load runs: a physics step that is still a load's goes back.
        private void MendStep()
        {
            float was = Time.fixedDeltaTime;
            float back = _step.StuckAt(was);
            if (back <= 0f) return;
            Time.fixedDeltaTime = back;
            _log.LogWarning("Run start: the physics step was left at " + was.ToString("0.###") + " s by a load - put back to " + back.ToString("0.0000") + " s.");
        }

        private void StartNow(RunPreset preset, Action<string> done)
        {
            if (!Busy && (preset == null || !preset.Joined)) MendStep();   // a teammate's world may be loading
            if (preset != null && preset.IsNewGame)
            {
                string why = _busy || Busy ? "a run start is already loading" : preset.Coop ? _coop.Start(preset, done) : _newGame.Start(preset, done);
                if (why == null) return;
                _log.LogWarning("Run start: '" + preset.Name + "' did not start - " + why + ".");
                if (done != null) done(why);
                return;
            }
            string error = Begin(preset);
            if (error == null) { _done = done; return; }
            _log.LogWarning("Run start: '" + (preset != null ? preset.Name : "") + "' did not start - " + error + ".");
            if (done != null) done(error);
        }

        private string Begin(RunPreset p)
        {
            if (_busy || _newGame.Busy || _coop.Busy) return "a run start is already loading";
            if (!_bound)
            {
                _log.LogWarning("Run start error: the game's load members were not all bound (see the Run start lines at load).");
                return "run starts did not set up in this game - restart the game; if it stays, tell the author";
            }
            if (p == null || !p.IsPreset) return "this spot has no game save";
            if (IsDeserializing()) return "the game is already loading";
            bool atTitle = PlayerRef.AtTitleScreen;

            // 1. Before the load: statics a load keeps.
            string cheats = RunReset.ModeCheats();

            // 2. The game setup a menu load starts from.
            try
            {
                _setGameType.Invoke(null, new[] { Enum.Parse(_gameTypes, "Standard") });
                _setInitType.Invoke(null, new[] { _initContinue });
            }
            catch (Exception ex)
            {
                _log.LogWarning("Run start error: the game setup refused " + (ex.InnerException ?? ex));
                return "the game could not start this run, try again or tell the author";
            }

            // 3. The load. From here until Finish no Resume reads the
            // runner's slot (TitleLoad.RunStartLoading; one timeout: ours).
            TitleLoad.RunStartLoading = true;
            string error;
            if (atTitle) error = TitleLoad.Start(p.Save, true, true);
            else
            {
                error = TitleLoad.Arm(p.Save, true);
                if (error == null)
                {
                    string prefabs = PrefabList.Ensure();
                    if (prefabs != null) _log.LogInfo("Run start: " + prefabs + ".");
                    RunReset.TitleOnlyClears(_log, "Run start");
                    try { _resume.Invoke(null, null); }
                    catch (Exception ex)
                    {
                        // The runner's line names no exception; the log has it all (T-0543).
                        _log.LogWarning("Run start error: the game's Resume threw " + (ex.InnerException ?? ex));
                        error = "the game could not load this save, try again or tell the author";
                    }
                }
            }
            if (error != null) { TitleLoad.Clear(); TitleLoad.RunStartLoading = false; return error; }

            _busy = true;
            _sawLoading = false;
            _inGameFrame = -1;
            _since = Time.realtimeSinceStartup;
            _what = "'" + p.Name + "'";
            _log.LogInfo("Run start: " + _what + " (" + p.Describe() + ") loading through the game's own load " +
                         (atTitle ? "from the title screen" : "in game (Resume)") +
                         (cheats.Length > 0 ? "; cheats off first: " + cheats : "") + ".");
            return null;
        }

        /// Once a frame (Plugin.Update): the load's end.
        public void Tick()
        {
            _newGame.Tick();
            _coop.Tick();
            if (_waiting != null) { TickWaiting(); return; }
            if (!_busy) return;
            float took = Time.realtimeSinceStartup - _since;
            bool finished = GameLoadFinished();
            if (!finished) { _sawLoading = true; _inGameFrame = -1; }
            else if (_sawLoading && !PlayerRef.AtTitleScreen)
            {
                if (_inGameFrame < 0) _inGameFrame = Time.frameCount;
                if (Time.frameCount - _inGameFrame >= InGameFrames)
                {
                    Finish(null, "in game after " + took.ToString("0.0") + " s");
                    return;
                }
            }
            if (took > Timeout)
                Finish("the load did not finish within " + Timeout.ToString("0") + " s", null,
                       " (FinishGameLoad " + (_sawLoading ? "never came back" : "never changed") + ")");
        }

        /// `detail`: for the log only (the runner sees `error`).
        private void Finish(string error, string note, string detail = "")
        {
            _busy = false;
            TitleLoad.Clear();
            TitleLoad.RunStartLoading = false;
            if (error == null) MendStep();
            if (error == null) _log.LogInfo("Run start: " + _what + " " + note + ".");
            else _log.LogWarning("Run start: " + _what + " failed - " + error + detail + ".");
            Action<string> done = _done;
            _done = null;
            if (done == null) return;
            try { done(error); }
            catch (Exception ex) { _log.LogWarning("Run start: continuation failed: " + ex.Message); }
        }

        private bool IsDeserializing()
        {
            try { return _isDeserializing != null && (bool)_isDeserializing.GetValue(null, null); }
            catch (Exception) { return false; }
        }

        private bool GameLoadFinished()
        {
            try { return (bool)_finishGameLoad.GetValue(null); }
            catch (Exception) { return true; }
        }
    }
}
