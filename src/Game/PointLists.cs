using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The buildings' lists of points, cut back after a load (T-2648).
    //
    // WHY (PC, 2026-12-30): a saved state grew from 0.4 to 150 MB over one
    // session of loads. One list doubled each time: `_multiPointsPositions`
    // of a defensive gate, the same two points 131,000 times over.
    //
    // HOW (counted live, and IL by the tester's reading): a load in place gives
    // the list back twice as long as the state holds it. The game notes the
    // length as it saves (`_multiPointsPositionsCount`) and cuts the list back
    // to it after a load, but not on a building that is already set up, as one
    // that stands through a load in place is. The next save notes the longer list.
    //
    // WHAT: after a Quick load and a Full load each such list is cut to the note,
    // as the game does. A note of 0 sets no limit: the building stands as it is.
    // A state saved while the list was already too long has a note just as
    // long, so points that repeat as a whole are cut to one set.
    // Only the two lists whose `<name>Count` is known to be such a note.
    // ------------------------------------------------------------------
    internal static class PointLists
    {
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly string[] Names = { "_multiPointsPositions", "_holes" };

        private sealed class Pair
        {
            public string Name;
            public FieldInfo List, Count;
            public MethodInfo RemoveRange, Trim;
        }

        private static readonly Dictionary<Type, Pair[]> Pairs = new Dictionary<Type, Pair[]>();
        private static readonly List<MonoBehaviour> On = new List<MonoBehaviour>();
        private static PropertyInfo _all;
        private static ManualLogSource _log;

        /// Once, before a world is loaded: it reads the game's list of types.
        public static void Install(ManualLogSource log)
        {
            _log = log;
            Pairs.Clear();
            try
            {
                Type uid = GameBridge.FindGameType("UniqueIdentifier");
                _all = uid != null ? uid.GetProperty("AllIdentifiers", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                List<Type> types = PartTable.GameTypes();
                List<string> names = new List<string>();
                for (int i = 0; i < types.Count; i++)
                {
                    Type t = types[i];
                    if (t == null || t.IsAbstract || t.ContainsGenericParameters || t.Namespace == null || !t.Namespace.StartsWith("TheForest.Buildings", StringComparison.Ordinal) || !typeof(MonoBehaviour).IsAssignableFrom(t)) continue;
                    Pair[] of = Of(t);
                    if (of.Length == 0) continue;
                    Pairs[t] = of;
                    for (int k = 0; k < of.Length; k++) if (!names.Contains(of[k].Name)) names.Add(of[k].Name);
                }
                if (_all == null || Pairs.Count == 0) log.LogWarning("Point lists: the game's members were not found; saved states can grow with each Quick load.");
                else log.LogInfo("Point lists: " + Pairs.Count + " kind(s) of building looked after, by " + string.Join(", ", names.ToArray()) + ".");
            }
            catch (Exception e)
            {
                Pairs.Clear();
                log.LogWarning("Point lists: off, saved states can grow with each Quick load, " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static Pair[] Of(Type t)
        {
            List<Pair> found = new List<Pair>();
            for (Type b = t; b != null && b != typeof(MonoBehaviour); b = b.BaseType)
            {
                FieldInfo[] fields = b.GetFields(Own);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (Array.IndexOf(Names, fields[i].Name) < 0) continue;
                    Type l = fields[i].FieldType;
                    if (!l.IsGenericType || l.GetGenericTypeDefinition() != typeof(List<>)) continue;
                    FieldInfo count = b.GetField(fields[i].Name + "Count", Own);
                    if (count == null || count.FieldType != typeof(int)) continue;
                    Pair p = new Pair();
                    p.Name = b.Name + "." + fields[i].Name;
                    p.List = fields[i];
                    p.Count = count;
                    p.RemoveRange = l.GetMethod("RemoveRange");
                    p.Trim = l.GetMethod("TrimExcess");
                    found.Add(p);
                }
            }
            return found.ToArray();
        }

        /// `loaded`: a load has just gone through, so the game's notes of the lengths are the loaded state's. Else (before a
        /// capture) they may be old, and only points that repeat are cut. Says in the log what it cut.
        public static void Mend(bool loaded, string when)
        {
            if (_all == null || Pairs.Count == 0) return;
            Stopwatch sw = Stopwatch.StartNew();
            int lists = 0, gone = 0, failed = 0;
            StringBuilder sb = new StringBuilder();
            string error = "";
            try
            {
                IList all = _all.GetValue(null, null) as IList;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    Component u = all[i] as Component;
                    if (u == null) continue;
                    u.GetComponents(On);
                    for (int k = 0; k < On.Count; k++)
                    {
                        Pair[] of;
                        if (On[k] == null || !Pairs.TryGetValue(On[k].GetType(), out of)) continue;
                        for (int n = 0; n < of.Length; n++)
                        {
                            try
                            {
                                int was, now;
                                if (!Cut(On[k], of[n], loaded, out was, out now)) continue;
                                lists++;
                                gone += was - now;
                                if (lists <= 6) sb.Append(sb.Length > 0 ? ", " : "").Append(On[k].GetType().Name).Append(' ').Append(was).Append(" -> ").Append(now);
                            }
                            catch (Exception e) { failed++; error = (e.InnerException ?? e).Message; }
                        }
                    }
                }
            }
            catch (Exception e) { failed++; error = e.Message; }
            On.Clear();
            if (failed > 0) _log.LogWarning("Point lists: " + failed + " list(s) could not be cut " + when + ": " + error);
            if (lists > 0 || sw.ElapsedMilliseconds >= 10)
                _log.LogInfo("Point lists: " + lists + " list(s) cut " + when + ", " + gone + " extra entries gone (" + sb + (lists > 6 ? ", ..." : "") + "), " + sw.Elapsed.TotalMilliseconds.ToString("0.0") + " ms.");
        }

        private static bool Cut(object on, Pair p, bool loaded, out int was, out int now)
        {
            IList list = p.List.GetValue(on) as IList;
            was = now = list != null ? list.Count : 0;
            if (was == 0) return false;
            int noted = loaded ? (int)p.Count.GetValue(on) : 0;
            List<Vector3> points = list as List<Vector3>;
            if (points != null) now = PointRepeat.After(points, noted);
            else if (noted > 0 && noted < was) now = noted;
            if (now >= was) return false;
            p.RemoveRange.Invoke(list, new object[] { now, was - now });
            // The room of a list of a hundred thousand would stay, and be saved.
            p.Trim.Invoke(list, null);
            // The game's own cut may still come, on a building this load made: with an old note it would ask for too much.
            p.Count.SetValue(on, now);
            return true;
        }
    }
}
