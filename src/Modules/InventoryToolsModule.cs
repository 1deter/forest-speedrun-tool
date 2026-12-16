using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The inventory's gameplay mods (T-0474, out of InventoryModule):
    // "Logs in the inventory" (Game/LogStore), item caps (Game/ItemCapPatch)
    // and fast building (Game/FastBuild). Each is off by default and marks
    // practice when on. In the practice file: the run file holds no item-cap
    // code, and no Inventory tab (T-0752: the game's inventory shows what is
    // held, tracked items are Edit HUD values). This module's tab holds the
    // tools alone, no item list; InventoryModule shows the Logs HUD value
    // through Ctx.InventoryTools. Config section and keys unchanged
    // ([Inventory] LogsInInventory, LogsInInventoryCap, ItemCapsOn, ItemCaps,
    // FastBuilding).
    // ------------------------------------------------------------------
    public sealed class InventoryToolsModule : OverlayModule, IInventoryTools
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }
        public override string Id { get { return "inventorytools"; } }
        public override string DisplayName { get { return "Inventory tools"; } }
        public override bool IsPracticeOnly { get { return true; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Inventory"; } }
        public override int TabOrder { get { return 40; } }
        public override float MenuInset { get { return 10; } }

        private const float RefreshInterval = 0.25f;
        private float _nextRefresh;

        // Logs in the inventory (Game/LogStore).
        private ConfigEntry<bool> _logsCfg;
        private ConfigEntry<int> _logCapCfg;
        private int _capLive = -1;         // < 0 = the config's value
        private float _capWriteAt;
        private int _logsHudStored = int.MinValue, _logsHudCap;
        private bool _logsHudCfg;

        // Fast building (Game/FastBuild, v0.24.196).
        private ConfigEntry<bool> _fastBuildCfg;
        private bool _fastBuildMarked;
        private static readonly GUIContent FastBuildText = new GUIContent(
            "Hold the build button to keep adding resources to a blueprint, as Creative does - every resource still comes from " +
            "the inventory. Changes gameplay: marks practice.");

        // Item caps (Game/ItemCapPatch, v0.24.192): any item's carry cap.
        private ConfigEntry<bool> _capsOnCfg;
        private ConfigEntry<string> _capsCfg;
        private List<KeyValuePair<int, int>> _caps = new List<KeyValuePair<int, int>>();
        private readonly List<GUIContent> _capLabels = new List<GUIContent>();
        private readonly List<string> _capTexts = new List<string>();
        // Adding a cap: a row of its own that is the typing line, the game's items under it;
        // an item capped already and logs (their own row) are not offered (T-0774, mock
        // T-0712-practice-settings.html cap).
        private readonly Dropdown _capAddDd = new Dropdown();
        private readonly ItemChoices _capChoices = new ItemChoices();
        private bool[] _capTaken = new bool[0];
        private int _capTakenFor = -1;
        private static readonly GUIContent AddCapText = new GUIContent("Add an item");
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
            "The run's category sets these caps for everyone; the list set here is kept and comes back after the run.");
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
            "Picked-up logs go into the inventory up to the cap instead of into the arms - hands stay free, " +
            "no energy cost. A full store leaves the log on the ground. Building, fires, the log sled, holders " +
            "and repairs take from the store; a log on a zipline still needs the arms (turn this off). " +
            "Turning it off puts up to 2 back in the arms and drops the rest. Changes gameplay: marks practice.");

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _logsCfg = Ctx.Config.Bind("Inventory", "LogsInInventory", false,
                "Gameplay mod: picked-up logs are stored with a counter up to LogsInInventoryCap instead of carried in the arms. Marks practice.");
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
            ctx.InventoryTools = this;   // InventoryModule reads the Logs HUD value
        }

        public override void Shutdown()
        {
            if (ReferenceEquals(Ctx.InventoryTools, this)) Ctx.InventoryTools = null;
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

        // The tab scrolls by whole rows with the flat bar (Core/BlockFrame, T-0775).
        private readonly BlockFrame _frame = new BlockFrame();
        private const int BarId = 0x5e81;

        public override void DrawTab(Rect area)
        {
            float cw = _frame.Begin(BarId, new Rect(0f, 0f, area.width, area.height), MenuRows.Black);
            _frame.End(DrawTools(4f, cw) + 10f);
        }

        public override void Tick()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;
            TickLogs();
            TickCaps();
        }

        // IInventoryTools ----------------------------------------------------

        public string LogsHud { get { return _logsHud; } }

        private float DrawTools(float y, float tabW)
        {
            return DrawFastBuild(DrawCaps(DrawLogs(y, tabW), tabW), tabW);
        }

        // --------------------------------------------------------------------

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
            ApplyCaps();
            _capsStatus.text = "Added " + item.Name + " at the game's cap (" + cap + ") - type the cap you want.";
        }

        private string _capCatalogFor;
        private readonly GUIContent _capCatalogText = new GUIContent("");

        // The items not offered for a new cap: the capped ones, and logs (their own row above).
        private void RefreshCapTaken()
        {
            _capTakenFor = _caps.Count;
            int[] ids = _capChoices.Ids;
            if (_capTaken.Length != ids.Length) _capTaken = new bool[ids.Length];
            for (int i = 0; i < ids.Length; i++)
                _capTaken[i] = ids[i] == ItemCapPatch.LogItemId || ItemCaps.IndexOf(_caps, ids[i]) >= 0;
            _capAddDd.SetTaken(_capTaken);
            _capAddDd.TakenChanged();
        }

        private void RemoveCap(int index)
        {
            string name = _capLabels[index].text;
            _caps.RemoveAt(index);
            _capsCfg.Value = ItemCaps.Format(_caps);
            ApplyCaps();
            _capsStatus.text = "Removed " + name + " - the game's cap again.";
        }

        private float DrawFastBuild(float y, float tabW)
        {
            float w = tabW - 20f;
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
        private float DrawCaps(float y, float tabW)
        {
            float w = tabW - 20f;
            bool guiWas = GUI.enabled;
            // ITEM CAPS: a heading band with its master tick (the kit, T-0773; mock
            // T-0712-practice-settings GAME); off, the caps grey in place - nothing moves.
            GUI.enabled = guiWas && !RunLocked("itemcaps");
            bool flip = MenuRows.BandTick(10f, ref y, w, ItemCapsHead, _capsOnCfg.Value, 0f);
            GUI.enabled = guiWas;
            if (flip) { _capsOnCfg.Value = !_capsOnCfg.Value; ApplyCaps(); }
            y += 4f;
            // Locked in a run: why, short and grey under the band, as the locked rows say it
            // in their label (RunToggleText; checker, T-0773).
            GUIContent why = Ctx.Run.Forces("itemcaps") ? CapsForcedWhy : Ctx.Run.Locks("itemcaps") ? CapsLockedWhy : null;
            if (why != null) y += UiText.DrawDim(30, y, w - 20f, why);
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
            GUI.enabled = guiWas && _capsOnCfg.Value;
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

            // the new row: its label until it opens, then the typing line itself, flush left like the items above
            if (_capChoices.Refresh(Ctx.Inventory)) _capTakenFor = -1;
            if (_capTakenFor != _caps.Count) RefreshCapTaken();
            _capAddDd.Adding = true;
            _capAddDd.SetItems(_capChoices.Items);
            _capAddDd.SetTaken(_capTaken);
            if (!_capAddDd.IsOpen) WinPx.Label(new Rect(30, y, 260, 22), AddCapText);
            int add = _capAddDd.Draw(new Rect(30, y - 1f, 354f, 24f), -1, "");
            if (add >= 0 && add < _capChoices.Ids.Length)
            {
                ItemInfo item;
                item.Id = _capChoices.Ids[add];
                item.Name = _capChoices.Items[add].Text;
                AddCap(item);
            }
            y += _capAddDd.Height + 2f;
            if (_capChoices.Items.Length == 0)
            {
                // the catalogue not read yet: said, not an empty list
                string st = Ctx.Inventory.CatalogStatus;
                if (!ReferenceEquals(st, _capCatalogFor)) { _capCatalogFor = st; _capCatalogText.text = "The item list is not read yet (" + st + ")."; }
                y += UiText.DrawDim(30, y, w - 20f, _capCatalogText) + 2f;
            }
            y += UiText.Draw(30, y, w - 20f, _capsStatus) + 2f;
            y += UiText.Note(30, y, w - 20f, CapsText) + 8f;
            GUI.enabled = guiWas;
            return y;
        }

        private static readonly GUIContent ItemCapsHead = new GUIContent("ITEM CAPS");
        private static readonly GUIContent CapsForcedWhy = new GUIContent("On for this run (the category)");
        private static readonly GUIContent CapsLockedWhy = new GUIContent("Locked during a run");

        // The gameplay mod, above the list. Returns the y below it.
        private float DrawLogs(float y, float tabW)
        {
            float w = tabW - 20f;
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
    }
}
