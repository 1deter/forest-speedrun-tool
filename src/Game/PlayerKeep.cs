using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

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
    // Bag upgrades are InventoryItem._maxAmountBonus (game-notes *Inventory*),
    // written on the entry, before the counts so a bigger bag takes them.
    // Logs are not an inventory item (game-notes *Logs*): LogControler._logs,
    // set back by its own Lift() / PutDown(false, false, false, false), one
    // log each, so the model, the weapon put away and the animator follow the
    // game's own steps (with Logs in the inventory on, Lift stores one).
    // ------------------------------------------------------------------
    public sealed class PlayerKeep
    {
        private static readonly string[] StatNames = { "Health", "HealthTarget", "Energy", "Fullness", "Thirst" };

        private bool _resolved;
        private FieldInfo[] _stats;
        private FieldInfo _stamina;
        private MethodInfo _setStamina;
        private FieldInfo _possessed, _itemId, _amount;
        private MethodInfo _addItem, _removeItem;
        private MethodInfo _amountOf;   // AmountOf(id, allowFallback): counts the held item too (game-notes *Counting an item*)

        private float[] _values;
        private float _staminaValue;
        private Dictionary<int, int> _items;
        private Dictionary<int, int> _bonus;   // item id -> _maxAmountBonus
        private int _logsKept = -1;            // LogControler._logs; -1 = not taken

        private FieldInfo _maxBonus;           // InventoryItem._maxAmountBonus
        private PropertyInfo _logsProp;        // PlayerInventory.Logs
        private FieldInfo _logsCount;          // LogControler._logs
        private MethodInfo _lift, _putDown;    // LogControler.Lift(), PutDown(fake, drop, equipPrevious, preSpawned)

        public bool Has { get { return _values != null; } }

        public void Forget() { _values = null; _items = null; _bonus = null; _logsKept = -1; }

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
            _amountOf = inv.GetMethod("AmountOf", inst, null, new[] { typeof(int), typeof(bool) }, null);
            // Optional: without them the bag upgrades or the logs stay as they are, and the note says so.
            _maxBonus = item.GetField("_maxAmountBonus", inst);
            if (_maxBonus != null && _maxBonus.FieldType != typeof(int)) _maxBonus = null;
            _logsProp = inv.GetProperty("Logs", inst);
            Type logs = GameBridge.FindGameType("TheForest.Items.Special.LogControler");
            if (logs != null)
            {
                _logsCount = logs.GetField("_logs", inst);
                if (_logsCount != null && _logsCount.FieldType != typeof(int)) _logsCount = null;
                _lift = logs.GetMethod("Lift", inst, null, Type.EmptyTypes, null);
                _putDown = logs.GetMethod("PutDown", inst, null, new[] { typeof(bool), typeof(bool), typeof(bool), typeof(bool) }, null);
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
        public string Take() { return Take(true); }

        /// Health, stamina, energy, food and water alone: Restore leaves the items as they are then.
        public string TakeStats() { return Take(false); }

        private string Take(bool items)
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
                if (items)
                {
                    _bonus = Bonuses(inv);
                    _logsKept = LogsOf(inv);
                }
                _values = v;
                return "";
            }
            catch (Exception ex) { return "player: taking failed (" + ex.Message + ")"; }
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

        /// The taken items alone, to be put back later (RestoreItems), while this one keeps the stats;
        /// null when no items were taken.
        public PlayerKeep ItemsOnly()
        {
            if (_items == null) return null;
            PlayerKeep k = new PlayerKeep();
            k._items = _items;
            k._bonus = _bonus;
            k._logsKept = _logsKept;
            _items = null;
            _bonus = null;
            _logsKept = -1;
            return k;
        }

        /// The stats alone (the items are left as they are).
        public string RestoreStats()
        {
            Dictionary<int, int> items = _items, bonus = _bonus;
            _items = null;
            _bonus = null;
            try { return Restore(); }
            finally { _items = items; _bonus = bonus; }
        }

        /// The item counts alone, set back to the taken ones (a replay's put-back: after the hands
        /// are emptied, before they are filled, SavestateBridge.HandsBack).
        public string RestoreItems()
        {
            if (_items == null) return "items: nothing taken";
            if (!Resolve()) return "items: PlayerInventory members not found";
            object inv = Inventory();
            if (inv == null) return "items: no live player";
            string note;
            try { note = SetItems(inv); }
            catch (Exception ex) { note = "items: putting back failed (" + (ex.InnerException ?? ex).Message + ")"; }
            string logs = SetLogs(inv);
            return logs.Length > 0 ? note + ", " + logs : note;
        }

        /// The bag upgrades first (a bigger bag takes the counts), the counts, then the upgrades of
        /// entries the counts made, and the counts again for what those refused.
        private string SetItems(object inv)
        {
            int bonuses = SetBonuses(inv);
            string note = SetCounts(inv);
            int later = SetBonuses(inv);
            if (later > 0 && note.IndexOf("refused", StringComparison.Ordinal) >= 0) note = SetCounts(inv);
            bonuses += later;
            if (_bonus != null && _maxBonus == null) note += ", bag upgrades not set back (_maxAmountBonus not found)";
            else if (bonuses > 0) note += ", " + bonuses + " bag upgrade(s) set back";
            return note;
        }

        private Dictionary<int, int> Bonuses(object inv)
        {
            if (_maxBonus == null) return new Dictionary<int, int>();
            Dictionary<int, int> d = new Dictionary<int, int>();
            IList list = _possessed.GetValue(inv) as IList;
            if (list == null) return d;
            for (int i = 0; i < list.Count; i++)
            {
                object it = list[i];
                if (it == null) continue;
                d[(int)_itemId.GetValue(it)] = (int)_maxBonus.GetValue(it);
            }
            return d;
        }

        /// Each entry's _maxAmountBonus to the taken one (0 for an id not taken); the entries changed.
        private int SetBonuses(object inv)
        {
            if (_bonus == null || _maxBonus == null) return 0;
            IList list = _possessed.GetValue(inv) as IList;
            if (list == null) return 0;
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                object it = list[i];
                if (it == null) continue;
                int want;
                _bonus.TryGetValue((int)_itemId.GetValue(it), out want);
                if ((int)_maxBonus.GetValue(it) == want) continue;
                _maxBonus.SetValue(it, want);
                n++;
            }
            return n;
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

        /// The carried logs back to the taken count, one Lift or PutDown at a time (the game's own
        /// steps: the model, the weapon put away, the animator). "" when there is nothing to do.
        private string SetLogs(object inv)
        {
            if (_logsKept < 0) return "";
            object c = LogsController(inv);
            if (c == null || _lift == null || _putDown == null) return "logs not set back (LogControler not found)";
            try
            {
                int was = (int)_logsCount.GetValue(c);
                for (int guard = 0; guard < 8; guard++)
                {
                    int have = (int)_logsCount.GetValue(c);
                    if (have == _logsKept) break;
                    if (have < _logsKept) _lift.Invoke(c, null);
                    else _putDown.Invoke(c, new object[] { false, false, false, false });
                    if ((int)_logsCount.GetValue(c) == have) break;   // refused (swimming, a sled...): no retries
                }
                int now = (int)_logsCount.GetValue(c);
                if (was == now && now == _logsKept) return "";
                return "logs " + was + " -> " + now + (now != _logsKept ? " (wanted " + _logsKept + ", the game refused)" : "");
            }
            catch (Exception ex) { return "logs not set back (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        private string SetCounts(object inv)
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
                for (int i = 0; i < _stats.Length; i++) _stats[i].SetValue(stats, _values[i]);
                if (_setStamina != null) _setStamina.Invoke(stats, new object[] { _staminaValue });
                else _stamina.SetValue(stats, _staminaValue);

                string note = "player: health " + _values[0].ToString("0") + ", stamina " + _staminaValue.ToString("0");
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
