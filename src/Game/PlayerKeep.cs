using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The player's state as a start state restore left it, for Keep loaded
    // (T-0212): taken right after the real restore, put back on each cheap
    // restart (author, 2026-10-10: "Player + endgame movers").
    //
    // THE GAME (live, bridge 2026-10-10, v0.24.270): PlayerStats fields
    // Health, HealthTarget, Stamina (+ setStamina(float), which keeps the
    // FSM's copy in step), Energy, Fullness, Thirst; PlayerInventory
    // _possessedItems (List<InventoryItem>: _itemId, _amount), AddItem(id,
    // amount, preventAutoEquip, fromCraftingCog, properties), RemoveItem(id,
    // amount, allowAmountOverflow, shouldEquipPrevious). Logs (item 78) are
    // not in the list (LogStore). The held items come back from the start
    // state file (SavestateBridge.ReEquip), not from here.
    //
    // A replay takes the stats and the items before WATCH restores the spot's
    // start and puts them back with the runner (author, 2026-12-22: "noclip +
    // replay shouldn't refill your health"; "of course you'd get your own
    // inventory back"; the coordinator's reading 2026-12-22: the whole of it,
    // carried logs and bag upgrades too).
    //
    // Bag upgrades are InventoryItem._maxAmountBonus, set back (replay only)
    // with the game's own PlayerInventory.SetMaxAmountBonus(id, bonus), which
    // sets one item's bonus and leaves its _amount (game-notes *Bag upgrades*).
    // Never FixMaxAmountBonuses, which re-applies every owned stat effect.
    //
    // Logs are not an inventory item (game-notes *Logs*): LogControler._logs,
    // set back by its own Lift() / PutDown(false, false, false, null), one
    // log each, so the model, the weapon put away and the animator follow the
    // game's own steps (with Logs in the inventory on, Lift stores one).
    // ------------------------------------------------------------------
    public sealed class PlayerKeep
    {
        private static readonly string[] StatNames = { "Health", "HealthTarget", "Energy", "Fullness", "Thirst" };

        // The rest of the watcher's own numbers a loaded start replaces (T-2511), by the names a save holds them
        // under (docs/game-notes.md *What a new game's save holds*). Left out: DaySurvived and NextSleepTime,
        // which go with the start's clock, and AirBreathing, whose flags the rebreather's own effect sets.
        private static readonly string[] OwnNames =
        {
            "BatteryCharge", "Starvation", "StarvationCurrentDuration", "Fuel", "hairSprayFuel", "Skills", "Sanity",
            "PhysicalStrength", "Calories"
        };
        private OwnValues _own;        // a replay's WATCH only (views)
        private FieldInfo _quickField;  // PlayerInventory._quickSelectItemIds, int[4]
        private int[] _quick;           // the items on keys 1 to 4

        private bool _resolved;
        private FieldInfo[] _stats;
        private FieldInfo _stamina;
        private MethodInfo _setStamina;
        private FieldInfo _possessed, _itemId, _amount;
        private MethodInfo _addItem, _removeItem;
        private MethodInfo _setBonus;   // PlayerInventory.SetMaxAmountBonus(int, int)
        private FieldInfo _bonusField;  // InventoryItem._maxAmountBonus
        private Dictionary<int, int> _bonus;   // item id -> _maxAmountBonus at Take
        private Dictionary<int, List<object>> _viewProps;   // item id -> its owned views' ItemProperties clones, in list order
        private Dictionary<int, List<MeatClock.Left?>> _meat;   // beside _viewProps: how long each piece of meat still has
        private float _meatBack = -1f;   // the game's time at its first put-back; -1: none yet
        private float _meatGone;         // seconds it had by then already gone on from an earlier one
        private FieldInfo _viewsCache;          // PlayerInventory._inventoryItemViewsCache (id -> List<InventoryItemView>)
        private PropertyInfo _viewPropsProp;    // InventoryItemView.Properties
        private FieldInfo _viewPropsField;      // ... when a field
        private PropertyInfo _viewBonus;        // InventoryItemView.ActiveBonus (its setter also sets the material)
        private PropertyInfo _propsBonus;       // ItemProperties.ActiveBonus, when a property
        private FieldInfo _propsBonusField;     // ItemProperties._activeBonus (the IL read names this field)
        private MethodInfo _propsClone, _propsCopy;   // ItemProperties.Clone(), Copy(ItemProperties)
        private MethodInfo _amountOf;   // AmountOf(id, allowFallback): counts the held item too (game-notes *Counting an item*)

        private float[] _values;
        private float _staminaValue;
        private Dictionary<int, int> _items;
        private int _logsKept = -1;            // LogControler._logs; -1 = not taken

        private PropertyInfo _logsProp;        // PlayerInventory.Logs
        private FieldInfo _logsCount;          // LogControler._logs
        private MethodInfo _lift, _putDown;    // LogControler.Lift(), PutDown(fake, drop, equipPrevious, preSpawned)

        /// Counts the times any of these put stats back (a Keep loaded restart does before it says so).
        public static int Restores { get; private set; }

        public bool Has { get { return _values != null; } }

        public void Forget() { _values = null; _items = null; _bonus = null; _viewProps = null; _meat = null; _logsKept = -1; _quick = null; _own = null; }

        private bool Resolve()
        {
            if (_resolved) return _stats != null;
            _resolved = true;
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type stats = GameBridge.FindGameType("PlayerStats");
            Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
            Type item = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItem");
            if (stats == null || inv == null || item == null) return false;

            FieldInfo[] f = new FieldInfo[StatNames.Length];
            for (int i = 0; i < f.Length; i++)
            {
                f[i] = stats.GetField(StatNames[i], inst);
                if (f[i] == null || f[i].FieldType != typeof(float)) return false;
            }
            _stamina = stats.GetField("Stamina", inst);
            _setStamina = stats.GetMethod("setStamina", inst, null, new[] { typeof(float) }, null);
            _possessed = inv.GetField("_possessedItems", inst);
            _itemId = item.GetField("_itemId", inst);
            _amount = item.GetField("_amount", inst);
            foreach (MethodInfo m in inv.GetMethods(inst))
            {
                if (m.Name == "AddItem" && m.GetParameters().Length == 5) _addItem = m;
                else if (m.Name == "RemoveItem" && m.GetParameters().Length == 4) _removeItem = m;
            }
            // Optional: without it keys 1 to 4 stay the start's.
            _quickField = inv.GetField("_quickSelectItemIds", inst);
            _amountOf = inv.GetMethod("AmountOf", inst, null, new[] { typeof(int), typeof(bool) }, null);
            // Optional: without them the bag upgrades stay the start's, and the note says so.
            _setBonus = inv.GetMethod("SetMaxAmountBonus", inst, null, new[] { typeof(int), typeof(int) }, null);
            _bonusField = item.GetField("_maxAmountBonus", inst);
            // An item's own upgrade (ActiveBonus: sticky, burning, poison...) sits on each owned view's
            // Properties, which counts never touch; set back as ActiveBonusMassSaver loads it (I-0616).
            _viewsCache = inv.GetField("_inventoryItemViewsCache", inst);
            Type view = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItemView");
            if (view != null)
            {
                _viewPropsProp = view.GetProperty("Properties", inst);
                if (_viewPropsProp == null) _viewPropsField = view.GetField("Properties", inst);
                _viewBonus = view.GetProperty("ActiveBonus", inst);
                if (_viewBonus != null && !_viewBonus.CanWrite) _viewBonus = null;
                Type props = _viewPropsProp != null ? _viewPropsProp.PropertyType : _viewPropsField != null ? _viewPropsField.FieldType : null;
                if (props != null)
                {
                    _propsBonus = props.GetProperty("ActiveBonus", inst);
                    if (_propsBonus != null && !_propsBonus.CanRead) _propsBonus = null;
                    _propsBonusField = props.GetField("_activeBonus", inst);
                    _propsClone = props.GetMethod("Clone", inst, null, Type.EmptyTypes, null);
                    _propsCopy = props.GetMethod("Copy", inst, null, new[] { props }, null);
                }
            }
            if (_bonusField != null && _bonusField.FieldType != typeof(int)) _bonusField = null;
            // Optional: without them the logs stay as they are, and the note says so.
            _logsProp = inv.GetProperty("Logs", inst);
            Type logs = GameBridge.FindGameType("TheForest.Items.Special.LogControler");
            if (logs != null)
            {
                _logsCount = logs.GetField("_logs", inst);
                if (_logsCount != null && _logsCount.FieldType != typeof(int)) _logsCount = null;
                _lift = logs.GetMethod("Lift", inst, null, Type.EmptyTypes, null);
                // PutDown(bool fake, bool drop, bool equipPrevious, GameObject preSpawned): live read on the PC, 2026-12-23.
                _putDown = logs.GetMethod("PutDown", inst, null, new[] { typeof(bool), typeof(bool), typeof(bool), typeof(UnityEngine.GameObject) }, null);
            }
            if (_stamina == null || _possessed == null || _itemId == null || _amount == null ||
                _addItem == null || _removeItem == null) return false;
            _stats = f;
            return true;
        }

        private static object Stats() { return Live(GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Stats")); }
        private static object Inventory() { return Live(GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory")); }

        private static object Live(object o)
        {
            UnityEngine.Object u = o as UnityEngine.Object;
            return u != null ? o : null;
        }

        /// Takes the live player's state; a note when it could not.
        public string Take() { return Take(true, false); }

        /// Take, with each owned item view's own upgrade too (a replay's WATCH: only its put-back,
        /// RestoreItems, sets them back; Keep loaded never needs them).
        public string TakeWithViews() { return Take(true, true); }

        /// Health, stamina, energy, food and water alone: Restore leaves the items as they are then.
        public string TakeStats() { return Take(false, false); }

        private string Take(bool items, bool views)
        {
            Forget();
            if (!Resolve()) return "player: PlayerStats / PlayerInventory members not found";
            object stats = Stats(), inv = Inventory();
            if (stats == null || inv == null) return "player: no live player";
            try
            {
                float[] v = new float[_stats.Length];
                for (int i = 0; i < v.Length; i++) v[i] = (float)_stats[i].GetValue(stats);
                _staminaValue = (float)_stamina.GetValue(stats);
                if (v[0] <= 0f) return "player: no health to keep";   // dying: never put back
                _items = items ? Items(inv) : null;
                if (items) { _logsKept = LogsOf(inv); _bonus = Bonuses(inv); }
                _values = v;
                if (!views) return "";
                // Each its own try: a failure here never costs the stats and the bag.
                string lost = TakeOwn(stats, inv);
                try { _viewProps = ViewProps(inv, _items); }
                catch (Exception ex) { _viewProps = null; return lost + "item upgrades not kept (" + (ex.InnerException ?? ex).Message + "); the stats and the bag are"; }
                _meatGone = 0f;
                _meatBack = -1f;
                try { _meat = Meat(inv); }
                catch (Exception ex) { _meat = null; return lost + "the meat's time not kept (" + (ex.InnerException ?? ex).Message + "); the bag is"; }
                return lost.TrimEnd(' ', ';');
            }
            catch (Exception ex) { return "player: taking failed (" + ex.Message + ")"; }
        }

        // Quick slots and the other stats; what could not be kept, ending "; ".
        private string TakeOwn(object stats, object inv)
        {
            try
            {
                int[] quick = _quickField != null ? _quickField.GetValue(inv) as int[] : null;
                _quick = quick != null ? (int[])quick.Clone() : null;
                OwnValues own = new OwnValues();
                string missing = own.Take(stats, OwnNames);
                _own = own;
                if (_quick == null) missing += (missing.Length > 0 ? ", " : "") + "quick slots";
                return missing.Length > 0 ? "not found, so not kept: " + missing + "; " : "";
            }
            catch (Exception ex) { return "quick slots or other stats not kept (" + (ex.InnerException ?? ex).Message + "); "; }
        }

        /// Keys 1 to 4 as taken, into the game's own array (its writers are element stores too). After the
        /// counts: adding an item puts a weapon on the first empty key by itself.
        private string SetQuick(object inv)
        {
            int[] now = _quick != null && _quickField != null ? _quickField.GetValue(inv) as int[] : null;
            if (now == null) return "";
            int changed = 0;
            for (int i = 0; i < now.Length && i < _quick.Length; i++)
            {
                if (now[i] == _quick[i]) continue;
                now[i] = _quick[i];
                changed++;
            }
            return changed > 0 ? changed + " quick slot(s) set back" : "";
        }

        private Dictionary<int, int> Items(object inv)
        {
            Dictionary<int, int> d = new Dictionary<int, int>();
            IList list = _possessed.GetValue(inv) as IList;
            if (list == null) return d;
            for (int i = 0; i < list.Count; i++)
            {
                object it = list[i];
                if (it == null) continue;
                int id = (int)_itemId.GetValue(it);
                if (_amountOf != null)
                {
                    // A held item reads _amount 0 in the list (game-notes *Phantom entries*): the game's own count.
                    if (!d.ContainsKey(id)) d[id] = (int)_amountOf.Invoke(inv, new object[] { id, false });
                    continue;
                }
                int n = (int)_amount.GetValue(it), had;
                d.TryGetValue(id, out had);
                d[id] = had + n;
            }
            return d;
        }

        /// The items `from` still has to put back, instead of the ones taken here (a replay begun
        /// before the one before it had given the watcher's bag back).
        public void ItemsOf(PlayerKeep from) { _items = from._items; _bonus = from._bonus; _viewProps = from._viewProps; _meat = from._meat; _meatGone = from.MeatGone; _meatBack = -1f; _logsKept = from._logsKept; _quick = from._quick; }

        /// The taken items alone, to be put back later (RestoreItems), while this one keeps the stats;
        /// null when no items were taken.
        public PlayerKeep ItemsOnly()
        {
            if (_items == null) return null;
            PlayerKeep k = new PlayerKeep();
            k._items = _items;
            k._logsKept = _logsKept;
            k._bonus = _bonus;
            k._viewProps = _viewProps;
            k._meat = _meat;
            k._meatGone = _meatGone;
            k._quick = _quick;
            _quick = null;
            _bonus = null;
            _viewProps = null;
            _meat = null;
            _items = null;
            _logsKept = -1;
            return k;
        }

        /// The stats alone (the items are left as they are).
        public string RestoreStats()
        {
            Dictionary<int, int> items = _items;
            _items = null;
            try { return Restore(); }
            finally { _items = items; }
        }

        /// The item counts alone, set back to the taken ones (a replay's put-back: after the hands
        /// are emptied, before they are filled, SavestateBridge.HandsBack).
        public string RestoreItems()
        {
            if (_items == null) return "items: nothing taken";
            if (!Resolve()) return "items: PlayerInventory members not found";
            object inv = Inventory();
            if (inv == null) return "items: no live player";
            try
            {
                // Upgrades first (a bigger bag takes the counts), the counts (adding or removing a pouch
                // moves its bonus by itself), the upgrades again (set, not added: exact), and the counts
                // once more when the first pass was refused.
                int bonuses = SetBonuses(inv);
                string note = SetItems(inv);
                int again = SetBonuses(inv);
                if (again > 0 && note.IndexOf("refused", StringComparison.Ordinal) >= 0) note = SetItems(inv);
                if (_bonus != null && (_setBonus == null || _bonusField == null)) note += ", bag upgrades not set back (SetMaxAmountBonus not found)";
                else if (bonuses + again > 0) note += ", " + (bonuses + again) + " bag upgrade(s) set back";
                string own = SetQuick(inv);
                if (own.Length > 0) note += ", " + own;
                // After the last count pass: a removed food view resets its own (OnItemRemoved).
                try { own = SetViewProps(inv); }
                catch (Exception ex) { own = "item upgrades not set back (" + (ex.InnerException ?? ex).Message + ")"; }
                if (own.Length > 0) note += ", " + own;
                // Last: the steps above set its clock anew from the item, which knows its age only as of the last save or load.
                if (_meatBack < 0f) _meatBack = UnityEngine.Time.time;
                try { own = SetMeat(inv, false); }
                catch (Exception ex) { own = "the meat's time not set back (" + (ex.InnerException ?? ex).Message + ")"; }
                if (own.Length > 0) note += ", " + own;
                return note;
            }
            catch (Exception ex) { return "items: putting back failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        private object PropsOf(object view)
        {
            return _viewPropsProp != null ? _viewPropsProp.GetValue(view, null) : _viewPropsField.GetValue(view);
        }

        private bool ViewPropsBound
        {
            get { return _viewsCache != null && (_viewPropsProp != null || _viewPropsField != null) && _viewBonus != null && (_propsBonus != null || _propsBonusField != null) && _propsClone != null && _propsCopy != null; }
        }

        private object PropsBonus(object props)
        {
            return _propsBonusField != null ? _propsBonusField.GetValue(props) : _propsBonus.GetValue(props, null);
        }

        /// `value` as the view's ActiveBonus type (the two may be different enums or an int).
        private object AsViewBonus(object value)
        {
            Type t = _viewBonus.PropertyType;
            if (value == null || t.IsInstanceOfType(value)) return value;
            int n = Convert.ToInt32(value);
            return t.IsEnum ? Enum.ToObject(t, n) : Convert.ChangeType(n, t);
        }

        /// The owned views' properties, cloned, per item id: the first `count` views of its list (the
        /// owned ones, ToggleInventoryItemView), in list order as the game's own save takes them.
        private Dictionary<int, List<object>> ViewProps(object inv, Dictionary<int, int> counts)
        {
            if (counts == null) return null;
            if (!ViewPropsBound) return new Dictionary<int, List<object>>();   // the put-back's note names the absence
            IDictionary cache = _viewsCache.GetValue(inv) as IDictionary;
            if (cache == null) return null;
            Dictionary<int, List<object>> d = new Dictionary<int, List<object>>();
            foreach (KeyValuePair<int, int> c in counts)
            {
                if (c.Value <= 0 || !cache.Contains(c.Key)) continue;
                IList views = cache[c.Key] as IList;
                if (views == null) continue;
                List<object> kept = new List<object>();
                for (int i = 0; i < views.Count && i < c.Value; i++)
                {
                    object v = views[i];
                    object props = (v as UnityEngine.Object) != null ? PropsOf(v) : null;
                    kept.Add(props != null ? _propsClone.Invoke(props, null) : null);   // virtual: food keeps its decay
                }
                if (kept.Count > 0) d[c.Key] = kept;
            }
            return d;
        }

        /// Beside _viewProps, by item id and index; null for what never turns.
        private Dictionary<int, List<MeatClock.Left?>> Meat(object inv)
        {
            IDictionary cache = _viewProps != null && _viewsCache != null ? _viewsCache.GetValue(inv) as IDictionary : null;
            if (cache == null) return null;
            Dictionary<object, MeatClock.Left> now = MeatClock.Read();
            Dictionary<int, List<MeatClock.Left?>> d = new Dictionary<int, List<MeatClock.Left?>>();
            if (now.Count == 0) return d;
            foreach (KeyValuePair<int, List<object>> kv in _viewProps)
            {
                IList views = cache[kv.Key] as IList;
                List<MeatClock.Left?> kept = null;
                for (int i = 0; views != null && i < views.Count && i < kv.Value.Count; i++)
                {
                    MeatClock.Left l;
                    if (views[i] == null || !now.TryGetValue(views[i], out l)) continue;
                    if (kept == null) kept = new List<MeatClock.Left?>();
                    while (kept.Count < i) kept.Add(null);
                    kept.Add(l);
                }
                if (kept != null) d[kv.Key] = kept;
            }
            return d;
        }

        /// Once the hands are filled: a piece of meat put in one has started its stage anew.
        public string MeatAgain()
        {
            if (_meatBack < 0f || _meat == null || _meat.Count == 0) return "";
            try
            {
                object inv = Inventory();
                if (inv != null) SetMeat(inv, true);
                return "";
            }
            catch (Exception ex) { return "the meat's time not set again (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        // Seconds since the watcher's bag was first given back; a replay's own don't count.
        private float MeatGone { get { return _meatGone + (_meatBack >= 0f ? UnityEngine.Time.time - _meatBack : 0f); } }

        private string SetMeat(object inv, bool again)
        {
            IDictionary cache = _meat != null && _meat.Count > 0 ? _viewsCache.GetValue(inv) as IDictionary : null;
            if (cache == null) return "";
            Dictionary<object, MeatClock.Left> want = new Dictionary<object, MeatClock.Left>();
            foreach (KeyValuePair<int, List<MeatClock.Left?>> kv in _meat)
            {
                IList views = cache.Contains(kv.Key) ? cache[kv.Key] as IList : null;
                for (int i = 0; views != null && i < views.Count && i < kv.Value.Count; i++)
                    if (kv.Value[i].HasValue && views[i] != null) want[views[i]] = kv.Value[i].Value;
            }
            int not = MeatClock.Write(want, MeatGone, again);
            string note = want.Count > not ? want.Count - not + " piece(s) of meat as old as before" : "";
            return not > 0 ? note + (note.Length > 0 ? ", " : "") + not + " without a clock" : note;
        }

        /// Each owned view's properties back by index (Copy(null) clears to none), then its ActiveBonus
        /// through the view's setter, which also sets the arrow's material. "" when nothing changed.
        private string SetViewProps(object inv)
        {
            if (_viewProps == null) return "";
            if (!ViewPropsBound) return "item upgrades not set back (InventoryItemView.Properties / ActiveBonus not found)";
            IDictionary cache = _viewsCache.GetValue(inv) as IDictionary;
            if (cache == null) return "";
            int changed = 0, failed = 0;
            string error = null;
            foreach (KeyValuePair<int, List<object>> kv in _viewProps)
            {
                if (!cache.Contains(kv.Key)) continue;
                IList views = cache[kv.Key] as IList;
                if (views == null) continue;
                // Only the views owned now (a refused count leaves fewer).
                int owned = _amountOf != null ? (int)_amountOf.Invoke(inv, new object[] { kv.Key, false }) : kv.Value.Count;
                for (int i = 0; i < views.Count && i < kv.Value.Count && i < owned; i++)
                {
                    object v = views[i];
                    if ((v as UnityEngine.Object) == null) continue;
                    try
                    {
                        object props = PropsOf(v);
                        if (props == null) continue;
                        object before = PropsBonus(props);
                        _propsCopy.Invoke(props, new object[] { kv.Value[i] });
                        object now = PropsBonus(props);
                        _viewBonus.SetValue(v, AsViewBonus(now), null);
                        if (Convert.ToInt32(before) != Convert.ToInt32(now)) changed++;
                    }
                    catch (Exception ex) { failed++; error = (ex.InnerException ?? ex).Message; }
                }
            }
            string note = changed > 0 ? changed + " item upgrade(s) set back" : "";
            if (failed > 0) note += (note.Length > 0 ? ", " : "") + failed + " item upgrade(s) not set back (" + error + ")";
            return note;
        }

        private Dictionary<int, int> Bonuses(object inv)
        {
            Dictionary<int, int> d = new Dictionary<int, int>();
            if (_bonusField == null) return d;
            IList list = _possessed.GetValue(inv) as IList;
            if (list == null) return d;
            for (int i = 0; i < list.Count; i++)
            {
                object it = list[i];
                if (it == null) continue;
                int b = (int)_bonusField.GetValue(it);
                if (b != 0) d[(int)_itemId.GetValue(it)] = b;
            }
            return d;
        }

        /// Each item's bonus to the taken one (0 for an item without one then); the calls made.
        /// An id taken with a bonus and no entry now gets one with _amount 0 (the game's own way).
        private int SetBonuses(object inv)
        {
            if (_bonus == null || _setBonus == null || _bonusField == null) return 0;
            Dictionary<int, int> now = Bonuses(inv);
            List<KeyValuePair<int, int>> calls = new List<KeyValuePair<int, int>>();
            foreach (KeyValuePair<int, int> want in _bonus)
            {
                int have;
                now.TryGetValue(want.Key, out have);
                if (have != want.Value) calls.Add(new KeyValuePair<int, int>(want.Key, want.Value));
            }
            foreach (KeyValuePair<int, int> extra in now)
                if (!_bonus.ContainsKey(extra.Key)) calls.Add(new KeyValuePair<int, int>(extra.Key, 0));
            for (int i = 0; i < calls.Count; i++) _setBonus.Invoke(inv, new object[] { calls[i].Key, calls[i].Value });
            return calls.Count;
        }

        /// Logs carried beyond the taken count put down (a replay's put-back, before the hands are
        /// filled: Equip reads HasLogs). "" when there is nothing to do.
        /// `toEquip`: something is put on after this, so all of them (HandPlan.LogsBefore, T-2510).
        public string LogsDown(bool toEquip) { return Logs(false, HandPlan.LogsBefore(_logsKept, toEquip, LogStore.Active)); }

        /// Logs up to the taken count lifted (once the hands are filled). "" when nothing to do.
        public string LogsUp() { return Logs(true, _logsKept); }

        /// The logs alone: true when some are carried (a restore's own equip puts them down and up again, T-2510).
        public bool TakeLogs()
        {
            Forget();
            object inv = Resolve() ? Inventory() : null;
            if (inv != null) _logsKept = LogsOf(inv);
            return _logsKept > 0;
        }

        /// `n` logs are to be carried: true when fewer are now, and LogsUp then lifts them (T-2514).
        public bool WantLogs(int n)
        {
            if (n > _logsKept) _logsKept = n;
            return LogsShort();
        }

        /// Fewer logs are carried than are to be.
        public bool LogsShort()
        {
            if (_logsKept <= 0 || !Resolve()) return false;
            object inv = Inventory();
            int now = inv != null ? LogsOf(inv) : -1;
            return now >= 0 && now < _logsKept;
        }

        /// Logs were taken carried and some are carried now (the hands' put-away memory then belongs
        /// to the taken state, whether or not a Lift ran).
        public bool CarriesTakenLogs()
        {
            if (_logsKept <= 0 || !Resolve()) return false;
            object inv = Inventory();
            return inv != null && LogsOf(inv) > 0;
        }

        private string Logs(bool up, int to)
        {
            if (_logsKept < 0) return "";
            if (!Resolve()) return "logs: PlayerInventory members not found";
            object inv = Inventory();
            if (inv == null) return "logs: no live player";
            return SetLogs(inv, up, to);
        }

        private object LogsController(object inv)
        {
            if (_logsProp == null || _logsCount == null) return null;
            return Live(_logsProp.GetValue(inv, null));
        }

        private int LogsOf(object inv)
        {
            object c = LogsController(inv);
            return c != null ? (int)_logsCount.GetValue(c) : -1;
        }

        /// The carried logs toward `to` (`up`: Lifts only; else PutDowns only), one at a time (the game's own
        /// steps: the model, the weapon put away, the animator). "" when there is nothing to do.
        private string SetLogs(object inv, bool up, int to)
        {
            if (_logsKept < 0) return "";
            object c = LogsController(inv);
            if (c == null) return "logs not set back (LogControler not found)";
            try
            {
                int was = (int)_logsCount.GetValue(c);
                if (up ? was >= to : was <= to) return "";   // nothing to do this way
                if ((up ? _lift : _putDown) == null) return "logs not set back (LogControler." + (up ? "Lift" : "PutDown") + " not found)";
                // With Logs in the inventory on, _logs is the stored count (cap up to 99): one call a log.
                for (int guard = 0; guard < 256; guard++)
                {
                    int have = (int)_logsCount.GetValue(c);
                    if (have == to || (have < to) != up) break;
                    if (up) _lift.Invoke(c, null);
                    else _putDown.Invoke(c, new object[] { false, false, false, null });
                    if ((int)_logsCount.GetValue(c) == have) break;   // refused (swimming, a sled...): no retries
                }
                int now = (int)_logsCount.GetValue(c);
                bool missing = up ? now < to : now > to;
                if (was == now && !missing) return "";
                return "logs " + was + " -> " + now + (missing ? " (wanted " + to + ", the game refused)" : "");
            }
            catch (Exception ex) { return "logs not set back (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        private string SetItems(object inv)
        {
            Dictionary<int, int> now = Items(inv);
            int changed = 0, failed = 0;
            foreach (KeyValuePair<int, int> want in _items)
            {
                int have;
                now.TryGetValue(want.Key, out have);
                if (have == want.Value) continue;
                changed++;
                if (!Change(inv, want.Key, want.Value - have)) failed++;
            }
            foreach (KeyValuePair<int, int> extra in now)
            {
                if (_items.ContainsKey(extra.Key) || extra.Value == 0) continue;
                changed++;
                if (!Change(inv, extra.Key, -extra.Value)) failed++;
            }
            return changed + " item(s) set back" + (failed > 0 ? " (" + failed + " refused)" : "");
        }

        /// Puts the taken state back; the note for the restart's line.
        public string Restore()
        {
            if (_values == null) return "player: nothing taken";
            object stats = Stats(), inv = Inventory();
            if (stats == null || inv == null) return "player: no live player";
            try
            {
                Restores++;
                for (int i = 0; i < _stats.Length; i++) _stats[i].SetValue(stats, _values[i]);
                if (_setStamina != null) _setStamina.Invoke(stats, new object[] { _staminaValue });
                else _stamina.SetValue(stats, _staminaValue);

                string note = "player: health " + _values[0].ToString("0") + ", stamina " + _staminaValue.ToString("0");
                try
                {
                    int own = _own != null ? _own.Put(stats) : 0;
                    if (own > 0) note += ", " + own + " other value(s) (battery, strength...)";
                }
                catch (Exception ex) { note += ", the other values not set back (" + (ex.InnerException ?? ex).Message + ")"; }
                if (_items == null) return note;
                return note + ", " + SetItems(inv);
            }
            catch (Exception ex) { return "player: putting back failed (" + ex.Message + ")"; }
        }

        private bool Change(object inv, int id, int by)
        {
            object ok = by > 0
                ? _addItem.Invoke(inv, new object[] { id, by, true, false, null })
                : _removeItem.Invoke(inv, new object[] { id, -by, false, false });
            return ok is bool && (bool)ok;
        }
    }
}
