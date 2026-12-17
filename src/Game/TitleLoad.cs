using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A Full load from the title screen, the way the menu loads a slot.
    //
    // WHY: LoadSavedLevel called at the title screen loads the game scene
    // and hangs on LOADING (v0.24.211, bridge): Activation waits for
    // LocalPlayer.Rigidbody, and the player never appears. The menu's
    // loader (TitleSceneMain/Loading, LoadAsync.LoadLevelWithProgress)
    // first instantiates Resources "PreloadingPrefabs" and calls
    // LevelSerializer.InitPrefabList - the prefabs a save's objects (the
    // player among them) are built from - and only then Resume(), which
    // reads the slot file and calls LoadSavedLevel. In game those are
    // already there, so the in-game Full load works.
    //
    // WHAT: the title screen's own clicks (OnSinglePlayer, OnLoad,
    // OnSlotSelection), with Resume replaced while a load is pending: a
    // prefix calls LoadSavedLevel(the capture) instead of reading the
    // slot, and CanResume answers true (it checks the slot has a save).
    // Everything else is the menu's load. The load needs a slot (the
    // game's current one, Slot 1 when none was chosen yet); once in game
    // the slot is set back to none (0, as on a fresh launch; v0.24.215,
    // author): no slot was really loaded, and the game's save picker
    // (SaveSlotSelectionScreen.OnSlotSelection) skips its "overwrite?"
    // question for the loaded slot - with Slot 1 kept, a save there
    // overwrote it unasked. The save goes to the slot picked (bridge:
    // with 0, Slot 1 asks).
    //
    // A RUN PRESET (T-0469): the game's own save text (a slot's
    // `__RESUME__`, Data/RunPreset) - Resume is NOT replaced then: a prefix
    // on PlayerPrefsFile.GetString hands it the preset's text for the
    // `__RESUME__` key, so the game's own Resume reads it as if the slot
    // held it (IL: Resume's only input is that GetString, a File.ReadAllText
    // of the slot's file; it sets the difficulty from the save's name and
    // calls SaveEntry.Load -> LoadSavedLevel(Data)). The same from in game
    // (Arm, then the caller calls Resume - T-0531's in-game reload path).
    // ------------------------------------------------------------------
    public static class TitleLoad
    {
        /// A practice load's pending time (a run start's has none here: its
        /// owner, Game/RunStartLoad, ends it - Data/PresetServe).
        private const float Timeout = 120f;

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static MethodInfo _loadSavedLevel;
        private static string _pending;
        private static bool _pendingIsSave;   // _pending is a save's own text (GetString hands it to Resume), not level data
        private static bool _owned;           // a run start's: no expiry here, Clear ends it
        private static bool _blockedLogged;
        private static FieldInfo _playerName;  // LevelSerializer.PlayerName (static string)
        private static float _since;
        private static int _resumes, _reads;
        private static PropertyInfo _slotProp;
        private static MethodInfo _setSlot;

        /// Once: the savestates and the run start both install it (T-0469).
        public static void Install(ManualLogSource log, string harmonyId)
        {
            if (_harmony != null) return;
            _log = log;
            try
            {
                BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                Type ls = GameBridge.FindGameType("LevelSerializer");
                MethodInfo resume = ls != null ? ls.GetMethod("Resume", stat, null, Type.EmptyTypes, null) : null;
                PropertyInfo canResume = ls != null ? ls.GetProperty("CanResume", stat) : null;
                _loadSavedLevel = ls != null ? ls.GetMethod("LoadSavedLevel", stat, null, new[] { typeof(string) }, null) : null;
                if (resume == null || canResume == null || canResume.GetGetMethod(true) == null || _loadSavedLevel == null)
                {
                    _log.LogWarning("TitleLoad: LevelSerializer.Resume / CanResume / LoadSavedLevel not found - no restores from the title screen.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".titleload");
                _harmony.Patch(resume, prefix: new HarmonyMethod(typeof(TitleLoad).GetMethod("ResumePrefix", stat)));
                _harmony.Patch(canResume.GetGetMethod(true), prefix: new HarmonyMethod(typeof(TitleLoad).GetMethod("CanResumePrefix", stat)));

                // PlayerPrefsFile.GetString(string key, string defaultValue, bool useSlots)
                // (IL): the run preset's text in place of the slot's file.
                _playerName = ls.GetField("PlayerName", stat);
                Type prefs = GameBridge.FindGameType("PlayerPrefsFile");
                MethodInfo getString = prefs != null ? prefs.GetMethod("GetString", stat, null, new[] { typeof(string), typeof(string), typeof(bool) }, null) : null;
                if (getString != null && getString.ReturnType == typeof(string) && _playerName != null && _playerName.FieldType == typeof(string))
                    _harmony.Patch(getString, prefix: new HarmonyMethod(typeof(TitleLoad).GetMethod("GetStringPrefix", stat)));
                else
                {
                    _playerName = null;
                    _log.LogWarning("TitleLoad: PlayerPrefsFile.GetString / LevelSerializer.PlayerName not found - run presets cannot load.");
                }
            }
            catch (Exception ex)
            {
                _harmony = null;
                _log.LogWarning("TitleLoad: " + ex.Message);
            }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        /// Set by Game/RunStartLoad for the whole of its load: while it is
        /// on, Resume never reads the runner's slot - a read the preset does
        /// not answer gets nothing (Data/PresetServe; checker, T-0469).
        public static bool RunStartLoading
        {
            get { return _runStartLoading; }
            set { _runStartLoading = value; _blockedLogged = false; }
        }

        private static bool _runStartLoading;

        /// The plugin's own presses of the title's load buttons this launch
        /// (Continue / a slot here, New Game in Game/NewGameStart): a load
        /// with no key or click, which Game/TitlePrefabs must not add its
        /// request to (T-0795).
        public static int Presses { get; private set; }

        public static void NotePress() { Presses++; }

        /// A run preset can be loaded (the GetString patch is in).
        public static bool SavesAvailable { get { return _harmony != null && _playerName != null; } }

        private static bool Active
        {
            get
            {
                if (_pending == null) return false;
                if (!ForestOverlay.Data.PresetServe.Expired(_owned, _since, Time.realtimeSinceStartup, Timeout)) return true;
                _log.LogWarning("TitleLoad: the pending title-screen load timed out - Resume reads the slot again.");
                _pending = null;
                return false;
            }
        }

        /// Starts the menu's load with `data` in place of the slot's save.
        /// The caller has set Continue, the game mode and the difficulty.
        /// Null when started, else why not.
        public static string Start(string data)
        {
            return Start(data, false, false);
        }

        /// `isSave`: `text` is a save's own text (a run preset), read by the
        /// game's Resume; else level data, loaded in place of Resume.
        /// `owned`: a run start's - pending until its Clear, never expiring here.
        public static string Start(string text, bool isSave, bool owned)
        {
            if (_harmony == null) return "the title-screen load is not available (see the log)";
            if (isSave && !SavesAvailable) return "a preset save cannot be loaded (see the log)";
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = GameBridge.FindGameType("TitleScreen");
            object title = FindTitle(t);
            MethodInfo single = t != null ? t.GetMethod("OnSinglePlayer", inst, null, Type.EmptyTypes, null) : null;
            MethodInfo slotSel = t != null ? t.GetMethod("OnSlotSelection", inst, null, new[] { typeof(int) }, null) : null;
            if (title == null || single == null || slotSel == null) return "the title screen's load buttons were not found";

            Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
            _slotProp = setup != null ? setup.GetProperty("Slot", stat) : null;
            // The property's own setter: SetSlot clamps to 1-5, and "none"
            // is 0 - what a fresh launch has (bridge, 2026-10-02).
            _setSlot = _slotProp != null ? _slotProp.GetSetMethod(true) : null;
            int slot = 0;
            try { if (_slotProp != null) slot = Convert.ToInt32(_slotProp.GetValue(null, null)); }
            catch (Exception) { }
            if (slot <= 0) slot = 1;

            Pend(text, isSave, owned);
            try
            {
                // OnSinglePlayer: the player mode only (IL); Continue is set
                // by the caller, as OnLoad would.
                NotePress();
                single.Invoke(title, null);
                slotSel.Invoke(title, new object[] { slot });
                _log.LogInfo("TitleLoad: the menu's load started (slot " + slot + "), " +
                             (isSave ? "the run preset's save read in place of the slot's file." : "the capture in place of the slot's save."));
                return null;
            }
            catch (Exception ex)
            {
                _pending = null;
                return "the title screen refused: " + (ex.InnerException ?? ex).Message;
            }
        }

        /// In game: the next Resume reads `text` (a run preset's own save,
        /// `isSave`) in place of the slot's file, or loads it as level data
        /// in place of Resume; the caller calls Resume, then Clear once the
        /// load is done. Always a run start's (owned). Null when armed, else
        /// why not.
        public static string Arm(string text, bool isSave)
        {
            if (_harmony == null) return "the game's load is not available (see the log)";
            if (isSave && !SavesAvailable) return "a preset save cannot be loaded (see the log)";
            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
            _slotProp = setup != null ? setup.GetProperty("Slot", stat) : null;
            _setSlot = _slotProp != null ? _slotProp.GetSetMethod(true) : null;
            Pend(text, isSave, true);
            return null;
        }

        private static void Pend(string text, bool isSave, bool owned)
        {
            _pending = text;
            _pendingIsSave = isSave;
            _owned = owned;
            _since = Time.realtimeSinceStartup;
            _resumes = 0;
            _reads = 0;
        }

        /// The title screen's TitleScreen, null when there is none.
        /// TitleScreen.Instance is null on a return to the title (the pause
        /// menu's exit; bridge, 2026-10-09: the scene's one TitleScreen is
        /// there but disabled, Instance null - a fresh launch has both;
        /// T-0247), and its buttons still work on it - so the scene's
        /// object is looked up then.
        public static UnityEngine.Object FindTitle(Type titleType)
        {
            if (titleType == null) return null;
            FieldInfo instance = titleType.GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            UnityEngine.Object title = instance != null ? instance.GetValue(null) as UnityEngine.Object : null;
            if (title != null) return title;

            // Its place in the title scene (bridge, both visits).
            GameObject go = GameObject.Find(TitlePath);
            Component c = go != null ? go.GetComponent(titleType) : null;
            if (c == null) return null;
            int id = c.GetInstanceID();
            if (id != _sceneTitleLogged && _log != null)
            {
                _sceneTitleLogged = id;
                Behaviour b = c as Behaviour;
                _log.LogInfo("TitleLoad: TitleScreen.Instance is null (a return to the title) - using " + TitlePath +
                             (b != null && !b.enabled ? " (disabled)" : "") + ".");
            }
            return c;
        }

        private const string TitlePath = "TitleSceneMain/TitleScreen";

        private static int _sceneTitleLogged;

        /// The load finished or failed: Resume reads slots again.
        public static void Clear()
        {
            if (_pending == null) return;
            _pending = null;
            string slot = "slot left as it was (GameSetup.Slot's setter not found)";
            try
            {
                if (_setSlot != null)
                {
                    _setSlot.Invoke(null, new[] { Enum.ToObject(_slotProp.PropertyType, 0) });
                    slot = "slot set to none - saving asks before overwriting any slot";
                }
            }
            catch (Exception ex) { slot = "slot not reset: " + (ex.InnerException ?? ex).Message; }
            _log.LogInfo("TitleLoad: done (" + _resumes + (_pendingIsSave ? " Resume call(s), the preset's save read " + _reads + " time(s)" : " Resume call(s) replaced") +
                         "; " + slot + ").");
        }

        private static bool ResumePrefix()
        {
            bool serving = Active;
            ForestOverlay.Data.ResumeRead what = ForestOverlay.Data.PresetServe.Resume(serving, _pendingIsSave, _runStartLoading);
            if (what == ForestOverlay.Data.ResumeRead.Nothing) { Blocked("Resume"); return false; }
            if (!serving) return true;
            _resumes++;
            if (what == ForestOverlay.Data.ResumeRead.Slot) return true;   // the game's own Resume, reading the preset (GetStringPrefix)
            try { _loadSavedLevel.Invoke(null, new object[] { _pending }); }
            catch (Exception ex) { _log.LogWarning("TitleLoad: LoadSavedLevel threw: " + (ex.InnerException ?? ex).Message); }
            return false;
        }

        // Resume's read of the slot's file: the preset's text instead.
        private static bool GetStringPrefix(string __0, bool __2, ref string __result)
        {
            if (!__2 || __0 == null || !__0.EndsWith("__RESUME__", StringComparison.Ordinal)) return true;
            if (_pending == null && !_runStartLoading) return true;   // the usual case: no string work
            string key;
            try { key = (_playerName.GetValue(null) as string) + "__RESUME__"; }
            catch (Exception) { key = null; }
            bool isKey = key != null && __0 == key;
            if (key == null && _runStartLoading) isKey = true;   // cannot tell: never the slot during a run start
            ForestOverlay.Data.ResumeRead what = ForestOverlay.Data.PresetServe.Read(isKey, Active, _pendingIsSave, _runStartLoading);
            if (what == ForestOverlay.Data.ResumeRead.Slot) return true;
            if (what == ForestOverlay.Data.ResumeRead.Nothing) { Blocked("the save's read"); __result = ""; return false; }
            _reads++;
            __result = _pending;
            return false;
        }

        // A run start's load asked for the slot's save with no preset
        // served: refused, once per run start (the run start then fails).
        private static void Blocked(string what)
        {
            if (_blockedLogged || _log == null) return;
            _blockedLogged = true;
            _log.LogWarning("TitleLoad: " + what + " during a run start had no preset to serve - the runner's slot is not read; nothing loads.");
        }

        private static bool CanResumePrefix(ref bool __result)
        {
            if (!Active) return true;
            __result = true;
            return false;
        }
    }
}
