using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Per-item inventory breakdown. INFO-ONLY.
    //
    // The HUD keeps only the total plus a short watch list, because the
    // full inventory is far too long to sit on screen during a run. The
    // watch list is the point: a runner cares about a handful of counts
    // (rope, cloth, sticks...) and wants them visible without opening
    // anything. The panel is for finding the exact names to watch.
    //
    // All display strings are rebuilt on a 4 Hz throttle rather than per
    // frame - reflection over the item list plus string building is far
    // too expensive to do at OnGUI rate.
    //
    // The gameplay mods above the list (logs in the inventory, item caps,
    // fast building) are the practice file's (InventoryToolsModule,
    // through Ctx.InventoryTools, T-0474); without it the tab has none.
    // ------------------------------------------------------------------
    public sealed class InventoryModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float RefreshInterval = 0.25f;
        private const float RowHeight = 19f;

        public override string Id { get { return "inventory"; } }
        public override string DisplayName { get { return "Inventory"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Inventory"; } }
        public override int TabOrder { get { return 40; } }

        private float _nextRefresh;
        private int _total = -1;
        private int _stackCount;

        // Item names the HUD should always show, as the game spells them
        // (an item not held shows that name, x0); matched case ignored.
        private readonly List<string> _watch = new List<string>();
        // The HUD lines for them ("  name xN"), rebuilt only when a name or
        // an amount changes; what each was built from beside it.
        private readonly List<string> _watchLines = new List<string>();
        private readonly List<string> _watchShownName = new List<string>();
        private readonly List<int> _watchShownAmount = new List<int>();

        // The Items / Logs HUD values, rebuilt when their numbers change.
        private string _itemsHud = "";
        private int _itemsHudTotal = int.MinValue, _itemsHudStacks;
        private bool _itemsHudCompact;

        private Vector2 _scroll;
        private string _filter = "";

        private GUIStyle _rowStyle;

        // Row labels are cached and rebuilt only when the stack list
        // changes (4 Hz), never inside OnGUI. The pin marker is drawn as a
        // separate cached glyph so toggling a pin does not force the whole
        // label to be rebuilt.
        private readonly List<GUIContent> _rowLabels = new List<GUIContent>();
        private static readonly GUIContent PinMark = new GUIContent("*");

        // Stack indices that pass the filter, rebuilt with the rows or when
        // the filter changes - lowercasing every name on every OnGUI pass
        // allocated for as long as the tab was open.
        private readonly List<int> _shown = new List<int>();
        private string _shownFilter = "";
        private bool _wasShowing;

        // T-0289: a filter also lists the game's items not held, greyed x0,
        // so one can be pinned before it is picked up (author, 2026-10-10).
        // From the reader's catalogue (ItemDatabase, the item caps' search);
        // names and labels built once per catalogue / phantom setting.
        private readonly List<string> _catalogNames = new List<string>();
        private readonly List<GUIContent> _catalogLabels = new List<GUIContent>();
        private int _catalogBuiltFrom = -1;     // the catalogue's count they were built from
        private bool _catalogPhantomsHidden;
        private readonly List<string> _heldNames = new List<string>();
        private readonly List<int> _notHeld = new List<int>();   // indices into _catalogNames
        private readonly GUIContent _notHeldNote = new GUIContent("");
        private GUIStyle _notHeldStyle;

        // Kept across launches (v0.24.191).
        private ConfigEntry<bool> _hidePhantomsCfg, _showZerosCfg;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _hidePhantomsCfg = Ctx.Config.Bind("Inventory", "HidePhantoms", true, "Inventory tab: hide ids that are not real inventory contents.");
            _showZerosCfg = Ctx.Config.Bind("Inventory", "ShowZeroAmounts", true, "Inventory tab: list items held 0 times.");
            Ctx.Inventory.FilterPhantomItems = _hidePhantomsCfg.Value;
            Ctx.Inventory.ShowZeroAmounts = _showZerosCfg.Value;
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("tab.inventory", KeyCode.None, "Open Inventory tab", OpenMyTab);
        }

        public override void Tick()
        {
            // The first frame on the tab refreshes at once: it opened empty
            // until Refresh was clicked (author, v0.22.6; the button went in
            // T-0254) - rows were only
            // rebuilt behind PanelOpen, which a tab never sets.
            bool showing = TabShowing;
            if (showing && !_wasShowing) _nextRefresh = 0f;
            _wasShowing = showing;

            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;

            Ctx.Inventory.Resolve();

            // Always refresh: the HUD total is derived from the live list
            // now, because _possessedItemsCount does not track reliably.
            Ctx.Inventory.Refresh();
            _total = Ctx.Inventory.TotalItems;
            _stackCount = Ctx.Inventory.TotalStacks;

            if (showing) RebuildRowLabels();

            if (showing) RefreshTitle();   // the tab's line only (refreshed at once when it opens)
            RebuildWatchLines();
        }

        private void RebuildRowLabels()
        {
            IList<ItemStack> stacks = Ctx.Inventory.Stacks;

            for (int i = 0; i < stacks.Count; i++)
            {
                string text = ItemWords.Say(stacks[i].Name) + "   x" + stacks[i].Amount +
                              "   (id " + stacks[i].Id + ")" +
                              (stacks[i].Equipped ? "   [equipped]" : "");

                if (i < _rowLabels.Count) _rowLabels[i].text = text;
                else _rowLabels.Add(new GUIContent(text));
            }

            RebuildShown();
        }

        private void RebuildShown()
        {
            _shownFilter = _filter;
            IList<ItemStack> stacks = Ctx.Inventory.Stacks;

            _shown.Clear();
            _heldNames.Clear();
            for (int i = 0; i < stacks.Count && i < _rowLabels.Count; i++)
            {
                _heldNames.Add(stacks[i].Name);
                if (InventoryFilter.Matches(stacks[i].Name, _filter)) _shown.Add(i);
            }

            _notHeld.Clear();
            string note = "";
            if (_filter.Length > 0)
            {
                if (Ctx.Inventory.CatalogReady)
                {
                    BuildCatalogNames();
                    InventoryFilter.NotHeld(_catalogNames, _heldNames, _filter, _notHeld);
                }
                else
                    // Wording proposed (T-0289 notes), not yet the author's.
                    note = "Items you do not hold are listed once the game's item list is read (" + Ctx.Inventory.CatalogStatus + ").";
            }
            if (note != _notHeldNote.text) _notHeldNote.text = note;
        }

        // The catalogue's names, phantoms left out while the held list hides
        // them (a pin on one would read x0 for good); labels as a held row's.
        private void BuildCatalogNames()
        {
            IList<ItemInfo> catalog = Ctx.Inventory.Catalog;
            bool hide = Ctx.Inventory.FilterPhantomItems;
            if (catalog.Count == _catalogBuiltFrom && hide == _catalogPhantomsHidden) return;
            _catalogBuiltFrom = catalog.Count;
            _catalogPhantomsHidden = hide;
            _catalogNames.Clear();
            _catalogLabels.Clear();
            for (int i = 0; i < catalog.Count; i++)
            {
                if (hide && !InventoryReader.IsRealItem(catalog[i].Id)) continue;
                _catalogNames.Add(catalog[i].Name);
                _catalogLabels.Add(new GUIContent(ItemWords.Say(catalog[i].Name) + "   x0   (id " + catalog[i].Id + ")"));
            }
        }

        private void RebuildWatchLines()
        {
            if (_watch.Count == 0)
            {
                _watchLines.Clear();
                _watchShownName.Clear();
                _watchShownAmount.Clear();
                return;
            }

            IList<ItemStack> stacks = Ctx.Inventory.Stacks;
            while (_watchLines.Count > _watch.Count)
            {
                _watchLines.RemoveAt(_watchLines.Count - 1);
                _watchShownName.RemoveAt(_watchShownName.Count - 1);
                _watchShownAmount.RemoveAt(_watchShownAmount.Count - 1);
            }

            for (int w = 0; w < _watch.Count; w++)
            {
                int amount = 0;
                string display = _watch[w];

                for (int i = 0; i < stacks.Count; i++)
                {
                    if (stacks[i].Name == null) continue;
                    // The names are plain ASCII: case ignored, no string per stack.
                    if (!string.Equals(stacks[i].Name, _watch[w], System.StringComparison.OrdinalIgnoreCase)) continue;
                    amount += stacks[i].Amount;
                    display = stacks[i].Name;
                }

                if (w < _watchLines.Count && amount == _watchShownAmount[w] && string.Equals(display, _watchShownName[w])) continue;
                string line = "  " + display + " x" + amount;
                if (w < _watchLines.Count)
                {
                    _watchLines[w] = line;
                    _watchShownName[w] = display;
                    _watchShownAmount[w] = amount;
                }
                else
                {
                    _watchLines.Add(line);
                    _watchShownName.Add(display);
                    _watchShownAmount.Add(amount);
                }
            }
        }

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

            for (int i = 0; i < _watchLines.Count; i++)
                hud.Pair("", _watchLines[i]);   // built with its indent
        }

        // ------------------------------------------------------------------
        private float _tabW;
        private MainWindowModule _main;

        // The fullscreen menu's list reaches the shared right edge; the old window keeps its margin.
        private bool MenuList
        {
            get
            {
                if (_main == null) _main = Host.Find<MainWindowModule>();
                return _main != null && _main.FullscreenMenu;
            }
        }
        private float _tabH;

        public override float MenuInset { get { return 10; } }

        public override void DrawTab(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;
            DrawContents(0);
        }

        // Rebuilt on the throttle, not in OnGUI.
        private readonly GUIContent _summary = new GUIContent("");

        private void RefreshTitle()
        {
            _summary.text = (Ctx.Inventory.Available
                ? _total + " items in " + _stackCount + " stacks" +
                  (Ctx.Inventory.FilteredOut > 0 ? " (" + Ctx.Inventory.FilteredOut + " filtered)" : "")
                : "inventory not resolved - load a game") +
                (_watch.Count > 0 ? "   |   pinned: " + _watch.Count : "   |   click a row to pin it to the HUD");
        }

        private void DrawContents(int id)
        {
            if (_rowStyle == null)
            {
                _rowStyle = UiKit.Style(GUI.skin.label);
                _rowStyle.alignment = TextAnchor.MiddleLeft;
                _rowStyle.padding = new RectOffset(4, 4, 0, 0);
                _notHeldStyle = UiKit.Style(_rowStyle);
                _notHeldStyle.normal.textColor = UiKit.DimColour;
                _notHeldStyle.hover.textColor = UiKit.DimColour;
            }

            float top = Ctx.InventoryTools != null ? Ctx.InventoryTools.DrawTools(4f, _tabW) : 4f;

            WinPx.Label(new Rect(10, top, 46, 22), "Filter");
            _filter = WinPx.TextField(new Rect(58, top, 200, 22), _filter);

            if (WinPx.Button(new Rect(266, top, 56, 22), "Clear")) _filter = "";
            if (!ReferenceEquals(_filter, _shownFilter)) RebuildShown();
            // No Refresh (T-0254): Tick rebuilds the rows 4 times a second while the tab shows.

            // Exploration toggles: the filter hides ids the autosplitter
            // proved are not real inventory contents (dev id 302 and
            // anything outside 29-311), but seeing the raw list is exactly
            // the kind of thing this tool exists for.
            bool filter = UiKit.Toggle(new Rect(10, top + 26, 130, 20),
                                     Ctx.Inventory.FilterPhantomItems, " hide phantoms");
            if (filter != Ctx.Inventory.FilterPhantomItems)
            {
                Ctx.Inventory.FilterPhantomItems = filter;
                _hidePhantomsCfg.Value = filter;
                Ctx.Inventory.Refresh();
                RebuildRowLabels();
            }

            bool zeros = UiKit.Toggle(new Rect(146, top + 26, 120, 20),
                                    Ctx.Inventory.ShowZeroAmounts, " show x0");
            if (zeros != Ctx.Inventory.ShowZeroAmounts)
            {
                Ctx.Inventory.ShowZeroAmounts = zeros;
                _showZerosCfg.Value = zeros;
                Ctx.Inventory.Refresh();
                RebuildRowLabels();
            }

            float y = top + 50f + UiText.Draw(10, top + 50f, _tabW - 20, _summary);
            if (_notHeldNote.text.Length > 0) y += UiText.Draw(10, y, _tabW - 20, _notHeldNote);

            Rect listRect = new Rect(8, y, _tabW - (MenuList ? 8f : 16f), _tabH - y - 10);
            DrawList(listRect);

        }

        private void DrawList(Rect listRect)
        {
            IList<ItemStack> stacks = Ctx.Inventory.Stacks;

            // The held rows, then the items not held the filter matches.
            int rows = _shown.Count + _notHeld.Count;
            Rect content = new Rect(0, 0, listRect.width - 20f, rows * RowHeight);
            _scroll = WinPx.BeginScrollView(listRect, _scroll, content);

            // Virtualised: only rows inside the viewport are drawn. Drawing
            // every row on every OnGUI pass is what caused the GC spike the
            // type explorer had to be rewritten to avoid.
            int first = Mathf.Max(0, (int)(_scroll.y / RowHeight) - 1);
            int visible = (int)(listRect.height / RowHeight) + 3;

            int last = Mathf.Min(rows - 1, first + visible);
            for (int thisRow = first; thisRow <= last; thisRow++)
            {
                if (thisRow >= _shown.Count)
                {
                    int c = _notHeld[thisRow - _shown.Count];
                    if (c >= _catalogNames.Count) continue;
                    if (IsPinned(_catalogNames[c]))
                        WinPx.Label(new Rect(2f, thisRow * RowHeight, 14f, RowHeight), PinMark);
                    if (WinPx.Button(new Rect(16f, thisRow * RowHeight, content.width - 16f, RowHeight), _catalogLabels[c], _notHeldStyle))
                        TogglePin(_catalogNames[c]);
                    continue;
                }

                int i = _shown[thisRow];
                if (i >= stacks.Count || i >= _rowLabels.Count) continue;

                Rect r = new Rect(16f, thisRow * RowHeight, content.width - 16f, RowHeight);

                if (IsPinned(stacks[i].Name))
                    WinPx.Label(new Rect(2f, thisRow * RowHeight, 14f, RowHeight), PinMark);

                if (WinPx.Button(r, _rowLabels[i], _rowStyle))
                    TogglePin(stacks[i].Name);
            }

            WinPx.EndScrollView();
        }

        private bool IsPinned(string name)
        {
            if (name == null) return false;
            for (int i = 0; i < _watch.Count; i++)
                if (string.Equals(_watch[i], name, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void TogglePin(string name)
        {
            if (name == null) return;
            int at = -1;
            for (int i = 0; i < _watch.Count && at < 0; i++)
                if (string.Equals(_watch[i], name, System.StringComparison.OrdinalIgnoreCase)) at = i;
            if (at >= 0) _watch.RemoveAt(at);
            else _watch.Add(name);
            RebuildWatchLines();
            RefreshTitle();
        }
    }
}
