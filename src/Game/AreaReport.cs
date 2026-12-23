using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // One log line describing which parts of the world are loaded: the
    // player's area flags, every loaded scene, and each streamed section
    // (Scene.SceneLoaders, TheForest.World.SceneUnloadInCave).
    //
    // WHY: a runner reported the lab and the hellcave not coming back as
    // captured - even with a load - once the red elevator had loaded the
    // overlook area; the last lab section must stay "loaded in collision
    // wise but invisible", which runners use blind. Which object holds
    // that state is not visible in IL (the endgame areas are switched by
    // scene objects and PlayMaker, not code the scanner can follow), so
    // this line is logged at capture and after every restore first
    // (gotcha 25): the difference between the two is the fix's target.
    // ------------------------------------------------------------------
    public static class AreaReport
    {
        private static bool _resolved;
        private static PropertyInfo _inCaves, _inEndgame, _inOverlook;
        private static FieldInfo _loaders;
        private static FieldInfo _sceneName, _forced, _root;
        private static object _playerBus, _exitOverlook;     // EventRegistry.Player, TfEvent.ExitOverlookArea
        private static MethodInfo _publish;

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;

            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (local != null)
            {
                _inCaves = local.GetProperty("IsInCaves", stat);
                _inEndgame = local.GetProperty("IsInEndgame", stat);
                _inOverlook = local.GetProperty("IsInOverlookArea", stat);
            }

            // The full name: a bare "Scene" found nothing (v0.24.4-0.24.8
            // logged "streamed: (none bound)").
            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
            if (scene != null) _loaders = scene.GetField("SceneLoaders", stat);

            Type loader = GameBridge.FindGameType("TheForest.World.SceneUnloadInCave");
            if (loader != null)
            {
                _sceneName = loader.GetField("_sceneName", inst);
                _forced = loader.GetField("_forcedUnload", inst);
                _root = loader.GetField("_loadedSceneRoot", inst);
            }

            Type registry = GameBridge.FindGameType("TheForest.Tools.EventRegistry");
            Type tfEvent = GameBridge.FindGameType("TheForest.Tools.TfEvent");
            if (registry != null && tfEvent != null)
            {
                FieldInfo player = registry.GetField("Player", stat);
                FieldInfo exit = tfEvent.GetField("ExitOverlookArea", stat);
                _playerBus = player != null ? player.GetValue(null) : null;
                _exitOverlook = exit != null ? exit.GetValue(null) : null;
                _publish = registry.GetMethod("Publish", inst, null, new[] { typeof(object), typeof(object) }, null);
            }
        }

        private static Transform _poolCaves;   // Pooling/Pool_Caves, found again after a load

        /// The cave rock models shown within `radius` of `at`, or -1 when the pool is not found.
        /// The cave LODs spawn their models (walls, ledges, spikes) into Pooling/Pool_Caves
        /// (game-notes *Cave collision*), measured from where the player and the main camera are;
        /// 0 until the cave's walls are there (tester-1, 2026-12-22: a replay begun 0.8 s after a
        /// teleport into a cave drew no walls, 5 s after it did).
        public static int CavePiecesNear(Vector3 at, float radius)
        {
            if (_poolCaves == null)
            {
                GameObject pool = GameObject.Find("Pooling/Pool_Caves");
                _poolCaves = pool != null ? pool.transform : null;
                if (_poolCaves == null) return -1;
            }
            float r2 = radius * radius;
            int n = 0;
            for (int i = 0; i < _poolCaves.childCount; i++)
            {
                Transform c = _poolCaves.GetChild(i);
                if (c.gameObject.activeSelf && (c.position - at).sqrMagnitude <= r2) n++;
            }
            return n;
        }

        public static string Describe()
        {
            try
            {
                Resolve();
                StringBuilder sb = new StringBuilder(256);
                sb.Append("caves ").Append(Flag(_inCaves))
                  .Append(", endgame ").Append(Flag(_inEndgame))
                  .Append(", overlook ").Append(Flag(_inOverlook));

                // Sorted: the same set in another load order is the same
                // state, and the capture / restore lines are compared as text.
                List<string> scenes = new List<string>();
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    UnityEngine.SceneManagement.Scene s = SceneManager.GetSceneAt(i);
                    scenes.Add(s.isLoaded ? s.name : s.name + " (loading)");
                }
                scenes.Sort(StringComparer.Ordinal);
                sb.Append(" | scenes: ").Append(string.Join(", ", scenes.ToArray()));

                Array loaders = _loaders != null ? _loaders.GetValue(null) as Array : null;
                sb.Append(" | streamed:");
                if (loaders == null) sb.Append(" (none bound)");
                else
                {
                    List<string> streamed = new List<string>();
                    for (int i = 0; i < loaders.Length; i++)
                    {
                        object l = loaders.GetValue(i);
                        UnityEngine.Object alive = l as UnityEngine.Object;
                        if (alive == null) { streamed.Add("(destroyed)"); continue; }

                        string name = _sceneName != null ? _sceneName.GetValue(l) as string : null;
                        GameObject root = _root != null ? _root.GetValue(l) as GameObject : null;
                        bool forced = _forced != null && (bool)_forced.GetValue(l);

                        streamed.Add((string.IsNullOrEmpty(name) ? ((Component)l).name : name) +
                                     (root == null ? " unloaded" : (root.activeInHierarchy ? " loaded" : " loaded-inactive")) +
                                     (forced ? " (forced unload)" : ""));
                    }
                    streamed.Sort(StringComparer.Ordinal);
                    sb.Append(streamed.Count == 0 ? " (none)" : " " + string.Join(", ", streamed.ToArray()));
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                return "area report failed: " + ex.Message;
            }
        }

        /// The overlook flag (`LocalPlayer.SetInOverlookArea`, set by scene
        /// objects on the red elevator's ride) is not in the save, and the
        /// game reads it every frame (atmosphere, cull distances,
        /// IsInClosedArea). Capture is refused while it is set, so every
        /// savestate was taken outside: an in-place restore clears it
        /// (runner's log: `overlook yes` after the restore, `no` at capture).
        public static bool InOverlook()
        {
            try
            {
                Resolve();
                return _inOverlook != null && (bool)_inOverlook.GetValue(null, null);
            }
            catch (Exception) { return false; }
        }

        public static bool InEndgame()
        {
            try
            {
                Resolve();
                return _inEndgame != null && (bool)_inEndgame.GetValue(null, null);
            }
            catch (Exception) { return false; }
        }

        /// LocalPlayer.IsInEndgame is set by the endgame's own triggers
        /// (SetInEndGame has no caller in code) and read for the lighting:
        /// a teleport out of the lab kept it, and the surface looked like a
        /// cave (author, 2026-09-25; clearing it by hand fixed the look).
        /// What walking back out over the LoadEndgame box does: its backward
        /// crossing event (ExitEndgame), whose listeners clear the flag AND
        /// switch the outdoor sun back on (TimeAndWeather/R10, switched off
        /// in the endgame). Clearing the flag alone left a save loaded in the
        /// lab and teleported out with no sunlight - every aerial capture
        /// tile 3-15x darker (v0.24.222). The flag is still cleared by hand
        /// if the event is missing or did not.
        public static string LeaveEndgame()
        {
            try
            {
                Resolve();
                if (_inEndgame == null || !(bool)_inEndgame.GetValue(null, null)) return "";
                string how = CrossBackwards();
                if (!(bool)_inEndgame.GetValue(null, null)) return "endgame left as walking out does (" + how + ")";
                MethodInfo set = _inEndgame.GetSetMethod(true);
                if (set == null) return "endgame: still set (no setter; " + how + ")";
                set.Invoke(null, new object[] { false });
                return "endgame flag cleared (" + how + ")";
            }
            catch (Exception ex)
            {
                return "endgame: clearing failed (" + ex.Message + ")";
            }
        }

        /// Invokes the LoadEndgame SceneLoadTrigger's _onCrossingBackwards
        /// (the event only - not its DelayedUnload). Says what it did.
        private static string CrossBackwards()
        {
            GameObject go = GameObject.FindWithTag("EndgameLoader");
            if (go == null) return "no EndgameLoader";
            Component trigger = null;
            Component[] cs = go.GetComponents<Component>();
            for (int i = 0; i < cs.Length; i++)
                if (cs[i] != null && cs[i].GetType().Name == "SceneLoadTrigger") trigger = cs[i];
            if (trigger == null) return "no SceneLoadTrigger";
            FieldInfo f = trigger.GetType().GetField("_onCrossingBackwards", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            UnityEngine.Events.UnityEvent ev = f != null ? f.GetValue(trigger) as UnityEngine.Events.UnityEvent : null;
            if (ev == null) return "no backward crossing event";
            ev.Invoke();
            return "ExitEndgame sent";
        }

        /// What the LoadEndgame box's forward crossing does (EnterEndgame ->
        /// LocalPlayer.SetInEndGame(true)), for a teleport past it.
        public static string EnterEndgame()
        {
            try
            {
                Resolve();
                if (_inEndgame == null || (bool)_inEndgame.GetValue(null, null)) return "";
                MethodInfo set = _inEndgame.GetSetMethod(true);
                if (set == null) return "endgame: not set (no setter)";
                set.Invoke(null, new object[] { true });
                return "endgame flag set";
            }
            catch (Exception ex)
            {
                return "endgame: setting failed (" + ex.Message + ")";
            }
        }

        /// The overlook area is entered when the red elevator's car reaches
        /// the top (ElevatorAll/Enter Overlook Area Event, a proximity test
        /// on the car): its EnterOverlookArea listeners set the flag AND
        /// switch the outdoor sky on (TimeAndWeather/R10, off in the
        /// endgame). Clearing the flag alone left R10 on inside the endgame:
        /// an Elevator Boost restart after a ride that reached the top drew
        /// the overlook foggy-white until a game restart (T-0222, maks;
        /// bridge 2026-10-08). So in the endgame this sends the game's own
        /// ExitOverlookArea (as PlayerStats.KillPlayer does): its listeners
        /// clear the flag and switch R10 off. Outside the endgame R10
        /// belongs on, so only the flag is cleared there (a teleport out
        /// sends ExitEndgame after this, which switches it on).
        public static string LeaveOverlook()
        {
            try
            {
                Resolve();
                if (_inOverlook == null) return "";
                if (!(bool)_inOverlook.GetValue(null, null)) return "";
                string how = "";
                if (_inEndgame != null && (bool)_inEndgame.GetValue(null, null))
                {
                    if (_publish != null && _playerBus != null && _exitOverlook != null)
                    {
                        _publish.Invoke(_playerBus, new object[] { _exitOverlook, null });
                        how = " - ExitOverlookArea sent, outdoor sky off";
                    }
                    else how = " - no ExitOverlookArea event, outdoor sky left as it is";
                }
                if ((bool)_inOverlook.GetValue(null, null))
                {
                    MethodInfo set = _inOverlook.GetSetMethod(true);
                    if (set == null) return "overlook: still set (no setter" + how + ")";
                    set.Invoke(null, new object[] { false });
                }
                return "overlook: left (set by the elevator ride, not at capture" + how + ")";
            }
            catch (Exception ex)
            {
                return "overlook: clearing failed (" + ex.Message + ")";
            }
        }

        private static string Flag(PropertyInfo p)
        {
            if (p == null) return "?";
            try { return (bool)p.GetValue(null, null) ? "yes" : "no"; }
            catch (Exception) { return "?"; }
        }
    }
}
