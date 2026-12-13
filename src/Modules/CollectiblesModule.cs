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
        private const float RowHeight = 19f;

        public override string Id { get { return "collectibles"; } }
        public override string DisplayName { get { return "100%"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "100%"; } }
        public override int TabOrder { get { return 45; } }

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

        private bool _showFound = true;
        private bool _showMissing = true;
        private bool _pinSummary;
        // Kept across launches (v0.24.191, runner maks: settings that persist).
        private BepInEx.Configuration.ConfigEntry<bool> _showFoundCfg, _showMissingCfg, _pinSummaryCfg;

        private GUIStyle _rowStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _doneStyle;
        private GUIStyle _missingStyle;
        private GUIStyle _warnStyle;

        private readonly List<GUIContent> _labels = new List<GUIContent>();
        private readonly List<int> _kinds = new List<int>();   // 0 header, 1 done, 2 missing, 3 warn
        private int _rowCount;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _showFoundCfg = ctx.Config.Bind("100%", "ShowCollected", true, "100% tab: list what is collected.");
            _showMissingCfg = ctx.Config.Bind("100%", "ShowMissing", true, "100% tab: list what is missing.");
            _pinSummaryCfg = ctx.Config.Bind("100%", "TotalsOnHud", false, "Show the 100% totals on the HUD.");
            _showFound = _showFoundCfg.Value;
            _showMissing = _showMissingCfg.Value;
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

        private string _drawingsText = "pieces: none found yet";
        private int _drawingsFound;

        private int[] _drawingsShown;

        private void UpdateDrawings()
        {
            int[] found = DrawingsReader.Found();
            if (SameIds(found, _drawingsShown)) return;   // the text only when they change
            _drawingsShown = found;
            _drawingsFound = found.Length;
            if (found.Length == 0) { _drawingsText = "pieces: none found yet"; return; }
            var sb = new System.Text.StringBuilder("pieces found (held or on the wall): ");
            for (int i = 0; i < found.Length; i++) sb.Append(i == 0 ? "" : ", ").Append('#').Append(found[i]);
            sb.Append("  (").Append(found.Length).Append(')');
            _drawingsText = sb.ToString();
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
            }, _book.Todo.Count, open);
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
        private void RebuildRows()
        {
            int n = 0;

            // --- collection ------------------------------------------------
            n = Add(n, "UNIQUE COLLECTION   " + _list.SeenCount + "/" + _list.Total, 0);

            if (_list.Unresolved > 0)
            {
                n = Add(n, "  " + _list.Unresolved +
                           " name(s) did not match an item - shown below as (?)", 3);
            }

            // An empty list once rendered as a bare "0/0" header, which a
            // runner reported as "everything is missing".
            if (_list.Total == 0)
            {
                n = Add(n, "  No checklist loaded - expected a .txt file in", 3);
                n = Add(n, "  " + _list.Folder, 3);
            }

            IList<string> categories = _list.Categories;
            IList<CollectionEntry> entries = _list.Entries;

            for (int c = 0; c < categories.Count; c++)
            {
                string category = categories[c];
                n = Add(n, "  " + category + "   " + _list.SeenIn(category) + "/" + _list.TotalIn(category), 0);

                for (int i = 0; i < entries.Count; i++)
                {
                    CollectionEntry e = entries[i];
                    if (e.Category != category) continue;

                    if (e.Seen && !_showFound) continue;
                    if (!e.Seen && !_showMissing) continue;

                    if (e.ItemId < 0)
                    {
                        n = Add(n, "      " + e.Name + "   -   (?) not recognised", 3);
                        continue;
                    }

                    string state = e.Seen ? "collected" : "missing";
                    if (e.Required > 1) state += "  " + e.Held + "/" + e.Required;

                    n = Add(n, "      " + e.Name + "   -   " + state, e.Seen ? 1 : 2);
                }

                // The pieces inside the drawings item (DrawingsReader).
                if (category == "Timmy drawings")
                    n = Add(n, "      " + _drawingsText, _drawingsFound > 0 ? 1 : 2);
            }

            // --- nature guide ----------------------------------------------
            n = Add(n, "", 0);
            n = Add(n, "NATURE GUIDE   " + _nature.TickedCount + "/" + _nature.Entries.Count, 0);

            if (_nature.Entries.Count == 0)
                n = Add(n, "  " + _nature.Status, 3);

            IList<NaturePage> pages = _nature.Pages;
            IList<NatureEntry> nature = _nature.Entries;

            for (int p = 0; p < pages.Count; p++)
            {
                n = Add(n, "  " + pages[p].Name + "   " + pages[p].Ticked + "/" + pages[p].Total, 0);

                for (int i = 0; i < nature.Count; i++)
                {
                    NatureEntry e = nature[i];
                    if (e.PageIndex != p) continue;

                    if (e.Ticked && !_showFound) continue;
                    if (!e.Ticked && !_showMissing) continue;

                    n = Add(n, "      " + e.Name + "   -   " + (e.Ticked ? "found" : "not found"),
                            e.Ticked ? 1 : 2);
                }
            }

            // --- passengers ------------------------------------------------
            n = Add(n, "", 0);
            IList<PassengerSeat> seats = _passengers.Seats;
            n = Add(n, "PASSENGERS   " + _passengers.FoundCount + "/" + seats.Count, 0);
            if (seats.Count == 0)
                n = Add(n, "  " + _passengers.Status, 3);
            else if (!_passengers.HasManifest)
                n = Add(n, "  Not carrying the passenger manifest - passengers only count while you have it", 3);

            for (int i = 0; i < seats.Count; i++)
            {
                if (seats[i].Found && !_showFound) continue;
                if (!seats[i].Found && !_showMissing) continue;
                n = Add(n, "      Seat " + seats[i].Seat + "   -   " + (seats[i].Found ? "found" : "not found"),
                        seats[i].Found ? 1 : 2);
            }

            // --- todo ------------------------------------------------------
            if (_book.Todo.Count > 0)
            {
                n = Add(n, "", 0);
                n = Add(n, "TO DO LIST   " + _book.TodoDone + "/" + _book.Todo.Count, 0);

                for (int i = 0; i < _book.Todo.Count; i++)
                {
                    BookEntry task = _book.Todo[i];

                    if (task.Done && !_showFound) continue;
                    if (!task.Done && !_showMissing) continue;

                    n = Add(n, "      " + task.Name + "   -   " + (task.Done ? "done" : "to do"),
                            task.Done ? 1 : 2);
                }
            }

            _rowCount = n;
        }

        private int Add(int index, string text, int kind)
        {
            if (index < _labels.Count)
            {
                _labels[index].text = text;
                _kinds[index] = kind;
            }
            else
            {
                _labels.Add(new GUIContent(text));
                _kinds.Add(kind);
            }

            return index + 1;
        }

        // ------------------------------------------------------------------
        public override void DrawTab(Rect area)
        {
            _tabW = area.width;
            _tabH = area.height;
            EnsureStyles();

            float w = _tabW;

            bool found = UiKit.Toggle(new Rect(0, 2, 110, 20), _showFound, " collected");
            if (found != _showFound) { _showFound = found; _showFoundCfg.Value = found; RebuildRows(); }

            bool missing = UiKit.Toggle(new Rect(116, 2, 110, 20), _showMissing, " missing");
            if (missing != _showMissing) { _showMissing = missing; _showMissingCfg.Value = missing; RebuildRows(); }

            bool pin = UiKit.Toggle(new Rect(w - 190, 2, 190, 20), _pinSummary, " show totals on the HUD");
            if (pin != _pinSummary) { _pinSummary = pin; _pinSummaryCfg.Value = pin; }

            // No Refresh / Reload list (T-0254): Tick refreshes every second
            // while the tab shows and reads the list again when its files change.

            // Where the list and the book came from.
            RefreshTabText();
            float y = 26f;
            y += UiText.DrawDim(0, y, w, _sourceText);

            DrawList(new Rect(0, y + 2f, w, _tabH - y - 6f));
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

        private string _dumpStatus = "";

        // Tab text, rebuilt only when a source string changes (a reference
        // compare per pass, no allocation otherwise).
        private readonly GUIContent _dumpText = new GUIContent("");
        private readonly GUIContent _sourceText = new GUIContent("");
        private readonly GUIContent _emptyText = new GUIContent("");
        private string _dumpShown, _listShown, _bookShown;

        private void RefreshTabText()
        {
            if (!ReferenceEquals(_dumpStatus, _dumpShown)) { _dumpShown = _dumpStatus; _dumpText.text = _dumpStatus; }

            string list = _list.Status, book = _book.Status;
            if (ReferenceEquals(list, _listShown) && ReferenceEquals(book, _bookShown)) return;
            _listShown = list;
            _bookShown = book;
            _sourceText.text = list + "   |   " + book;
            _emptyText.text = "Nothing to show yet.\n\n" + list;
        }

        private void EnsureStyles()
        {
            if (_rowStyle != null) return;

            _rowStyle = UiKit.Style(GUI.skin.label);
            _rowStyle.alignment = TextAnchor.MiddleLeft;
            _rowStyle.padding = new RectOffset(2, 2, 0, 0);

            _headerStyle = UiKit.Style(_rowStyle);
            _headerStyle.fontStyle = FontStyle.Bold;

            // Muted rather than saturated, for the same reason the zone
            // colours were toned down.
            _doneStyle = UiKit.Style(_rowStyle);
            _doneStyle.normal.textColor = new Color(0.45f, 0.82f, 0.50f);

            _missingStyle = UiKit.Style(_rowStyle);
            _missingStyle.normal.textColor = new Color(0.92f, 0.72f, 0.32f);

            _warnStyle = UiKit.Style(_rowStyle);
            _warnStyle.normal.textColor = new Color(0.90f, 0.45f, 0.45f);
        }

        private void DrawList(Rect area)
        {
            WinPx.Box(area, GUIContent.none);

            Rect content = new Rect(0, 0, area.width - 20f, _rowCount * RowHeight + 4f);
            _scroll = WinPx.BeginScrollView(area, _scroll, content);

            for (int i = 0; i < _rowCount && i < _labels.Count; i++)
            {
                float y = 2f + i * RowHeight;
                if (y + RowHeight < _scroll.y || y > _scroll.y + area.height) continue;

                GUIStyle style;
                switch (_kinds[i])
                {
                    case 0: style = _headerStyle; break;
                    case 1: style = _doneStyle; break;
                    case 3: style = _warnStyle; break;
                    default: style = _missingStyle; break;
                }

                WinPx.Label(new Rect(4f, y, content.width - 8f, RowHeight), _labels[i], style);
            }

            WinPx.EndScrollView();

            if (_rowCount == 0)
            {
                UiText.Draw(area.x + 8, area.y + 8, area.width - 16, _emptyText);
            }
        }
    }
}
