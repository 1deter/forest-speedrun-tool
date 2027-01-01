using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Bushes, saplings and trees that burn during a timed run, for the
    // replay (T-2292; the run file). Only reads the game. What it finds goes
    // the way of Game/WorldWatch's changes, as marks of their own (Data/WorldSet):
    //
    //   flame|<prefab>       one flame at its place, "lit" until "gone"
    //   burn|<name>          the plant, how far it has burnt (Data/BurnState)
    //   bush|<name>|gone     burnt down and taken away, as if cut
    //
    // THE FIRE A MOLOTOV LEAVES (T-2282) is such a flame too, with no plant:
    // MasterFireSpread, which sits on the broken bottle, takes it from the
    // same pool, parents it to nothing and gives it back as it is destroyed
    // (live, tasks/notes/T-0416.md). Which of its fields holds the flame is
    // not in the notes, so they are asked for what they hold: an object that
    // is on, is no part of the bottle and is named as a fire (right in game,
    // 2027-01-01). Once the run showed two more flames and a burning plant
    // beside it that were not recorded, cause not known (tasks/notes/T-2283.md, B):
    // so for a while after one the pool is looked through for flames nobody
    // told of, and the log says whose they were (Missed).
    //
    // IL (docs/game-notes.md *Fire, and what a Quick load leaves of it* and
    // *Burning plants, flame by flame*): Ignite sets a plant alight, BurnPoint takes one
    // flame after another from the pool, each with fuel of its own;
    // FinishedBurning ends it (FireDamageTree has one of its own, which only
    // stops). Burn lets go of the plant's scene object just before Ignite, so
    // its name is read in Burn's prefix. The pieces of a burnt bush fly as a
    // cut one's do: Game/PartTable.
    //
    // The ends are looked for, not hooked: a flame or a plant can stop in
    // many ways (its fuel, the distance, a restore, a load), and all of them
    // leave it off, unparented or destroyed. Nothing burns = nothing is read.
    // ------------------------------------------------------------------
    public static class BurnWatch
    {
        private sealed class Plant
        {
            public Component Fire;            // the game's FireDamage
            public int Id;
            public string Name;               // null: its scene object is not known
            public Vector3 P;
            public bool Tree;
            public BurnState Said;            // the last mark, and when
            public float SaidAt, LastUsed;
            public bool Look;                 // new flames may be on it
        }

        private struct Flame
        {
            public Component Fire;            // the game's FireParticle
            public Transform At;
            public Plant Of;                  // null: a molotov's
            public string Name;
            public Vector3 P;
        }

        private sealed class Spread
        {
            public Component C;               // the game's MasterFireSpread
            public Transform Root;            // the bottle
            public float Since;
            public int Lit;                   // instance id of the flame it was seen to have
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MostPlants = 200, MostFlames = 800, MostSpreads = 32;
        private const float SpreadFor = 60f;      // s a bottle that is not broken is asked
        private const float MissedFor = 20f, MissedEvery = 0.25f;   // s

        private static readonly List<Plant> Plants = new List<Plant>();
        private static readonly List<Flame> Flames = new List<Flame>();
        private static readonly List<Spread> Spreads = new List<Spread>();
        private static Type _spread, _damage, _particle;
        private static Transform _pool;           // where the game's flames lie, known from a bottle's
        private static float _poolUntil, _poolNext;
        private static bool _missedSaid, _hookSaid;
        private static readonly List<FieldInfo> SpreadHolds = new List<FieldInfo>();
        private static readonly Dictionary<GameObject, string> Names = new Dictionary<GameObject, string>();

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static FieldInfo _lodBase, _points, _pointFlame, _myWhole, _destroys;
        private static Func<object, bool> _burning;
        private static Func<object, float> _used;
        private static Func<object, object> _parent;
        private static Type _tree;
        private static bool _said;
        // What Burn is about to let go of, for the Ignite it calls, or for Missed if that went past us. The latest last.
        private struct Left { public object Fire; public string Name; public Vector3 P; }
        private const int MostLeft = 64;
        private static readonly List<Left> LetGo = new List<Left>();

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            string missing = "";
            int hooks = 0;
            try
            {
                _spread = PartTable.FindType("MasterFireSpread");
                SpreadHolds.Clear();
                for (Type t = _spread; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    foreach (FieldInfo f in t.GetFields(Inst | BindingFlags.DeclaredOnly))
                        if (f.FieldType == typeof(GameObject) || typeof(Component).IsAssignableFrom(f.FieldType)) SpreadHolds.Add(f);
                if (SpreadHolds.Count == 0) missing += " MasterFireSpread's flame";
                Type fire = PartTable.FindType("FireDamage"), flame = PartTable.FindType("FireParticle");
                _tree = PartTable.FindType("FireDamageTree");
                _damage = fire;
                _particle = flame;
                if (fire != null)
                {
                    _lodBase = fire.GetField("LodBase", Inst);
                    _points = fire.GetField("FirePoints", Inst);
                    _myWhole = fire.GetField("FuelSeconds", Inst);
                    _destroys = fire.GetField("DestroyWhenComplete", Inst);
                    PropertyInfo burning = fire.GetProperty("isBurning", Inst | BindingFlags.DeclaredOnly), used = fire.GetProperty("usedFuelSeconds", Inst | BindingFlags.DeclaredOnly);
                    _burning = burning != null && burning.PropertyType == typeof(bool) ? FastField.InstanceProperty<bool>(burning) : null;
                    _used = used != null && used.PropertyType == typeof(float) ? FastField.InstanceProperty<float>(used) : null;
                }
                Type point = _points != null && _points.FieldType.IsArray ? _points.FieldType.GetElementType() : null;
                _pointFlame = point != null ? point.GetField("particleSystem", Inst) : null;
                FieldInfo parent = flame != null ? flame.GetField("Parent", Inst) : null;
                _parent = parent != null && !parent.FieldType.IsValueType ? FastField.Instance<object>(parent) : null;
                if (fire == null || _burning == null || _used == null || _myWhole == null || _myWhole.FieldType != typeof(float)) missing += " FireDamage's members";
                if (_pointFlame == null || _parent == null) missing += " the flames' members";
                if (_lodBase == null) missing += " FireDamage.LodBase";
                if (_burning != null && _used != null && _myWhole != null && _myWhole.FieldType == typeof(float))
                {
                    _harmony = new Harmony(harmonyId + ".burnwatch");
                    hooks += Patch(fire, "Burn", "BurnPrefix", null, ref missing);
                    hooks += Patch(fire, "Ignite", null, "IgnitePostfix", ref missing);
                    hooks += Patch(fire, "BurnPoint", null, "PointPostfix", ref missing);
                    hooks += Patch(fire, "FinishedBurning", "FinishedPrefix", null, ref missing);
                }
            }
            catch (Exception e) { missing += " " + e.GetType().Name + ": " + e.Message; }
            if (log != null) log.LogInfo("Replay fires: watching what burns (" + hooks + " hook(s))" + (missing.Length > 0 ? ", not found:" + missing : "") + ".");
        }

        // Whatever each of them takes: the hooks ask for the plant alone.
        private static int Patch(Type t, string name, string prefix, string postfix, ref string missing)
        {
            int n = 0;
            MethodInfo[] all = t.GetMethods(Inst | BindingFlags.DeclaredOnly);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Name != name || all[i].IsAbstract) continue;
                _harmony.Patch(all[i], Mine(prefix), Mine(postfix));
                n++;
            }
            if (n == 0) missing += " " + t.Name + "." + name;
            return n;
        }

        private static HarmonyMethod Mine(string name)
        {
            return name != null ? new HarmonyMethod(typeof(BurnWatch).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)) : null;
        }

        public static void Uninstall()
        {
            Plants.Clear();
            Flames.Clear();
            Spreads.Clear();
            Names.Clear();
            LetGo.Clear();
            _pool = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        /// The clock starts: what burns already is in the run from its first moment.
        public static void Begin()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < Plants.Count; i++)
            {
                Plant p = Plants[i];
                // One lit a moment ago is told already: said again as it is now, it is the same fire.
                if (Lives(p)) Say(p, _used(p.Fire), 1f, now);
            }
            for (int i = 0; i < Flames.Count; i++) if (Burns(Flames[i])) Tell(Flames[i], WorldMark.Lit, now);
        }

        /// Each frame. `told`: a run records (or is about to), else only what has ended is forgotten.
        public static void Tick(bool told)
        {
            if (Plants.Count == 0 && Flames.Count == 0 && Spreads.Count == 0 && _pool == null) { if (Names.Count > 0) Names.Clear(); return; }
            try { Look(told); }
            catch (Exception e)
            {
                if (!_said && _log != null) _log.LogWarning("Replay fires: a look at what burns failed, " + e.GetType().Name + ": " + e.Message);
                _said = true;
                Plants.Clear();
                Flames.Clear();
                Spreads.Clear();
            }
        }

        private static void Look(bool told)
        {
            float now = Time.unscaledTime;
            for (int i = Flames.Count - 1; i >= 0; i--)
            {
                if (Burns(Flames[i])) continue;
                if (told) Tell(Flames[i], WorldMark.Gone, now);
                Flames.RemoveAt(i);
            }
            for (int i = Spreads.Count - 1; i >= 0; i--) if (!Spreading(Spreads[i], now, told)) Spreads.RemoveAt(i);
            if (_pool != null && now >= _poolNext) Missed(now, told);
            for (int i = Plants.Count - 1; i >= 0; i--)
            {
                Plant p = Plants[i];
                if (!Lives(p))
                {
                    if (told && p.Name != null) WorldWatch.Tell(WorldMark.Burn, p.Name, WorldMark.Gone, p.P, now);
                    Plants.RemoveAt(i);
                    continue;
                }
                if (p.Look) NewFlames(p, now, told);
                float used = _used(p.Fire);
                // It stands while the game does, and goes on with it.
                if (Mathf.Abs(used - p.Said.UsedAt(now - p.SaidAt)) > BurnState.Off) Say(p, used, used > p.LastUsed ? 1f : 0f, told ? now : -1f);
                p.LastUsed = used;
            }
        }

        private static bool Lives(Plant p)
        {
            return p.Fire != null && p.Fire.gameObject.activeInHierarchy && _burning(p.Fire);
        }

        // Its own still, where it was lit: the pool may have handed it to another plant, or to another of its points.
        private static bool Burns(Flame f)
        {
            return f.At != null && f.At.gameObject.activeInHierarchy && (f.Of == null || ReferenceEquals(_parent(f.Fire), f.Of.Fire)) && (f.At.position - f.P).sqrMagnitude < 0.01f;
        }

        // `at` below 0: nothing is told, only kept.
        private static void Say(Plant p, float used, float rate, float at)
        {
            p.Said.Used = p.LastUsed = used;
            p.Said.Whole = (float)_myWhole.GetValue(p.Fire);
            p.Said.Rate = rate;
            p.SaidAt = at < 0f ? Time.unscaledTime : at;
            if (at >= 0f && p.Name != null && p.Said.Whole > 0f) WorldWatch.Tell(WorldMark.Burn, p.Name, p.Said.Write(), p.P, at);
        }

        private static void Tell(Flame f, string state, float at)
        {
            WorldWatch.Tell(WorldMark.Flame, f.Name, state, f.P, at);
        }

        private static void NewFlames(Plant p, float now, bool told)
        {
            p.Look = false;
            Array points = _pointFlame != null && _parent != null ? _points.GetValue(p.Fire) as Array : null;
            for (int i = 0; points != null && i < points.Length && Flames.Count < MostFlames; i++)
            {
                object point = points.GetValue(i);
                Component c = point != null ? _pointFlame.GetValue(point) as Component : null;
                // A point keeps the flame that ran out, and the pool may have given that to another plant.
                if (c == null || !c.gameObject.activeInHierarchy || !ReferenceEquals(_parent(c), p.Fire)) continue;
                bool known = false;
                for (int k = 0; k < Flames.Count && !known; k++) known = ReferenceEquals(Flames[k].At, c.transform);
                if (known) continue;
                Flame f;
                f.Fire = c;
                f.At = c.transform;
                f.Of = p;
                f.P = f.At.position;
                f.Name = NameOf(c.gameObject);
                Flames.Add(f);
                if (told) Tell(f, WorldMark.Lit, now);
            }
        }

        /// Something thrown was followed (Game/PropWatch): one that can set the ground on fire is asked for its flame.
        public static void Bottle(Transform root)
        {
            if (_spread == null || root == null) return;
            Component[] all = root.GetComponentsInChildren(_spread, true);
            for (int i = 0; i < all.Length && Spreads.Count < MostSpreads; i++)
            {
                bool had = false;
                for (int k = 0; k < Spreads.Count && !had; k++) had = ReferenceEquals(Spreads[k].C, all[i]);
                if (had) continue;
                Spread s = new Spread();
                s.C = all[i];
                s.Root = root;
                s.Since = Time.unscaledTime;
                Spreads.Add(s);
            }
        }

        /// The part of a thrown thing that sets the ground on fire as it breaks, and holds its pieces (`SmirBroken`); null
        /// when it has none.
        public static Transform BreaksAt(Transform root)
        {
            Component c = _spread != null ? root.GetComponentInChildren(_spread, true) : null;
            return c != null && c.transform != root ? c.transform : null;
        }

        // False: nothing more is to come from it.
        private static bool Spreading(Spread s, float now, bool told)
        {
            if (s.C == null || s.Root == null) return false;
            if (!s.C.gameObject.activeInHierarchy) return now - s.Since < SpreadFor;
            for (int i = 0; i < SpreadHolds.Count && Flames.Count < MostFlames; i++)
            {
                object held = SpreadHolds[i].GetValue(s.C);
                Component c = held as Component;
                GameObject g = c != null ? c.gameObject : held as GameObject;
                // One of them may hold the prefab, which is in no scene.
                if (g == null || g.GetInstanceID() == s.Lit || !g.activeInHierarchy || !g.scene.IsValid() || g.transform.IsChildOf(s.Root)) continue;
                string name = NameOf(g);
                if (!name.StartsWith("Fire", StringComparison.Ordinal)) continue;
                s.Lit = g.GetInstanceID();
                bool known = false;
                for (int k = 0; k < Flames.Count && !known; k++) known = ReferenceEquals(Flames[k].At, g.transform);
                if (known) continue;
                Flame f;
                f.Fire = null;
                f.Of = null;
                f.At = g.transform;
                f.P = f.At.position;
                f.Name = name;
                Flames.Add(f);
                if (told) Tell(f, WorldMark.Lit, now);
                _pool = f.At.parent;
                _poolUntil = now + MissedFor;
                _poolNext = now + MissedEvery;
            }
            return true;
        }

        // Flames in the game's pool that burn and were not told of: a plant's, whose lighting went past the hooks, or
        // nobody's. What lies under another parent than the pool is not looked at.
        private static void Missed(float now, bool told)
        {
            _poolNext = now + MissedEvery;
            if (now >= _poolUntil || _particle == null || _parent == null) { _pool = null; return; }
            for (int i = 0; i < _pool.childCount && Flames.Count < MostFlames; i++)
            {
                Transform at = _pool.GetChild(i);
                if (!at.gameObject.activeInHierarchy) continue;
                bool known = false;
                for (int k = 0; k < Flames.Count && !known; k++) known = ReferenceEquals(Flames[k].At, at);
                if (known) continue;
                Component c = at.GetComponent(_particle);
                if (c == null) continue;
                Component of = _parent(c) as Component;
                Plant p = of != null ? Of(of) : null;
                // A plant we know: its new flames are looked for in this same frame.
                if (p != null) { p.Look = true; continue; }
                bool plant = of != null && _damage.IsInstanceOfType(of);
                if (of != null && !plant) continue;   // some other thing's fire, which is recorded as its own
                if (plant && !_burning(of)) plant = false;   // the one it was lent to before
                if (plant)
                {
                    // Not followed = its flames alone, as nobody's; an error here must not end the others' watch.
                    try { Follow(of, told ? now : -1f); }
                    catch (Exception e) { NotFollowed(e); }
                    plant = Of(of) != null;
                }
                if (!plant)
                {
                    Flame f;
                    f.Fire = null;
                    f.Of = null;
                    f.At = at;
                    f.P = at.position;
                    f.Name = NameOf(at.gameObject);
                    Flames.Add(f);
                    if (told) Tell(f, WorldMark.Lit, now);
                }
                if (_missedSaid || _log == null) continue;
                _missedSaid = true;
                _log.LogInfo("Replay fires: a flame beside a thrown fire that no hook told of, " + (plant ? "of " + of.name + " (" + of.GetType().Name + ")" : "of nobody") + "; recorded from now on.");
            }
        }

        // Each name read is a new string; the pool's flames are the same few.
        private static string NameOf(GameObject g)
        {
            string name;
            if (!Names.TryGetValue(g, out name)) Names[g] = name = PropSet.KindOf(g.name);
            return name;
        }

        private static Plant Of(object fire)
        {
            for (int i = 0; i < Plants.Count; i++) if (ReferenceEquals(Plants[i].Fire, fire)) return Plants[i];
            return null;
        }

        /// The scene object of a burning view that has let go of it, for a bush cut while it burns; false for none.
        public static bool SceneOf(Component view, out string name, out Vector3 p)
        {
            for (int i = 0; view != null && i < Plants.Count; i++)
            {
                Plant k = Plants[i];
                if (k.Tree || k.Name == null || k.Fire == null) continue;
                if (!k.Fire.transform.IsChildOf(view.transform) && !view.transform.IsChildOf(k.Fire.transform)) continue;
                name = k.Name;
                p = k.P;
                return true;
            }
            name = null;
            p = Vector3.zero;
            return false;
        }

        // Read-only; none of these throws into the game.
        private static void BurnPrefix(object __instance)
        {
            try
            {
                int old = LeftBy(__instance);
                if (old >= 0) LetGo.RemoveAt(old);
                Component lod = _lodBase != null ? _lodBase.GetValue(__instance) as Component : null;
                if (lod == null) return;
                bool tree;
                Left l;
                l.Fire = __instance;
                l.Name = WorldWatch.SceneName(lod, out tree);
                l.P = lod.transform.position;
                if (LetGo.Count >= MostLeft) LetGo.RemoveAt(0);
                LetGo.Add(l);
            }
            catch (Exception) { }
        }

        private static void IgnitePostfix(object __instance)
        {
            try
            {
                Component fire = __instance as Component;
                if (fire != null && _burning(fire) && Of(fire) == null) Follow(fire, WorldWatch.Recording ? Time.unscaledTime : -1f);
            }
            catch (Exception e) { NotFollowed(e); }
        }

        private static void NotFollowed(Exception e)
        {
            if (!_hookSaid && _log != null) _log.LogWarning("Replay fires: a plant that was lit could not be followed, " + e.GetType().Name + ": " + e.Message);
            _hookSaid = true;
        }

        // Its place in LetGo, or -1.
        private static int LeftBy(object fire)
        {
            for (int i = LetGo.Count - 1; i >= 0; i--) if (ReferenceEquals(LetGo[i].Fire, fire)) return i;
            return -1;
        }

        // A burning plant not known yet. `at` below 0: nothing is told, only kept.
        private static void Follow(Component fire, float at)
        {
            if (Plants.Count >= MostPlants) return;
            Plant p = new Plant();
            p.Fire = fire;
            p.P = fire.transform.position;
            p.Tree = _tree != null && _tree.IsInstanceOfType(fire);
            p.Look = true;
            Component lod = _lodBase != null ? _lodBase.GetValue(fire) as Component : null;
            if (lod == null && p.Tree) lod = WorldWatch.TreeLod(fire);
            if (lod != null)
            {
                p.Name = WorldWatch.SceneName(lod, out p.Tree);
                p.P = lod.transform.position;
            }
            else
            {
                int left = LeftBy(fire);
                if (left >= 0)
                {
                    p.Name = LetGo[left].Name;
                    p.P = LetGo[left].P;
                    LetGo.RemoveAt(left);
                }
            }
            Say(p, _used(fire), 1f, at);
            Plants.Add(p);   // last: one that can't be read is not asked each frame
        }

        private static void PointPostfix(object __instance)
        {
            Plant p = Of(__instance);
            if (p != null) p.Look = true;
        }

        // The base class's alone: a tree's own only stops.
        private static void FinishedPrefix(object __instance)
        {
            try
            {
                Plant p = Of(__instance);
                if (p == null || p.Tree || p.Name == null || !WorldWatch.Recording) return;
                if (_destroys != null && (bool)_destroys.GetValue(__instance)) WorldWatch.Tell(WorldMark.Bush, p.Name, WorldMark.Gone, p.P, Time.unscaledTime);
            }
            catch (Exception) { }
        }
    }
}
