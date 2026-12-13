using System;
using System.Reflection;
using BepInEx.Logging;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The current slot's save loaded from in game, without the menu - the
    // death reload's load (Modules/DeathReloadModule, T-0531). Moved out of
    // SavestateBridge (T-0474) so the run file holds no savestate code: it
    // is the game's own load, nothing restored by us.
    //
    // WHAT: InitType Continue (a game that began as New would otherwise
    // treat the reload as a new game), the prefab list (Game/PrefabList),
    // the title scene's one clear (Game/RunReset.TitleOnlyClears), then
    // LevelSerializer.Resume, which reads the slot file, sets the
    // difficulty from it and calls LoadSavedLevel - exactly what
    // LoadSave.Awake does (IL).
    // ------------------------------------------------------------------
    public sealed class SlotReload
    {
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ManualLogSource _log;
        private bool _resolved;
        private MethodInfo _resume;              // static void LevelSerializer.Resume()
        private PropertyInfo _isDeserializing;   // static bool LevelSerializer.IsDeserializing
        private MethodInfo _setInitType;         // static void GameSetup.SetInitType(InitTypes)
        private object _initContinue;            // InitTypes.Continue

        /// Restores and loads started this launch - the practice file's
        /// restores (SavestateBridge) and the death reload's slot loads
        /// (Data/KeepLoaded: a cheap restart only while none ran since the
        /// restore it keeps, T-0212).
        public static int Restores { get; private set; }

        /// One more restore or load (SavestateBridge counts its own here).
        public static void CountRestore() { Restores++; }

        public SlotReload(ManualLogSource log) { _log = log; }

        private bool Resolve()
        {
            if (_resolved) return _resume != null;
            _resolved = true;
            try
            {
                Type ls = GameBridge.FindGameType("LevelSerializer");
                if (ls != null)
                {
                    _resume = ls.GetMethod("Resume", Stat, null, Type.EmptyTypes, null);
                    _isDeserializing = ls.GetProperty("IsDeserializing", Stat);
                }
                Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
                PropertyInfo init = setup != null ? setup.GetProperty("Init", Stat) : null;
                if (init != null)
                {
                    _setInitType = setup.GetMethod("SetInitType", Stat, null, new[] { init.PropertyType }, null);
                    try { _initContinue = Enum.Parse(init.PropertyType, "Continue"); }
                    catch (Exception) { _initContinue = null; }
                }
            }
            catch (Exception ex) { _log.LogWarning("Savestate slot load: " + ex.Message); }
            return _resume != null;
        }

        private bool IsDeserializing()
        {
            try { return _isDeserializing != null && (bool)_isDeserializing.GetValue(null, null); }
            catch (Exception) { return false; }
        }

        /// Null when the load started, else why not.
        public string LoadSlotWithoutMenu()
        {
            if (!Resolve()) return "LevelSerializer.Resume not found";
            if (IsDeserializing()) return "the game is already loading";
            Restores++;

            try
            {
                if (_setInitType != null && _initContinue != null)
                    _setInitType.Invoke(null, new[] { _initContinue });
            }
            catch (Exception) { }

            string prefabs = PrefabList.Ensure();
            if (prefabs != null) _log.LogInfo("Savestate slot load: " + prefabs + ".");
            RunReset.TitleOnlyClears(_log, "Quick-load");
            try
            {
                _resume.Invoke(null, null);
                return null;
            }
            catch (Exception ex)
            {
                Exception inner = ex.InnerException ?? ex;
                _log.LogWarning("Savestate slot load: " + inner);
                // Its caller logs this reason (the Quick-load line); the exception is in the line above.
                return "the game could not load this save - try again";
            }
        }
    }
}
