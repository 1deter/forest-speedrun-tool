using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Timmy's drawings, piece by piece (the author's list, Next up 13;
    // v0.24.197). The game keeps every drawing inside one item (208): its
    // inventory view, DrawingsInventoryItemView on INVENTORY/Special/
    // TimmyDrawings_Inv, lists the pieces held (`_ids`) and the ones put up
    // on the wall (`_usedIds`, DrawingsPlacer -> PopLast). A piece's id is
    // its DrawingPickUp._id, an index into Prefabs.TimmyDrawingsMats
    // (11 materials, 0 the blank page; pickups 9 and 10 seen live). The
    // game counts no total, so neither does this - it says which are found.
    //
    // The view sits under its own root and is inactive: found under
    // PlayerInventory._inventoryGO (the "INVENTORY" scene root, Game/
    // SavestateBridge) with inactive children, FindObjectsOfTypeAll (gotcha
    // 11) only when that finds none; re-found when it goes. No search with
    // no player inventory (the title). The full scan every 10 s through a
    // load was the collectibles module's last ~20 ms tick (T-0839, PR 64
    // round 7).
    // ------------------------------------------------------------------
    public static class DrawingsReader
    {
        private static Type _type;
        private static FieldInfo _ids, _used;
        private static UnityEngine.Object _view;
        private static float _nextSearch;
        private static readonly System.Collections.Generic.List<int> Now = new System.Collections.Generic.List<int>();
        private static int[] _last = new int[0];   // never written to, only replaced: the caller keeps it

        /// The view was found and is alive: an empty Found() is then a real
        /// none, not a view not loaded yet (T-0752, run 41's false "+5").
        public static bool Readable { get { return _view != null; } }

        /// The ids found so far (held or placed), sorted; empty when none
        /// or the view is not loaded.
        public static int[] Found()
        {
            try
            {
                if (_type == null)
                {
                    _type = GameBridge.FindGameType("TheForest.Items.Inventory.DrawingsInventoryItemView");
                    if (_type == null) return new int[0];
                    const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    _ids = _type.GetField("_ids", f);
                    _used = _type.GetField("_usedIds", f);
                }
                if (_ids == null || _used == null) return new int[0];
                if (_view == null)
                {
                    if (Time.unscaledTime < _nextSearch) return new int[0];
                    _nextSearch = Time.unscaledTime + 10f;
                    Component inv = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory") as Component;
                    if (inv == null) return new int[0];   // no game loaded
                    _view = UnderInventoryRoot(inv);
                    if (_view == null)
                    {
                        UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(_type);
                        for (int i = 0; i < all.Length; i++)
                        {
                            Component c = all[i] as Component;
                            if (c != null && c.gameObject.scene.IsValid()) { _view = c; break; }
                        }
                    }
                    if (_view == null) return new int[0];
                }
                // Asked twice a second: a new array only when one more is found.
                Now.Clear();
                Add(Now, _ids.GetValue(_view) as IList);
                Add(Now, _used.GetValue(_view) as IList);
                Now.Sort();
                bool same = Now.Count == _last.Length;
                for (int i = 0; same && i < _last.Length; i++) same = Now[i] == _last[i];
                if (!same) _last = Now.ToArray();
                return _last;
            }
            catch (Exception) { return new int[0]; }
        }

        private static FieldInfo _inventoryGo;   // PlayerInventory._inventoryGO

        private static Component UnderInventoryRoot(Component inv)
        {
            if (_inventoryGo == null)
                _inventoryGo = inv.GetType().GetField("_inventoryGO", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_inventoryGo == null) return null;
            GameObject root = _inventoryGo.GetValue(inv) as GameObject;
            if (root == null) return null;
            Component[] views = root.GetComponentsInChildren(_type, true);
            for (int i = 0; i < views.Length; i++)
                if (views[i] != null) return views[i];
            return null;
        }

        /// After a load (T-0034): the search can run during the load and
        /// keep the old world's view; once destroyed, its C# fields (the old
        /// PlayerInventory -> the player -> sceneTracker -> the navmesh)
        /// held the whole previous world (~120 MB) until the next search,
        /// up to 10 s later (measured live: 433 -> 314 MB at the re-search).
        public static void ForgetView()
        {
            _view = null;
            _nextSearch = 0f;
        }

        private static void Add(System.Collections.Generic.List<int> found, IList list)
        {
            if (list == null) return;
            System.Collections.Generic.List<int> ids = list as System.Collections.Generic.List<int>;   // typed: no box for each id
            for (int i = 0; i < list.Count; i++)
            {
                int id = ids != null ? ids[i] : (int)list[i];
                if (!found.Contains(id)) found.Add(id);
            }
        }
    }
}
