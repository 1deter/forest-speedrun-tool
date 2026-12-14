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
    // PracticeRunModule's and draws these two sections through this module
    // at the same place (it sets Ctx.RunsTabInPractice, and this module
    // then has no tab). WITHOUT it this is the Runs tab: the sections alone.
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
        private MainWindowModule _window;
        private bool _wasShowing;
        private Vector2 _scroll;
        private float _pageH;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _runMode = Host.Find<RunModeModule>();
            _upload = Host.Find<RunUploadModule>();
            _timer = Host.Find<RunTimerModule>();
            _window = Host.Find<MainWindowModule>();
            // The board data (T-0545 slice 2): the site's board per category + difficulty + view.
            Boards = new CategoryBoardClient(ctx,
                delegate { return _upload != null ? _upload.SiteUrl : null; },
                delegate { return _timer != null ? _timer.SiteRunnerIdNow() : ""; },
                delegate { return _upload != null && _upload.SendOn; });
        }

        // ------------------------------------------------------------------
        // The foundations of the new Runs tab (T-0545 slice 2, part A); the
        // layout itself draws from these.
        // ------------------------------------------------------------------

        /// The website's boards, cached: Get(category id, RunsBoard.BoardDifficulty, view).
        public CategoryBoardClient Boards { get; private set; }

        /// True when the window is wide enough for the board and the picked
        /// run side by side; false: the picked run goes under the board.
        public bool SideBySide { get { return _window == null || _window.RunsSideBySide; } }

        private OwnRunsReader _own;
        private SplitStats _ownStatsFor;
        private OwnRunData _ownFromStats;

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
            }
            return _own.Get(categoryId);
        }

        public bool OwnLoading { get { return _own != null && _own.Loading; } }

        /// The category's attempt files could not be read (its numbers are empty for that reason).
        public bool OwnFailed(string categoryId) { return _own != null && _own.Failed(categoryId); }

        // The timer's own stats when it holds that category's segment: no disk read.
        private OwnRunData OwnFromTimer(string categoryId)
        {
            if (_timer.Stats == null || _timer.LoadedSegmentId != OwnRunData.SegmentId(categoryId)) return null;
            if (!ReferenceEquals(_ownStatsFor, _timer.Stats))
            {
                _ownStatsFor = _timer.Stats;
                _ownFromStats = OwnRunData.From(_timer.Stats);
            }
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

        /// The Upload switch (finished runs and run attempts together).
        public bool UploadsOn { get { return _upload != null && _upload.SendOn; } }
        public void SetUploads(bool on) { if (_upload != null) _upload.SetUploads(on); }

        /// The Problem reports switch.
        public bool ProblemsOn
        {
            get { ProblemModule(); return _problems != null && _problems.SendOn; }
        }

        public void SetProblems(bool on) { ProblemModule(); if (_problems != null) _problems.SetSend(on); }

        private void ProblemModule()
        {
            if (!_problemsLooked) { _problems = Host.Find<ProblemReportModule>(); _problemsLooked = true; }
        }

        public override void Tick()
        {
            if (Ctx.RunsTabInPractice) return;   // the practice Runs tab calls TabShown itself
            TabShown(TabShowing);
        }

        /// Every frame, with whether the Runs tab is in view: the text of
        /// the two sections is built only then, and at once when the tab opens.
        public void TabShown(bool showing)
        {
            if (showing && !_wasShowing) { _pickMsg = ""; _cmpMsgUntil = 0f; ForgetYou(); ForgetHeldHeights(); TabOpenedNav(); }   // a stale line from last time is not shown again
            if (showing && !_wasShowing && _own != null) _own.Invalidate();   // read the attempt files again
            if (showing && !_wasShowing && _runMode != null) _runMode.RunsTabOpened();
            _wasShowing = showing;
            if (_own != null) _own.Poll();   // once a frame, outside OnGUI: a read's answer never lands between the Layout and Repaint passes
            if (showing && _upload != null) _upload.RefreshText();
        }

        /// Run mode's section from the top of the page; returns the y below it.
        public float DrawModeSection(float w)
        {
            return _runMode != null ? _runMode.DrawSection(0f, w) + 4f : 0f;
        }

        /// Run mode's open category list, drawn last over the page (T-0512, T-0583).
        public void DrawModeMenus(float top, float bottom)
        {
            if (_runMode != null) _runMode.DrawCategoryMenu(top, bottom);
        }

        /// The upload section (closed behind its header until opened) from `y`;
        /// returns the y below it.
        public float DrawUploadSection(float y, float w)
        {
            bool open = _upload != null && UiKit.Section(0f, ref y, w, "runs.upload", TextUpload, _upload != null ? _upload.HoldSummary : null, TipUpload, false);
            if (open)
            {
                y = _upload.DrawSection(y, w);
            }

            // Problem reports: its own fold (author, 2026-12-11), two clicks to
            // change. An open offer of the held reports is shown outside it.
            ProblemModule();
            if (_problems != null)
            {
                y = _problems.DrawOffer(y, w);
                _problems.RefreshText();
                _problemSummary.text = _problems.SendOn ? "on" : "off";
                if (UiKit.Section(0f, ref y, w, "runs.problems", TextProblems, _problemSummary, TipProblems, false))
                    y = _problems.DrawSection(y, w);
            }
            return y;
        }

        private ProblemReportModule _problems;
        private bool _problemsLooked;
        private static readonly GUIContent TextProblems = new GUIContent("Problem reports");
        private static readonly GUIContent TipProblems = new GUIContent("When the tool hits a problem it can send a report (logs and settings, no save files) so it can be fixed.");
        private readonly GUIContent _problemSummary = new GUIContent("");

        private static readonly GUIContent TextUpload = new GUIContent("Upload to the website");
        private static readonly GUIContent TipUpload = new GUIContent("Finished runs go to forest.deter.cloud automatically, under your runner name; the queue and refused files are here.");
    }
}
