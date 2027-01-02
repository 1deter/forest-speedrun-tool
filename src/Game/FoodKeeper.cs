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
    // ON A DRYING RACK (T-2888) it is in the save, and the game's load sets its
    // age, but not its look: one dried since the capture stayed dried. So such a
    // piece is deleted before the load: the loader makes what it misses from the
    // save (game-notes; seen with the rack gone too, not yet with the rack standing).
    // A piece made anew begins at 0 (PC, 2027-01-02), so its age is set after the
    // load as well. Told by its id in the save, for a rack may ride on a raft.
    //
    // POTS (T-2860). A pot and what is in it are in the save, how long it has
    // cooked is not: one a load makes anew began again (PC, 2027-01-01, I-1733:
    // its Start sets both times to 0), and the game's saved time counts from the
    // pot, not from the last thing put in, so the load itself finishes a stew in
    // an older pot. So the capture writes the time too, a captured save holds
    // one that changes nothing (LendPots), and a load sets the true one back; only a pot that is further than then, and the same
    // object still, stays as it is: the game has no way back for it.
    // A pot whose fire a load takes away is thrown down beside it as a pickup
    // (I-1732, seen; which of the game's methods does it is not read, nor the
    // moment: it lay there a second later). It is in no start: what of that item
    // comes up there from the load's first step to a second after it is taken
    // away again.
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
        private FieldInfo _potItem;
        private Type _rack, _identifier;
        private PropertyInfo _id;

        // What the next load in place has on racks: the state's `food` line, null without one.
        public static string AtCapture;

        private static FoodKeeper _one;
        private static readonly List<Vector3> PotPlaces = new List<Vector3>();   // as the load began
        private static int _potMark, _potId = -1;
        private const float PotFalls = 1.5f;        // metres; seen 0.6
        private static readonly float[] SweepAt = { 0f, 0.1f, 0.4f, 1f };     // seconds

        public FoodKeeper(ManualLogSource log)
        {
            _log = log;
            _one = this;
        }

        private bool Bind()
        {
            if (_bound) return _ok;
            _bound = true;
            string missing = "";
            _cook = PartTable.FindType("Cook");
            _fire = PartTable.FindType("Fire2");
            _stew = PartTable.FindType("CookStew");
            _rack = PartTable.FindType("DryingRack");
            _identifier = PartTable.FindType("UniqueIdentifier");
            _id = _identifier != null ? _identifier.GetProperty("Id", Inst) : null;
            if (_rack == null || _id == null) _log.LogWarning("FoodKeeper: DryingRack / UniqueIdentifier.Id not found - food dried since a capture stays dried.");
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
            _potItem = _fire != null ? _fire.GetField("waterCleaningItem", Inst) : null;
            if (_potItem == null) _log.LogWarning("FoodKeeper: Fire2.waterCleaningItem not found - a pot a load throws down at its fire stays.");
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

        // `pots`: these alone, else the rest. `dry`: also those without water.
        private void Read(List<MonoBehaviour> food, List<FireFood.Piece> pieces, bool pots, bool dry = false)
        {
            food.Clear();
            pieces.Clear();
            StandStill.FoodNow(_known, _cook);
            for (int i = 0; i < _known.Count; i++)
            {
                MonoBehaviour m = _known[i];
                Transform parent = m != null ? m.transform.parent : null;
                if (parent == null || !m.gameObject.activeInHierarchy) continue;
                if (parent.GetComponentInChildren(_fire) == null || IsPot(m, parent) != pots) continue;
                FireFood.Piece p = Of(m);
                if (pots && !AsPot(m, p) && !dry) continue;
                food.Add(m);
                pieces.Add(p);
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

        // A pot without water (the game's fourth state) is none of these: left as it is.
        private bool AsPot(MonoBehaviour m, FireFood.Piece p)
        {
            string s = Convert.ToString(_status(m));
            if (s != "Cooking" && s != "Cooked" && s != "Burnt") return false;
            if (s == "Cooking") p.State = FireFood.Raw;
            p.Pot = true;
            p.CookFor = (float)_cookTime.GetValue(m);
            float age, burns;
            if (StandStill.StewAge(m, out age, out burns)) { p.Age = Math.Max(0f, age); p.BurnFor = burns; }
            else p.BurnFor = (float)_burnTime.GetValue(m);
            return true;
        }

        // Food on drying racks. A rack's script hangs beside the food, on its trigger (live: DryingRackLiteBuilt(Clone)/Trigger).
        private void ReadRacks(List<MonoBehaviour> food, List<FireFood.Piece> pieces)
        {
            food.Clear();
            pieces.Clear();
            if (_rack == null || _id == null) return;
            StandStill.FoodNow(_known, _cook);
            for (int i = 0; i < _known.Count; i++)
            {
                MonoBehaviour m = _known[i];
                Transform parent = m != null ? m.transform.parent : null;
                if (parent == null || !m.gameObject.activeInHierarchy || parent.GetComponentInChildren(_rack) == null) continue;
                if (parent.GetComponentInChildren(_fire) != null) continue;      // told as a fire's
                Component own = m.GetComponent(_identifier);
                string id = own != null ? _id.GetValue(own, null) as string : null;
                if (string.IsNullOrEmpty(id)) continue;      // not in the save
                FireFood.Piece p = Of(m);
                p.RackId = id;
                food.Add(m);
                pieces.Add(p);
            }
            _known.Clear();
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
                Read(new List<MonoBehaviour>(), pieces, false);
                List<FireFood.Piece> pots = new List<FireFood.Piece>();
                Read(new List<MonoBehaviour>(), pots, true);
                pieces.AddRange(pots);
                List<FireFood.Piece> racks = new List<FireFood.Piece>();
                ReadRacks(new List<MonoBehaviour>(), racks);
                pieces.AddRange(racks);
                return FireFood.Write(pieces);
            }
            catch (Exception ex)
            {
                _log.LogWarning("FoodKeeper: capture failed: " + ex.Message);
                return null;
            }
        }

        // --- the save a capture makes -----------------------------------------------------

        private static readonly List<MonoBehaviour> Lent = new List<MonoBehaviour>();
        private static readonly List<float> LentDone = new List<float>();

        /// Right before SerializeLevel and in its frame: the save gets each pot's SavedPotTime. TakeBackPots after it, always.
        public static void LendPots()
        {
            Lent.Clear();
            LentDone.Clear();
            if (_one == null) return;
            try { _one.Lend(); }
            catch (Exception ex) { _one._log.LogWarning("FoodKeeper: pots keep the game's own time in this capture: " + ex.Message); }
        }

        private void Lend()
        {
            if (!Bind()) return;
            List<MonoBehaviour> pots = new List<MonoBehaviour>();
            List<FireFood.Piece> pieces = new List<FireFood.Piece>();
            Read(pots, pieces, true);
            float now = Time.time;
            for (int i = 0; i < pots.Count; i++)
            {
                LentDone.Add((float)_done.GetValue(pots[i]) + now - (float)_from.GetValue(pots[i]));
                Lent.Add(pots[i]);
                _done.SetValue(pots[i], FireFood.SavedPotTime(pieces[i].State, pieces[i].Age));
                _from.SetValue(pots[i], now);      // OnSerializing adds what is between (IL)
            }
        }

        /// Their own time again, as OnSerializing would have left it.
        public static void TakeBackPots()
        {
            for (int i = 0; i < Lent.Count; i++)
            {
                if (Lent[i] == null) continue;
                _one._done.SetValue(Lent[i], LentDone[i]);
                _one._from.SetValue(Lent[i], Time.time);
            }
            Lent.Clear();
            LentDone.Clear();
        }

        // --- after a load -------------------------------------------------------------

        /// Run once the load is through. A few frames long: a new piece must have had its Start.
        public IEnumerator Restore(string line, string what)
        {
            int turn = ++_turn;
            if (line == null || !Bind()) yield break;
            yield return null;     // what the load destroyed is gone by then, what it made has woken
            if (turn != _turn) yield break;
            List<FireFood.Piece> wanted = FireFood.Parse(line), pots = FireFood.TakePots(wanted), racks = FireFood.TakeRacks(wanted);
            List<FireFood.Piece> made = new List<FireFood.Piece>();
            List<MonoBehaviour> anew = new List<MonoBehaviour>();
            string note = null;
            try { note = Put(wanted, made, anew); }
            catch (Exception ex) { _log.LogWarning("FoodKeeper: " + what + ": food not put back: " + ex.Message); }
            if (anew.Count > 0 || pots.Count > 0 || racks.Count > 0)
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
                if (turn != _turn) yield break;
                string potNote = "";
                try { potNote = PutPots(pots); }
                catch (Exception ex) { _log.LogWarning("FoodKeeper: " + what + ": pots not put back: " + ex.Message); }
                if (potNote.Length > 0) note = string.IsNullOrEmpty(note) ? potNote : note + "; " + potNote;
                string rackNote = "";
                try { rackNote = PutRacks(racks); }
                catch (Exception ex) { _log.LogWarning("FoodKeeper: " + what + ": food on racks not put back: " + ex.Message); }
                if (rackNote.Length > 0) note = string.IsNullOrEmpty(note) ? rackNote : note + "; " + rackNote;
            }
            if (!string.IsNullOrEmpty(note)) _log.LogInfo("FoodKeeper: " + what + ": " + note + ".");
        }

        private string Put(List<FireFood.Piece> wanted, List<FireFood.Piece> made, List<MonoBehaviour> anew)
        {
            List<MonoBehaviour> food = new List<MonoBehaviour>();
            List<FireFood.Piece> live = new List<FireFood.Piece>();
            Read(food, live, false);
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

        private string PutPots(List<FireFood.Piece> wanted)
        {
            if (wanted.Count == 0) return "";
            List<MonoBehaviour> there = new List<MonoBehaviour>();
            List<FireFood.Piece> live = new List<FireFood.Piece>();
            Read(there, live, true);
            int[] of = FireFood.Match(wanted, live);
            int set = 0, further = 0, none = 0;
            for (int i = 0; i < of.Length; i++)
            {
                if (of[i] < 0) { none++; continue; }
                if (!FireFood.CanBecome(live[of[i]].State, wanted[i].State)) { further++; continue; }
                MonoBehaviour pot = there[of[i]];
                _cookTime.SetValue(pot, wanted[i].CookFor);
                _burnTime.SetValue(pot, wanted[i].BurnFor);
                StandStill.ForgetStew(pot);
                Times(pot, wanted[i], live[of[i]].State);
                set++;
            }
            return FireFood.DescribePots(set, further, none);
        }

        // --- food on a drying rack ---------------------------------------------------------

        /// Before a load in place deletes anything: what dried since the capture. The load makes it anew once it is gone, if the save has it.
        /// `ids`: each one's id in the save, in the same order.
        public static List<GameObject> DriedSince(List<string> ids)
        {
            List<GameObject> gone = new List<GameObject>();
            string line = AtCapture;
            AtCapture = null;
            if (_one == null || string.IsNullOrEmpty(line)) return gone;
            try { _one.FindDried(FireFood.TakeRacks(FireFood.Parse(line)), gone, ids); }
            catch (Exception ex) { gone.Clear(); ids.Clear(); _one._log.LogWarning("FoodKeeper: food dried since the capture stays dried: " + ex.Message); }
            return gone;
        }

        private void FindDried(List<FireFood.Piece> wanted, List<GameObject> into, List<string> ids)
        {
            if (wanted.Count == 0 || !Bind()) return;
            List<MonoBehaviour> there = new List<MonoBehaviour>();
            List<FireFood.Piece> live = new List<FireFood.Piece>();
            ReadRacks(there, live);
            List<int> on = FireFood.FurtherOn(wanted, live);
            for (int i = 0; i < on.Count; i++)
            {
                into.Add(there[on[i]].gameObject);
                ids.Add(live[on[i]].RackId);
            }
        }

        private string PutRacks(List<FireFood.Piece> wanted)
        {
            if (wanted.Count == 0) return "";
            List<MonoBehaviour> there = new List<MonoBehaviour>();
            List<FireFood.Piece> live = new List<FireFood.Piece>();
            ReadRacks(there, live);
            int[] of = FireFood.MatchRacks(wanted, live);
            int set = 0, further = 0, none = 0;
            for (int i = 0; i < of.Length; i++)
            {
                if (of[i] < 0) { none++; continue; }
                if (!FireFood.CanBecome(live[of[i]].State, wanted[i].State)) { further++; continue; }
                Times(there[of[i]], wanted[i], live[of[i]].State);
                set++;
            }
            return FireFood.DescribeRacks(set, further, none);
        }

        // --- a pot the load throws down ----------------------------------------------------

        /// Before a load in place deletes anything.
        public static void LoadBegins()
        {
            PotPlaces.Clear();
            if (_one == null) return;
            try { _one.NotePots(); }
            catch (Exception ex) { PotPlaces.Clear(); _one._log.LogWarning("FoodKeeper: pots not noted before the load: " + ex.Message); }
        }

        private void NotePots()
        {
            if (!Bind() || _potItem == null) return;
            List<MonoBehaviour> pots = new List<MonoBehaviour>();
            Read(pots, new List<FireFood.Piece>(), true, true);
            if (pots.Count == 0) return;
            object item = _potItem.GetValue(pots[0].transform.parent.GetComponentInChildren(_fire));
            FieldInfo id = item != null ? item.GetType().GetField("_itemId", Inst) : null;
            if (id == null || id.FieldType != typeof(int))
            {
                _log.LogWarning("FoodKeeper: a pot's item number not readable - one the load throws down stays.");
                return;
            }
            _potId = (int)id.GetValue(item);
            GameObject probe = new GameObject("ForestOverlay pot mark");
            _potMark = probe.GetInstanceID();
            UnityEngine.Object.Destroy(probe);
            for (int i = 0; i < pots.Count; i++) PotPlaces.Add(pots[i].transform.position);
        }

        /// Run once a load in place is through: a few looks within a second of real time, for a replay may stand still.
        public IEnumerator SweepLate()
        {
            int mark = _potMark;
            float from = Time.realtimeSinceStartup;
            for (int i = 0; i < SweepAt.Length; i++)
            {
                do
                {
                    yield return null;
                    if (PotPlaces.Count == 0 || mark != _potMark) yield break;      // another load has begun
                } while (Time.realtimeSinceStartup - from < SweepAt[i]);
                SweepPots();
            }
            PotPlaces.Clear();
        }

        /// Another world is loaded: none of them is there.
        public static void NoPots() { PotPlaces.Clear(); }

        /// What the load threw down of them so far.
        public static void SweepPots()
        {
            if (_one == null || PotPlaces.Count == 0) return;
            try
            {
                int n = PickupKeeper.RemoveSince(_potMark, _potId, PotPlaces, PotFalls);
                if (n > 0) _one._log.LogInfo("FoodKeeper: " + n + " pot(s) thrown down by the load at their fire, taken away.");
            }
            catch (Exception ex) { PotPlaces.Clear(); _one._log.LogWarning("FoodKeeper: a pot the load threw down stays: " + ex.Message); }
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
            Times(food, p, now);
        }

        private void Times(MonoBehaviour food, FireFood.Piece p, char now)
        {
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
