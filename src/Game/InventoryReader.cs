using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    /// One entry from the game item database, for name lookup and search.
    public struct ItemInfo
    {
        public int Id;
        public string Name;
    }

    public struct ItemStack
    {
        public int Id;
        public int Amount;
        public string Name;
        public bool Equipped;
    }

    // ------------------------------------------------------------------
    // Reads the player's inventory. INFO-ONLY.
    //
    // Field layout confirmed from an F11 filtered dump:
    //
    //   TheForest.Items.Inventory.PlayerInventory
    //     ._possessedItems      List<InventoryItem>
    //     ._possessedItemsCount int
    //     ._itemDatabase        ItemDatabase
    //     ._equipmentSlots      InventoryItemView[] - the held views (EquipmentIds;
    //                           ._equipmentSlotsIds only lags them until a save)
    //
    //   TheForest.Items.Inventory.InventoryItem
    //     ._itemId int / ._amount int / ._maxAmount int
    //
    //   TheForest.Items.ItemDatabase
    //     .ItemById(int) -> Item, whose ._name is the display name.
    //
    // THE INVENTORY HANDLE MUST NOT BE CACHED ACROSS A LOAD.
    // An earlier version cached a FindObjectOfType result, which goes
    // stale when a save is loaded - the counter then froze at whatever it
    // read at load time. The canonical handle is the static
    // TheForest.Utils.LocalPlayer.Inventory, which is what the game's own
    // code (and the author's LiveSplit autosplitter) reads, so that is
    // re-read on every refresh.
    //
    // The list is read through the non-generic IList interface, which
    // avoids constructing a List<InventoryItem> generic type by
    // reflection - the kind of thing that upsets the old Mono runtime.
    // ------------------------------------------------------------------
    public sealed class InventoryReader
    {
        // ------------------------------------------------------------------
        // Phantom item filtering.
        //
        // _possessedItems contains entries that are not real inventory
        // contents: dev/ghost ids, and multiplayer-only items that are
        // listed but unreachable in singleplayer. These bounds come from
        // the author's own LiveSplit autosplitter for this game
        // (github.com/1deter/auto-splitters), where they are already
        // proven against real runs:
        //
        //     if (itemId > 311 || itemId < 29 || itemId == 302) continue;
        //
        // Kept as named constants rather than inlined so the provenance
        // stays attached to the numbers.
        // ------------------------------------------------------------------
        public const int MinValidItemId = 29;
        public const int MaxValidItemId = 311;
        public const int GhostItemId = 302;

        private readonly ManualLogSource _log;

        private Component _inventory;
        private Type _inventoryType;

        private FieldInfo _possessedCountField;
        private FieldInfo _possessedItemsField;
        private FieldInfo _itemDatabaseField;

        private FieldInfo _itemIdField;
        private FieldInfo _amountField;
        private bool _itemFieldsResolved;
        // The two reads per item, a few times a second: bound once, no
        // boxing (FastField); the sort's comparer kept, not made per sort.
        private Func<object, int> _itemIdGet, _amountGet;
        private static readonly Comparison<ItemStack> StackOrder = CompareStacks;

        private object _itemDatabase;
        private MethodInfo _itemByIdMethod;
        private FieldInfo _itemNameField;

        private readonly Dictionary<int, string> _nameCache = new Dictionary<int, string>();
        private readonly List<ItemStack> _stacks = new List<ItemStack>();
        private readonly List<int> _equipped = new List<int>();

        /// When false, entries outside the valid id range are shown too.
        /// Useful while exploring what the game actually exposes.
        public bool FilterPhantomItems = true;

        /// When false, stacks with amount 0 are hidden. They are shown by
        /// default because an equipped item legitimately reads 0 while
        /// held, and hiding it looks like the item vanished.
        public bool ShowZeroAmounts = true;

        public bool Available { get { return _inventory != null && _possessedItemsField != null; } }
        public IList<ItemStack> Stacks { get { return _stacks; } }

        /// Total across visible stacks. Derived from the live list rather
        /// than _possessedItemsCount, which does not track reliably.
        public int TotalItems { get; private set; }
        public int TotalStacks { get; private set; }

        /// Moves each time Resolve binds a different inventory object (a
        /// load replaces it) - a reader that skips Refresh while nothing
        /// changed uses it to know the list is another one's.
        public int Generation { get; private set; }
        public int FilteredOut { get; private set; }

        // ------------------------------------------------------------------
        // Item catalogue.
        //
        // The whole database, not just what is held - trigger editing
        // needs to find "rope" before you own any. Built once from
        // ItemDatabase.Items and cached, because it does not change.
        // ------------------------------------------------------------------
        private readonly List<ItemInfo> _catalog = new List<ItemInfo>();
        private bool _catalogBuilt;

        public IList<ItemInfo> Catalog { get { return _catalog; } }

        /// Human-readable state, shown in the UI. A catalogue that
        /// silently yields nothing is indistinguishable from "no matches",
        /// which is exactly how the first version failed.
        public string CatalogStatus { get; private set; }

        public void BuildCatalog()
        {
            if (_catalogBuilt) return;

            object db = FindItemDatabase();
            if (db == null)
            {
                CatalogStatus = "item database not found yet";
                return;
            }

            try
            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                                     BindingFlags.NonPublic;

                // Property first, then the backing field. The property is
                // the documented surface but goes through a getter that can
                // be lazy; the field is what actually holds the array.
                IEnumerable items = null;

                PropertyInfo itemsProp = db.GetType().GetProperty("Items", flags);
                if (itemsProp != null) items = itemsProp.GetValue(db, null) as IEnumerable;

                if (items == null)
                {
                    FieldInfo itemsField = db.GetType().GetField("_items", flags);
                    if (itemsField != null) items = itemsField.GetValue(db) as IEnumerable;
                }

                if (items == null)
                {
                    CatalogStatus = "item database has no readable Items";
                    _log.LogWarning("Item catalogue: " + CatalogStatus);
                    return;
                }

                FieldInfo idField = null;
                FieldInfo nameField = null;
                int seen = 0;

                foreach (object item in items)
                {
                    if (item == null) continue;
                    seen++;

                    if (idField == null)
                    {
                        idField = item.GetType().GetField("_id", flags);
                        nameField = item.GetType().GetField("_name", flags);

                        if (idField == null || nameField == null)
                        {
                            CatalogStatus = "item type has no _id/_name";
                            _log.LogWarning("Item catalogue: " + CatalogStatus + " (" + item.GetType().Name + ")");
                            return;
                        }
                    }

                    ItemInfo info;
                    info.Id = (int)idField.GetValue(item);
                    info.Name = nameField.GetValue(item) as string;

                    if (string.IsNullOrEmpty(info.Name)) continue;

                    // NOT filtered by the phantom-id range here. That range
                    // describes what can appear in _possessedItems, not what
                    // exists in the database, and applying it hid real items
                    // from the search.
                    _catalog.Add(info);
                }

                if (_catalog.Count == 0)
                {
                    // Do not latch: the database may simply not be populated
                    // yet, and latching would leave search permanently dead.
                    CatalogStatus = "database held " + seen + " entries, none usable";
                    _log.LogWarning("Item catalogue: " + CatalogStatus);
                    return;
                }

                _catalog.Sort(CompareCatalog);
                _catalogBuilt = true;
                CatalogStatus = _catalog.Count + " items";
                _log.LogInfo("Item catalogue: " + CatalogStatus);
            }
            catch (Exception ex)
            {
                CatalogStatus = "catalogue failed: " + ex.Message;
                _log.LogWarning("Item catalogue: " + CatalogStatus);
            }
        }

        // ------------------------------------------------------------------
        // The database is found independently of the player.
        //
        // Hanging it off PlayerInventory._itemDatabase meant the whole
        // search depended on the inventory having resolved, so editing a
        // trigger before the player existed - or after any link in that
        // chain failed - returned an empty list that looked exactly like
        // "no matches".
        // ------------------------------------------------------------------
        private object FindItemDatabase()
        {
            if (_itemDatabase != null) return _itemDatabase;

            // The type keeps its own static instance.
            object viaStatic = GameBridge.ReadStaticField("TheForest.Items.ItemDatabase", "_instance");
            if (viaStatic != null) { _itemDatabase = viaStatic; return _itemDatabase; }

            // Otherwise whatever the inventory is holding.
            ResolveDatabase();
            if (_itemDatabase != null) return _itemDatabase;

            // Last resort: it is a ScriptableObject, so it will not be found
            // by FindObjectOfType but IS in the loaded object set.
            Type t = GameBridge.FindGameType("TheForest.Items.ItemDatabase");
            if (t == null) return null;

            try
            {
                UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(t);
                if (all != null && all.Length > 0) _itemDatabase = all[0];
            }
            catch (Exception) { }

            return _itemDatabase;
        }

        private static int CompareCatalog(ItemInfo a, ItemInfo b)
        {
            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        public string NameForId(int id)
        {
            BuildCatalog();

            for (int i = 0; i < _catalog.Count; i++)
                if (_catalog[i].Id == id) return _catalog[i].Name;

            return null;
        }

        /// The id of the item called `name` (case and spaces ignored: a
        /// category's "Duct Tape" finds DuctTape); 0 when the database is
        /// not readable yet or has no such item.
        public int IdForName(string name)
        {
            BuildCatalog();
            if (string.IsNullOrEmpty(name)) return 0;
            string want = name.Replace(" ", "");
            for (int i = 0; i < _catalog.Count; i++)
                if (string.Equals(_catalog[i].Name, name, StringComparison.OrdinalIgnoreCase)) return _catalog[i].Id;
            for (int i = 0; i < _catalog.Count; i++)
                if (string.Equals(_catalog[i].Name.Replace(" ", ""), want, StringComparison.OrdinalIgnoreCase)) return _catalog[i].Id;
            return 0;
        }

        /// True once the item database has been read.
        public bool CatalogReady { get { BuildCatalog(); return _catalogBuilt; } }

        public InventoryReader(ManualLogSource log)
        {
            _log = log;
        }

        public void Reset()
        {
            _inventory = null;
            _inventoryType = null;
            _itemFieldsResolved = false;
            _itemDatabase = null;
            _itemByIdMethod = null;
            _nameCache.Clear();
            _stacks.Clear();
        }

        // ------------------------------------------------------------------
        public void Resolve()
        {
            // Re-read the static every time. Cheap, and it is what makes
            // the counters survive a save load.
            object live = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory");
            Component comp = live as Component;

            if (comp == null)
            {
                // The static exists but is empty: no save loaded (the title).
                // The scan below then found nothing, at 5-18 ms every tick
                // there (maks's v0.24.129 log).
                if (StaticExists()) return;

                // Fallback for a build where the static is missing.
                Type invType = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
                if (invType == null) return;

                try { comp = UnityEngine.Object.FindObjectOfType(invType) as Component; }
                catch (Exception) { return; }

                if (comp == null) return;
            }

            if (ReferenceEquals(comp, _inventory) && _inventory != null) return;

            _inventory = comp;
            Generation++;
            _inventoryType = comp.GetType();
            BindFields();
        }

        private int _staticExists = -1;   // -1 not checked, 0 no, 1 yes

        private bool StaticExists()
        {
            if (_staticExists < 0)
            {
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                _staticExists = local != null && local.GetField("Inventory", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) != null ? 1 : 0;
            }
            return _staticExists == 1;
        }

        private void BindFields()
        {
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            _possessedCountField = _inventoryType.GetField("_possessedItemsCount", flags);
            _possessedItemsField = _inventoryType.GetField("_possessedItems", flags);
            _itemDatabaseField = _inventoryType.GetField("_itemDatabase", flags);

            // The database hangs off this inventory instance, so it has to
            // be re-resolved whenever the inventory is rebound.
            _itemDatabase = null;
            _itemByIdMethod = null;

            // The game's own count of an item (docs/game-notes.md *Counting an
            // item*): AmountOf(id, false) includes what is held, which the list's
            // _amount does not (an equipped item reads 0 there).
            _amountOf = null;
            _nextTried = false;
            _nextSlots = null;
            _nextIdGet = null;
            try
            {
                MethodInfo m = _inventoryType.GetMethod("AmountOf", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(int), typeof(bool) }, null);
                if (m != null) _amountOf = (Func<int, bool, int>)Delegate.CreateDelegate(typeof(Func<int, bool, int>), _inventory, m);
            }
            catch (Exception) { _amountOf = null; }

            _log.LogInfo("PlayerInventory bound. items:" + (_possessedItemsField != null) +
                         " count:" + (_possessedCountField != null) +
                         " db:" + (_itemDatabaseField != null) +
                         " amountOf:" + (_amountOf != null));
        }

        private Func<int, bool, int> _amountOf;

        /// How many of an item the player has, the held one included: the game's
        /// AmountOf(id, false) on the bound inventory. -1 when it cannot be asked
        /// (no inventory, a build without the method, the call threw): the caller
        /// falls back to the stack list.
        ///
        /// AmountOf dips while the last one of an item is on its way to a hand that
        /// holds something else (IL, 2026-12-22, T-1340: Equip takes 1 off _amount at
        /// once, EquipSequence fills the slot only after the old item's
        /// _unequipDelay; the item waits in _equipmentSlotsNext, which AmountOf does
        /// not count). So an item waiting there and in no slot yet counts 1 more:
        /// an equip never reads as a change.
        public int OwnedCount(int itemId)
        {
            if (_amountOf == null || _inventory == null) return -1;
            try
            {
                int n = _amountOf(itemId, false);
                if (OnItsWayToAHand(itemId)) n++;
                return n;
            }
            catch (Exception) { return -1; }   // asked again next time: one early throw (a load) must not cost the hands for the session
        }

        /// How many of an item the player has, in the bag or in a hand: OwnedCount,
        /// else what Stacks lists (refresh it first). An equipped item's stack reads
        /// 0, so whoever asks "does the player have it" asks here, not the stacks.
        public int HeldNow(int itemId)
        {
            int owned = OwnedCount(itemId);
            if (owned >= 0) return owned;
            int listed = 0;
            for (int s = 0; s < _stacks.Count; s++)
                if (_stacks[s].Id == itemId) listed += _stacks[s].Amount;
            return listed;
        }

        private Func<object, object> _nextSlots;   // bound once (FastField): asked every frame of a run with an item trigger
        private Func<object, int> _nextIdGet;
        private bool _nextTried;
        private readonly int[] _heldNow = new int[8];

        // In _equipmentSlotsNext and in no live slot. The field's element is read as
        // the live slots' is (a view with _itemId) or as a plain id; found once per
        // inventory type, and said in the log either way.
        private bool OnItsWayToAHand(int itemId)
        {
            if (!_nextTried)
            {
                _nextTried = true;
                BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                FieldInfo next = _inventoryType.GetField("_equipmentSlotsNext", f);
                Type el = next != null && next.FieldType.IsArray ? next.FieldType.GetElementType() : null;
                FieldInfo id = el != null && el != typeof(int) ? el.GetField("_itemId", f) : null;
                if (id != null) _nextIdGet = FastField.Instance<int>(id);
                _nextSlots = el != null && (el == typeof(int) || id != null) ? FastField.Instance<object>(next) : null;
                _log.LogInfo("Inventory: items on their way to a hand " + (_nextSlots != null ? "are counted (" + el.Name + "[])." : "cannot be read - an equip over a held item may read as one less for a moment."));
            }
            if (_nextSlots == null) return false;
            Array a = _nextSlots(_inventory) as Array;
            if (a == null) return false;
            bool waiting = false;
            int[] ids = a as int[];   // no boxing per element
            for (int i = 0; i < a.Length && !waiting; i++)
            {
                if (ids != null) { waiting = ids[i] == itemId; continue; }
                UnityEngine.Object o = a.GetValue(i) as UnityEngine.Object;
                waiting = o != null && _nextIdGet != null && _nextIdGet(o) == itemId;
            }
            if (!waiting) return false;
            int n = EquipmentIds(_heldNow);
            for (int i = 0; i < n; i++) if (_heldNow[i] == itemId) return false;
            return true;
        }

        // ------------------------------------------------------------------
        /// Refills Stacks from the live inventory. Call from Tick on a
        /// throttle, never from OnGUI.
        public void Refresh()
        {
            _stacks.Clear();
            TotalItems = 0;
            TotalStacks = 0;
            FilteredOut = 0;

            if (_inventory == null || _possessedItemsField == null) return;

            RefreshEquipped();

            IList list;
            try { list = _possessedItemsField.GetValue(_inventory) as IList; }
            catch (Exception) { return; }
            if (list == null) return;

            for (int i = 0; i < list.Count; i++)
            {
                object item = list[i];
                if (item == null) continue;

                if (!_itemFieldsResolved) ResolveItemFields(item.GetType());
                if (_itemIdField == null || _amountField == null) return;

                int id, amount;
                try
                {
                    id = _itemIdGet(item);
                    amount = _amountGet(item);
                }
                catch (Exception) { continue; }

                if (FilterPhantomItems && !IsRealItem(id)) { FilteredOut++; continue; }
                if (!ShowZeroAmounts && amount <= 0) continue;

                ItemStack stack;
                stack.Id = id;
                stack.Amount = amount;
                stack.Name = NameFor(id);
                stack.Equipped = _equipped.Contains(id);

                _stacks.Add(stack);
                TotalStacks++;
                if (amount > 0) TotalItems += amount;
            }

            _stacks.Sort(StackOrder);
        }

        public static bool IsRealItem(int id)
        {
            if (id < MinValidItemId || id > MaxValidItemId) return false;
            if (id == GhostItemId) return false;
            return true;
        }

        /// The item id in each equipment slot now (-1 empty) into `into`,
        /// read from the live slots (`_equipmentSlots` views' `_itemId`):
        /// `_equipmentSlotsIds` is only filled when the game saves
        /// (PlayerInventory.OnSerializing, docs/game-notes.md). The slot
        /// count, 0 when the inventory is not bound. No allocation (the
        /// getters are compiled once). T-0387: the held items of a run.
        public int EquipmentIds(int[] into)
        {
            if (_inventory == null || into == null) return 0;
            try
            {
                if (_slotsGet == null)
                {
                    if (_slotsTried) return 0;
                    _slotsTried = true;
                    BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    FieldInfo slots = _inventoryType.GetField("_equipmentSlots", f);
                    FieldInfo none = _inventoryType.GetField("_noEquipedItem", f);
                    Type view = slots != null && slots.FieldType.IsArray ? slots.FieldType.GetElementType() : null;
                    FieldInfo id = view != null ? view.GetField("_itemId", f) : null;
                    if (slots == null || none == null || id == null) { _log.LogWarning("Inventory: equipment slots not found - replays record no held items."); return 0; }
                    _noneGet = FastField.Instance<object>(none);
                    _viewIdGet = FastField.Instance<int>(id);
                    _slotsGet = FastField.Instance<object>(slots);
                }
                Array a = _slotsGet(_inventory) as Array;
                if (a == null) return 0;
                object noneView = _noneGet(_inventory);
                int n = Math.Min(a.Length, into.Length);
                for (int i = 0; i < n; i++)
                {
                    UnityEngine.Object v = a.GetValue(i) as UnityEngine.Object;
                    if (v == null || ReferenceEquals(v, noneView)) { into[i] = -1; continue; }
                    int id = _viewIdGet(v);
                    into[i] = id > 0 ? id : -1;
                }
                return n;
            }
            catch (Exception) { return 0; }
        }

        private Func<object, object> _slotsGet, _noneGet;
        private Func<object, int> _viewIdGet;
        private bool _slotsTried;

        /// The items on the backpack's 1-4 hotkeys (T-0344, docs/game-notes.md
        /// *quick-select slots*): `_quickSelectItemIds`, 4 ids, <= 0 empty.
        /// Re-reads LocalPlayer.Inventory and the array every call (a load
        /// replaces both; the writers are element stores, nothing to hook).
        /// False (all 0) with no player or no field. No allocation.
        public bool QuickSlotIds(int[] into)
        {
            if (into == null) return false;
            for (int i = 0; i < into.Length; i++) into[i] = 0;
            Resolve();
            if (_inventory == null) return false;
            try
            {
                if (_quickGet == null || _quickType != _inventoryType)
                {
                    _quickType = _inventoryType;
                    FieldInfo f = _inventoryType.GetField("_quickSelectItemIds", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f == null)
                    {
                        if (!_quickTold) { _quickTold = true; _log.LogWarning("Inventory: _quickSelectItemIds not found - runs record no quick slots."); }
                        _quickGet = null;
                        return false;
                    }
                    _quickGet = FastField.Instance<object>(f);
                }
                int[] ids = _quickGet(_inventory) as int[];
                if (ids == null) return false;
                int n = Math.Min(ids.Length, into.Length);
                for (int i = 0; i < n; i++) into[i] = ids[i];
                return true;
            }
            catch (Exception) { return false; }
        }

        private Func<object, object> _quickGet;
        private Type _quickType;
        private bool _quickTold;

        // Equipped ids explain the "x0" entries: an item that is currently
        // held reads amount 0 in _possessedItems, which looks like a ghost
        // until you can see it is in a slot. Read from the live slots
        // (EquipmentIds): `_equipmentSlotsIds` lags until the next save
        // (T-0398).
        private void RefreshEquipped()
        {
            _equipped.Clear();
            int n = EquipmentIds(_equipBuf);
            for (int i = 0; i < n; i++)
                if (_equipBuf[i] > 0 && !_equipped.Contains(_equipBuf[i])) _equipped.Add(_equipBuf[i]);
        }

        private readonly int[] _equipBuf = new int[16];

        private static int CompareStacks(ItemStack a, ItemStack b)
        {
            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        private void ResolveItemFields(Type itemType)
        {
            _itemFieldsResolved = true;
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _itemIdField = itemType.GetField("_itemId", flags);
            _amountField = itemType.GetField("_amount", flags);
            _itemIdGet = FastField.Instance<int>(_itemIdField);
            _amountGet = FastField.Instance<int>(_amountField);

            _log.LogInfo("InventoryItem fields. _itemId:" + (_itemIdField != null) +
                         " _amount:" + (_amountField != null));
        }

        // ------------------------------------------------------------------
        private string NameFor(int id)
        {
            string cached;
            if (_nameCache.TryGetValue(id, out cached)) return cached;

            // The catalogue first: it is built from ItemDatabase.Items and
            // is the lookup the search already proves. ItemById is a
            // *static* method (IL), which the instance-only binding below
            // never found - so every held item read "item <id>" until
            // v0.19.4.
            string name = NameForId(id);
            if (string.IsNullOrEmpty(name)) name = ResolveName(id);
            if (string.IsNullOrEmpty(name))
            {
                // Not cached until the catalogue exists, or an item read
                // before the database loaded would stay nameless for good.
                if (!_catalogBuilt) return "item " + id;
                name = "item " + id;
            }

            _nameCache[id] = name;
            return name;
        }

        private string ResolveName(int id)
        {
            if (_itemDatabase == null) ResolveDatabase();
            if (_itemDatabase == null || _itemByIdMethod == null) return null;

            try
            {
                object item = _itemByIdMethod.Invoke(_itemDatabase, new object[] { id });
                if (item == null) return null;

                if (_itemNameField == null)
                {
                    _itemNameField = item.GetType().GetField("_name",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (_itemNameField == null) return null;
                }

                return _itemNameField.GetValue(item) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void ResolveDatabase()
        {
            if (_inventory == null || _itemDatabaseField == null) return;

            try { _itemDatabase = _itemDatabaseField.GetValue(_inventory); }
            catch (Exception) { return; }

            if (_itemDatabase == null) return;

            _itemByIdMethod = _itemDatabase.GetType().GetMethod("ItemById",
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            _log.LogInfo("ItemDatabase resolved. ItemById:" + (_itemByIdMethod != null));
        }
    }
}
