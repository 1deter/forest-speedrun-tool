using ForestOverlay.Core;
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
    public sealed class RunsTabModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public override string Id { get { return "runstab"; } }
        public override string DisplayName { get { return "Runs"; } }
        public override bool HasTab { get { return Ctx != null && !Ctx.RunsTabInPractice; } }
        public override string TabTitle { get { return "Runs"; } }
        public override int TabOrder { get { return 30; } }

        private RunModeModule _runMode;
        private RunUploadModule _upload;
        private RunTimerModule _timer;
        private bool _wasShowing;
        private Vector2 _scroll;
        private float _pageH;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _runMode = Host.Find<RunModeModule>();
            _upload = Host.Find<RunUploadModule>();
            _timer = Host.Find<RunTimerModule>();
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
            if (showing && !_wasShowing && _runMode != null) _runMode.RunsTabOpened();
            _wasShowing = showing;
            if (showing && _upload != null) _upload.RefreshText();
        }

        /// Run mode's section from the top of the page; returns the y below it.
        public float DrawModeSection(float w)
        {
            return _runMode != null ? _runMode.DrawSection(0f, w) + 4f : 0f;
        }

        /// The upload section (closed behind its header until opened) from `y`;
        /// returns the y below it.
        public float DrawUploadSection(float y, float w)
        {
            bool open = _upload != null && UiKit.Section(0f, ref y, w, "runs.upload", TextUpload, null, TipUpload, false);
            if (open)
            {
                y = _upload.DrawSection(y, w);
                if (_timer != null) y = _timer.DrawRunnerName(y, w);
            }
            if (!open && _timer != null) _timer.ResetRunnerEdit();   // re-read the Steam name and the setting on the next open

            // Problem reports: its own fold (author, 2026-12-11), two clicks to
            // change. An open offer of the held reports is shown outside it.
            if (!_problemsLooked) { _problems = Host.Find<ProblemReportModule>(); _problemsLooked = true; }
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

        public override void DrawTab(Rect area)
        {
            float w = area.width, h = area.height;
            bool scrolls = _pageH > h;
            float cw = scrolls ? w - 20f : w;
            _scroll = WinPx.BeginScrollView(new Rect(0, 0, w, h), _scroll, new Rect(0, 0, cw, Mathf.Max(_pageH, h)));
            float y = DrawModeSection(cw);
            y = DrawUploadSection(y, cw);
            _pageH = y + 4f;
            WinPx.EndScrollView();
        }
    }
}
