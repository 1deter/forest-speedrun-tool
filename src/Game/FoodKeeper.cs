using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The food on fires, back as it was at the capture (T-2296, I-1207).
    //
    // WHY (PC, 2026-12-24, v0.24.504): the save brings a fire's fuel back, but
    // the food on it is not in the save. A start state's meat cooked on from
    // RESTART to RESTART and was burnt after 90 s; a Full load had none.
    //
    // WHAT: a piece is a Cook beside its Fire2, under the same parent (IL). The
    // capture writes each one's place, age and state (Data/FireFood). A load
    // sets the age of one that is still there and no further than then, with
    // its two calls anew, as the game's own load does. One that has cooked,
    // burnt or gone since is put on again through Fire2.SpawnFoodPrefab; one
    // put on since is taken off.
    //
    // NOT HERE: food on a rack (in the save, the game's own load does it) and
    // pots of stew (left as they are; a CookStew holds its Cook in a field).
    // ------------------------------------------------------------------
    public sealed class FoodKeeper
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string CookCall = "CookMe", BurnCall = "OverCooked", StopCall = "CancelCook";
        private const float FireNear = 3f;

        private readonly ManualLogSource _log;
        private bool _bound, _ok;
        private Type _cook, _fire, _stew;
        private FieldInfo _from, _done, _cookTime, _burnTime, _decay, _items, _prefab, _stewCook;
        private MethodInfo _spawn;
        private Func<object, object> _status;
        private int _turn;       // a newer restore ends an older one's waiting
        private readonly List<MonoBehaviour> _known = new List<MonoBehaviour>();

        public FoodKeeper(ManualLogSource log) { _log = log; }

        private bool Bind()
        {
            if (_bound) return _ok;
            _bound = true;
            string missing = "";
            _cook = PartTable.FindType("Cook");
            _fire = PartTable.FindType("Fire2");
            _stew = PartTable.FindType("CookStew");
            _from = Need(_cook, "_startTime", ref missing);
            _done = Need(_cook, "_doneTime", ref missing);
            _cookTime = Need(_cook, "_cookDuration", ref missing);
            _burnTime = Need(_cook, "_overcookDuration", ref missing);
            _decay = Need(_cook, "_decayState", ref missing);
            _items = Need(_fire, "foodItems", ref missing);
            _stewCook = Need(_stew, "_cookController", ref missing);
            _prefab = _items != null && _items.FieldType.IsArray ? Need(_items.FieldType.GetElementType(), "_cookPrefab", ref missing) : null;
            PropertyInfo property = _cook != null ? _cook.GetProperty("CurrentStatus", Inst) : null;
            FieldInfo field = _cook != null && property == null ? _cook.GetField("CurrentStatus", Inst) : null;
            if (property != null) _status = delegate(object o) { return property.GetValue(o, null); };
            else if (field != null) _status = delegate(object o) { return field.GetValue(o); };
            else missing += " Cook.CurrentStatus";
            _spawn = _fire != null ? _fire.GetMethod("SpawnFoodPrefab", Inst) : null;
            if (_spawn == null || _spawn.GetParameters().Length != 3) missing += " Fire2.SpawnFoodPrefab";
            if (_prefab == null) missing += " Fire2.foodItems";
            _ok = missing.Length == 0;
            if (!_ok) _log.LogWarning("FoodKeeper: not found:" + missing + " - the food on fires is not put back.");
            return _ok;
        }

        private static FieldInfo Need(Type t, string name, ref string missing)
        {
            FieldInfo f = t != null ? t.GetField(name, Inst) : null;
            if (f == null) missing += " " + (t != null ? t.Name : "?") + "." + name;
            return f;
        }

        // --- what lies on fires now ---------------------------------------------------

        private void Read(List<MonoBehaviour> food, List<FireFood.Piece> pieces)
        {
            food.Clear();
            pieces.Clear();
            StandStill.FoodNow(_known, _cook);
            for (int i = 0; i < _known.Count; i++)
            {
                MonoBehaviour m = _known[i];
                Transform parent = m != null ? m.transform.parent : null;
                if (parent == null || !m.gameObject.activeInHierarchy) continue;
                if (parent.GetComponentInChildren(_fire) == null || IsPot(m, parent)) continue;
                food.Add(m);
                pieces.Add(Of(m));
            }
            _known.Clear();
        }

        // A pot's Cook does not know its CookStew: on the same object, above it, below it, or beside it and holding it.
        private bool IsPot(MonoBehaviour m, Transform parent)
        {
            if (m.GetComponentInParent(_stew) != null || m.GetComponentInChildren(_stew) != null) return true;
            Component[] pots = parent.GetComponentsInChildren(_stew, true);
            for (int i = 0; i < pots.Length; i++) if (ReferenceEquals(_stewCook.GetValue(pots[i]), m)) return true;
            return false;
        }

        private FireFood.Piece Of(MonoBehaviour m)
        {
            FireFood.Piece p = new FireFood.Piece();
            p.Place = m.transform.position;
            p.Turn = m.transform.eulerAngles;
            p.Name = NameOf(m.name);
            p.Decay = Convert.ToInt32(_decay.GetValue(m));
            p.State = StateOf(m);
            if (StandStill.ToCome(m, CookCall)) p.Calls |= FireFood.CookedToCome;
            if (StandStill.ToCome(m, BurnCall)) p.Calls |= FireFood.BurntToCome;
            p.Age = Math.Max(0f, (float)_done.GetValue(m) + Time.time - (float)_from.GetValue(m));
            return p;
        }

        private char StateOf(MonoBehaviour m)
        {
            string s = Convert.ToString(_status(m));
            if (s == "Burnt") return FireFood.Burnt;
            if (s == "Cooked") return FireFood.Cooked;
            return StandStill.ToCome(m, CookCall) ? FireFood.Raw : FireFood.Stopped;
        }

        private static string NameOf(string name) { return name.Replace("(Clone)", "").Trim(); }

        /// The savestate's `food` line; null when it can't be read (then a restore leaves the food alone).
        public string Capture()
        {
            try
            {
                if (!Bind()) return null;
                List<FireFood.Piece> pieces = new List<FireFood.Piece>();
                Read(new List<MonoBehaviour>(), pieces);
                return FireFood.Write(pieces);
            }
            catch (Exception ex)
            {
                _log.LogWarning("FoodKeeper: capture failed: " + ex.Message);
                return null;
            }
        }

        // --- after a load -------------------------------------------------------------

        /// Run once the load is through. A few frames long: a new piece must have had its Start.
        public IEnumerator Restore(string line, string what)
        {
            int turn = ++_turn;
            if (line == null || !Bind()) yield break;
            yield return null;     // what the load destroyed is gone by then, what it made has woken
            if (turn != _turn) yield break;
            List<FireFood.Piece> made = new List<FireFood.Piece>();
            List<MonoBehaviour> anew = new List<MonoBehaviour>();
            string note = null;
            try { note = Put(FireFood.Parse(line), made, anew); }
            catch (Exception ex) { _log.LogWarning("FoodKeeper: " + what + ": food not put back: " + ex.Message); }
            if (anew.Count > 0)
            {
                yield return null;
                yield return null;
                for (int i = 0; turn == _turn && i < anew.Count; i++)
                {
                    try
                    {
                        if (anew[i] == null) continue;
                        Lay(anew[i], made[i]);   // its Start has let it down onto what is below (T-2298)
                        SetAge(anew[i], made[i]);
                    }
                    catch (Exception ex) { _log.LogWarning("FoodKeeper: " + what + ": the age of " + made[i].Name + " not set: " + ex.Message); }
                }
            }
            if (!string.IsNullOrEmpty(note)) _log.LogInfo("FoodKeeper: " + what + ": " + note + ".");
        }

        private string Put(List<FireFood.Piece> wanted, List<FireFood.Piece> made, List<MonoBehaviour> anew)
        {
            List<MonoBehaviour> food = new List<MonoBehaviour>();
            List<FireFood.Piece> live = new List<FireFood.Piece>();
            Read(food, live);
            if (wanted.Count == 0 && food.Count == 0) return "";
            int[] of = FireFood.Match(wanted, live);
            bool[] stays = new bool[food.Count];
            int set = 0, removed = 0, noFire = 0;
            for (int i = 0; i < of.Length; i++)
            {
                if (of[i] < 0 || !FireFood.CanBecome(live[of[i]].State, wanted[i].State)) continue;
                stays[of[i]] = true;
                SetAge(food[of[i]], wanted[i]);
                set++;
            }
            for (int i = 0; i < stays.Length; i++)
            {
                if (stays[i]) continue;
                food[i].CancelInvoke();
                UnityEngine.Object.Destroy(food[i].gameObject);
                removed++;
            }
            UnityEngine.Object[] fires = null;
            for (int i = 0; i < of.Length; i++)
            {
                if (of[i] >= 0 && stays[of[i]]) continue;
                if (fires == null) fires = UnityEngine.Object.FindObjectsOfType(_fire);
                MonoBehaviour one = Make(wanted[i], fires);
                if (one == null) { noFire++; continue; }
                made.Add(wanted[i]);
                anew.Add(one);
            }
            return FireFood.Describe(set, anew.Count, removed, noFire);
        }

        private MonoBehaviour Make(FireFood.Piece p, UnityEngine.Object[] fires)
        {
            Component fire = null;
            float best = FireNear * FireNear;
            for (int i = 0; i < fires.Length; i++)
            {
                Component c = fires[i] as Component;
                if (c == null || c.transform.parent == null) continue;
                float d = (c.transform.position - p.Place).sqrMagnitude;
                if (d < best) { best = d; fire = c; }
            }
            Array items = fire != null ? _items.GetValue(fire) as Array : null;
            UnityEngine.Object prefab = null;
            for (int i = 0; items != null && prefab == null && i < items.Length; i++)
            {
                object item = items.GetValue(i);
                UnityEngine.Object o = item != null ? _prefab.GetValue(item) as UnityEngine.Object : null;
                if (o != null && NameOf(o.name) == p.Name) prefab = o;
            }
            if (prefab == null) return null;
            Transform parent = fire.transform.parent;
            HashSet<int> before = new HashSet<int>();
            Component[] there = parent.GetComponentsInChildren(_cook, true);
            for (int i = 0; i < there.Length; i++) before.Add(there[i].GetInstanceID());
            _spawn.Invoke(fire, new object[] { prefab, false, Enum.ToObject(_spawn.GetParameters()[2].ParameterType, p.Decay) });
            there = parent.GetComponentsInChildren(_cook, true);
            for (int i = 0; i < there.Length; i++)
            {
                if (before.Contains(there[i].GetInstanceID())) continue;
                Lay(there[i], p);
                return there[i] as MonoBehaviour;
            }
            return null;
        }

        private static void Lay(Component food, FireFood.Piece p)
        {
            food.transform.position = p.Place;
            food.transform.eulerAngles = p.Turn;
        }

        // As the game's own load sets them (Cook.OnDeserialized, IL), by the age of the capture. Only the calls
        // it had then: a fire that goes out tells its food CancelCook (which of them that ends is not read).
        private void SetAge(MonoBehaviour food, FireFood.Piece p)
        {
            char now = StateOf(food);
            if (p.State == FireFood.Stopped && now != FireFood.Stopped) food.SendMessage(StopCall, SendMessageOptions.DontRequireReceiver);
            StandStill.ForgetCalls(food);
            food.CancelInvoke(CookCall);
            food.CancelInvoke(BurnCall);
            bool done = p.State == FireFood.Cooked || p.State == FireFood.Burnt;
            if (done && now != FireFood.Cooked && now != FireFood.Burnt) Call(food, CookCall);
            if (p.State == FireFood.Burnt && now != FireFood.Burnt) Call(food, BurnCall);
            _done.SetValue(food, p.Age);
            _from.SetValue(food, Time.time);
            if ((p.Calls & FireFood.CookedToCome) != 0) food.Invoke(CookCall, FireFood.Left((float)_cookTime.GetValue(food), p.Age));
            if ((p.Calls & FireFood.BurntToCome) != 0) food.Invoke(BurnCall, FireFood.Left((float)_burnTime.GetValue(food), p.Age));
        }

        private void Call(MonoBehaviour food, string name)
        {
            MethodInfo m = _cook.GetMethod(name, Inst, null, Type.EmptyTypes, null);
            if (m == null) return;
            StandStill.LetThrough = true;     // WATCH's replay may play already
            try { m.Invoke(food, null); }
            finally { StandStill.LetThrough = false; }
        }
    }
}
