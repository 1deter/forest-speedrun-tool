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
    // code. InventoryModule shows the Logs HUD value through
    // Ctx.InventoryTools. Config section and keys unchanged ([Inventory]
    // LogsInInventory, LogsInInventoryCap, ItemCapsOn, ItemCaps, FastBuilding).
    //
    // No tab (T-0781): the rows are Settings > GAME (the accepted mock
    // docs/mocks/T-0712-practice-settings.html, frames GAME / cap / capnum):
    // PLAYER (god mode, no blood, no stagger: DeathModule declares them),
    // WORLD (fast building, logs in the inventory as a tick and a number,
    // killed enemies after a restore: SavestateModule's row), ITEM CAPS under a ticked band (off: the rows grey
    // in place), a cap added by typing on its own row (the list form's
    // Adding row; capped items and logs not offered), the new row arriving
    // with its number picked for typing.
    // ------------------------------------------------------------------
    public sealed class InventoryToolsModule : OverlayModule, IInventoryTools
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }
        public override string Id { get { return "inventorytools"; } }
        public override ForestOverlay.Data.Feature Feature { get { return ForestOverlay.Data.Feature.Game; } }
        public override string DisplayName { get { return "Inventory tools"; } }
        public override bool IsPracticeOnly { get { return true; } }

        private const float RefreshInterval = 0.25f;
        private float _nextRefresh;

        // Logs in the inventory (Game/LogStore).
        private ConfigEntry<bool> _logsCfg;
        private ConfigEntry<int> _logCapCfg;
        private int _logsHudStored = int.MinValue, _logsHudCap;
        private bool _logsHudCfg;

        // Fast building (Game/FastBuild, v0.24.196).
        private ConfigEntry<bool> _fastBuildCfg;
        private bool _fastBuildMarked;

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
        private int _openCapRow = -1;     // a new cap's row: its number picked for typing on the next repaint
        private bool _capsMarked;
        private bool _capNamesResolved;   // names re-read once the game's item database answers
        // Run mode: a category that forces item caps / logs brings its own
        // numbers (author, 2026-10-02: a manhunt host sets them); the
        // runner's own stay saved and come back after the run.
        private List<KeyValuePair<int, int>> _runCaps = new List<KeyValuePair<int, int>>();
        private string _runCapsKey = "";          // category id + version the list was resolved for
        private bool _runCapsComplete;            // resolved against the game's item list
        private readonly List<GUIContent> _runCapLabels = new List<GUIContent>();
        private readonly List<GUIContent> _runCapNumbers = new List<GUIContent>();
        private readonly GUIContent _runCapsStatus = new GUIContent("");
        private bool _logsMarked;
        private string _logsHud;
        private string _logsHudStatus;
        private readonly GUIContent _logsStatus = new GUIContent("");

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _logsCfg = Ctx.Config.Bind("Inventory", "LogsInInventory", false,
                "Gameplay mod: picked-up logs are stored with a counter up to LogsInInventoryCap instead of carried in the arms. Marks practice.");
            _logCapCfg = Ctx.Config.Bind("Inventory", "LogsInInventoryCap", 5,
                "How many logs the inventory holds with LogsInInventory on (1-99).");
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
            // the cap is GAME's Logs in the inventory: the key opens Settings there, the row lit (T-0784)
            LogStore.Full = cap => Ctx.Notice.ShowAt(NoticeKind.Happened, "LOGS FULL", "the inventory holds " + cap, SettingsModule.TabId, "Settings",
                                                     SettingRows.PageOf(SettingRows.Logs), SettingRows.Logs);
            ctx.InventoryTools = this;   // InventoryModule reads the Logs HUD value
            DeclareSettings(ctx.Settings);   // Settings > GAME's WORLD and ITEM CAPS (T-0781, T-0955)
            _capAddDd.Adding = true;
        }

        public override void Shutdown()
        {
            if (ReferenceEquals(Ctx.InventoryTools, this)) Ctx.InventoryTools = null;
            LogStore.Full = null;
            LogStore.Shutdown();
            ItemCapPatch.Uninstall();
            FastBuild.Uninstall();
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

        // --------------------------------------------------------------------

        private int LogCap
        {
            get
            {
                return Ctx.Run.Forces("logs") && Ctx.Run.Category != null ? Ctx.Run.Category.EffectiveLogCap
                    : Mathf.Clamp(_logCapCfg.Value, GameNumbers.LogsMin, GameNumbers.LogsMax);
            }
        }

        private void TickLogs()
        {
            int logCap = LogCap;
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
            // Only what is wrong: on and not storing (in the world) says why under the row.
            string status = !_logsCfg.Value || stored >= 0 || PlayerRef.AtTitleScreen ? "" : "Logs in the inventory: " + LogStore.Status;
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
                _capLabels[i].text = CapName(_caps[i].Key);
                _capTexts.Add(_caps[i].Value.ToString());
            }
        }

        // A cap's row reads the item in runner words (T-0863); the id is what is saved.
        private string CapName(int id)
        {
            string n = Ctx.Inventory.NameForId(id);
            return n != null ? ItemWords.Say(n) : "Item " + id;
        }

        private bool _capsApplied;
        // Run mode: each mod follows the run's category - locked (off, the
        // saved setting kept), the runner's choice, or forced on.
        private bool CapsOn { get { return RunSetting("itemcaps", _capsOnCfg.Value); } }
        private bool LogsOn { get { return RunSetting("logs", _logsCfg.Value); } }
        private bool FastBuildOn { get { return RunSetting("fastbuild", _fastBuildCfg.Value); } }

        // Overlay features > Game off: none of the three applies (the settings stay, T-0786).
        private bool RunSetting(string feature, bool setting)
        {
            if (!Host.FeatureShown(ForestOverlay.Data.Feature.Game)) return false;
            return Ctx.Run.Forces(feature) || (setting && !Ctx.Run.Locks(feature));
        }

        /// The row is the run's category's, not the runner's, in a run.
        private bool RunLocked(string feature) { return Ctx.Run.Locks(feature) || Ctx.Run.Forces(feature); }

        private void TickCaps()
        {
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
                if (i >= _runCapLabels.Count) { _runCapLabels.Add(new GUIContent("")); _runCapNumbers.Add(new GUIContent("")); }
                _runCapLabels[i].text = CapName(_runCaps[i].Key);
                _runCapNumbers[i].text = _runCaps[i].Value.ToString();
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

        // The new row arrives at the game's own cap, its number picked for typing (mock capnum).
        private void AddCap(int id, string name)
        {
            if (id == ItemCapPatch.LogItemId || ItemCaps.IndexOf(_caps, id) >= 0) return;   // not offered
            int game = GameCapOf(id);
            int cap = game > 0 && game < ItemCaps.MaxCap ? game : 10;
            _caps.Add(new KeyValuePair<int, int>(id, cap));
            _capsCfg.Value = ItemCaps.Format(_caps);
            ApplyCaps();
            _openCapRow = _caps.Count - 1;
            Ctx.Log.LogInfo("Item caps: added " + name + " at " + cap + " (Settings).");
        }

        private void SetCap(int index, int cap)
        {
            if (index < 0 || index >= _caps.Count || _caps[index].Value == cap) return;
            _caps[index] = new KeyValuePair<int, int>(_caps[index].Key, cap);
            _capsCfg.Value = ItemCaps.Format(_caps);   // one write: the number is kept once (Enter or a click away)
            ApplyCaps();
            Ctx.Log.LogInfo("Item caps: " + _capLabels[index].text + " set to " + cap + " (Settings).");
        }

        private void RemoveCap(int index)
        {
            string name = _capLabels[index].text;
            _caps.RemoveAt(index);
            _capsCfg.Value = ItemCaps.Format(_caps);
            ApplyCaps();
            Ctx.Log.LogInfo("Item caps: removed " + name + " - the game's cap again (Settings).");
        }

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

        // --- Settings > GAME ---------------------------------------------------

        private static readonly GUIContent LogsText = new GUIContent("Logs in the inventory");
        private static readonly GUIContent AddCapText = new GUIContent("+  Item");
        // In a run the category decides: said once, in the band (T-0773's accept: not twice).
        private static readonly GUIContent ByCategoryText = new GUIContent("SET BY THE RUN'S CATEGORY");
        private static readonly GUIContent LockedText = new GUIContent("OFF DURING A RUN");
        // One WORLD row held by the run, the other live: said under that row (T-0781 review).
        private static readonly GUIContent RowByCategoryText = new GUIContent("Set by the run's category.");
        private static readonly GUIContent RowLockedText = new GUIContent("Off during a run.");
        private static readonly GUIContent RunCapsBack = new GUIContent("The list set here comes back after the run.");
        private readonly GUIContent _capCatalogText = new GUIContent("");
        private string _capCatalogFor;
        private int _logCapShownFor = int.MinValue;
        private string _logCapShown = "";
        private readonly object _logCapOwner = new object();

        private const float CrossW = 24f, NumGap = 14f;

        /// Settings > GAME (T-0781): returns the y below the page.
        // Settings > GAME (T-0781; T-0955: declared, drawn by the registry). PLAYER is the death
        // tools' (DeathModule); WORLD's band note only when the run holds both rows the same way,
        // else the held row says why under itself, so no note describes a live row; ITEM CAPS
        // under a ticked band (off: the rows grey in place, nothing moves).
        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.BandNote(this, SettingGroups.World, WorldNote);
            settings.Claim("game.fastbuild", _fastBuildCfg);   // its search row (T-0958)
            settings.Tick(this, SettingGroups.World, 10, "game.fastbuild", "Fast building", FastBuildShown, FlipFastBuild)
                    .Off(FastBuildHeld)
                    .NoteWhen(FastBuildNote);
            settings.Part(this, SettingGroups.World, 20, SettingRows.Logs, DrawLogsPart);
            // 30: the enemies after a restore (SavestateModule)
            settings.BandTick(this, SettingGroups.ItemCaps, CapsShown, CapsHeld, FlipCaps);
            settings.BandNote(this, SettingGroups.ItemCaps, CapsNote);
            settings.Part(this, SettingGroups.ItemCaps, 10, "game.itemcaps.rows", DrawCapRows);
        }

        private bool FastBuildShown() { return FastBuildOn; }
        private bool FastBuildHeld() { return RunLocked("fastbuild"); }
        private bool LogsHeld() { return RunLocked("logs"); }
        private bool CapsShown() { return CapsOn; }
        private bool CapsHeld() { return RunLocked("itemcaps"); }

        // The band says it when the run holds both WORLD rows the same way.
        private bool WorldBandSays()
        {
            return FastBuildHeld() && LogsHeld() && Ctx.Run.Forces("fastbuild") == Ctx.Run.Forces("logs");
        }

        private GUIContent WorldNote()
        {
            if (!WorldBandSays()) return null;
            return Ctx.Run.Forces("fastbuild") ? ByCategoryText : LockedText;
        }

        private string FastBuildNote()
        {
            if (!FastBuildHeld() || WorldBandSays()) return null;
            return Ctx.Run.Forces("fastbuild") ? RowByCategoryText.text : RowLockedText.text;
        }

        private void FlipFastBuild(bool on)
        {
            _fastBuildCfg.Value = on;
            LogSwitch("fast building", _fastBuildCfg.Value);
        }

        private GUIContent CapsNote()
        {
            bool forced = Ctx.Run.Forces("itemcaps");
            return forced || Ctx.Run.Locks("itemcaps") ? (forced ? ByCategoryText : LockedText) : null;
        }

        private void FlipCaps()
        {
            _capsOnCfg.Value = !_capsOnCfg.Value;
            ApplyCaps();
            LogSwitch("item caps", _capsOnCfg.Value);
        }

        // The logs row and, held by the run alone, why under it.
        private float DrawLogsPart(float x, float y, float w)
        {
            y = DrawLogsRow(x, y, w, MenuRows.PageRow);
            if (LogsHeld() && !WorldBandSays())
                y += UiText.DrawDim(x + MenuRows.BandPad, y + 2f, w - MenuRows.BandPad * 2f, Ctx.Run.Forces("logs") ? RowByCategoryText : RowLockedText) + 6f;
            return y;
        }

        private float DrawCapRows(float x, float y, float w) { return DrawCaps(x, y, w, MenuRows.PageRow); }

        private void LogSwitch(string what, bool on)
        {
            Ctx.Log.LogInfo("Settings: " + what + " " + (on ? "on" : "off") + " (GAME).");
        }

        // Logs in the inventory: the label, how many (typed in place), the tick (mock GAME).
        private float DrawLogsRow(float x, float y, float w, RowLook k)
        {
            float x0 = x + MenuRows.BandPad, bw = w;   // `w` is the page's band extent; the row sits inside it (T-0882)
            w -= MenuRows.BandPad * 2f;
            bool off = RunLocked("logs");
            bool on = LogsOn;
            int cap = LogCap;
            if (cap != _logCapShownFor) { _logCapShownFor = cap; _logCapShown = cap.ToString(); }
            LitRow.Mark(Ctx.Lit, SettingRows.Logs, new Rect(x, y, bw, k.H));   // LOGS FULL's row (T-0784)
            MenuRows.RowLine(x0, y, w);
            float tickR = x0 + w;
            Rect num = new Rect(tickR - MenuRows.TickSide - NumGap - MenuRows.NumW, y, MenuRows.NumW, k.H);
            Rect label = new Rect(x0, y, num.x - 8f - x0, k.H);
            Rect tick = new Rect(num.xMax, y, tickR - num.xMax, k.H);
            bool hot = !off && (MenuRows.Hot(label) || MenuRows.Hot(tick));
            MenuRows.Text(label, LogsText, k.Label, TextAnchor.MiddleLeft, off ? MenuRows.Faint : hot ? MenuRows.Hover : MenuRows.White, false);
            string typed = MenuRows.TypingText(_logCapOwner);
            string kept;
            // the number greys and does not type while its tick is off (I-0206), as the caps' rows do
            if (MenuRows.TypedValue(num, _logCapOwner, _logCapShown, k.Value, off || !on, false,
                                    GameNumbers.Bad(typed, GameNumbers.LogsMin, GameNumbers.LogsMax), out kept))
            {
                int v;
                if (GameNumbers.TryParse(kept, GameNumbers.LogsMin, GameNumbers.LogsMax, out v) && v != _logCapCfg.Value)
                {
                    _logCapCfg.Value = v;   // one write, once the number is kept (gotcha 60)
                    Ctx.Log.LogInfo("Settings: logs in the inventory hold " + v + " (GAME).");
                }
            }
            MenuRows.Tick(tickR, y + k.H * 0.5f, on, hot, off);
            if (!off && (MenuRows.Click(label) || MenuRows.Click(tick)))
            {
                _logsCfg.Value = !_logsCfg.Value;
                LogSwitch("logs in the inventory", _logsCfg.Value);
            }
            y += k.H;
            if (_logsStatus.text.Length > 0) y += UiText.DrawDim(x0, y + 2f, w, _logsStatus) + 6f;
            return y;
        }

        private float DrawCaps(float x, float y, float w, RowLook k)
        {
            float x0 = x + MenuRows.BandPad;   // `w` is the page's band extent; the rows sit inside it (T-0882)
            w -= MenuRows.BandPad * 2f;
            // the band, its tick and note: the registry's (DeclareSettings)
            bool forced = Ctx.Run.Forces("itemcaps");
            bool locked = RunLocked("itemcaps");

            if (forced)
            {
                // The category's numbers, grey: not the runner's to change.
                for (int i = 0; i < _runCaps.Count && i < _runCapLabels.Count; i++)
                {
                    MenuRows.RowLine(x0, y, w);
                    MenuRows.Text(new Rect(x0, y, w - CrossW - MenuRows.NumW - 8f, k.H), _runCapLabels[i], k.Label, TextAnchor.MiddleLeft, MenuRows.Faint, false);
                    MenuRows.Text(new Rect(x0 + w - CrossW - MenuRows.NumW, y, MenuRows.NumW, k.H), _runCapNumbers[i], k.Value, TextAnchor.MiddleRight, MenuRows.Faint, true);
                    y += k.H;
                }
                if (_runCapsStatus.text.Length > 0) y += UiText.DrawDim(x0, y + 2f, w, _runCapsStatus) + 2f;
                y += UiText.DrawDim(x0, y + 2f, w, RunCapsBack) + 6f;
                return y;
            }

            bool off = locked || !_capsOnCfg.Value;
            bool repaint = Event.current != null && Event.current.type == EventType.Repaint;
            for (int i = 0; i < _caps.Count && i < _capLabels.Count && i < _capTexts.Count; i++)
            {
                MenuRows.RowLine(x0, y, w);
                Rect num = new Rect(x0 + w - CrossW - MenuRows.NumW, y, MenuRows.NumW, k.H);
                MenuRows.Text(new Rect(x0, y, num.x - 8f - x0, k.H), _capLabels[i], k.Label, TextAnchor.MiddleLeft, off ? MenuRows.Faint : MenuRows.White, false);
                GUIContent owner = _capLabels[i];
                bool open = _openCapRow == i && repaint && !off;
                if (open) _openCapRow = -1;
                string typed = MenuRows.TypingText(owner);
                string kept;
                if (MenuRows.TypedValue(num, owner, _capTexts[i], k.Value, off, open,
                                        GameNumbers.Bad(typed, ItemCaps.MinCap, ItemCaps.MaxCap), out kept))
                {
                    int v;
                    if (GameNumbers.TryParse(kept, ItemCaps.MinCap, ItemCaps.MaxCap, out v)) SetCap(i, v);   // red: not kept
                }
                Rect cross = new Rect(x0 + w - CrossW, y, CrossW, k.H);
                bool ch = !off && MenuRows.Hot(cross);
                if (MenuRows.Repaint) Icons.Draw(IconKind.Cross, cross.center.x + 2f, cross.center.y, 10f, off ? MenuRows.Faint : ch ? MenuRows.Hover : MenuRows.Grey);
                if (!off && MenuRows.Click(cross)) { MenuRows.CancelTyping(); RemoveCap(i); break; }
                y += k.H;
            }
            if (_openCapRow >= _caps.Count) _openCapRow = -1;

            // the new row: "+ Item" until it opens, then the typing line itself, flush left like the items above
            if (_capChoices.Refresh(Ctx.Inventory)) _capTakenFor = -1;
            if (_capTakenFor != _caps.Count) RefreshCapTaken();
            _capAddDd.Tight = true;   // the game's items (T-0863)
            _capAddDd.SetItems(_capChoices.Items);
            _capAddDd.SetTaken(_capTaken);
            _capAddDd.Look(k.Value, Mathf.Round(k.H * 36f / 44f));
            bool any = _capChoices.Items.Length > 0;
            Rect row = new Rect(x0, y, w, k.H);
            MenuRows.RowLine(x0, y, w);
            if (off || !any) _capAddDd.Close();
            if (!_capAddDd.IsOpen)
            {
                // off: grey in place with the band's rows (I-0206), as the caps above it
                bool hot = !off && any && MenuRows.Hot(row);
                MenuRows.Text(row, AddCapText, k.Label, TextAnchor.MiddleLeft, off || !any ? MenuRows.Faint : hot ? MenuRows.Hover : MenuRows.Grey, false);
                if (!off && any && MenuRows.Click(row) && !Dropdown.AnyOpen) { MenuRows.CancelTyping(); _capAddDd.Open(); }
                y += k.H;
            }
            if (_capAddDd.IsOpen)
            {
                int add = _capAddDd.Draw(row, -1, "");
                if (add >= 0 && add < _capChoices.Ids.Length) AddCap(_capChoices.Ids[add], _capChoices.Items[add].Text);
                y += _capAddDd.Height;
            }
            if (!any)
            {
                // the catalogue not read yet: said, not an empty list
                string st = Ctx.Inventory.CatalogStatus;
                if (!ReferenceEquals(st, _capCatalogFor)) { _capCatalogFor = st; _capCatalogText.text = "The item list is not read yet (" + st + ")."; }
                y += UiText.DrawDim(x0, y + 2f, w, _capCatalogText) + 6f;
            }
            return y;
        }
    }
}
