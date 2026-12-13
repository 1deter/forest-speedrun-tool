using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // 100% tracking. INFO-ONLY.
    //
    // Tracked here:
    //   1. a unique-item collection (weapons, story documents, drawings,
    //      tapes, toy pieces, keycards...)
    //   2. the survival book's nature guide - animals, birds, fish,
    //      plants, grouped by the book page they are on
    //   3. the survival book's To Do List
//   4. the passenger manifest - found / missing by seat (Game/PassengerReader)
    //
    // The tab follows speedrun.com's 100% rules (T-0752, docs/mocks/T-0712-
    // lists.html): six blocks, one per column, with groups and counts;
    // ALL / MISSING. The layout is Data/HundredLayout; this module reads
    // the game, hands it the readings and draws what comes back.
    //
    // The collection list is DATA (config/ForestOverlay/collectibles), not
    // code, because what counts is an admin decision that will change
    // without the plugin changing.
    //
    // An earlier version showed the in-game bestiary instead. That was
    // wrong - it is not part of the requirement, and the game carries two
    // bestiary components so it also rendered twice.
    //
    // Collection state LATCHES: once an item has been seen in the
    // inventory it stays ticked. Story items persist, but latching means
    // the checklist cannot un-tick itself if something is dropped, and it
    // survives an item being consumed mid-run.
    //
    // Flower and plant COORDINATES are deliberately absent - the author
    // judged that over the line for the category.
    // ------------------------------------------------------------------
    public sealed class CollectiblesModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float RefreshInterval = 1f;
        // How often the list's files are looked at while the tab shows
        // (T-0254: an edited list reads itself, no Reload list button).
        private const float ListCheckInterval = 2f;

        public override string Id { get { return "collectibles"; } }
        public override string DisplayName { get { return "100%"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "100%"; } }
        public override int TabOrder { get { return 47; } }   // after Deaths (45), before Settings (60)

        private SurvivalBookReader _book;
        private NatureGuideReader _nature;
        private PassengerReader _passengers;
        private CollectionList _list;
        private FolderStamp _listFiles;
        private float _nextRefresh;
        private bool _resolved;

        private float _tabW;
        private float _tabH;
        private Vector2 _scroll;

        private bool _missingOnly;
        private bool _pinSummary;
        // Kept across launches (v0.24.191, runner maks: settings that persist).
        // The checkbox is gone from the tab (T-0752); the switch lives in
        // Settings -> HUD and Edit HUD through HudSettings.
        private BepInEx.Configuration.ConfigEntry<bool> _pinSummaryCfg;

        // What the tab draws: built on the 1 s refresh while it shows.
        private HundredView _view;
        private int _capBuilt = -1;
        private int _capNow = 400;
        private string _totalWord = "FOUND", _totalNum = "";
        private readonly GUIContent _stateText = new GUIContent("");
        private bool _hasState;

        private GUIStyle _flat, _itemStyle, _countStyle, _groupStyle, _groupCountStyle, _blockStyle, _blockCountStyle,
                         _subStyle, _totalStyle, _totalWordStyle, _seatStyle;

        // Pixels per tenth of a row (Data/HundredLayout.Cost).
        private const float Px = 2.1f;
        private const float ColGap = 20f;
        private static readonly Color Found = new Color(1f, 1f, 1f, 1f);
        private static readonly Color Missing = new Color(0.478f, 0.478f, 0.478f, 1f);
        private static readonly Color Green = new Color(0.4f, 0.85f, 0.45f, 1f);
        private static readonly Color Band = new Color(1f, 1f, 1f, 0.09f);
        private static readonly Color Line = new Color(1f, 1f, 1f, 0.10f);
        private static readonly Color Yellow = new Color(0.89f, 0.765f, 0f, 1f);

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _pinSummaryCfg = ctx.Config.Bind("100%", "TotalsOnHud", false, "Show the 100% totals on the HUD.");
            _pinSummary = _pinSummaryCfg.Value;
            // Settings -> HUD and Edit HUD switch the totals through the HUD's settings.
            HudSettings hud = Host.Hud.Settings;
            hud.ExternalGet = delegate { return TotalsOnHud; };
            hud.ExternalSet = delegate (bool on) { TotalsOnHud = on; };
            Host.Hud.Widgets.RegisterProfileEntry(_pinSummaryCfg, delegate (object v) { TotalsOnHud = (bool)v; });

            _book = new SurvivalBookReader(ctx.Log);
            _nature = new NatureGuideReader(ctx.Log, ctx.Inventory.NameForId);
            _passengers = new PassengerReader(ctx.Log);
            _list = new CollectionList(new Core.BepLog(ctx.Log), ctx.ConfigDirectory);
            _list.WriteReadmeIfMissing();
            _listFiles = new FolderStamp(_list.Folder, ListCheckInterval, "*.txt");
            _listFiles.Take(Time.unscaledTime);
            _list.Reload();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("tab.collectibles", KeyCode.None, "Open 100% tab", OpenMyTab);
        }

        public override void Tick()
        {
            // The rows (a few hundred strings) are only built while the tab
            // shows - every second behind a closed window they were the
            // overlay's biggest idle garbage. The first frame on the tab
            // refreshes at once - and looks at the list's files, read again
            // when one was added, removed or edited (T-0254).
            bool showing = TabShowing;
            if (showing && !_wasShowing) { _nextRefresh = 0f; _listFiles.CheckNow(); }
            _wasShowing = showing;

            if (showing && _listFiles.Changed(Time.unscaledTime))
            {
                _list.Reload();   // keeps what was collected (CollectionList)
                _resolved = false;
                _nextRefresh = 0f;
            }

            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;

            _book.Refresh();
            _nature.Refresh();
            _passengers.Refresh();

            // Names resolve once the item catalogue exists, which needs the
            // game loaded - so keep trying until it takes.
            if (!_resolved)
            {
                Ctx.Inventory.BuildCatalog();
                if (Ctx.Inventory.Catalog.Count > 0)
                {
                    _list.Resolve(FindItemId);
                    _resolved = true;
                }
            }

            UpdateSeen();
            if (showing) RebuildRows();
        }

        private bool _wasShowing;

        /// Exact name match first, then a unique substring. Deliberately
        /// refuses an ambiguous match rather than guessing, so a wrong tick
        /// never appears.
        private int FindItemId(string name)
        {
            IList<ItemInfo> catalog = Ctx.Inventory.Catalog;
            string lower = name.ToLowerInvariant();

            for (int i = 0; i < catalog.Count; i++)
                if (catalog[i].Name.ToLowerInvariant() == lower) return catalog[i].Id;

            int found = -1;

            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog[i].Name.ToLowerInvariant().IndexOf(lower, System.StringComparison.Ordinal) < 0)
                    continue;

                if (found >= 0) return -1;   // ambiguous
                found = catalog[i].Id;
            }

            return found;
        }

        private int[] _drawingsShown = new int[0];

        private void UpdateDrawings()
        {
            int[] found = DrawingsReader.Found();
            if (SameIds(found, _drawingsShown)) return;   // the rows only when they change
            _drawingsShown = found;
        }

        private static bool SameIds(int[] a, int[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private void UpdateSeen()
        {
            UpdateDrawings();
            Ctx.Inventory.Resolve();
            Ctx.Inventory.Refresh();

            IList<ItemStack> stacks = Ctx.Inventory.Stacks;
            IList<CollectionEntry> entries = _list.Entries;

            for (int i = 0; i < entries.Count; i++)
            {
                CollectionEntry e = entries[i];
                if (e.ItemId < 0) continue;

                int held = 0;
                for (int s = 0; s < stacks.Count; s++)
                    if (stacks[s].Id == e.ItemId) held += stacks[s].Amount;

                // Latched: the highest count seen, so the checklist
                // cannot un-tick itself when something is used up.
                if (held > e.Held) e.Held = held;
                if (e.Held >= e.Required) e.Seen = true;
            }
        }

        /// The 100% rule's check as the player stands now (T-0645): what the
        /// inventory holds at this moment, not the tab's once-seen latch,
        /// and the To Do List's open tasks. Read fresh (the book and the
        /// bag), so it is right in the frame it is asked for. The text for
        /// the run log's `hundred` line (Data/HundredPercent.Detail).
        public string HundredPercentNow()
        {
            _book.Refresh();
            _nature.Refresh();
            _passengers.Refresh();
            Ctx.Inventory.BuildCatalog();
            if (!_resolved && Ctx.Inventory.Catalog.Count > 0) { _list.Resolve(FindItemId); _resolved = true; }
            Ctx.Inventory.Resolve();
            Ctx.Inventory.Refresh();
            // The ruling is the list embedded in the DLL, never the config
            // folder's files: a runner's own list or an edit of
            // 100-percent.txt must not change an official run's verdict.
            CollectionList ruling = CollectionList.FromText(new Core.BepLog(Ctx.Log), ShippedData.ReadEmbedded("collectibles/100-percent.txt"));
            if (Ctx.Inventory.Catalog.Count > 0) ruling.Resolve(FindItemId);
            IList<ItemStack> stacks = Ctx.Inventory.Stacks;
            List<string> open = new List<string>();
            for (int i = 0; i < _book.Todo.Count; i++)
                if (!_book.Todo[i].Done) open.Add(_book.Todo[i].Name);
            HundredPercent.Result r = HundredPercent.Evaluate(ruling.Entries, delegate(int id)
            {
                int held = 0;
                for (int s = 0; s < stacks.Count; s++)
                    if (stacks[s].Id == id) held += stacks[s].Amount;
                return held;
            }, _book.Todo.Count, open,
               _nature.Entries.Count, _nature.Entries.Count - _nature.TickedCount,
               _passengers.Seats.Count, _passengers.Seats.Count - _passengers.FoundCount);
            string detail = HundredPercent.Detail(r);
            Ctx.Log.LogInfo("Hundred percent: " + detail);
            return detail;
        }

        /// The 100% totals on the HUD: this tab's switch, also in Settings -> HUD.
        public bool TotalsOnHud
        {
            get { return _pinSummary; }
            set { if (value != _pinSummary) { _pinSummary = value; _pinSummaryCfg.Value = value; } }
        }

        public override void ContributeHud(HudBuilder hud)
        {
            if (!_pinSummary) return;

            if (_list.Total > 0) hud.Pair("Items", _list.SeenCount + "/" + _list.Total);
            if (_nature.Entries.Count > 0) hud.Pair("Nature", _nature.TickedCount + "/" + _nature.Entries.Count);
            if (_book.Todo.Count > 0) hud.Pair("Tasks", _book.TodoDone + "/" + _book.Todo.Count);
            if (_passengers.Seats.Count > 0) hud.Pair("Passengers", _passengers.FoundCount + "/" + _passengers.Seats.Count);
        }

        // ------------------------------------------------------------------
        // The blocks the game gives (nature guide, passengers, to do list)
        // and the list's own, laid out by Data/HundredLayout.
        private void RebuildRows()
        {
            HundredBlock nature = new HundredBlock { Name = "NATURE GUIDE" };
            IList<NaturePage> pages = _nature.Pages;
            IList<NatureEntry> entries = _nature.Entries;
            for (int p = 0; p < pages.Count; p++)
            {
                HundredGroup g = nature.Group(pages[p].Name);
                for (int i = 0; i < entries.Count; i++)
                    if (entries[i].PageIndex == p) g.Items.Add(new HundredItem { Name = entries[i].Name, Found = entries[i].Ticked });
            }

            HundredBlock passengers = new HundredBlock { Name = "PASSENGERS" };
            HundredGroup seats = passengers.Group("");
            seats.Seats = true;
            for (int i = 0; i < _passengers.Seats.Count; i++)
                seats.Items.Add(new HundredItem { Name = _passengers.Seats[i].Seat, Found = _passengers.Seats[i].Found });

            HundredBlock todo = new HundredBlock { Name = "TO DO LIST", StackBelow = true };
            HundredGroup tasks = todo.Group("");
            for (int i = 0; i < _book.Todo.Count; i++)
                tasks.Items.Add(new HundredItem { Name = _book.Todo[i].Name, Found = _book.Todo[i].Done });

            List<HundredBlock> blocks = HundredLayout.Assemble(_list.Entries, _drawingsShown,
                new HundredBlock[] { nature, passengers, todo });
            _capBuilt = _capNow;
            _view = HundredLayout.Build(blocks, _missingOnly, _capNow);
            _totalWord = _missingOnly ? "MISSING" : "FOUND";
            _totalNum = _missingOnly ? _view.Left.ToString() : _view.Found + " / " + _view.Total;

            // A dim line only when something could not be read.
            System.Text.StringBuilder sb = null;
            if (_list.Total == 0) sb = Note(sb, "No checklist loaded - expected a .txt file in " + _list.Folder);
            else if (_list.Unresolved > 0) sb = Note(sb, _list.Unresolved + " name(s) did not match an item.");
            if (_nature.Entries.Count == 0) sb = Note(sb, _nature.Status);
            if (_passengers.Seats.Count == 0) sb = Note(sb, _passengers.Status);
            else if (!_passengers.HasManifest) sb = Note(sb, "Not carrying the passenger manifest - passengers only count while you have it");
            if (_book.Todo.Count == 0) sb = Note(sb, _book.Status);
            _hasState = sb != null;
            _stateText.text = sb != null ? sb.ToString() : "";
        }

        private static System.Text.StringBuilder Note(System.Text.StringBuilder sb, string text)
        {
            if (sb == null) sb = new System.Text.StringBuilder(); else sb.Append("   |   ");
            return sb.Append(text);
        }

        private void EnsureStyles()
        {
            if (_itemStyle != null) return;
            _flat = UiKit.Style(GUI.skin.button);
            _flat.normal.background = null; _flat.hover.background = null; _flat.active.background = null;
            _flat.onNormal.background = null; _flat.onHover.background = null; _flat.onActive.background = null;
            _flat.focused.background = null; _flat.onFocused.background = null;
            _itemStyle = Text(13, FontStyle.Normal, TextAnchor.MiddleLeft);
            _countStyle = Text(13, FontStyle.Bold, TextAnchor.MiddleRight);
            _groupStyle = Text(12, FontStyle.Bold, TextAnchor.MiddleLeft);
            _groupCountStyle = Text(12, FontStyle.Bold, TextAnchor.MiddleRight);
            _blockStyle = Text(16, FontStyle.Bold, TextAnchor.LowerLeft);
            _blockCountStyle = Text(16, FontStyle.Bold, TextAnchor.LowerRight);
            _subStyle = Text(22, FontStyle.Normal, TextAnchor.MiddleLeft);
            _totalStyle = Text(22, FontStyle.Normal, TextAnchor.MiddleRight);
            _totalWordStyle = Text(13, FontStyle.Normal, TextAnchor.MiddleRight);
            _seatStyle = Text(13, FontStyle.Bold, TextAnchor.MiddleLeft);
        }

        // White text, tinted by GUI.color at the draw.
        private static GUIStyle Text(int size, FontStyle fs, TextAnchor a)
        {
            GUIStyle s = UiKit.Style(GUI.skin.label);
            s.fontSize = size;
            s.fontStyle = fs;
            s.alignment = a;
            s.wordWrap = false;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.normal.background = null; s.hover.background = null; s.active.background = null;
            s.normal.textColor = Color.white; s.hover.textColor = Color.white; s.active.textColor = Color.white;
            return s;
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        private static void Say(Rect r, string text, GUIStyle style, Color tint)
        {
            Color was = GUI.color;
            GUI.color = tint;
            WinPx.Label(r, text, style);
            GUI.color = was;
        }

        // ------------------------------------------------------------------
        public override void DrawTab(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;
            EnsureStyles();

            // ALL / MISSING, the total at the right. The list's files are read
            // again by Tick when one changes (T-0254).
            float y = 0f;
            Rect all = new Rect(0f, y, 60f, 34f), miss = new Rect(86f, y, 120f, 34f);
            if (SubTab(all, "ALL", !_missingOnly) && _missingOnly) { _missingOnly = false; RebuildRows(); }
            if (SubTab(miss, "MISSING", _missingOnly) && !_missingOnly) { _missingOnly = true; RebuildRows(); }
            Say(new Rect(_tabW - 150f, y, 150f, 34f), _totalNum, _totalStyle, Color.white);
            Say(new Rect(_tabW - 330f, y, 170f, 34f), _totalWord, _totalWordStyle, Missing);
            y += 44f;

            if (_hasState) y += UiText.DrawDim(0f, y, _tabW, _stateText) + 4f;

            Rect body = new Rect(0f, y, _tabW, _tabH - y);
            // The columns fit the height: when it changes, lay out again.
            int cap = (int)(body.height / Px);
            if (cap != _capNow && System.Math.Abs(cap - _capBuilt) > 2) { _capNow = cap; RebuildRows(); }
            if (_view == null) return;

            float need = _view.Height * Px;
            bool scroll = need > body.height + 1f;   // a runner's own long list: the fallback
            if (scroll) _scroll = WinPx.BeginScrollView(body, _scroll, new Rect(0f, 0f, body.width - 20f, need + 8f));
            float ox = scroll ? 0f : body.x, oy = scroll ? 0f : body.y;
            DrawBlocks(ox, oy, scroll ? body.width - 20f : body.width);
            if (scroll) WinPx.EndScrollView();
        }

        private bool SubTab(Rect r, string text, bool selected)
        {
            Say(r, text, _subStyle, selected ? Color.white : Missing);
            if (selected) Fill(new Rect(r.x, r.yMax - 2f, r.width - 20f, 2f), Yellow);
            return WinPx.Button(r, GUIContent.none, _flat);
        }

        private void DrawBlocks(float ox, float oy, float width)
        {
            int cols = _view.Columns < 1 ? 1 : _view.Columns;
            float colW = (width - ColGap * (cols - 1)) / cols;
            for (int b = 0; b < _view.Blocks.Count; b++)
            {
                HundredBlockView blk = _view.Blocks[b];
                float bx = ox + blk.Col * (colW + ColGap);
                float bw = blk.Span * colW + (blk.Span - 1) * ColGap;
                float by = oy + blk.Top * Px;
                Say(new Rect(bx, by, bw - 70f, 28f), blk.Name, _blockStyle, Color.white);
                Say(new Rect(bx + bw - 90f, by, 90f, 28f), blk.Count, _blockCountStyle, blk.Complete ? Green : Color.white);
                Fill(new Rect(bx, by + 31f, bw, 2f), Color.white);
                float top = by + HundredLayout.BlockHeadCost * Px;
                for (int c = 0; c < blk.Cols.Count; c++)
                {
                    float cx = bx + c * (colW + ColGap);
                    float ly = top;
                    System.Collections.Generic.List<HundredLine> lines = blk.Cols[c];
                    for (int i = 0; i < lines.Count; i++)
                    {
                        DrawLine(lines[i], cx, ly, colW);
                        ly += lines[i].Cost * Px;
                    }
                }
            }
        }

        private void DrawLine(HundredLine l, float x, float y, float w)
        {
            switch (l.Kind)
            {
                case HundredLineKind.Group:
                    Fill(new Rect(x, y, w, 24f), Band);
                    Say(new Rect(x + 5f, y, w - 70f, 24f), l.Text, _groupStyle, Color.white);
                    Say(new Rect(x + w - 65f, y, 60f, 24f), l.Count, _groupCountStyle, l.Complete ? Green : Color.white);
                    break;
                case HundredLineKind.Seats:
                    float cell = (w - 7f) / HundredLayout.SeatsPerRow;
                    for (int i = 0; i < l.SeatCount; i++)
                        Say(new Rect(x + 7f + i * cell, y, cell, 21f), l.Seats[i], _seatStyle, l.SeatFound[i] ? Found : Missing);
                    break;
                default:
                    Fill(new Rect(x, y, w, 1f), Line);
                    Color tint = l.Found ? Found : Missing;
                    Say(new Rect(x + 5f, y, w - 10f, 21f), l.Text, _itemStyle, tint);
                    if (l.Count != null) Say(new Rect(x + w - 65f, y, 60f, 21f), l.Count, _countStyle, tint);
                    break;
            }
        }

#if DEV
        /// The Developer tab's Dumps fold (T-0226; was a button on this tab):
        /// the button, then its result under it. Dev build only (T-0472).
        public float DrawDumps(float x, float y, float w)
        {
            if (WinPx.Button(new Rect(x, y, 200, 22), "Write item / nature dumps"))
                DumpItems();
            y += 26f;
            RefreshTabText();
            y += UiText.Draw(x, y, w, _dumpText);
            return y;
        }

        /// Writes every id and name the game knows, so a checklist can
        /// be authored against the real names rather than guessed ones.
        private void DumpItems()
        {
            Ctx.Inventory.BuildCatalog();

            if (Ctx.Inventory.Catalog.Count == 0)
            {
                _dumpStatus = "no items yet - " + Ctx.Inventory.CatalogStatus;
                return;
            }

            try
            {
                string path = GameDumper.WriteItemCatalogue(Ctx.Log, Ctx.Inventory.Catalog);
                _dumpStatus = "wrote " + Ctx.Inventory.Catalog.Count + " items";

                // The nature guide only exists in a loaded save.
                if (_nature.Entries.Count > 0)
                {
                    _nature.WriteDump();
                    _dumpStatus += " + nature guide";
                }

                _dumpStatus += " -> " + System.IO.Path.GetDirectoryName(path);
            }
            catch (System.Exception ex)
            {
                _dumpStatus = "dump failed - see log";
                Ctx.Log.LogError("Item dump failed: " + ex);
            }
        }
#endif

#if DEV
        private string _dumpStatus = "";

        // Tab text, rebuilt only when a source string changes (a reference
        // compare per pass, no allocation otherwise).
        private readonly GUIContent _dumpText = new GUIContent("");
        private string _dumpShown;

        private void RefreshTabText()
        {
            if (!ReferenceEquals(_dumpStatus, _dumpShown)) { _dumpShown = _dumpStatus; _dumpText.text = _dumpStatus; }
        }
#endif
    }
}
