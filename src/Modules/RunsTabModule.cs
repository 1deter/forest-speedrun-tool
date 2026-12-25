using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Runs tab's run mode and upload sections (T-0482; author,
    // 2026-12-09: they get a home without the practice file, decisions.md
    // *Refactor and race build*).
    //
    // Core, in the run file. WITH the practice file the Runs tab is
    // PracticeRunModule's (it sets Ctx.RunsTabInPractice, and this module
    // then has no tab); since T-0762 the practice file has no Runs tab at
    // all (decisions.md, the practice tool), so these sections are not
    // drawn there. WITHOUT it this is the Runs tab: the sections alone.
    // The run mode and upload modules stay the owners of their state; this
    // one only lays them out.
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public const string TabId = "runstab";
        public override string Id { get { return TabId; } }
        public override string DisplayName { get { return "Runs"; } }
        public override bool HasTab { get { return Ctx != null && !Ctx.RunsTabInPractice; } }
        public override string TabTitle { get { return "Runs"; } }
        public override int TabOrder { get { return 30; } }

        private RunModeModule _runMode;
        private RunUploadModule _upload;
        private RunTimerModule _timer;
        private bool _wasShowing;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _runMode = Host.Find<RunModeModule>();
            _upload = Host.Find<RunUploadModule>();
            _timer = Host.Find<RunTimerModule>();
            _src = Host.Find<SrcSendModule>();
            // The board data (T-0545 slice 2): the site's board per category + difficulty + view.
            Boards = new CategoryBoardClient(ctx,
                delegate { return _upload != null ? _upload.SiteUrl : null; },
                delegate { return _timer != null ? _timer.SiteRunnerIdNow() : ""; },
                delegate { return _upload != null && _upload.SendOn; });
            if (_runMode != null && _runMode.OfficialRunsAllowed) DeclareCommands(ctx.Commands);
        }

        // ------------------------------------------------------------------
        // What the Runs tab draws from (T-0545 slice 2).
        // ------------------------------------------------------------------

        /// The website's boards, cached: Get(category id, RunsBoard.BoardDifficulty, view).
        public CategoryBoardClient Boards { get; private set; }

        private OwnRunsReader _own;
        private SplitStats _ownStatsFor;
        private int _ownStatsVersion;
        private OwnRunData _ownFromStats;
        private OwnRunData _ownNow;          // built after runs the timer's stats do not hold yet
        private int _ownNowFinished = -1;
        private string _ownNowFor;
        private int _ownNowVersion;
        private string _boardNoteShown;      // the "Back to Best: ..." the tab drew (each one a new string; I-1503)

        /// The runner's own numbers for a category's new-game runs (best,
        /// last, average, best segments): null while they are being read
        /// (OwnLoading). Cheap to call every frame.
        public OwnRunData OwnRuns(string categoryId)
        {
            if (_own == null)
            {
                if (_timer == null || _timer.Store == null) return null;
                _own = new OwnRunsReader(_timer.Store, delegate { return _timer.RunnerIdNow(); }, delegate { return _timer.PreviousRunnerIdNow(); }, OwnFromTimer,
                                         delegate { return _timer.FinishedRuns; },
                                         delegate(string why) { Ctx.Log.LogWarning("Runs tab: own runs not read - " + why + "."); });
                _own.Info = delegate(string line) { Ctx.Log.LogInfo("Runs tab: own runs of " + line + "."); };   // one line a read (T-2542)
                _own.CategoryOf = CategoryOf;   // where its runs are saved, and its route (T-2554, T-2555)
                if (_runMode != null) _own.KeptSpotPath = _runMode.KeptSpotPath;
            }
            return _own.Get(categoryId);
        }

        public bool OwnLoading { get { return _own != null && _own.Loading; } }

        /// The category's attempt files could not be read (its numbers are empty for that reason).
        public bool OwnFailed(string categoryId) { return _own != null && _own.Failed(categoryId); }

        // The category of an id (the list run mode reads), null when not known.
        private RunCategory CategoryOf(string categoryId)
        {
            return _runMode != null && categoryId != null ? RunCategory.Find(_runMode.Categories, categoryId) : null;
        }

        /// The segment a category's runs are saved and timed under (a spot category's is its spot's, T-2555).
        private string SegmentOf(string categoryId)
        {
            RunCategory c = CategoryOf(categoryId);
            return c != null ? OwnRunData.SegmentFor(c) : OwnRunData.SegmentId(categoryId ?? "");
        }

        // The timer's own stats when it holds that category's segment: no disk read.
        private OwnRunData OwnFromTimer(string categoryId)
        {
            if (_timer.Stats == null || _timer.LoadedSegmentId != SegmentOf(categoryId)) return null;
            // a spot id is not one category's alone (the spot played in practice, another category on it): the
            // timer's stats are this category's only on the route the list last read it on (T-2555)
            RunCategory cat = CategoryOf(categoryId);
            if (cat != null && SpotStart.HasRunSpot(cat) && (_own == null || _own.RouteRead(categoryId) != _timer.ArmedRoute)) return null;
            // A run finished since the timer built its stats (they wait for the next run's start): the
            // tab's own from every attempt now, once per finished run (I-1502: the best one run behind).
            if (_timer.FinishedRuns != _timer.StatsFinishedRuns)
            {
                if (_ownNowFinished != _timer.FinishedRuns || _ownNowFor != _timer.LoadedSegmentId || _ownNowVersion != _timer.Stats.Version)
                {
                    _ownNowFinished = _timer.FinishedRuns;
                    _ownNowFor = _timer.LoadedSegmentId;
                    _ownNowVersion = _timer.Stats.Version;   // a change in place (the website's best landing)
                    SplitStats now = _timer.StatsNow();
                    _ownNow = now != null ? OwnRunData.From(now) : null;
                }
                if (_ownNow != null) { _ownNow.OlderRoute = _timer.OwnOtherRoute; _ownNow.Unread = _timer.Unread; return _ownNow; }
            }
            if (!ReferenceEquals(_ownStatsFor, _timer.Stats) || _ownStatsVersion != _timer.Stats.Version)
            {
                _ownStatsFor = _timer.Stats;
                _ownStatsVersion = _timer.Stats.Version;
                _ownFromStats = OwnRunData.From(_timer.Stats);
            }
            _ownFromStats.OlderRoute = _timer.OwnOtherRoute;   // what the disk read counts too (T-2554)
            _ownFromStats.Unread = _timer.Unread;              // and its unread files (T-2556)
            return _ownFromStats;
        }

        /// Compare to a run from the picked category's board. False while an attempt is open.
        public bool CompareToBoardRun(CategoryRun run)
        {
            RunCategory cat = _runMode != null ? _runMode.PickedCategory : null;
            if (_timer == null || cat == null || run == null) return false;
            return _timer.SetBoardComparison(BoardComparison.From(cat.Id, run));
        }

        /// Compare to one of your own four. False while an attempt is open.
        public bool CompareToOwn(Reference kind) { return _timer != null && _timer.SelectComparison(kind); }

        public void SetUploads(bool on) { if (_upload != null) _upload.SetUploads(on); }

        public override void Tick()
        {
            if (Ctx.RunsTabInPractice) return;   // the practice Runs tab calls TabShown itself
            TabShown(TabShowing);
        }

        /// Every frame, with whether the Runs tab is in view: the text of
        /// the two sections is built only then, and at once when the tab opens.
        public void TabShown(bool showing)
        {
            if (showing && !_wasShowing)
            {
                _pickMsg = ""; _cmpMsgUntil = 0f; ForgetYou(); TabOpenedNav();
                // "Back to Best: ..." too once it was on screen (I-1503); one set while the tab was closed still shows
                if (_timer != null && _boardNoteShown != null && ReferenceEquals(_timer.BoardComparisonNote, _boardNoteShown)) _timer.ForgetBoardComparisonNote();
                _boardNoteShown = null;
            }   // a stale line from last time is not shown again
            if (showing && !_wasShowing && _own != null) _own.Invalidate();   // read the attempt files again
            if (showing && !_wasShowing && _runMode != null) _runMode.RunsTabOpened();
            if (showing && _goAttempt != null) GoToSentRun();   // after the tab opened its own way
            if (!showing) _openedId = "";
            _wasShowing = showing;
            if (_own != null) _own.Poll();   // once a frame, outside OnGUI: a read's answer never lands between the Layout and Repaint passes
            if (showing && _upload != null) _upload.RefreshText();
        }

    }
}
