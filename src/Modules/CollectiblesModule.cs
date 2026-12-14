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
    /// One 100% line under the clock: label, the found number (rolls on a
    /// change) and " / total"; the timer draws it (T-0752).
    public sealed class HundredTimerLine
    {
        public string Key = "";
        public readonly GUIContent LabelText = new GUIContent("");
        public readonly GUIContent Suffix = new GUIContent("");
        public readonly RollingNumber Roll = new RollingNumber();
        public int Total = -1;
        public bool Complete;
    }

    public sealed class CollectiblesModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float RefreshInterval = 0.5f;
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
        // The old "show totals on the HUD" switch (v0.24.191): read once to
        // carry a runner who had it on over to the timer's total line, then off.
        private BepInEx.Configuration.ConfigEntry<bool> _oldTotalsCfg;
        // The 100% lines under the clock (T-0752): keys, joined by "|".
        private BepInEx.Configuration.ConfigEntry<string> _timerLinesCfg;
        private readonly List<string> _timerKeys = new List<string>();
        private readonly List<HundredTimerLine> _timerLines = new List<HundredTimerLine>();
        private readonly Dictionary<string, HundredTimerLine> _timerState = new Dictionary<string, HundredTimerLine>();
        private List<HundredChoice> _choices = new List<HundredChoice>();
        private float _choicesUntil = -1f;

        // The held key's panel and the pick-up notice (T-0752).
        private HotkeyMap.Binding _peekKey;
        private bool _peeking;
        private HundredView _peekView;
        private float _peekAt;
        private readonly PickupNotice _notice = new PickupNotice();
        private readonly PickupGate _gate = new PickupGate();
        // Each source its own silent baseline (Data/PickupSource).
        private readonly PickupSource _listSrc = new PickupSource(), _natureSrc = new PickupSource(),
                                      _seatSrc = new PickupSource(), _todoSrc = new PickupSource();
        // The blocks, built again only when a count changed (no per-second garbage).
        private List<HundredBlock> _blocks;
        private int _sigFound, _sigEntries, _sigTotal, _sigNature, _sigSeats, _sigTodo, _sigDrawings;
        private int _blocksVersion, _peekVersion = -1;
        private int _drawingsPrev = -1;
        private bool _ready;
        private readonly List<string> _rises = new List<string>();

        // What the tab draws: built on the 1 s refresh while it shows.
        private HundredView _view;
        private int _capBuilt = -1;
        private int _capNow = 400;
        private string _totalWord = "FOUND", _totalNum = "";
        private readonly GUIContent _stateText = new GUIContent("");
        private bool _hasState;

        private GUIStyle _flat, _itemStyle, _countStyle, _groupStyle, _groupCountStyle, _blockStyle, _blockCountStyle,
                         _subStyle, _totalStyle, _totalWordStyle, _seatStyle;

        // The screen draws (the held key's panel and the pick-up notice), in
        // 1080p-mock pixels times the screen's k; sizes set again when k moves.
        private GUIStyle _pkHead, _pkHeadN, _pkBlock, _pkBlockN, _pkGroup, _pkGroupN, _pkItem, _pkSeat,
                         _toName, _toPlus, _toNum;
        private float _pkK = -1f;
        private readonly GUIContent _tmp = new GUIContent("");
        private readonly GUIContent _missingHead = new GUIContent("Missing");
        private readonly GUIContent _peekNum = new GUIContent("");
        private readonly GUIContent _toastName = new GUIContent(""), _toastPlus = new GUIContent("");
        private int _toastVersion = -1;
        private static readonly Color PeekGrey = new Color(0.706f, 0.706f, 0.706f, 1f);
        private static readonly Color PeekBack = new Color(0f, 0f, 0f, 0.8f);
        private static readonly Color ToastBack = new Color(0f, 0f, 0f, 0.72f);
        private const float PeekColW = 214f, PeekGap = 22f;

        // Pixels per tenth of a row (Data/HundredLayout.Cost).
        private const float Px = 2.1f;
        private const float ColGap = 20f;
        private static readonly Color Found = new Color(1f, 1f, 1f, 1f);
        private static readonly Color Missing = new Color(0.478f, 0.478f, 0.478f, 1f);
        // The timer's ahead green (SplitStyles.Palette), one green everywhere.
        private static readonly Color Green = SplitStyles.Palette[(int)SplitColour.AheadGaining];
        private static readonly Color Band = new Color(1f, 1f, 1f, 0.09f);
        private static readonly Color Line = new Color(1f, 1f, 1f, 0.10f);
        private static readonly Color Yellow = new Color(0.89f, 0.765f, 0f, 1f);

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _oldTotalsCfg = ctx.Config.Bind("100%", "TotalsOnHud", false, "Old switch: the total now is a line under the clock (Edit HUD, Timer). Read once, then off.");
            _timerLinesCfg = ctx.Config.Bind("100%", "TimerLines", "",
                "The 100% lines under the clock: TOTAL, B:<block>, G:<block>/<group>, joined by |. Ticked in Edit HUD on the Timer's options.");
            _timerKeys.AddRange(HundredTimerLines.Parse(_timerLinesCfg.Value));
            if (_oldTotalsCfg.Value)
            {
                // A runner who had the totals on gets the total line (T-0752).
                if (!_timerKeys.Contains(HundredTimerLines.Total)) _timerKeys.Add(HundredTimerLines.Total);
                _timerLinesCfg.Value = HundredTimerLines.Format(_timerKeys);
                _oldTotalsCfg.Value = false;
                ctx.Log.LogInfo("Hundred line: the old totals on the HUD became the total line under the clock.");
            }
            Host.Hud.Widgets.RegisterProfileEntry(_timerLinesCfg, delegate (object v)
            {
                _timerLinesCfg.Value = (string)v;
                _timerKeys.Clear();
                _timerKeys.AddRange(HundredTimerLines.Parse(_timerLinesCfg.Value));
                _timerLines.Clear();   // the lines of the old profile go at once
                _nextRefresh = 0f;
            });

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
            // Held, read in Tick: what is missing shows while it is down (T-0752).
            map.Add("collectibles.peek", KeyCode.None, "Show what is missing (hold)", Nothing);
            for (int i = 0; i < map.Bindings.Count; i++)
                if (map.Bindings[i].Id == "collectibles.peek") _peekKey = map.Bindings[i];
        }

        private static void Nothing() { }

        public override void Tick()
        {
            float now = Time.unscaledTime;
            bool held = PeekHeld;
            if (held && !_peeking) _nextRefresh = 0f;   // the freshest reading at the press
            bool refreshed = TickRefresh(now);
            // Held with the tab closed: the blocks are read here, so a pick-up
            // while the key is down updates the list (checker, T-0752).
            if (held && refreshed) BuildBlocks();
            if (held && (!_peeking || (refreshed && _blocksVersion != _peekVersion))) BuildPeekView();
            if (!held) _peekView = null;
            _peeking = held;
        }

        /// In the world, no window or game menu over it (the cursor stays the game's).
        private bool PeekHeld
        {
            get
            {
                if (_peekKey == null || _peekKey.Key == KeyCode.None || !Input.GetKey(_peekKey.Key)) return false;
                if (Cursor.visible || Host.AnyPanelOpen()) return false;
                return Ctx.Player.Found && !PlayerRef.AtTitleScreen;
            }
        }

        private bool TickRefresh(float now)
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
                _listSrc.Reset();   // the reloaded list reads silent once
                _blocks = null;
                _nextRefresh = 0f;
            }

            if (Time.unscaledTime < _nextRefresh) return false;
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
                    _blocks = null;
                }
            }

            UpdateSeen();
            DetectPickups(now);
            if (showing) RebuildRows();
            else if (_timerKeys.Count > 0 || _timerLines.Count > 0 || now < _choicesUntil) UpdateTimerLines(BuildBlocks(), now);
            return true;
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
            if (!_resolved && Ctx.Inventory.Catalog.Count > 0) { _list.Resolve(FindItemId); _resolved = true; _listSrc.Reset(); _blocks = null; }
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

        // ------------------------------------------------------------------
        // The 100% lines under the clock (T-0752): the timer asks for them,
        // Edit HUD for the choices and to tick one.
        public IList<HundredTimerLine> TimerLines { get { return _timerLines; } }

        public bool TimerLineOn(string key) { return _timerKeys.Contains(key); }

        public void ToggleTimerLine(string key)
        {
            bool on = HundredTimerLines.Toggle(_timerKeys, key);
            _timerLinesCfg.Value = HundredTimerLines.Format(_timerKeys);
            _nextRefresh = 0f;
            Ctx.Log.LogInfo("Hundred line: under the clock " + key + (on ? " on." : " off."));
        }

        /// What Edit HUD offers. Asking keeps the list fresh for a few seconds.
        public IList<HundredChoice> TimerChoices()
        {
            _choicesUntil = Time.unscaledTime + 3f;
            if (_choices.Count == 0) _choices = HundredTimerLines.Choices(BuildBlocks());
            return _choices;
        }

        private void UpdateTimerLines(List<HundredBlock> blocks, float now)
        {
            _timerLines.Clear();
            if (_timerKeys.Count == 0 && now >= _choicesUntil) return;
            for (int i = 0; i < _timerKeys.Count; i++)
            {
                string label; int found, total;
                if (!HundredTimerLines.Resolve(_timerKeys[i], blocks, out label, out found, out total)) continue;
                HundredTimerLine line;
                if (!_timerState.TryGetValue(_timerKeys[i], out line))
                {
                    line = new HundredTimerLine { Key = _timerKeys[i] };
                    line.Roll.Reset(found);
                    _timerState[line.Key] = line;
                }
                if (line.LabelText.text != label) line.LabelText.text = label;
                if (line.Total != total) { line.Total = total; line.Suffix.text = " / " + total; }
                // A step rolls; a load or a restore only sets the number.
                if (_ready) line.Roll.Set(found, now); else line.Roll.Reset(found);
                line.Complete = found >= total;
                _timerLines.Add(line);
            }
            if (now < _choicesUntil) _choices = HundredTimerLines.Choices(blocks);
        }

        // ------------------------------------------------------------------
        // A pick-up (T-0752): an item, a nature guide tick, a passenger or a
        // to-do task newly found while playing. Not on a load, a restore or
        // the first reading after a save loads (Data/PickupGate): those only
        // take the baseline.
        private static bool IsDrawings(CollectionEntry e)
        {
            return string.Equals(e.Category, "Timmy drawings", System.StringComparison.OrdinalIgnoreCase);
        }

        private void DetectPickups(float now)
        {
            _gate.Observe(Ctx.Player.Found && !PlayerRef.AtTitleScreen, now);
            _ready = _gate.Ready(now, RestoreClock.EndedAt);
            _rises.Clear();

            IList<CollectionEntry> entries = _list.Entries;
            // The list reads only once its names resolved: before, nothing can be seen.
            bool allow = _listSrc.Begin(_resolved ? entries.Count : 0, _ready);
            for (int i = 0; _resolved && i < entries.Count; i++)
                if (_listSrc.Step(i, entries[i].Seen && !IsDrawings(entries[i]), allow)) _rises.Add(entries[i].Name);
            allow = _natureSrc.Begin(_nature.Entries.Count, _ready);
            for (int i = 0; i < _nature.Entries.Count; i++)
                if (_natureSrc.Step(i, _nature.Entries[i].Ticked, allow)) _rises.Add(_nature.Entries[i].Name);
            allow = _seatSrc.Begin(_passengers.Seats.Count, _ready);
            for (int i = 0; i < _passengers.Seats.Count; i++)
                if (_seatSrc.Step(i, _passengers.Seats[i].Found, allow)) _rises.Add("Passenger " + _passengers.Seats[i].Seat);
            allow = _todoSrc.Begin(_book.Todo.Count, _ready);
            for (int i = 0; i < _book.Todo.Count; i++)
                if (_todoSrc.Step(i, _book.Todo[i].Done, allow)) _rises.Add(_book.Todo[i].Name);
            int drawings = _drawingsShown.Length;
            if (_ready && _drawingsPrev >= 0)
                for (int i = _drawingsPrev; i < drawings; i++) _rises.Add("Timmy drawing");
            _drawingsPrev = drawings;

            if (_rises.Count == 0) return;
            int total = FoundNow() - _rises.Count;
            for (int i = 0; i < _rises.Count; i++) _notice.Add(_rises[i], 1, total + i + 1, now);
            Ctx.Log.LogInfo("Hundred pickup: found " + _rises[_rises.Count - 1] + (_rises.Count > 1 ? " (+" + _rises.Count + ")" : "") + ", " + (total + _rises.Count) + " found.");
        }

        /// Everything found now, as the tab's FOUND counts it (without building it).
        private int FoundNow()
        {
            int n = _drawingsShown.Length;
            IList<CollectionEntry> entries = _list.Entries;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Seen && !IsDrawings(entries[i])) n++;
            return n + _nature.TickedCount + _passengers.FoundCount + _book.TodoDone;
        }

        /// The held counts of the items needed more than once (Arm, Leg x2):
        /// their "1 / 2" moves before they count as found (checker, T-0752).
        private int PartsHeld()
        {
            int n = 0;
            IList<CollectionEntry> entries = _list.Entries;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Required > 1) n += System.Math.Min(entries[i].Held, entries[i].Required);
            return n;
        }

        private int _sigParts;

        // ------------------------------------------------------------------
        // The blocks the game gives (nature guide, passengers, to do list)
        // and the list's own, laid out by Data/HundredLayout.
        private List<HundredBlock> BuildBlocks()
        {
            // Rebuilt only when a count moved (or the list was reloaded / resolved).
            if (_blocks != null && FoundNow() == _sigFound && PartsHeld() == _sigParts && _list.Entries.Count == _sigEntries && _list.Total == _sigTotal
                && _nature.Entries.Count == _sigNature && _passengers.Seats.Count == _sigSeats
                && _book.Todo.Count == _sigTodo && _drawingsShown.Length == _sigDrawings) return _blocks;
            _sigFound = FoundNow(); _sigParts = PartsHeld(); _sigEntries = _list.Entries.Count; _sigTotal = _list.Total;
            _sigNature = _nature.Entries.Count; _sigSeats = _passengers.Seats.Count;
            _sigTodo = _book.Todo.Count; _sigDrawings = _drawingsShown.Length;
            _blocksVersion++;
            _blocks = BuildBlocksNow();
            return _blocks;
        }

        private List<HundredBlock> BuildBlocksNow()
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

            return HundredLayout.Assemble(_list.Entries, _drawingsShown,
                new HundredBlock[] { nature, passengers, todo });
        }

        private void RebuildRows()
        {
            List<HundredBlock> blocks = BuildBlocks();
            if (_timerKeys.Count > 0 || Time.unscaledTime < _choicesUntil) UpdateTimerLines(blocks, Time.unscaledTime);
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

        private void BuildPeekView()
        {
            _peekView = HundredLayout.BuildPeek(BuildBlocks(), _capNow);   // the tab's cap: each block in the same column as on the tab
            _peekVersion = _blocksVersion;
            _peekNum.text = _peekView.Left.ToString();
        }

        private void EnsureScreenStyles(float k)
        {
            if (_pkHead == null)
            {
                _pkHead = Text(24, FontStyle.Normal, TextAnchor.MiddleLeft);
                _pkHeadN = Text(24, FontStyle.Normal, TextAnchor.MiddleRight);
                _pkBlock = Text(16, FontStyle.Bold, TextAnchor.LowerLeft);
                _pkBlockN = Text(16, FontStyle.Bold, TextAnchor.LowerRight);
                _pkGroup = Text(12, FontStyle.Bold, TextAnchor.MiddleLeft);
                _pkGroupN = Text(12, FontStyle.Bold, TextAnchor.MiddleRight);
                _pkItem = Text(13, FontStyle.Normal, TextAnchor.MiddleLeft);
                _pkSeat = Text(13, FontStyle.Bold, TextAnchor.MiddleLeft);
                _toName = Text(20, FontStyle.Normal, TextAnchor.MiddleLeft);
                _toPlus = Text(20, FontStyle.Bold, TextAnchor.MiddleLeft);
                _toNum = Text(20, FontStyle.Bold, TextAnchor.MiddleRight);
                _pkK = -1f;
            }
            if (_pkK == k) return;
            _pkK = k;
            Size(_pkHead, 24, k); Size(_pkHeadN, 24, k); Size(_pkBlock, 16, k); Size(_pkBlockN, 16, k);
            Size(_pkGroup, 12, k); Size(_pkGroupN, 12, k); Size(_pkItem, 13, k); Size(_pkSeat, 13, k);
            Size(_toName, 20, k); Size(_toPlus, 20, k); Size(_toNum, 20, k);
        }

        private static void Size(GUIStyle s, int px, float k) { s.fontSize = Mathf.Max(8, Mathf.RoundToInt(px * k)); }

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
        // The held key's panel and the pick-up notice: HUD draws, no window -
        // the cursor is never unlocked and no input is taken (T-0752).
        public override void DrawScreen()
        {
            float now = Time.unscaledTime;
            bool peek = _peeking && _peekView != null;
            bool toast = _notice.Visible(now);
            if (!peek && !toast) return;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try
            {
                UiKit.Ensure();
                UiScale ui = Host.Hud.Settings.Scale();
                float k = ui.VH / 1080f;
                EnsureScreenStyles(k);
                if (peek) DrawPeek(k);
                if (toast) DrawToast(ui, k, now);
            }
            finally { GUI.matrix = outer; }
        }

        private void Tint(Rect r, string text, GUIStyle style, Color tint)
        {
            Color was = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * was.a);
            if (!ReferenceEquals(_tmp.text, text)) _tmp.text = text;
            CrispText.Label(r, _tmp, style);
            GUI.color = was;
        }

        private static void Back(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * was.a);
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        private void DrawPeek(float k)
        {
            HundredView v = _peekView;
            int cols = v.Columns < 1 ? 1 : v.Columns;
            float padX = 24f * k, colW = PeekColW * k, gap = PeekGap * k, px = Px * k;
            float w = 2f * padX + cols * colW + (cols - 1) * gap;
            float x0 = 40f * k, y0 = 60f * k, headH = 73f * k;
            float h = headH + v.Height * px + 14f * k;
            Back(new Rect(x0, y0, w, h), PeekBack);
            Rect head = new Rect(x0 + padX, y0 + 18f * k, w - 2f * padX, 30f * k);
            Tint(head, _missingHead.text, _pkHead, Color.white);
            Tint(head, _peekNum.text, _pkHeadN, Color.white);
            Back(new Rect(x0 + padX, y0 + 56f * k, w - 2f * padX, Mathf.Max(1f, k)), new Color(1f, 1f, 1f, 0.16f));
            float ox = x0 + padX, oy = y0 + headH;
            for (int b = 0; b < v.Blocks.Count; b++)
            {
                HundredBlockView blk = v.Blocks[b];
                float bx = ox + blk.Col * (colW + gap);
                float bw = blk.Span * colW + (blk.Span - 1) * gap;
                float by = oy + blk.Top * px;
                Tint(new Rect(bx, by, bw - 70f * k, 28f * k), blk.Name, _pkBlock, Color.white);
                Tint(new Rect(bx + bw - 90f * k, by, 90f * k, 28f * k), blk.Count, _pkBlockN, Color.white);
                Back(new Rect(bx, by + 31f * k, bw, Mathf.Max(1f, 2f * k)), Color.white);
                float top = by + HundredLayout.BlockHeadCost * px;
                for (int c = 0; c < blk.Cols.Count; c++)
                {
                    float cx = bx + c * (colW + gap), ly = top;
                    List<HundredLine> lines = blk.Cols[c];
                    for (int i = 0; i < lines.Count; i++)
                    {
                        PeekLine(lines[i], cx, ly, colW, k);
                        ly += lines[i].Cost * px;
                    }
                }
            }
        }

        private void PeekLine(HundredLine l, float x, float y, float w, float k)
        {
            switch (l.Kind)
            {
                case HundredLineKind.Group:
                    Back(new Rect(x, y, w, 24f * k), Band);
                    Tint(new Rect(x + 5f * k, y, w - 70f * k, 24f * k), l.Text, _pkGroup, Color.white);
                    Tint(new Rect(x + w - 65f * k, y, 60f * k, 24f * k), l.Count, _pkGroupN, Color.white);
                    break;
                case HundredLineKind.Seats:
                    float cell = (w - 7f * k) / HundredLayout.SeatsPerRow;
                    for (int i = 0; i < l.SeatCount; i++)
                        Tint(new Rect(x + 7f * k + i * cell, y, cell, 21f * k), l.Seats[i], _pkSeat, PeekGrey);
                    break;
                default:
                    Back(new Rect(x, y, w, Mathf.Max(1f, k)), Line);
                    Tint(new Rect(x + 5f * k, y, w - 10f * k, 21f * k), l.Text, _pkItem, PeekGrey);
                    if (l.Count != null) Tint(new Rect(x + w - 65f * k, y, 60f * k, 21f * k), l.Count, _pkGroupN, PeekGrey);
                    break;
            }
        }

        /// Name, a green +N, the total found rolling; bottom centre.
        private void DrawToast(UiScale ui, float k, float now)
        {
            float alpha = _notice.Alpha(now);
            if (alpha <= 0f) return;
            if (_toastVersion != _notice.Version)
            {
                _toastVersion = _notice.Version;
                _toastName.text = _notice.Name.ToUpperInvariant();
                _toastPlus.text = "+" + _notice.Plus;
            }
            float gap = 16f * k, padX = 18f * k, boxH = 44f * k;
            float nameW = CrispText.CalcSize(_toName, _toastName).x + 2f;
            float plusW = CrispText.CalcSize(_toPlus, _toastPlus).x + 2f;
            float numW = RollDraw.Width(_notice.Roll, _toNum, now);
            float boxW = 2f * padX + nameW + gap + plusW + gap + numW;
            float bx = Mathf.Round((ui.VW - boxW) * 0.5f), by = 860f * k;
            Color was = GUI.color;
            GUI.color = new Color(was.r, was.g, was.b, was.a * alpha);
            Back(new Rect(bx, by, boxW, boxH), ToastBack);
            float x = bx + padX;
            Tint(new Rect(x, by, nameW, boxH), _toastName.text, _toName, Color.white);
            x += nameW + gap;
            Tint(new Rect(x, by, plusW, boxH), _toastPlus.text, _toPlus, Green);
            x += plusW + gap;
            RollDraw.Draw(new Rect(x, by, numW, boxH), _notice.Roll, _toNum, now);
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
