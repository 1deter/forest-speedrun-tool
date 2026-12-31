using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using ForestOverlay.Core;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Dev only, over the bridge, for I-1714: suitcases (the plant zones
    // with MpSync) fail to be put up at every second Quick load. What a
    // zone does in the frames of the load is too short for the bridge, so
    // this writes it down as it happens: the zone made, hidden, filled, and
    // where a place stays empty, what a ray down that place meets.
    //
    //   call static:ForestOverlay.Game.ZoneProbe Begin <reach>
    //   ... End <file>      all of it since Begin
    //   ... Hide            the zones near give their things back now
    //   ... Fill            the zones near are filled again now
    //
    // Hide and Fill are the game's own Despawn and Spawn. A test save only.
    // ------------------------------------------------------------------
    public static class ZoneProbe
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // What a zone put up, and where it lay when last seen standing.
        private sealed class Stood
        {
            public GameObject It;
            public string Name;
            public Vector3 At;
            public bool On;
        }

        private sealed class Eye : MonoBehaviour
        {
            private void LateUpdate()
            {
                try { Look("end of frame"); }
                catch (Exception ex) { Lifecycle.Fail("Eye.LateUpdate", ex); }
            }
        }

        private static readonly StringBuilder Text = new StringBuilder();
        private static readonly List<Stood> All = new List<Stood>();
        private static Harmony _harmony;
        private static GameObject _eye;
        private static Type _zone;
        private static FieldInfo _instances, _sync, _defs;
        private static MethodInfo _spawn, _despawn;
        private static float _reach;
        private static Vector3 _from;

        /// Reach: metres round the player whose zones are written down.
        public static string Begin(string reach)
        {
            Stop();
            Transform body = GameBridge.FindGameType("TheForest.Utils.LocalPlayer") != null ? Body() : null;
            if (body == null) return "no player";
            if (!float.TryParse(reach, NumberStyles.Float, CultureInfo.InvariantCulture, out _reach)) return "reach: metres";
            _from = body.position;
            _zone = GameBridge.FindGameType("GreebleZone");
            Type manager = GameBridge.FindGameType("GreebleZonesManager");
            if (_zone == null || manager == null) return "no GreebleZone";
            _instances = _zone.GetField("instances", Any);
            _sync = _zone.GetField("MpSync", Any);
            _defs = _zone.GetField("GreebleDefinitions", Any);
            _spawn = _zone.GetMethod("Spawn", Any, null, Type.EmptyTypes, null);
            _despawn = _zone.GetMethod("Despawn", Any, null, Type.EmptyTypes, null);
            MethodInfo index = _zone.GetMethod("SpawnIndex", Any, null, new[] { typeof(int) }, null);
            if (_instances == null || _sync == null || _defs == null || _spawn == null || _despawn == null || index == null) return "a member of GreebleZone is missing";
            Text.Length = 0;
            All.Clear();
            int zones = 0;
            foreach (Component z in Near())
            {
                zones++;
                Say("zone " + Id(z) + " " + z.name + " at " + V(z.transform.position) + ", " + Masks(z));
                Note(z);
            }
            _harmony = new Harmony(OverlayPlugin.PluginGuid + ".zoneprobe");
            Patch(_zone.GetMethod("OnEnable", Any, null, Type.EmptyTypes, null), "ZoneOn", null);
            Patch(_zone.GetMethod("OnDisable", Any, null, Type.EmptyTypes, null), "ZoneOff", null);
            Patch(_spawn, "Filling", null);
            Patch(_despawn, "Hiding", "Hid");
            Patch(index, null, "PutUp");
            string[] steps = { "Load", "Unload", "InitProxy", "OnSerializing", "ProxyUnloaded" };
            for (int i = 0; i < steps.Length; i++) Patch(manager.GetMethod(steps[i], Any), "Manager", null);
            _eye = new GameObject("ForestOverlay_ZoneProbe");
            UnityEngine.Object.DontDestroyOnLoad(_eye);
            _eye.AddComponent<Eye>();
            return zones + " zone(s), " + All.Count + " thing(s) standing";
        }

        public static string End(string file)
        {
            string said = Text.Length + " letters, " + All.Count + " thing(s) seen";
            Stop();
            File.WriteAllText(file, Text.ToString());
            return said;
        }

        public static string Hide() { return Each(_despawn, "Hide asked for"); }
        public static string Fill() { return Each(_spawn, "Fill asked for"); }

        private static string Each(MethodInfo what, string say)
        {
            if (_harmony == null) return "Begin first";
            Say(say);
            int n = 0;
            foreach (Component z in Near()) { what.Invoke(z, null); n++; }
            return n + " zone(s)";
        }

        private static void Stop()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
            _harmony = null;
            if (_eye != null) UnityEngine.Object.Destroy(_eye);
            _eye = null;
        }

        private static void Patch(MethodInfo on, string before, string after)
        {
            if (on == null) { Say("not found: " + (before ?? after)); return; }
            _harmony.Patch(on, before != null ? new HarmonyMethod(typeof(ZoneProbe).GetMethod(before, Any)) : null,
                           after != null ? new HarmonyMethod(typeof(ZoneProbe).GetMethod(after, Any)) : null);
        }

        // --- the game's moments -------------------------------------------------------

        private static void ZoneOn(object __instance) { Tell(__instance, "on"); }
        private static void ZoneOff(object __instance) { Tell(__instance, "off"); }
        private static void Filling(object __instance) { Tell(__instance, "is filled"); }
        private static void Hiding(object __instance) { Tell(__instance, "gives its things back"); }

        private static void Hid(object __instance)
        {
            if (Ours(__instance)) Look("given back");
        }

        private static void Manager(MethodBase __originalMethod) { Say("manager: " + __originalMethod.Name); }

        private static void PutUp(object __instance, int index)
        {
            try
            {
                if (!Ours(__instance)) return;
                Component z = (Component)__instance;
                GameObject[] all = _instances.GetValue(z) as GameObject[];
                GameObject one = all != null && index >= 0 && index < all.Length ? all[index] : null;
                if (one != null)
                {
                    Keep(one);
                    Say("zone " + Id(z) + " place " + index + ": " + one.name + " #" + one.GetInstanceID() + " at " + V(one.transform.position));
                    return;
                }
                Say("zone " + Id(z) + " place " + index + ": NOTHING, " + Masks(z));
                // The seed is the same each time: it was to come where one lay before. Said once a fill.
                if (index != 0) return;
                for (int i = 0; i < All.Count; i++) Down(All[i]);
            }
            catch (Exception e) { Say("place " + index + ": " + e.GetType().Name + " " + e.Message); }
        }

        private static void Down(Stood s)
        {
            Say("  where " + s.Name + " lay, " + V(s.At) + ", it is " + (s.It == null ? "destroyed" : s.It.activeInHierarchy ? "ON at " + V(s.It.transform.position) : "off") + ", a ray down meets:");
            RaycastHit[] hits = Physics.RaycastAll(s.At + Vector3.up * 8f, Vector3.down, 16f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, delegate(RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); });
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                Say("    " + hits[i].distance.ToString("0.00", CultureInfo.InvariantCulture) + " m: " + c.transform.root.name + "/../" +
                    (c.transform.parent != null ? c.transform.parent.name + "/" : "") + c.name + ", layer " + c.gameObject.layer + (c.isTrigger ? ", trigger" : ""));
            }
        }

        // --- what stands --------------------------------------------------------------

        private static void Look(string when)
        {
            int on = 0, off = 0;
            for (int i = 0; i < All.Count; i++)
            {
                Stood s = All[i];
                bool now = s.It != null && s.It.activeInHierarchy;
                if (now) s.At = s.It.transform.position;
                if (now == s.On) continue;
                s.On = now;
                if (now) on++;
                else off++;
            }
            if (on + off > 0) Say(when + ": " + on + " thing(s) came on, " + off + " went off");
        }

        private static void Note(Component z)
        {
            GameObject[] all = _instances.GetValue(z) as GameObject[];
            for (int i = 0; all != null && i < all.Length; i++) if (all[i] != null) Keep(all[i]);
        }

        private static void Keep(GameObject one)
        {
            Stood s = null;
            for (int i = 0; i < All.Count && s == null; i++) if (ReferenceEquals(All[i].It, one)) s = All[i];
            if (s == null) All.Add(s = new Stood { It = one, Name = one.name + " #" + one.GetInstanceID() });
            s.At = one.transform.position;
            s.On = one.activeInHierarchy;
        }

        private static IEnumerable<Component> Near()
        {
            List<Component> near = new List<Component>();
            UnityEngine.Object[] zones = UnityEngine.Object.FindObjectsOfType(_zone);
            for (int i = 0; i < zones.Length; i++) if (Ours(zones[i])) near.Add((Component)zones[i]);
            return near;
        }

        private static bool Ours(object zone)
        {
            Component z = zone as Component;
            return z != null && (bool)_sync.GetValue(z) && (z.transform.position - _from).sqrMagnitude < _reach * _reach;
        }

        private static string Masks(Component z)
        {
            Array defs = _defs.GetValue(z) as Array;
            StringBuilder sb = new StringBuilder("masks (surface / kill)");
            for (int i = 0; defs != null && i < defs.Length; i++)
            {
                object d = defs.GetValue(i);
                if (d == null) continue;
                FieldInfo surface = d.GetType().GetField("SurfaceMask", Any), kill = d.GetType().GetField("KillMask", Any);
                sb.Append(' ').Append(surface != null ? ((LayerMask)surface.GetValue(d)).value.ToString() : "?").Append('/').Append(kill != null ? ((LayerMask)kill.GetValue(d)).value.ToString() : "?");
            }
            return sb.ToString();
        }

        private static Transform Body()
        {
            FieldInfo f = GameBridge.FindGameType("TheForest.Utils.LocalPlayer").GetField("Transform", Any);
            return f != null ? f.GetValue(null) as Transform : null;
        }

        private static void Tell(object zone, string what)
        {
            if (Ours(zone)) Say("zone " + Id((Component)zone) + " " + what);
        }

        private static string Id(Component z) { return "#" + z.GetInstanceID(); }

        private static string V(Vector3 p)
        {
            return "(" + p.x.ToString("0.00", CultureInfo.InvariantCulture) + ", " + p.y.ToString("0.00", CultureInfo.InvariantCulture) + ", " + p.z.ToString("0.00", CultureInfo.InvariantCulture) + ")";
        }

        private static void Say(string what)
        {
            Text.Append("frame ").Append(Time.frameCount).Append(' ').Append(Time.realtimeSinceStartup.ToString("0.000", CultureInfo.InvariantCulture)).Append(" s: ").Append(what).Append('\n');
        }
    }
}
