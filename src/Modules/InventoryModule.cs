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
    // Also the home of "Logs in the inventory" (Game/LogStore), a
    // gameplay mod - off by default, marks practice when on.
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
        private int _logsHudStored = int.MinValue, _logsHudCap;
        private bool _logsHudCfg;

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

        // Logs in the inventory (Game/LogStore).
        private ConfigEntry<bool> _logsCfg;
        private ConfigEntry<int> _logCapCfg;
        private int _capLive = -1;         // < 0 = the config's value
        private float _capWriteAt;
        // Kept across launches (v0.24.191).
        private ConfigEntry<bool> _hidePhantomsCfg, _showZerosCfg;

        // Fast building (Game/FastBuild, v0.24.196).
        private ConfigEntry<bool> _fastBuildCfg;
        private bool _fastBuildMarked;
        private static readonly GUIContent FastBuildText = new GUIContent(
            "Hold the build button to keep adding resources to a blueprint, as Creative does - every resource still comes from " +
            "your inventory. Changes gameplay: marks practice.");

        // Item caps (Game/ItemCapPatch, v0.24.192): any item's carry cap.
        private ConfigEntry<bool> _capsOnCfg;
        private ConfigEntry<string> _capsCfg;
        private List<KeyValuePair<int, int>> _caps = new List<KeyValuePair<int, int>>();
        private readonly List<GUIContent> _capLabels = new List<GUIContent>();
        private readonly List<string> _capTexts = new List<string>();
        private string _capQuery = "";
        private readonly List<ItemInfo> _capResults = new List<ItemInfo>();
        private readonly List<GUIContent> _capResultLabels = new List<GUIContent>();
        private readonly GUIContent _capsStatus = new GUIContent("");
        private float _capsWriteAt;
        private bool _capsMarked;
        private bool _capNamesResolved;   // names re-read once the game's item database answers
        // Run mode: a category that forces item caps / logs brings its own
        // numbers (author, 2026-10-02: a manhunt host sets them); the
        // runner's own stay saved and come back after the run.
        private List<KeyValuePair<int, int>> _runCaps = new List<KeyValuePair<int, int>>();
        private string _runCapsKey = "";          // category id + version the list was resolved for
        private bool _runCapsComplete;            // resolved against the game's item list
        private readonly List<GUIContent> _runCapLabels = new List<GUIContent>();
        private readonly GUIContent _runCapsStatus = new GUIContent("");
        private readonly GUIContent _runLogCapText = new GUIContent("");
        private static readonly GUIContent RunCapsText = new GUIContent(
            "The run's category sets these caps for everyone; your own list is kept and comes back after the run.");
        private static readonly GUIContent CapsText = new GUIContent(
            "Carry as many of an item as you set (the game's own cap otherwise, pouches included). Find an item, add it, " +
            "type its cap. A cap below what you carry keeps the extra until the game next trims it. Logs: use the option above. " +
            "Changes gameplay: marks practice.");
        private string _capText;
        private bool _logsMarked;
        private string _logsHud;
        private string _logsHudStatus;
        private readonly GUIContent _logsStatus = new GUIContent("");
        private static readonly GUIContent LogsText = new GUIContent(
            "Picked-up logs go into the inventory up to the cap instead of into your arms - hands stay free, " +
            "no energy cost. A full store leaves the log on the ground. Building, fires, the log sled, holders " +
            "and repairs take from the store; a log on a zipline still needs the arms (turn this off). " +
            "Turning it off puts up to 2 back in your arms and drops the rest. Changes gameplay: marks practice.");

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _logsCfg = Ctx.Config.Bind("Inventory", "LogsInInventory", false,
                "Gameplay mod: picked-up logs are stored with a counter up to LogsInInventoryCap instead of carried in the arms. Marks practice.");
            _hidePhantomsCfg = Ctx.Config.Bind("Inventory", "HidePhantoms", true, "Inventory tab: hide ids that are not real inventory contents.");
            _showZerosCfg = Ctx.Config.Bind("Inventory", "ShowZeroAmounts", true, "Inventory tab: list items held 0 times.");
            Ctx.Inventory.FilterPhantomItems = _hidePhantomsCfg.Value;
            Ctx.Inventory.ShowZeroAmounts = _showZerosCfg.Value;
            _logCapCfg = Ctx.Config.Bind("Inventory", "LogsInInventoryCap", 5,
                "How many logs the inventory holds with LogsInInventory on (1-99).");
            _capText = _logCapCfg.Value.ToString();
            _capsOnCfg = Ctx.Config.Bind("Inventory", "ItemCapsOn", false,
                "Gameplay mod: the carry caps in ItemCaps replace the game's for those items. Marks practice.");
            _capsCfg = Ctx.Config.Bind("Inventory", "ItemCaps", "", "Item carry caps, item id : cap, separated by ';' (e.g. 53:50;57:30).");
            ItemCapPatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            _fastBuildCfg = Ctx.Config.Bind("Inventory", "FastBuilding", false,
                "Gameplay mod: hold the build button to keep adding resources to a blueprint (Creative's pace), resources still used. Marks practice.");
            FastBuild.Install(ctx.Log, OverlayPlugin.PluginGuid);
            _caps = ItemCaps.Parse(_capsCfg.Value);
            ApplyCaps();
            LogStore.Init(ctx.Log, OverlayPlugin.PluginGuid);
            LogStore.Full = cap => Ctx.Notice.Show("Logs: the inventory holds " + cap + " - full", 3f);
        }

        public override void Shutdown()
        {
            FlushLogCap(true);
            LogStore.Full = null;
            LogStore.Shutdown();
            ItemCapPatch.Uninstall();
            FastBuild.Uninstall();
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

            TickLogs();
            TickCaps();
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

        private void FlushLogCap(bool force)
        {
            if (_capLive < 0 || (!force && Time.unscaledTime < _capWriteAt)) return;
            _logCapCfg.Value = _capLive;
            _capLive = -1;
        }

        private void TickLogs()
        {
            FlushLogCap(false);
            int logCap = Ctx.Run.Forces("logs") && Ctx.Run.Category != null ? Ctx.Run.Category.EffectiveLogCap : Mathf.Clamp(_capLive >= 0 ? _capLive : _logCapCfg.Value, 1, 99);
            if (logCap != LogStore.Cap || _runLogCapText.text.Length == 0) _runLogCapText.text = logCap + "   (the run's category)";
            LogStore.Cap = logCap;
            LogStore.Maintain(LogsOn && !PlayerRef.AtTitleScreen);
            if (LogStore.Active && !_logsMarked)
            {
                _logsMarked = true;
                Ctx.Practice.Mark("logs in the inventory");
            }
            if (!LogsOn) _logsMarked = false;

            int stored = LogStore.Stored();
            // Built when a number (or the status, while not storing) changes.
            if (stored == _logsHudStored && LogStore.Cap == _logsHudCap && _logsCfg.Value == _logsHudCfg &&
                (stored >= 0 || !_logsCfg.Value || ReferenceEquals(LogStore.Status, _logsHudStatus))) return;
            _logsHudStored = stored;
            _logsHudCap = LogStore.Cap;
            _logsHudCfg = _logsCfg.Value;
            _logsHudStatus = LogStore.Status;
            string hud = stored >= 0 ? stored + " / " + LogStore.Cap : null;
            if (hud != _logsHud) _logsHud = hud;
            string status = !_logsCfg.Value ? "" :
                stored >= 0 ? "Stored: " + stored + " / " + LogStore.Cap + " logs" : "Logs in the inventory: " + LogStore.Status;
            if (status != _logsStatus.text) _logsStatus.text = status;
        }

        /// The caps in force: the run category's when it forces them.
        private List<KeyValuePair<int, int>> CapsInForce { get { return Ctx.Run.Forces("itemcaps") ? _runCaps : _caps; } }

        private void ApplyCaps()
        {
            _capsApplied = CapsOn;
            ItemCapPatch.Set(_capsApplied ? CapsInForce : null);
            _capTexts.Clear();
            for (int i = 0; i < _caps.Count; i++)
            {
                if (i >= _capLabels.Count) _capLabels.Add(new GUIContent(""));
                string name = Ctx.Inventory.NameForId(_caps[i].Key) ?? "item " + _caps[i].Key;
                _capLabels[i].text = name + "  (id " + _caps[i].Key + ")";
                _capTexts.Add(_caps[i].Value.ToString());
            }
        }

        private bool _capsApplied;
        // Run mode: each mod follows the run's category - locked (off, the
        // saved setting kept), the runner's choice, or forced on.
        private bool CapsOn { get { return RunSetting("itemcaps", _capsOnCfg.Value); } }
        private bool LogsOn { get { return RunSetting("logs", _logsCfg.Value); } }
        private bool FastBuildOn { get { return RunSetting("fastbuild", _fastBuildCfg.Value); } }

        private bool RunSetting(string feature, bool setting)
        {
            return Ctx.Run.Forces(feature) || (setting && !Ctx.Run.Locks(feature));
        }

        /// The toggle's label and whether it can be clicked, in a run.
        private bool RunLocked(string feature) { return Ctx.Run.Locks(feature) || Ctx.Run.Forces(feature); }

        private string RunToggleText(string feature, string name, string normal)
        {
            if (Ctx.Run.Forces(feature)) return " " + name + " - on for this run (the category)";
            if (Ctx.Run.Locks(feature)) return " " + name + " - locked during a run";
            return normal;
        }

        private void TickCaps()
        {
            if (_capsWriteAt > 0f && Time.unscaledTime >= _capsWriteAt)
            {
                _capsWriteAt = 0f;
                _capsCfg.Value = ItemCaps.Format(_caps);
            }
            if (!_capNamesResolved && _caps.Count > 0 && Ctx.Inventory.NameForId(_caps[0].Key) != null) { _capNamesResolved = true; ApplyCaps(); }
            ResolveRunCaps();
            // Run mode: caps off (the saved setting kept), back on after.
            bool capsOn = CapsOn;
            if (capsOn != _capsApplied) ApplyCaps();
            int inForce = CapsInForce.Count;
            bool active = capsOn && inForce > 0 && !PlayerRef.AtTitleScreen && Ctx.Inventory.Available;
            Ctx.Practice.SetOn("item caps", capsOn && inForce > 0);
            Ctx.Practice.SetOn("logs in the inventory", LogsOn);
            FastBuild.On = FastBuildOn && !PlayerRef.AtTitleScreen;
            Ctx.Practice.SetOn("fast building", FastBuildOn);
            if (FastBuild.On && !_fastBuildMarked) { _fastBuildMarked = true; Ctx.Practice.Mark("fast building"); }
            if (!FastBuildOn) _fastBuildMarked = false;
            if (active && !_capsMarked)
            {
                _capsMarked = true;
                Ctx.Practice.Mark("item caps");
                Ctx.Log.LogInfo("Item caps: " + ItemCaps.Format(CapsInForce) + (Ctx.Run.Forces("itemcaps") ? " (the run's category)" : "") +
                                " (" + ItemCapPatch.Status + ").");
            }
            if (!capsOn) _capsMarked = false;
        }

        // The forced category's caps by item id: resolved when the run's
        // category (or its version) changes, and again each tick until every
        // name is found (the item database can answer late after a load).
        private void ResolveRunCaps()
        {
            RunCategory cat = Ctx.Run.Forces("itemcaps") ? Ctx.Run.Category : null;
            string key = cat == null ? "" : cat.Id + " v" + cat.Version;
            // Again for the same version only once the item list is readable.
            if (key == _runCapsKey && (_runCapsComplete || cat == null || !Ctx.Inventory.CatalogReady)) return;
            _runCapsKey = key;
            _runCaps = new List<KeyValuePair<int, int>>();
            List<string> missing = new List<string>();
            if (cat != null)
                for (int i = 0; i < cat.ItemCaps.Count; i++)
                {
                    string name = cat.ItemCaps[i].Key;
                    int id = Ctx.Inventory.IdForName(name);
                    if (id == ItemCapPatch.LogItemId && id != 0) { missing.Add(name + " (logs use the log cap)"); continue; }
                    if (id <= 0) { missing.Add(name); continue; }
                    if (ItemCaps.IndexOf(_runCaps, id) < 0) _runCaps.Add(new KeyValuePair<int, int>(id, cat.ItemCaps[i].Value));
                }
            for (int i = 0; i < _runCaps.Count; i++)
            {
                if (i >= _runCapLabels.Count) _runCapLabels.Add(new GUIContent(""));
                _runCapLabels[i].text = (Ctx.Inventory.NameForId(_runCaps[i].Key) ?? "item " + _runCaps[i].Key) + "   " + _runCaps[i].Value;
            }
            _runCapsComplete = Ctx.Inventory.CatalogReady;   // a name missing then stays missing
            _runCapsStatus.text = cat == null ? "" :
                cat.ItemCaps.Count == 0 ? "The category sets no item caps: the game's own apply." :
                missing.Count == 0 ? "" :
                !Ctx.Inventory.CatalogReady ? "Waiting for the game's item list to apply the category's caps..." :
                "Not in the game's item list, so not capped: " + string.Join(", ", missing.ToArray()) + ".";
            if (cat != null && missing.Count > 0 && Ctx.Inventory.CatalogReady)
                Ctx.Log.LogWarning("Item caps: the run's category " + key + " names items the game does not have: " + string.Join(", ", missing.ToArray()) + ".");
            if (cat != null) Ctx.Log.LogInfo("Item caps: the run's category " + key + " - " + ItemCaps.Format(_runCaps) + ".");
            ApplyCaps();
        }

        /// The game's cap for an item now (before ours applies to it).
        private int GameCapOf(int id)
        {
            try
            {
                object inv = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory");
                System.Reflection.MethodInfo m = inv != null ? inv.GetType().GetMethod("GetMaxAmountOf", new[] { typeof(int) }) : null;
                if (m != null) return (int)m.Invoke(inv, new object[] { id });
            }
            catch (System.Exception) { }
            return 0;
        }

        private void AddCap(ItemInfo item)
        {
            if (item.Id == ItemCapPatch.LogItemId) { _capsStatus.text = "Logs have their own option above (Logs in the inventory)."; return; }
            if (ItemCaps.IndexOf(_caps, item.Id) >= 0) { _capsStatus.text = item.Name + " is in the list already."; return; }
            int game = GameCapOf(item.Id);
            int cap = game > 0 && game < ItemCaps.MaxCap ? game : 10;
            _caps.Add(new KeyValuePair<int, int>(item.Id, cap));
            _capsCfg.Value = ItemCaps.Format(_caps);
            _capQuery = "";
            _capResults.Clear();
            ApplyCaps();
            _capsStatus.text = "Added " + item.Name + " at the game's cap (" + cap + ") - type the cap you want.";
        }

        private void RemoveCap(int index)
        {
            string name = _capLabels[index].text;
            _caps.RemoveAt(index);
            _capsCfg.Value = ItemCaps.Format(_caps);
            ApplyCaps();
            _capsStatus.text = "Removed " + name + " - the game's cap again.";
        }

        private float DrawFastBuild(float y)
        {
            float w = _tabW - 20f;
            bool guiWas = GUI.enabled;
            GUI.enabled = guiWas && !RunLocked("fastbuild");
            bool on = UiKit.Toggle(new Rect(10, y, w, 22), _fastBuildCfg.Value, RunToggleText("fastbuild", "Fast building", " Fast building - hold to add, like Creative (gameplay mod, practice)"));
            GUI.enabled = guiWas;
            if (on != _fastBuildCfg.Value) _fastBuildCfg.Value = on;
            y += 24f;
            if (!_fastBuildCfg.Value) return y + 4f;
            y += UiText.Note(30, y, w - 20f, FastBuildText) + 8f;
            return y;
        }

        // Below the logs; returns the y below it.
        private float DrawCaps(float y)
        {
            float w = _tabW - 20f;
            bool guiWas = GUI.enabled;
            GUI.enabled = guiWas && !RunLocked("itemcaps");
            bool on = UiKit.Toggle(new Rect(10, y, w, 22), _capsOnCfg.Value, RunToggleText("itemcaps", "Item caps", " Item caps (gameplay mod, practice)"));
            GUI.enabled = guiWas;
            if (on != _capsOnCfg.Value) { _capsOnCfg.Value = on; ApplyCaps(); }
            y += 24f;
            if (Ctx.Run.Forces("itemcaps"))
            {
                // The category's numbers, greyed: not the runner's to change.
                GUI.enabled = false;
                for (int i = 0; i < _runCaps.Count && i < _runCapLabels.Count; i++)
                {
                    WinPx.Label(new Rect(30, y, w - 20f, 22), _runCapLabels[i]);
                    y += 22f;
                }
                GUI.enabled = guiWas;
                if (_runCapsStatus.text.Length > 0) y += UiText.Draw(30, y, w - 20f, _runCapsStatus) + 2f;
                y += UiText.Note(30, y, w - 20f, RunCapsText) + 8f;
                return y;
            }
            if (!_capsOnCfg.Value) return y + 4f;

            for (int i = 0; i < _caps.Count && i < _capLabels.Count && i < _capTexts.Count; i++)
            {
                WinPx.Label(new Rect(30, y, 260, 22), _capLabels[i]);
                string t = WinPx.TextField(new Rect(294, y, 60, 22), _capTexts[i]);
                if (t != _capTexts[i])
                {
                    _capTexts[i] = t;
                    int cap;
                    if (int.TryParse(t, out cap) && cap >= ItemCaps.MinCap && cap <= ItemCaps.MaxCap)
                    {
                        _caps[i] = new KeyValuePair<int, int>(_caps[i].Key, cap);
                        ItemCapPatch.Set(_caps);
                        _capsWriteAt = Time.unscaledTime + 0.6f;   // one config write once typing stops
                    }
                }
                if (WinPx.Button(new Rect(360, y, 24, 22), "x")) { RemoveCap(i); break; }
                y += 24f;
            }

            WinPx.Label(new Rect(30, y, 60, 22), "Find");
            string q = WinPx.TextField(new Rect(90, y, 200, 22), _capQuery);
            if (q != _capQuery)
            {
                _capQuery = q;
                Ctx.Inventory.SearchItems(q, _capResults, 6);
                while (_capResultLabels.Count < _capResults.Count) _capResultLabels.Add(new GUIContent(""));
                for (int i = 0; i < _capResults.Count; i++) _capResultLabels[i].text = "+ " + _capResults[i].Name;
            }
            y += 24f;
            for (int i = 0; i < _capResults.Count && i < _capResultLabels.Count; i++)
            {
                if (WinPx.Button(new Rect(90, y, 200, 20), _capResultLabels[i])) { AddCap(_capResults[i]); break; }
                y += 22f;
            }
            y += UiText.Draw(30, y, w - 20f, _capsStatus) + 2f;
            y += UiText.Note(30, y, w - 20f, CapsText) + 8f;
            return y;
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
            if (_logsHud != null) hud.Pair("Logs", _logsHud);

            for (int i = 0; i < _watchLines.Count; i++)
                hud.Pair("", _watchLines[i]);   // built with its indent
        }

        // ------------------------------------------------------------------
        private float _tabW;
        private float _tabH;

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

            float top = DrawFastBuild(DrawCaps(DrawLogs(4f)));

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

            Rect listRect = new Rect(8, y, _tabW - 16, _tabH - y - 10);
            DrawList(listRect);

        }

        // The gameplay mod, above the list. Returns the y below it.
        private float DrawLogs(float y)
        {
            float w = _tabW - 20f;
            bool guiWas = GUI.enabled;
            GUI.enabled = guiWas && !RunLocked("logs");
            bool on = UiKit.Toggle(new Rect(10, y, w, 22), _logsCfg.Value,
                                 RunToggleText("logs", "Logs in the inventory", " Logs in the inventory (gameplay mod, practice)"));
            GUI.enabled = guiWas;
            if (on != _logsCfg.Value) _logsCfg.Value = on;
            y += 24f;
            bool forced = Ctx.Run.Forces("logs");
            if (!_logsCfg.Value && !forced) return y + 4f;

            WinPx.Label(new Rect(30, y, 110, 22), "Logs it holds");
            if (forced)
            {
                // The category's number, greyed (the runner's own is kept).
                GUI.enabled = false;
                WinPx.Label(new Rect(140, y, w - 130f, 22), _runLogCapText);
                GUI.enabled = guiWas;
            }
            else
            {
                string t = WinPx.TextField(new Rect(140, y, 50, 22), _capText);
                if (t != _capText)
                {
                    _capText = t;
                    int cap;
                    if (int.TryParse(t, out cap) && cap >= 1 && cap <= 99)
                    {
                        // Held here and written once the typing stops (FlushLogCap): a config write
                        // saves the whole file, on every keystroke otherwise (gotcha 60).
                        _capLive = cap;
                        _capWriteAt = Time.unscaledTime + 0.5f;
                    }
                }
            }
            y += 26f;
            y += UiText.Draw(30, y, w - 20f, _logsStatus) + 2f;
            y += UiText.Note(30, y, w - 20f, LogsText) + 8f;
            return y;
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
