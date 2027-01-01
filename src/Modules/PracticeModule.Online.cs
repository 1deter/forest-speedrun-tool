using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Practice tab's ONLINE page, stage 3 of T-0762 (mock
    // docs/mocks/T-0712-practice.html rev 9, `online`; docs/ui-pass.md 8.1):
    // the runners' shared spots on the website, each with its best time, and
    // for the picked one its splits and its top times; ENTER DOWNLOAD copies
    // it here. It replaces the old community page (the Import view's website
    // rows and the read-only spot editor). The reads are the ones Add and
    // Compare to already make (CommunityModule.Website.cs, .Detail.cs); the
    // download is the existing one - a read-only copy under "Website" (with
    // its start state), which DUPLICATE turns into an editable spot of the
    // runner's own, REMOVE takes away, RESTART goes to like any spot.
    //
    // A spot that is here (a copy, or the runner's own) has a second page
    // beside TOP TIMES: ATTEMPTS, LOCAL's TIMES of it. Nothing is updated by
    // hand: a copy follows the website (T-0983), an own spot sends its edits
    // (T-1321, CommunityModule.OwnSend.cs), and its maker can DELETE it.
    //
    // States, each said where the list or the frames would be: the website is
    // being asked, it could not be read (the last list stays), no spots yet,
    // no spot matches, the times are being read / could not be read / none
    // yet. Nothing is built per frame: rows and lines are
    // rebuilt when the list, the filter or the picked spot's answer changes.
    // ------------------------------------------------------------------
    public sealed partial class PracticeModule
    {
        private string _onId;   // the picked shared spot's id
        private readonly List<CommunityModule.WebEntry> _onRows = new List<CommunityModule.WebEntry>();
        private readonly List<string> _onNames = new List<string>();
        private readonly List<int> _onOrder = new List<int>();
        private int _onVersion = -1, _onFirst;
        private string _onFilter = "";
        private long _onPickRun;       // the picked top-time row's run on the website (T-0878), 0 for none
        private string _onPickName = "";
        private const int OnlineBarId = 0x5e82, OnSplitBarId = 0x5e83, OnTopBarId = 0x5e84;

        private sealed class OnLine
        {
            public readonly GUIContent A = new GUIContent(""), B = new GUIContent(""), C = new GUIContent("");
            public bool Own;
            public long RunId;   // the run on the website (0: none to watch)
        }
        private readonly List<OnLine> _onSplits = new List<OnLine>(), _onTop = new List<OnLine>();
        private int _onSplitCount, _onTopCount, _onSplitFirst, _onTopFirst;
        private string _onBuiltId;
        private int _onBuiltVersion = -1;
        private readonly List<int> _onRank = new List<int>();
        private readonly GUIContent _onName = new GUIContent(""), _onBy = new GUIContent(""), _onSay = new GUIContent("");
        private string _onOwnId = "";
        private float _onOwnAt;
        /// The shared spot whose DOWNLOAD is under way: once the fetch ends, its copy
        /// becomes the pick, so DUPLICATE and RESTART act on it without a second click (T-0833).
        private string _onFollowCopy;

        private static readonly GUIContent FindHintOnline = new GUIContent("Find");
        private static readonly GUIContent OnSplitsHead = new GUIContent("SPLITS"), OnTopHead = new GUIContent("TOP TIMES");
        private static readonly GUIContent OnHeadBest = new GUIContent("BEST"), OnHeadRank = new GUIContent("#"),
                                           OnHeadRunner = new GUIContent("RUNNER"), OnHeadTime = new GUIContent("TIME"),
                                           OnHeadSplit = new GUIContent("SPLIT");
        private static readonly GUIContent RemoveAct = new GUIContent("REMOVE"), CheckNowAct = new GUIContent("CHECK NOW");
        private static readonly GUIContent DeleteOnlineAct = new GUIContent("DELETE ONLINE");   // over ATTEMPTS a bare DELETE reads as the times'
        private static readonly GUIContent EditsHeldNote = new GUIContent("Changes not sent: Runs is off in Settings > GENERAL.");
        private static readonly GUIContent DownloadedTag = new GUIContent("DOWNLOADED");
        private static readonly GUIContent EnterCap = new GUIContent("ENTER");
        private static readonly GUIContent WordDownload = new GUIContent("DOWNLOAD"),
                                           WordRestart = new GUIContent("RESTART");
        private static readonly GUIContent OnlineOff = new GUIContent("Online is off. Switch it on in Settings > GENERAL to see the shared spots.");
        private static readonly GUIContent NoTimesOnline = new GUIContent("No times on the website for this spot yet.");

        /// True while the main window is on the Practice tab (the run module builds its status text only then).
        public bool TabIsShowing { get { return TabShowing; } }

        /// Off the draw: while ONLINE shows, the list is asked for again when its last answer is old
        /// (the same rule as the Import view had), and the runner's own id is kept at hand for the
        /// own row's colour.
        private void TickOnline()
        {
            if (_onFollowCopy != null && _community != null && !_community.WebBusy) FollowCopy();
            if (_page != SpotPage.Online || _community == null || !TabShowing) return;
            _community.WebEnsureFresh();
            if (Time.unscaledTime >= _onOwnAt)
            {
                _onOwnAt = Time.unscaledTime + 2f;
                string id = _community.OwnRunnerId();
                _onOwnId = id ?? "";
            }
        }

        private CommunityModule.WebEntry OnlineEntry(string id)
        {
            if (_community == null || id == null) return null;
            for (int i = 0; i < _community.WebSpots.Count; i++)
                if (_community.WebSpots[i].Spot.Id == id) return _community.WebSpots[i];
            return null;
        }

        /// The fetch ended: pick the new copy if the runner still has that shared spot picked.
        private void FollowCopy()
        {
            string id = _onFollowCopy;
            _onFollowCopy = null;
            // the runner left ONLINE meanwhile: a pick made on LOCAL stays
            if (_page != SpotPage.Online || !OnlineSpots.FollowsCopy(id, _onId)) return;
            Segment here = OnlineLocal(id);
            if (here != null && !ReferenceEquals(_selected, here)) Select(here);
        }

        /// The picked shared spot as it is here: the runner's own, else a downloaded copy; null for neither.
        private Segment OnlineLocal(string id)
        {
            return id == null ? null : OwnById(id) ?? OnlineCopy(id);
        }

        /// The downloaded copy's entry in the library (a read-only "Website" spot), or null.
        private Segment OnlineCopy(string id)
        {
            for (int i = 0; i < _library.All.Count; i++)
            {
                Segment s = _library.All[i];
                if (SegmentLibrary.IsCommunity(s) && string.Equals(s.Id, id, System.StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        private void RebuildOnline()
        {
            _onVersion = _community.WebVersion;
            _onFilter = _filter;
            _onRows.Clear();
            _onNames.Clear();
            for (int i = 0; i < _community.WebSpots.Count; i++)
                if (SpotFind.Matches(_filter, _community.WebSpots[i].Spot.Name, ""))
                    _onNames.Add(_community.WebSpots[i].Spot.Name);
            // names and entries stay in step: matches only, then the order
            List<CommunityModule.WebEntry> match = _onRows;
            for (int i = 0; i < _community.WebSpots.Count; i++)
                if (SpotFind.Matches(_filter, _community.WebSpots[i].Spot.Name, "")) match.Add(_community.WebSpots[i]);
            OnlineSpots.ByName(_onNames, _onOrder);
            // reorder in place through the order list (a few hundred rows at most)
            _onSorted.Clear();
            for (int i = 0; i < _onOrder.Count; i++) _onSorted.Add(match[_onOrder[i]]);
            match.Clear();
            match.AddRange(_onSorted);
            for (int i = 0; _onReveal != null && i < match.Count; i++)
                if (string.Equals(match[i].Spot.Id, _onReveal, StringComparison.OrdinalIgnoreCase)) { _onFirst = Math.Max(0, i - 3); _onReveal = null; }
        }
        private readonly List<CommunityModule.WebEntry> _onSorted = new List<CommunityModule.WebEntry>();

        // --- the list ---------------------------------------------------------------------
        private void DrawOnlineList(Rect area)
        {
            if (_community == null || !_community.Online)
                return;   // empty: the right frame says why, once (T-0830)
            if (_onVersion != _community.WebVersion || !string.Equals(_onFilter, _filter)) RebuildOnline();

            int total = _onRows.Count;
            int vis = Mathf.Max(1, (int)(area.height / RowHeight));
            bool scrolls = total > vis;
            _onFirst = RowScroll.Clamp(_onFirst, total, vis);
            if (scrolls)
                _onFirst = FlatBar.Draw(OnlineBarId, new Rect(area.xMax - FlatBar.Width, area.y, FlatBar.Width, vis * RowHeight),
                                        area, total, vis, _onFirst);
            float cx = area.x, cw = area.width - (scrolls ? FlatBar.Width + 8f : 0f);
            RowLook k = MenuRows.DenseRow;
            float tagW = BestRoom(62f);
            for (int n = 0; n < vis && _onFirst + n < total; n++)
            {
                CommunityModule.WebEntry e = _onRows[_onFirst + n];
                float rowY = area.y + n * RowHeight;
                bool sel = e.Spot.Id == _onId;
                Rect row = new Rect(cx, rowY, cw, RowHeight);
                MenuRows.RowLine(cx, rowY, cw);
                if (sel)
                {
                    MenuRows.Fill(row, new Color(MenuRows.Yellow.r, MenuRows.Yellow.g, MenuRows.Yellow.b, 0.14f));
                    MenuRows.Fill(new Rect(cx, rowY, 2f, RowHeight), MenuRows.Yellow);
                }
                bool hot = MenuRows.Hot(row);
                float nw = cw - 10f - tagW - 8f;
                // shrunk a little first, then cut with '...' clear of the best time (T-0944)
                int rowSize = MenuRows.FitSize(e.Title, k.Label, nw);
                MenuRows.Text(new Rect(cx + 10f, rowY, nw, RowHeight), OnCut(_onRowCut, n, e.Title, nw, rowSize, false), rowSize, TextAnchor.MiddleLeft,
                              sel ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
                if (e.BestText.text.Length > 0)
                    MenuRows.Text(new Rect(row.xMax - tagW - MenuRows.Inset, rowY, tagW, RowHeight), e.BestText, 12, TextAnchor.MiddleRight, MenuRows.Grey, false);
                if (Live && !sel && MenuRows.Click(row)) { PickOnlineSpot(e); break; }
            }
            if (total == 0)
            {
                // the website's answer, where the rows would be: asking, could not read, none yet; or the filter's
                string say = _community.WebListKnown && _community.WebSpots.Count > 0 ? "No spot matches." : _community.WebStatus;
                if (say.Length == 0) say = _community.WebBusy ? "Asking the website..." : "No shared spots here yet.";
                if (!ReferenceEquals(_onSay.text, say)) _onSay.text = say;
                UiText.DrawDim(area.x, area.y + 8f, area.width, _onSay);
            }
        }

        // --- long names: cut with '...' to their room (T-0944) ------------------------------------
        // One cut per drawn slot (a list row, the head, a table row), each remembered in a CutMemo:
        // nothing is cut, measured or allocated again while the text, the room and the size stay.
        private sealed class OnCuts
        {
            public readonly List<CutMemo> Memo = new List<CutMemo>();
            public readonly List<GUIContent> Shown = new List<GUIContent>();
        }
        private readonly OnCuts _onRowCut = new OnCuts(), _onHeadCut = new OnCuts(), _onSplitCut = new OnCuts(), _onTopCut = new OnCuts();
        private readonly GUIContent _onProbe = new GUIContent("");
        private Func<string, float> _onMeasure;
        private int _onMeasureSize;
        private bool _onMeasureBold;

        private float OnWidth(string t) { _onProbe.text = t; return MenuRows.Width(_onProbe, _onMeasureSize, _onMeasureBold); }

        /// `full` cut with '...' to `room` at `size`, in slot `at` of `cuts`.
        private GUIContent OnCut(OnCuts cuts, int at, GUIContent full, float room, int size, bool bold)
        {
            if (_onMeasure == null) _onMeasure = OnWidth;
            while (cuts.Memo.Count <= at) { cuts.Memo.Add(new CutMemo()); cuts.Shown.Add(new GUIContent("")); }
            _onMeasureSize = size;
            _onMeasureBold = bold;
            cuts.Memo[at].Update(full.text, room, size * 2 + (bold ? 1 : 0), _onMeasure);
            GUIContent shown = cuts.Shown[at];
            if (!ReferenceEquals(shown.text, cuts.Memo[at].Text)) shown.text = cuts.Memo[at].Text;
            return shown;
        }

        /// A downloaded copy is on ONLINE alone: picked from a typed line, the map or the bridge, it
        /// shows there. It may be the selected one already: a click on a spot with no copy here keeps it.
        private void ShowCopyOnline(Segment s)
        {
            if (!OnlineSpots.OpensFor(SegmentLibrary.IsCommunity(s), _page == SpotPage.Online, _onId, s.Id)) return;
            OnlinePick(s.Id);
            ShowPage((int)SpotPage.Online);
            RevealCopy(s);
        }

        /// A downloaded copy's row comes into view with Find empty: for a typed line also when it is
        /// the picked one already (a click on a row keeps the letters).
        private void RevealCopy(Segment s)
        {
            if (!SegmentLibrary.IsCommunity(s)) return;
            ClearFind();
            _onReveal = s.Id;
            _onVersion = -1;   // the list is made again, at its row
            RebuildVisible();
        }
        private string _onReveal;   // the spot whose row is to come into view once the website's list has it

        private void OnlinePick(string id)
        {
            _onId = id;
            _onBuiltId = null;
            _onSplitFirst = 0;
            _onTopFirst = 0;
            _onPickRun = 0;
            PickAttempt(null);
        }

        private void PickOnlineSpot(CommunityModule.WebEntry e)
        {
            OnlinePick(e.Spot.Id);
            _onReveal = null;
            // it is a spot here too: picking it makes Restart (F7) and DUPLICATE act on it
            Segment here = OnlineLocal(e.Spot.Id);
            if (here != null) Select(here);
            Ctx.Log.LogInfo("Practice: ONLINE - picked '" + e.Spot.Id + "'" + (here == null ? "" : SegmentLibrary.IsCommunity(here) ? " (downloaded)" : " (own)") + ".");
        }

        // --- the picked spot ------------------------------------------------------------------
        private void BuildOnline(CommunityModule.WebEntry e, CommunityModule.WebDetail d)
        {
            _onBuiltId = e.Spot.Id;
            _onBuiltVersion = d.Version;
            _onName.text = e.Spot.Name;
            _onBy.text = e.Spot.By.Length > 0 ? "BY " + e.Spot.By.ToUpperInvariant() : "";
            _onSplitCount = 0;
            _onTopCount = 0;
            if (d.State != CommunityModule.DetailState.Ready || d.Board == null || d.Seg == null) return;

            int rows = d.Seg.Checkpoints.Count + 1;
            float[] best = OnlineSpots.TopSplits(d.Board, rows);
            for (int r = 0; r < rows; r++)
            {
                OnLine l = NextLine(_onSplits, _onSplitCount++);
                l.A.text = d.Seg.SplitName(r);
                l.B.text = SpotClock.Time(best[r], _places);
            }
            OnlineSpots.Ranked(d.Board, _onRank);
            for (int i = 0; i < _onRank.Count; i++)
            {
                BoardEntry b = d.Board[_onRank[i]];
                OnLine l = NextLine(_onTop, _onTopCount++);
                l.A.text = (i + 1).ToString();
                l.B.text = b.Name;
                l.C.text = SpotClock.Time(b.Duration, _places);
                l.Own = _onOwnId.Length > 0 && b.RunnerId == _onOwnId;
                l.RunId = b.RunId;
                if (b.RunId == _onPickRun) _onPickName = b.Name;
            }
            bool still = false;
            for (int i = 0; i < _onTopCount; i++) if (_onTop[i].RunId == _onPickRun) still = true;
            if (!still) _onPickRun = 0;
        }

        private static OnLine NextLine(List<OnLine> list, int index)
        {
            if (index < list.Count) return list[index];
            OnLine l = new OnLine();
            list.Add(l);
            return l;
        }

        private void DrawOnline(Rect right, float fx, float fw, float ex)
        {
            if (_community == null || !_community.Online) { UiText.DrawDim(right.x, right.y + 8f, right.width, OnlineOff); return; }
            CommunityModule.WebEntry e = OnlineEntry(_onId);
            if (e == null) return;   // nothing picked: the mock draws the list and the rule alone (T-0884)
            CommunityModule.WebDetail d = _community.WebDetailFor(e.Spot.Id);
            if (_onBuiltId != e.Spot.Id || _onBuiltVersion != d.Version) BuildOnline(e, d);

            RowLook k = MenuRows.DenseRow;
            float x = right.x, w = right.width, y = right.y;
            Segment copy = OnlineCopy(e.Spot.Id), here = OnlineLocal(e.Spot.Id);

            // the head: the name and BY, the actions at the right
            float rw = 0f, dw = 0f, cw = 0f;
            float del = OnlineDeletes(e) ? MenuRows.ActionWidth(DeleteOnlineAct, ActSize) : 0f;
            if (del > 0f && MenuRows.Action(new Rect(x + w - del, y, del, NameRowH), DeleteOnlineAct, ActSize, !_upload.Deleting, TextAnchor.MiddleRight)) AskDeleteOnline(e);
            if (copy != null && PracticeMock.ShowOnlineExtras)
            {
                rw = MenuRows.ActionWidth(RemoveAct, k.Value);
                dw = MenuRows.ActionWidth(DuplicateAct, k.Value);
            }
            else if (copy == null && !Ctx.Network.Refresh.Value) cw = MenuRows.ActionWidth(CheckNowAct, k.Value);
            // the name at the LOCAL pane's size (the mock's 34 px) with BY after it, the rule under (T-0935)
            float nameW = MenuRows.Width(_onName, NameSize, false);
            float room = w - rw - dw - cw - del - 40f;
            // a long name: shrunk a little, then cut with '...' to leave BY and the actions room (T-0944, I-0273);
            // BY keeps its width unless that would leave the name less than half the room
            float byW = _onBy.text.Length > 0 ? MenuRows.Width(_onBy, MenuRows.CapSize, true) + 10f : 0f;
            float nameRoom = Mathf.Max(room * 0.5f, room - byW);
            const float namePad = 6f;   // the name box is its text plus this
            float fitW = Mathf.Min(nameW + namePad, nameRoom);
            int nameSize = MenuRows.FitSize(_onName, NameSize, fitW);
            MenuRows.Text(new Rect(x, y, fitW, NameRowH), OnCut(_onHeadCut, 0, _onName, fitW, nameSize, false), nameSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            float tx = x + fitW - namePad + MenuFrame.Units(16f);   // the mock's small tag: 16 px after the name's text (not after its padded box)
            // on the name's baseline, as the mock's `align-items: baseline` (T-0985): both are centred in the row, so the smaller
            // text sits lower by 0.3 of the size difference (a font's baseline is about 0.3 em under the line's middle)
            float byDown = Mathf.Max(0f, (nameSize - MenuRows.CapSize) * 0.3f);
            if (_onBy.text.Length > 0 && tx < x + room)
                MenuRows.Text(new Rect(tx, y + byDown, x + room - tx, NameRowH), OnCut(_onHeadCut, 1, _onBy, x + room - tx, MenuRows.CapSize, true), MenuRows.CapSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);   // a long author: cut too
            float ruleY = y + RuleDown;
            MenuRows.Fill(new Rect(x, ruleY, w, MenuRows.Px), MenuRows.Line);
            if (rw > 0f)
            {
                w -= del;
                if (MenuRows.Action(new Rect(x + w - rw - MenuRows.Inset, y, rw, NameRowH), RemoveAct, k.Value, !_community.WebBusy, TextAnchor.MiddleRight)) AskRemoveCopy(e);
                if (MenuRows.Action(new Rect(x + w - rw - dw - 18f - MenuRows.Inset, y, dw, NameRowH), DuplicateAct, k.Value, copy != null && ReferenceEquals(_selected, copy), TextAnchor.MiddleRight))
                {
                    Duplicate();
                    _page = SpotPage.Local;
                    _listFirst = 0;
                    RebuildVisible();
                }
                w += del;
            }
            else if (cw > 0f && MenuRows.Action(new Rect(x + w - del - cw - MenuRows.Inset, y, cw, NameRowH), CheckNowAct, k.Value, d.State != CommunityModule.DetailState.Asking && !_community.WebBusy, TextAnchor.MiddleRight))
                _community.CheckDetailNow(e.Spot.Id);
            // a spot that is here and timed has its attempts beside the top times: LOCAL's page row and its tables' place
            if (TimesAvailable(here))
            {
                DrawOnlineWords(x, y + PageDown);
                y += TablesDown;
                if (_onAttempts)
                {
                    MenuRows.Fill(new Rect(ex - FrameGap * 0.5f, ruleY + MenuRows.Px, MenuRows.Px, Mathf.Max(0f, right.yMax - ruleY - MenuRows.Px)), MenuRows.Line);
                    DrawTimesPage(new Rect(fx, y, fw, Mathf.Max(0f, right.yMax - y)), ex, right.y + PageDown, here);
                    return;
                }
            }
            else y += OnlineTablesDown;   // the mock's tables start 90 px under the pane's top

            // the downloaded mark, the times' state; a click's answer sits at the pane's foot (Messages)
            if (copy != null && PracticeMock.ShowOnlineExtras) { MenuRows.Text(new Rect(x, y, w, 18f), DownloadedTag, MenuRows.CapSize, TextAnchor.MiddleLeft, MenuRows.Grey, true); y += 20f; }
            if (d.State == CommunityModule.DetailState.NotAsked)
            {
                y += UiText.DrawDim(x, y, w, NotAskedNote) + 4f;
                return;
            }
            if (d.State == CommunityModule.DetailState.Waiting || d.State == CommunityModule.DetailState.Asking)
            {
                y += UiText.DrawDim(x, y, w, AskingNote) + 4f;
                return;
            }
            if (d.State == CommunityModule.DetailState.Failed || d.Message.Length > 0)
            {
                if (!ReferenceEquals(_onSay.text, d.Message)) _onSay.text = d.Message;
                y += UiText.DrawDim(x, y, w, _onSay) + 4f;
                if (d.Board == null) return;
            }
            if (_onTopCount == 0) { UiText.DrawDim(x, y, w, NoTimesOnline); return; }

            // two equal frames: the splits, the top times
            Rect left = new Rect(fx, y, fw, right.yMax - y), rt = new Rect(ex, y, fw, right.yMax - y);
            DrawOnlineTable(left, OnSplitsHead, OnHeadBest, null, _onSplits, _onSplitCount, ref _onSplitFirst, OnSplitBarId, false);
            MenuRows.Fill(new Rect(ex - FrameGap * 0.5f, ruleY + MenuRows.Px, MenuRows.Px, Mathf.Max(0f, right.yMax - ruleY - MenuRows.Px)), MenuRows.Line);
            DrawOnlineTable(rt, OnTopHead, OnHeadTime, OnHeadRank, _onTop, _onTopCount, ref _onTopFirst, OnTopBarId, true);
        }

        // --- TOP TIMES / ATTEMPTS -------------------------------------------------------------------------
        private bool _onAttempts;
        private static readonly GUIContent[] OnlineWords = { new GUIContent("TOP TIMES"), new GUIContent("ATTEMPTS") };

        private void DrawOnlineWords(float x, float y)
        {
            for (int i = 0; i < OnlineWords.Length; i++)
            {
                bool clicked;
                x = DrawPageWord(x, y, OnlineWords[i], MenuRows.Width(OnlineWords[i], PageSize, true), (_onAttempts ? 1 : 0) == i, false, out clicked);
                if (!clicked) continue;
                _onAttempts = i == 1;
                _onPickRun = 0;
                PickAttempt(null);
            }
        }

        /// The picked shared spot's local one while its ATTEMPTS show, else null.
        private Segment OnlineTimesSpot()
        {
            if (!_onAttempts || _onId == null || _community == null || !_community.Online || OnlineEntry(_onId) == null) return null;
            Segment here = OnlineLocal(_onId);
            return TimesAvailable(here) ? here : null;
        }

        private static readonly GUIContent NotAskedNote = new GUIContent("Not checked yet.");
        private static readonly GUIContent AskingNote = new GUIContent("Asking the website...");

        /// One table: a band, the column heads, the rows (a scroll bar when they do not fit). `rank`: a
        /// third column - the first holds the place, the second the runner, the last the time; the own
        /// runner's row is yellow.
        private void DrawOnlineTable(Rect area, GUIContent band, GUIContent timeHead, GUIContent rankHead, List<OnLine> lines, int count, ref int first, int barId, bool rank)
        {
            OnCuts cuts = rank ? _onTopCut : _onSplitCut;
            float x = area.x, w = area.width, y = area.y;
            if (PracticeMock.ShowOnlineExtras)
            {
                MenuRows.PaintBand(new Rect(x, y, w, MenuRows.BandH), band, -1, false);
                y += MenuRows.BandH;
            }
            const float ColW = 76f;
            float tx = x + w - MenuRows.BandPad - ColW;
            MenuRows.Text(new Rect(tx, y, ColW, TableRowH), timeHead, MenuRows.CapSize, TextAnchor.MiddleRight, MenuRows.Grey, true);
            if (rank)
            {
                MenuRows.Text(new Rect(x + 10f, y, 28f, TableRowH), rankHead, MenuRows.CapSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
                MenuRows.Text(new Rect(x + 42f, y, 120f, TableRowH), OnHeadRunner, MenuRows.CapSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            }
            else MenuRows.Text(new Rect(x + 10f, y, 120f, TableRowH), OnHeadSplit, MenuRows.CapSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
            y += TableRowH;
            int vis = Mathf.Max(1, (int)((area.yMax - y) / TableRowH));
            bool scrolls = count > vis;
            first = RowScroll.Clamp(first, count, vis);
            if (scrolls)
                first = FlatBar.Draw(barId, new Rect(area.xMax - FlatBar.Width, y, FlatBar.Width, vis * TableRowH), new Rect(x, y, w, vis * TableRowH), count, vis, first);
            float shift = scrolls ? FlatBar.Width + 6f : 0f;
            for (int n = 0; n < vis && first + n < count; n++)
            {
                OnLine l = lines[first + n];
                float ry = y + n * TableRowH;
                MenuRows.RowLine(x, ry, w - shift);
                bool picked = rank && l.RunId > 0 && l.RunId == _onPickRun;
                if (rank && l.RunId > 0)
                {
                    Rect row = new Rect(x, ry, w - shift, TableRowH);
                    if (picked) MenuRows.Fill(row, PickedBand);
                    if (Live && MenuRows.Click(row)) { _onPickRun = OnlineRunFile.Toggle(_onPickRun, l.RunId); _onPickName = l.B.text; }
                }
                Color tint = l.Own || picked ? MenuRows.Yellow : MenuRows.White;
                if (rank)
                {
                    MenuRows.Text(new Rect(x + 10f, ry, 28f, TableRowH), l.A, 12, TextAnchor.MiddleLeft, l.Own ? MenuRows.Yellow : MenuRows.Grey, false);
                    float nw = tx - shift - (x + 42f) - 8f;
                    int bs = MenuRows.FitSize(l.B, 13, nw);
                    MenuRows.Text(new Rect(x + 42f, ry, nw, TableRowH), OnCut(cuts, n, l.B, nw, bs, false), bs, TextAnchor.MiddleLeft, tint, false);
                    MenuRows.Text(new Rect(tx - shift, ry, ColW, TableRowH), l.C, 12, TextAnchor.MiddleRight, tint, false);
                }
                else
                {
                    float nw = tx - shift - (x + 10f) - 8f;
                    int asz = MenuRows.FitSize(l.A, 13, nw);
                    MenuRows.Text(new Rect(x + 10f, ry, nw, TableRowH), OnCut(cuts, n, l.A, nw, asz, false), asz, TextAnchor.MiddleLeft, MenuRows.White, false);
                    MenuRows.Text(new Rect(tx - shift, ry, ColW, TableRowH), l.B, 12, TextAnchor.MiddleRight, MenuRows.White, false);
                }
            }
        }

        // --- the actions --------------------------------------------------------------------------
        /// Asked of the list as it is now: `e.Mine` is as the website's list was read.
        private bool CanDownload(CommunityModule.WebEntry e) { return OnlineSpots.CanDownload(e.Added, OwnById(e.Spot.Id) != null); }

        /// The bottom line's ENTER on the picked shared spot.
        private void OnlineEnter()
        {
            if (OnlineTimesSpot() != null) { WatchPicked(); return; }   // ATTEMPTS: a picked one (T-1321)
            if (_onPickRun > 0) { WatchOnline(); return; }   // a top time picked: ENTER watches it (T-0878)
            OnlineDownload();
        }

        private void OnlineDownload()
        {
            CommunityModule.WebEntry e = OnlineEntry(_onId);
            if (e == null || !Live || _community.WebBusy || !CanDownload(e)) return;
            Ctx.Log.LogInfo("Practice: ONLINE - download '" + e.Spot.Id + "'.");
            _community.WebAdd(e);
            if (_community.WebBusy) _onFollowCopy = e.Spot.Id;
        }

        /// DELETE is its maker's, with a token the website knows.
        private bool OnlineDeletes(CommunityModule.WebEntry e)
        {
            return _upload != null && _upload.CanSignIn && SiteSpots.IsOwner(e.Spot, _onOwnId);
        }

        /// The website refuses it while other runners have runs there; the answer is at the pane's foot.
        private void AskDeleteOnline(CommunityModule.WebEntry e)
        {
            string id = e.Spot.Id;
            Ask("Take it off the website?", OnlineLocal(id) != null ? DeleteSitePrompt : "The spot and all its runs there.", "Delete", delegate
            {
                _upload.DeleteFromSite(id, delegate(string text)
                {
                    CommunityModule.WebEntry now = OnlineEntry(id);   // the list may have been read again since
                    if (now != null) now.Message.text = text;
                });
            });
        }

        /// WATCH / STOP on the picked top time: the local watch action on its run file from the website.
        private void WatchOnline()
        {
            CommunityModule.WebEntry e = OnlineEntry(_onId);
            if (e == null || _runs == null || _onPickRun <= 0 || !CanWatchOnline(_runs.WatchingOnline(_onPickRun))) return;
            GUIContent say = e.Message;
            long run = _onPickRun;
            string spot = _onId;
            // the fetch plays only if this run is still the picked row of the same spot on the ONLINE page when it lands
            _runs.WatchOnlineRun(run, _onPickName, _library.ById(spot), _community.WebDetailFor(spot).Seg, delegate(string t) { say.text = t; },
                delegate { return _page == SpotPage.Online && _onPickRun == run && _onId == spot; });
        }

        /// The footer's WATCH / STOP and ENTER share this one check: live, no restore busy, and no fetch under way
        /// (a run being watched can always be stopped).
        private bool CanWatchOnline(bool watching)
        {
            return Live && !(_savestates != null && _savestates.Busy) && _runs != null && (watching || !_runs.OnlineFetching);
        }

        private void AskRemoveCopy(CommunityModule.WebEntry e)
        {
            CommunityModule.WebEntry ask = e;
            Ask("Remove the downloaded copy?", "'" + e.Spot.Name + "' and its start.", "Remove",
                delegate { RemoveCopy(ask); });
        }

        private void RemoveCopy(CommunityModule.WebEntry e)
        {
            Segment copy = OnlineCopy(e.Spot.Id);
            if (ReferenceEquals(_selected, copy)) _selected = null;
            if (ReferenceEquals(_current, copy)) _current = null;
            _community.WebRemove(e);
            RebuildVisible();
        }

        // --- the bottom line --------------------------------------------------------------------------
        /// The bottom line's right end: the spot's action with its key (the mock: BACK at the left,
        /// the action at the right). LOCAL: RESTART with the restart key. ONLINE: the same for a spot
        /// that is here, else ENTER DOWNLOAD.
        public override void DrawMenuFooter(Rect area)
        {
            if (_keysPage == null) _keysPage = Host.Find<SettingsModule>();
            // any release ends the find's press latch, whichever page's line this is (T-0884 checker)
            if (Event.current != null && Event.current.rawType == EventType.MouseUp) _findLatched = false;
            float cy = area.y + 13f;
            float right = area.xMax;
            bool live = Live && !(_savestates != null && _savestates.Busy);
            if (_page == SpotPage.Online)
            {
                CommunityModule.WebEntry e = OnlineEntry(_onId);
                if (e == null) return;
                // drawn first, so it keeps its place at the right end as on the local page (T-0924)
                Segment here = OnlineLocal(e.Spot.Id);
                Segment times = OnlineTimesSpot();
                if (here != null) { if (FooterAction(ref right, cy, null, "practice.goToSpot", WordRestart, live && here.HasSpawn)) Restart(here, null, RestartFrom.Strip); }
                // with a top time picked ENTER is WATCH's, and DOWNLOAD stays as a click (T-0878)
                else if (CanDownload(e) && FooterAction(ref right, cy, _onPickRun > 0 ? null : EnterCap, null, WordDownload, Live && !_community.WebBusy)) OnlineDownload();
                if (times != null) { FooterPick(ref right, cy, live); return; }
                if (_onPickRun > 0 && _runs != null)
                {
                    bool watching = _runs.WatchingOnline(_onPickRun);
                    if (FooterAction(ref right, cy, EnterCap, null, watching ? WordStop : WordWatch, CanWatchOnline(watching), true)) WatchOnline();
                }
                return;
            }
            // typing a name no spot has: ENTER makes the spot here (the mock's "new1"); F6 is hidden then, ENTER is the key.
            // At the title screen there is no place to make it, so the plain line below stays.
            if (InPlay && FindMakesSpot() && SpotFind.FooterMakesSpot(_finding, _findLatched, _findMakes))
            {
                // acts on the press itself: the find line's buttons come back on the release and shift
                // every later control id, so a GUI.Button here would lose its MouseUp (T-0884)
                bool made = FooterAction(ref right, cy, EnterCap, null, WordNewSpot, true, true);
                // the latch lasts from the press that ended the find to its release
                _findLatched = SpotFind.LatchAfter(_findLatched, Event.current.rawType == EventType.MouseUp);
                if (made) { _findLatched = false; CreateFromFind(_filter); }
                return;
            }
            _findLatched = SpotFind.LatchAfter(_findLatched, Event.current.rawType == EventType.MouseUp);
            Segment s = _selected;
            if (s == null)
            {
                // in play the line is the action (F6 or a click, T-0940); at the title it is said, grey
                FooterSaySpot(ref right, cy);
                return;
            }
            if (FooterAction(ref right, cy, null, "practice.goToSpot", WordRestart, live && s.HasSpawn)) Restart(s, null, RestartFrom.Strip);
            FooterPick(ref right, cy, live);
        }

        /// A picked attempt (the mock's `att`): ENTER WATCH when its recording is kept, P PIN, beside RESTART.
        /// They act on the press: they appear and go with the pick, so no control id is left to shift.
        private void FooterPick(ref float right, float cy, bool live)
        {
            if (!PickShown) return;
            bool kept = _pick.Samples.Count >= 2;
            bool watching = _runs != null && _runs.Watching(_pick);
            if (FooterAction(ref right, cy, EnterCap, null, watching ? WordStop : WordWatch, live && kept, true)) WatchPicked();
            if (FooterAction(ref right, cy, PinCap, null, PickIsPinned() ? WordUnpin : WordPin, Live && kept, true)) PinPicked();
        }

        private static readonly GUIContent PinCap = new GUIContent("P"), WordPin = new GUIContent("PIN"), WordUnpin = new GUIContent("UNPIN"),
                                           WordWatch = new GUIContent("WATCH"), WordStop = new GUIContent("STOP");

        /// ENTER in the find line would make a spot now (Local, a typed name nothing matches).
        private bool FindMakesSpot()
        {
            return _page == SpotPage.Local && _findMakes;   // worked out in RebuildVisible
        }

        private static readonly GUIContent WordNewSpot = new GUIContent("NEW SPOT HERE");

        /// The bottom line with no spot picked: the save key's cap and NEW SPOT HERE, a
        /// click in play (makes a spot where you stand, T-0940), grey and inert at the title screen
        /// where there is no place to save.
        private void FooterSaySpot(ref float right, float cy)
        {
            if (InPlay)
            {
                // typing blocks the key, so its cap is dimmed then; the click still works
                _capDim = SaveKeyTyping;
                bool hit = FooterAction(ref right, cy, null, "practice.saveSpot", WordNewSpot, true, true);
                _capDim = false;
                if (hit) QuickSaveSpot();
                return;
            }
            const int Size = 15;
            float ww = MenuRows.ActionWidth(WordNewSpot, Size);
            float cw = _keysPage != null ? _keysPage.KeyCapWidth("practice.saveSpot") : 0f;
            float gap = cw > 0f ? 10f : 0f;
            float x = right - ww - gap - cw;
            if (cw > 0f) _keysPage.DrawKeyCap(x + cw, cy, "practice.saveSpot", TitleCap);
            MenuRows.Text(new Rect(x + cw + gap, cy - 13f, ww, 26f), WordNewSpot, Size, TextAnchor.MiddleLeft, TitleCap, false);
        }
        private bool _capDim;   // FooterAction draws a bound key cap dim (the key is blocked right now)
        private static readonly Color TitleCap = new Color(1f, 1f, 1f, 0.35f);

        /// One key cap and word, laid out from `right` leftwards; true on a click. `cap` is a literal key,
        /// `keyId` a bound one (the cap then follows the runner's binding).
        private bool FooterAction(ref float right, float cy, GUIContent cap, string keyId, GUIContent word, bool can)
        {
            return FooterAction(ref right, cy, cap, keyId, word, can, false);
        }

        /// `onPress`: true on the press inside it (no button control, so no control id to lose).
        public bool FooterAction(ref float right, float cy, GUIContent cap, string keyId, GUIContent word, bool can, bool onPress)
        {
            const int Size = 15, CapSize = 12;
            float ww = MenuRows.ActionWidth(word, Size);
            float cw = cap != null ? MenuRows.CapWidth(cap, CapSize) : keyId != null && _keysPage != null ? _keysPage.KeyCapWidth(keyId) : 0f;
            float gap = cw > 0f ? 10f : 0f;
            Rect r = new Rect(right - ww - gap - cw, cy - 13f, ww + gap + cw, 26f);
            bool hot = can && MenuRows.Hot(r);
            Color tint = MenuRows.Hint(can, hot);
            if (cap != null) MenuRows.KeyCap(r.x, cy, cap, tint, CapSize);
            else if (cw > 0f && keyId != null && _keysPage != null) _keysPage.DrawKeyCap(r.x + cw, cy, keyId, _capDim ? TitleCap : tint);
            MenuRows.Text(new Rect(r.x + cw + gap, r.y, ww, r.height), word, Size, TextAnchor.MiddleLeft, tint, false);
            right = r.x - 28f;
            if (onPress)
            {
                // the press itself, not one a control drawn earlier (a ConfirmBox, a feature box) already used
                if (!can || Event.current.type != EventType.MouseDown || Event.current.button != 0 || !hot) return false;
                Event.current.Use();
                return true;
            }
            return can && MenuRows.Click(r);
        }
    }
}
