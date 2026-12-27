using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's way-finding must not read a world a replay has changed
    // (T-2617, I-0667).
    //
    // WHY: some seconds after a building goes (a restore takes away what the
    // save has not) the game works its tiles out anew, from the meshes of all
    // that stands there: RecastMeshGatherer.CollectRecastMeshObjs, which keeps
    // them by mesh. A replay hides the watcher's own buildings and stones by taking
    // their mesh off (Game/SceneStage, Game/LooseStage). A mesh that is not
    // there is a null key: ArgumentNullException, Dictionary<Mesh, Vector3[]>,
    // once a play of round 37, and the tiles stay as they were. That it
    // is these meshes fits what was seen and is not proved: should the call still
    // fail, the line below names what has no mesh.
    //
    // WHAT: while that call reads, the meshes are back. It runs in one go on the
    // main thread, so nothing of it is drawn.
    // ------------------------------------------------------------------
    public static class NavGather
    {
        /// True: the watcher's own meshes back on; false: off again.
        public static readonly List<Action<bool>> Hiders = new List<Action<bool>>();

        private static Harmony _harmony;
        private static ManualLogSource _log;
        private static Type _object;
        private static int _said;

        public static void Install(string harmonyId, ManualLogSource log)
        {
            _log = log;
            int hooks = 0;
            try
            {
                _harmony = new Harmony(harmonyId + ".navgather");
                const BindingFlags own = BindingFlags.Static | BindingFlags.NonPublic;
                List<Type> all = PartTable.GameTypes();
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i].Name == "RecastMeshObj") _object = all[i];
                    if (all[i].Name != "RecastMeshGatherer") continue;
                    MethodInfo[] ms = all[i].GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    for (int k = 0; k < ms.Length; k++)
                    {
                        if (ms[k].Name != "CollectRecastMeshObjs") continue;
                        _harmony.Patch(ms[k], new HarmonyMethod(typeof(NavGather).GetMethod("Reads", own)), finalizer: new HarmonyMethod(typeof(NavGather).GetMethod("HasRead", own)));
                        hooks++;
                    }
                }
            }
            catch (Exception e) { log.LogWarning("Way-finding: a replay's hidden buildings are not shown to it, " + e.GetType().Name + ": " + e.Message); return; }
            if (hooks == 0) log.LogWarning("Way-finding: a replay's hidden buildings are not shown to it, RecastMeshGatherer.CollectRecastMeshObjs not found.");
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Hiders.Clear();
        }

        private static void Tell(bool back)
        {
            for (int i = 0; i < Hiders.Count; i++)
            {
                try { Hiders[i](back); }
                catch (Exception e) { Say("the watcher's meshes, " + e.GetType().Name + ": " + e.Message); }
            }
        }

        private static void Reads() { Tell(true); }

        // Also when it threw, which goes on to the game as before.
        private static void HasRead(Exception __exception)
        {
            if (__exception is ArgumentNullException)
            {
                try { Say(Meshless()); }
                catch (Exception e) { Say(e.GetType().Name + ": " + e.Message); }
            }
            Tell(false);
        }

        private static void Say(string what)
        {
            if (_said++ < 5) _log.LogWarning("Way-finding: the game's reading of the meshes failed: " + what + ".");
        }

        private static string Meshless()
        {
            UnityEngine.Object[] all = _object != null ? UnityEngine.Object.FindObjectsOfType(_object) : new UnityEngine.Object[0];
            int n = 0;
            string named = "";
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                MeshFilter f = c != null ? c.GetComponent<MeshFilter>() : null;
                if (f == null || f.sharedMesh != null) continue;
                if (n++ < 3) named += " " + TransformPath.Of(c.transform);
            }
            return n + " of its " + all.Length + " objects have no mesh" + (n > 0 ? ", such as" + named : "");
        }
    }
}
