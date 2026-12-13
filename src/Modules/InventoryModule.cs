using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The inventory's HUD values. INFO-ONLY. No tab: the game's own
    // inventory shows what is held (author, 2026-12-13, T-0752); the tab
    // that was here only put an item's count on the HUD. The values:
    //
    // - Items: the total and the stack count.
    // - Logs: the practice file's logs-in-the-inventory line.
    // - A tracked item (Edit HUD > Values > +, Data/ItemValues): its count,
    //   0 included, rolling when it changes (Core/RollDraw); hidden at 0
    //   when its page says so. Its text before / after is the runner's.
    //
    // The counts are read at 4 Hz (reflection over the item list), the
    // strings rebuilt only when a count changes. The practice file's
    // inventory tools have their own small tab (InventoryToolsModule).
    // The old pin list was never saved, so there is nothing to carry over.
    // ------------------------------------------------------------------
    public sealed class InventoryModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float RefreshInterval = 0.25f;

        public override string Id { get { return "inventory"; } }
        public override string DisplayName { get { return "Inventory"; } }

        private float _nextRefresh;
        private int _total = -1;
        private int _stackCount;

        // The Items / Logs HUD values, rebuilt when their numbers change.
        private string _itemsHud = "";
        private int _itemsHudTotal = int.MinValue, _itemsHudStacks;
        private bool _itemsHudCompact;

        // The tracked items: what each slot's count was read as, and its text.
        private readonly int[] _count = new int[ItemValues.MaxSlots];
        private readonly string[] _text = new string[ItemValues.MaxSlots];
        private readonly string[] _tracked = new string[ItemValues.MaxSlots];
        private readonly string[] _gameName = new string[ItemValues.MaxSlots];

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            for (int s = 0; s < _tracked.Length; s++) { _tracked[s] = ""; _count[s] = -1; }
        }

        public override void Tick()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;

            Ctx.Inventory.Resolve();

            // Always refresh: the HUD total is derived from the live list
            // now, because _possessedItemsCount does not track reliably.
            Ctx.Inventory.Refresh();
            _total = Ctx.Inventory.TotalItems;
            _stackCount = Ctx.Inventory.TotalStacks;
            ReadTracked();
        }

        // The count of each tracked item in the held stacks (the names are plain ASCII: case ignored).
        private void ReadTracked()
        {
            HudSettings hs = Host.Hud != null ? Host.Hud.Settings : null;
            if (hs == null) return;
            IList<ItemStack> stacks = Ctx.Inventory.Stacks;
            for (int s = 0; s < _tracked.Length; s++)
            {
                string name = hs.ItemName(s);
                if (!string.Equals(name, _tracked[s]))
                {
                    _tracked[s] = name;   // another item (or none) in the slot: its number starts afresh
                    _count[s] = -1;
                    Host.Hud.ForgetRoll(Id, ItemValues.Label(s));
                }
                if (name.Length == 0) continue;
                int amount = 0;
                for (int i = 0; i < stacks.Count; i++)
                {
                    if (stacks[i].Name == null) continue;
                    if (!string.Equals(stacks[i].Name, name, System.StringComparison.OrdinalIgnoreCase)) continue;
                    amount += stacks[i].Amount;
                }
                if (amount != _count[s] || hs.ItemHidesAtZero(s) != _hideSeen[s])
                {
                    _count[s] = amount;
                    _hideSeen[s] = hs.ItemHidesAtZero(s);
                    _text[s] = ItemValues.Text(amount, _hideSeen[s]);
                }
                _gameName[s] = name;
            }
        }

        private readonly bool[] _hideSeen = new bool[ItemValues.MaxSlots];

        public override void ContributeHud(HudBuilder hud)
        {
            if (Ctx.Inventory.Available)
            {
                if (hud.Shows("Items"))
                {
                    bool compact = hud.Compact;
                    if (_total != _itemsHudTotal || _stackCount != _itemsHudStacks || compact != _itemsHudCompact)
                    {
                        _itemsHudTotal = _total;
                        _itemsHudStacks = _stackCount;
                        _itemsHudCompact = compact;
                        _itemsHud = Data.HudLines.Items(_total, _stackCount, compact);
                    }
                    hud.Pair("Items", _itemsHud);
                }
            }
            else
                hud.Pair("Items", "(inventory not resolved)");
            string logs = Ctx.InventoryTools != null ? Ctx.InventoryTools.LogsHud : null;
            if (logs != null) hud.Pair("Logs", logs);

            // The tracked items: nothing until the inventory is read (a 0 then would be a guess).
            for (int s = 0; s < _tracked.Length; s++)
            {
                if (_tracked[s].Length == 0) continue;
                string text = Ctx.Inventory.Available && _count[s] >= 0 ? _text[s] : null;
                if (text == null) { hud.ForgetRoll(Id, ItemValues.Label(s)); continue; }
                hud.PairRoll(ItemValues.Label(s), ItemWords.Say(_gameName[s]), text, _count[s]);
            }
        }
    }
}
