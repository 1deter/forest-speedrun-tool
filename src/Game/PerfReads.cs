using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The reads the performance summary needs (T-0953, Core/PerfFeed): the
    // game's load flag and endgame flag with no garbage, scene load / unload
    // counters, and the game's own quality options as name / value pairs.
    // Read-only; nothing here writes to the game. The members are the ones
    // WorldEvents, AreaReport and PerfMonitor already read (TheForest.Utils.
    // Scene.FinishGameLoad, LocalPlayer.IsInEndgame, TheForestQualitySettings).
    // ------------------------------------------------------------------
    public static class PerfReads
    {
        /// Scenes loaded / unloaded since Install (the events, every mode).
        public static int SceneLoads, SceneUnloads;
        /// Calls seen of the game's asset unload and forced GC: counted by Game/LoadTiming, which only
        /// the Dev build has (the cause tags unload-assets / forced-gc exist there only).
        public static int AssetUnloads, ForcedGcs;

        /// Deaths the game decided since startup (Game/DeathHooks, which the run file has): a load that
        /// follows one is a death restart.
        public static int Deaths { get { return DeathHooks.Deaths; } }

        private static bool _installed, _resolved;
        private static Func<bool> _finishLoad, _inEndgame;

        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.sceneUnloaded += OnUnloaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode) { SceneLoads++; }
        private static void OnUnloaded(Scene scene) { SceneUnloads++; }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
                if (scene != null) _finishLoad = FastField.Static<bool>(scene.GetField("FinishGameLoad", stat));
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                if (local != null) _inEndgame = FastField.StaticProperty<bool>(local.GetProperty("IsInEndgame", stat));
            }
            catch (Exception) { }
        }

        /// A game load is under way (Scene.FinishGameLoad false); false when unreadable.
        public static bool InLoad()
        {
            Resolve();
            if (_finishLoad == null) return false;
            try { return !_finishLoad(); }
            catch (Exception) { return false; }
        }

        public static bool InEndgame()
        {
            Resolve();
            if (_inEndgame == null) return false;
            try { return _inEndgame(); }
            catch (Exception) { return false; }
        }

        /// The game's options menu values (TheForestQualitySettings.UserSettings: preset, draw
        /// distance, shadows...) as name / value, in the order the fields are declared. False when
        /// unreadable (nothing added).
        public static bool GameOptions(List<KeyValuePair<string, string>> into)
        {
            try
            {
                Type t = GameBridge.FindGameType("TheForestQualitySettings");
                PropertyInfo p = t != null ? t.GetProperty("UserSettings",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                object s = p != null ? p.GetValue(null, null) : null;
                if (s == null) return false;
                FieldInfo[] fs = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fs.Length; i++)
                {
                    object v = fs[i].GetValue(s);
                    into.Add(new KeyValuePair<string, string>(fs[i].Name.TrimStart('_'),
                        v is float ? ((float)v).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)));
                }
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
