using System.Collections.Generic;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The game's items as a list's choices (T-0774): a checkpoint's item and
    // a new item cap pick from the whole catalogue in the in-place list form
    // (Core/Dropdown), typed letters narrowing it. Built once the catalogue
    // is read (tried at most once a second until then), never per frame.
    // Choices read in runner words (Data/ItemWords); a list showing them
    // sets Dropdown.Tight (T-0863).
    // ------------------------------------------------------------------
    public sealed class ItemChoices
    {
        public DropdownItem[] Items { get; private set; }
        public int[] Ids { get; private set; }
        private int _for = -1;
        private float _tryAt;

        public ItemChoices() { Items = new DropdownItem[0]; Ids = new int[0]; }

        /// Rebuilds the choices when the catalogue changed; true when it did.
        public bool Refresh(InventoryReader inv)
        {
            if (inv == null) return false;
            IList<ItemInfo> c = inv.Catalog;
            if ((c == null || c.Count == 0) && Time.unscaledTime >= _tryAt)
            {
                _tryAt = Time.unscaledTime + 1f;
                inv.BuildCatalog();
                c = inv.Catalog;
            }
            int n = c == null ? 0 : c.Count;
            if (n == _for) return false;
            _for = n;
            DropdownItem[] items = new DropdownItem[n];
            int[] ids = new int[n];
            // runner words (T-0863: Modern axe, not AxeModern); the id is what is kept
            for (int i = 0; i < n; i++) { items[i] = DropdownItem.Option(c[i].Name != null ? ItemWords.Say(c[i].Name) : "item " + c[i].Id); ids[i] = c[i].Id; }
            Items = items;
            Ids = ids;
            return true;
        }

        /// The choice of item `id`, -1 when it is not in the catalogue.
        public int IndexOf(int id)
        {
            int[] ids = Ids;
            for (int i = 0; i < ids.Length; i++) if (ids[i] == id) return i;
            return -1;
        }
    }
}
