using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Item count sources for trigger evaluation.
    //
    // Live counts are the game's own count of an item, the held one
    // included (InventoryReader.OwnedCount: PlayerInventory.AmountOf(id,
    // false)), asked once per item per frame. Before T-1340 they were summed
    // from the inventory list, where an equipped item reads 0: taking an item
    // into the hands looked like losing one (author, 2026-12-22), and a
    // count only moved when the list was next re-read. The list is still the
    // answer when the game's count cannot be asked.
    //
    // The baseline is a snapshot taken when a run starts, so a relative
    // trigger ("gain 3 more rope") can be measured from where you actually
    // began rather than from zero.
    // ------------------------------------------------------------------
    public sealed class LiveItemCounts : IItemCounts
    {
        private readonly InventoryReader _inventory;
        private readonly Dictionary<int, int> _frameCounts = new Dictionary<int, int>();
        private int _frame = -1;

        public LiveItemCounts(InventoryReader inventory)
        {
            _inventory = inventory;
        }

        public int AmountOf(int itemId)
        {
            if (_inventory == null) return 0;

            int frame = Time.frameCount;
            if (frame != _frame) { _frame = frame; _frameCounts.Clear(); }
            int total;
            if (_frameCounts.TryGetValue(itemId, out total)) return total;

            total = _inventory.OwnedCount(itemId);
            if (total < 0)
            {
                IList<ItemStack> stacks = _inventory.Stacks;
                total = 0;
                for (int i = 0; i < stacks.Count; i++)
                    if (stacks[i].Id == itemId) total += stacks[i].Amount;
            }
            _frameCounts[itemId] = total;
            return total;
        }
    }
}
