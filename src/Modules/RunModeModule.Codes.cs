using System;
using System.Diagnostics;
using System.IO;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Run mode's anti-splice codes and receipts (docs/run-mode.md, phase 2).
    //
    // Each attempt gets an id (made here, so its link exists offline) and a
    // hash chain (Data/AttemptChain): a step a second - real time, the
    // timer, the player's position - and the six-character code after it,
    // drawn big on screen (also with F5's overlay hidden: a recording needs
    // it). The site's nonce is folded in when it arrives; about once a
    // minute the head goes to the site as a checkpoint; at the end
    // (finished, reset, run mode ended, the game closed) the whole log,
    // with the run report after it, goes to the outbox
    // (Modules/RunUploadModule.Attempts) and to run-reports/ beside the
    // report. While it runs the log is rewritten every 30 s (open/ and
    // run-reports/), so a crash still leaves it.
    // ------------------------------------------------------------------
    public sealed partial class RunModeModule
    {
        private const long StepMs = 1000;
        private const long CheckpointMs = 60000;
        private const long SaveMs = 30000;

        private RunUploadModule _upload;
        private Segment _runSpot;              // the run spot of this run mode; null = a new game or none

        private AttemptChain _chain;
        private string _attemptId = "";
        private readonly Stopwatch _clock = new Stopwatch();
        private long _nextStepMs, _nextCheckpointMs, _nextSaveMs;
        private int _lastStepN;
        private byte[] _lastStepHead;   // as text only when it is sent, not every second
        private int _flagsFolded;
        // The run timer when each flag was folded in (the results' AT m:ss, T-0740).
        private readonly System.Collections.Generic.List<long> _flagTimerMs = new System.Collections.Generic.List<long>();
        private long _finalTimerMs = -1;
        private long _endAtMs = -1;            // the attempt's clock when EndAttempt began (-1: read it now)
        private bool _online;
        private bool _offline;                 // the start code will not come

        /// The run timer (Core/IRunTimer) from the context: the timer in ms
        /// (-1 when none) and the load ms it ever counted (a `load` line's
        /// timer ms is its growth over the load). The Runs module sets
        /// Ctx.Timer after this module starts, so the split / finish
        /// callbacks are taken on the first Tick (TimerReady). This module
        /// is the only consumer of them; a second owner is logged.
        private IRunTimer _hooked;

        private void TimerReady()
        {
            IRunTimer t = Ctx.Timer;
            if (t == null || ReferenceEquals(t, _hooked)) return;
            if (t.SplitReached != null || t.Finished != null)
                Ctx.Log.LogWarning("Run mode: the run timer already has a split / finish listener; replacing it.");
            t.SplitReached = TimerSplit;
            t.Finished = TimerFinished;
            t.Aborted = TimerAborted;
            t.BeforeFinish = TimerFinishing;
            _hooked = t;
        }

        private long TimerMs() { return Ctx.Timer != null ? Ctx.Timer.TimerMs() : -1; }
        private long TimedLoadMs() { return Ctx.Timer != null ? Ctx.Timer.TimedLoadMs() : 0; }

        // The game's loads in real time: a `load` line each (Data/LoadTimes).
        private readonly LoadSpan _loadSpan = new LoadSpan();
        private long _loadTimedBefore;
        private int _loadsLogged;

        // --- the code on screen ---
        private ConfigEntry<float> _codeX, _codeY, _codeSize;
        private readonly GUIContent _codeText = new GUIContent(AttemptChain.NoCode);
        private readonly GUIContent _codeSub = new GUIContent("");
        // The newest reason the run is not valid, a few words (T-0740; "" while valid).
        private readonly GUIContent _codeWhy = new GUIContent("");
        private string _codeWhyFull = "", _codeWhyFor;   // the words, and what _codeWhy was cut from
        private float _codeWhyW = -1f;
        private readonly GUIContent _measure = new GUIContent("");
        private Func<string, float> _whyWidth;
        private int _subAttempt = -1, _subFlags = -1, _subState = -1;
        private MainWindowModule _main;
        private GUIStyle _codeStyle, _subStyle, _subBadStyle, _boxStyle;
        // An invalid run's sub-line (NOT VALID) in red, so it stands out (T-0600).
        private static readonly Color NotValidRed = new Color(1f, 0.3f, 0.25f, 1f);
        private int _styleSize;
        private bool _dragging;
        private Vector2 _dragOffset;
        private float _dragX, _dragY;

        // The box's last place on the screen (pixels) and the frame it was drawn in: the notices keep
        // off it (T-2544: ATTEMPT N STARTED lay over the code, which moderators read from the video).
        private Rect _codeScreen;
        private int _codeFrame = -10;

        private Rect CodeKeepClear() { return Time.frameCount - _codeFrame <= 2 ? _codeScreen : new Rect(); }

        private void InitCodes(ModuleContext ctx)
        {
            if (ctx.Notice != null) ctx.Notice.KeepClear = CodeKeepClear;
            _codeX = ctx.Config.Bind("RunMode", "CodeX", -1f, "The run code's position from the left, in pixels (-1 = centred).");
            _codeY = ctx.Config.Bind("RunMode", "CodeY", 6f, "The run code's position from the top, in pixels.");
            _codeSize = ctx.Config.Bind("RunMode", "CodeSize", 40f,
                "The run code's text size in pixels. Big enough to read on a 720p video.");
        }

        public string AttemptId { get { return _attemptId; } }

        // The attempt's performance summary (T-0953): collected only with the runner's yes to sending
        // attempts and performance data; it goes after the report in `[perf]`, outside the hash chain.
        private PerfSampler _perfSampler;
        private string _perfText = "";

        private string FinishPerf()
        {
            string text = "";
            if (_perfSampler.Active)
            {
                try
                {
                    if (_upload != null && _upload.PerfWithAttempts)
                    {
                        PerfSummary s = Ctx.Perf.Build(_perfSampler, Ctx.Config);
                        text = s.Write();
                        Ctx.Log.LogInfo("Upload: performance summary of " + _attemptId + ": " + s.Hitches.Count + " hitch(es) " +
                                        "(over " + s.HitchRatio.ToString("0.0#") + "x the median, " + s.HitchMinMs.ToString("0.0#") + " ms or more above it), " + s.Loads.Count + " load(s), GC x" + s.GcCount + ".");
                    }
                }
                catch (Exception ex) { Ctx.Log.LogWarning("Upload: performance summary not made: " + ex.Message); }
                _perfSampler.End();
            }
            return text;
        }

        // --- the chain ----------------------------------------------------------

        private void BeginChain(string label)
        {
            _chain = new AttemptChain();
            _attemptId = AttemptChain.NewAttemptId();
            _online = false;
            _offline = _upload == null || !_upload.AttemptsOn;
            _flagsFolded = 0;
            _flagTimerMs.Clear();
            _finalTimerMs = -1;
            _endAtMs = -1;
            _loadSpan.Reset();
            _loadsLogged = 0;
            _perfText = "";
            if (_upload != null && _upload.PerfStarting(true)) Ctx.Perf.Start(_perfSampler, PerfSampler.MaxSplitRows);
            _loadTimedBefore = TimedLoadMs();
            _clock.Reset();
            _clock.Start();
            _nextStepMs = 0;
            _nextCheckpointMs = CheckpointMs;
            _nextSaveMs = SaveMs;

            string runnerId = _upload != null && _upload.RunnerIdNow != null ? _upload.RunnerIdNow() : "";
            string runnerName = _upload != null && _upload.RunnerNameNow != null ? _upload.RunnerNameNow() : "";
            // The site's category id when known (its page shows the version's rules).
            string category = Ctx.Run.Category != null ? Ctx.Run.Category.Id : _runSpot != null ? _runSpot.RunCategory : label;
            string spot = _runSpot != null ? _runSpot.Id : NewGameChainSpot() ?? "";
            _chain.Header(_attemptId, runnerId, runnerName, OverlayPlugin.PluginVersion, category, spot,
                          _startHash, AttemptChain.RandomHex(16), DateTime.UtcNow);   // the state loaded (T-0414 F4)
            if (_report != null) { _report.AttemptId = _attemptId; _reportDirty = true; }
            StepNow(0);

            string id = _attemptId;
            if (_upload != null)
                _upload.AttemptStart(id, category, spot, delegate(string nonce) { OnNonce(id, nonce); });
            Ctx.Log.LogInfo("Run mode: attempt " + Ctx.Run.Attempt + " is " + id + " (" +
                            (_offline ? (_upload != null && _upload.AttemptsWanted ? "no start code - it waits in the queue" : "not sent - sending attempts is off") : "asking the site for its start code") + ").");
        }

        private void OnNonce(string id, string nonce)
        {
            if (_chain == null || id != _attemptId || _chain.Ended) return;
            if (nonce == null) { _offline = true; return; }
            _chain.Nonce(_clock.ElapsedMilliseconds, nonce);
            _online = true;
            Ctx.Log.LogInfo("Run mode: " + id + " got the site's start code after " + _clock.ElapsedMilliseconds + " ms.");
        }

        private void TickChain()
        {
            if (Ctx.Run.Active) RebuildSub();
            if (_chain == null || _chain.Ended) return;
            long ms = _clock.ElapsedMilliseconds;

            FoldFlags(ms);
            TickLoads(ms);

            if (ms >= _nextStepMs) StepNow(ms);

            if (_online && ms >= _nextCheckpointMs && _upload != null)
            {
                _nextCheckpointMs = ms + CheckpointMs;
                // On disk first: a game that crashes right after must not leave a log
                // without the step the site now holds (it would judge it red).
                _nextSaveMs = ms + SaveMs;
                SaveOpen();
                _upload.AttemptCheckpoint(_attemptId, _lastStepN, _lastStepHead != null ? AttemptChain.Hex(_lastStepHead) : "");
            }
            if (ms >= _nextSaveMs)
            {
                _nextSaveMs = ms + SaveMs;
                SaveOpen();
            }
        }

        // A load's start and end by the game's own state (Game/GameLoading).
        // The timer's load count only grows during a load, so its value on
        // the last frame before one is the value at its start, whichever
        // module ticks first.
        private void TickLoads(long ms)
        {
            LoadSpanInfo span;
            if (_loadSpan.Update(GameLoading.Now, ms, out span)) WriteLoad(span);
            if (!_loadSpan.InLoad) _loadTimedBefore = TimedLoadMs();
        }

        private void WriteLoad(LoadSpanInfo span)
        {
            long timed = Math.Max(0L, TimedLoadMs() - _loadTimedBefore);
            long end = Math.Max(span.EndMs, _chain.LastMs);   // the chain's times never go back
            _chain.Load(end, span.LengthMs, timed);
            _loadsLogged++;
            Ctx.Log.LogInfo("Run mode: load " + _loadsLogged + " of " + _attemptId + ": " + span.LengthMs + " ms real time, " +
                            timed + " ms of it on the timer (load-removed time).");
        }

        private void StepNow(long ms)
        {
            bool hasPos = Ctx.Player.Found && !PlayerRef.AtTitleScreen && !_otherGame;
            Vector3 p = hasPos ? Ctx.Player.Transform.position : Vector3.zero;
            long timer = TimerMs();
            _codeText.text = _chain.Step(ms, timer, hasPos, p.x, p.y, p.z, GameClockMs());
            _lastStepN = _chain.Steps;
            _lastStepHead = _chain.HeadBytes;
            // A second a step; after a freeze (a load), from now on.
            _nextStepMs += StepMs;
            if (_nextStepMs <= ms) _nextStepMs = ms + StepMs;
        }

        // The game's clock since the attempt began, less what the plugin sped
        // up itself (loads, the cutscene fast-forward): never ahead of real
        // time in a normal game; the site flags a log where it is (T-0530).
        private long GameClockMs()
        {
            double ms = (Time.time - _gameBase) * 1000.0 - _gameExcuse.Ms;
            return ms < 0 ? 0 : (long)ms;
        }

        private void TimerSplit(int row, float seconds)
        {
            if (_chain == null || _chain.Ended || !_attemptOpen) return;
            _chain.Split(_clock.ElapsedMilliseconds, row, (long)Math.Round(seconds * 1000.0));
            _perfSampler.SetSplit(row + 1);
        }

        // The finishing frame, the clock still running: this frame's events go
        // in now, so the end event's mark has the final timer and reaches the
        // .run before it is saved (T-0644).
        private void TimerFinishing()
        {
            if (!AuditOpen) return;
            try { TakeGameEvents(_clock.ElapsedMilliseconds); }
            catch (Exception e) { AuditError("the finishing frame's events", e); }
        }

        /// The timed run finished during the attempt: the attempt ends with
        /// it. Returns what the results panel shows of it (null = no attempt
        /// was open).
        private RunModeOutcome TimerFinished(Segment segment, float seconds)
        {
            if (!_attemptOpen || _chain == null) return null;
            _finalTimerMs = (long)Math.Round(seconds * 1000.0);
            _endedOutcome = null;
            EndAttempt("finished" + (segment != null ? " '" + segment.Name + "'" : "") + " in " + seconds.ToString("0.00") + " s", "finished");
            return _endedOutcome;
        }

        /// The runner aborted an official run (key [): the attempt ends, as a finish ends it.
        private void TimerAborted(string why)
        {
            if (!_attemptOpen || _chain == null) return;
            _finalTimerMs = -1;
            EndAttempt("aborted by the runner - " + why, "aborted");
        }

        private RunModeOutcome _endedOutcome;

        // New flags into the chain, each with the run timer then.
        private void FoldFlags(long ms)
        {
            for (; _flagsFolded < Ctx.Run.Flags.Count; _flagsFolded++)
            {
                _chain.Flag(ms, Ctx.Run.Flags[_flagsFolded]);
                _flagTimerMs.Add(TimerMs());
            }
        }

        /// The report this computer kept of an attempt (its difficulty, for the speedrun.com box); null when it has none.
        /// `endedMs`: when the attempt was set, unix ms. Reads files: on a click only.
        public RunReport ReportOf(string attemptId, long endedMs)
        {
            try { return RunReportFiles.Find(Path.Combine(Ctx.ConfigDirectory, "run-reports"), attemptId, endedMs); }
            catch (Exception ex) { Ctx.Log.LogWarning("Run mode: an attempt's report not read: " + ex.Message); return null; }
        }

        // The attempt as it ended: its last code, online or not, the report.
        private RunModeOutcome Outcome()
        {
            RunModeOutcome o = new RunModeOutcome();
            o.Attempt = Ctx.Run.Attempt;
            o.Label = Ctx.Run.Label ?? "";
            o.AttemptId = _attemptId;
            o.Code = _chain.Code ?? "";
            o.Online = _online;
            o.SendOn = _upload != null && _upload.AttemptsWanted;
            o.AntiSplice = Ctx.Run.Category == null || Ctx.Run.Category.AntiSplice;
            o.Report = _report != null ? _report.Summary() : "";
            RunCategory cat = Ctx.Run.Category;
            o.Source = cat != null ? cat.Source ?? "" : "";
            o.CategoryId = cat != null ? cat.Id ?? "" : "";
            o.Difficulty = RunReportFiles.DifficultyWord(cat != null ? cat.Difficulty : "", _report);
            // Every reason and when it came (T-0740): the results panel's NOT VALID list.
            // The report's own findings that are no flag first (the game's code: from the start).
            System.Collections.Generic.List<string> report = NotValidWords.FromReport(NotOkFindings());
            for (int i = 0; i < report.Count; i++) { o.Reasons.Add(report[i]); o.ReasonsWhen.Add(NotValidWords.When(true, 0)); }
            System.Collections.Generic.List<string> words = NotValidWords.Reasons(Ctx.Run.Flags);
            for (int i = 0; i < words.Count; i++)
            {
                o.Reasons.Add(words[i]);
                o.ReasonsWhen.Add(NotValidWords.When(i < Ctx.Run.SessionFlags, i < _flagTimerMs.Count ? _flagTimerMs[i] : -1));
            }
            return o;
        }

        private void EndChain(string reason)
        {
            if (_chain == null || _chain.Ended) return;
            // The moment the attempt ended (EndAttempt took it before the
            // report was written): the end line sits right after the event
            // that ended the run, whatever a slow disk does (the site wants
            // them within 0.1 s, T-0536). The chain's times never go back.
            long ms = _endAtMs >= 0 ? Math.Max(_endAtMs, _chain.LastMs) : _clock.ElapsedMilliseconds;
            _endAtMs = -1;
            FoldFlags(ms);
            LoadSpanInfo cut;
            if (_loadSpan.Finish(ms, out cut)) WriteLoad(cut);   // ended during a load: up to now
            ms = Math.Max(ms, _chain.LastMs);
            StepNow(ms);   // the last position, and a code for the end
            long timer = _finalTimerMs >= 0 ? _finalTimerMs : (TimerMs());
            _chain.End(ms, reason, timer);
            _clock.Stop();

            try
            {
                _perfText = FinishPerf();
                string text = FullLog();   // what goes to the site: the chain, the report, then [perf] when there is one
                WriteLocalEnd();
                if (_upload != null)
                {
                    _upload.ClearOpenAttempt(_attemptId);
                    if (_upload.AttemptsWanted) _upload.QueueAttemptLog(_attemptId, text);
                }
            }
            finally { CloseLogStreams(); }
            Ctx.Log.LogInfo("Run mode: " + _attemptId + " ended (" + reason + ") after " + _chain.Steps + " step(s), " +
                            (_online ? "online" : "offline") + "; last code " + _chain.Code + ".");
            _endedOutcome = Outcome();
            _codeText.text = AttemptChain.NoCode;
        }

        private string FullLog()
        {
            return AttemptChain.WithReport(_chain.Text, _report != null ? _report.Format() : "", _perfText);
        }

        // The open log grows by appended lines (the report is its own file,
        // WriteReport); a log cut off without an end line still reads.
        private void SaveOpen()
        {
            WriteLocalSoFar();
            if (_upload != null && _upload.AttemptsWanted)
                _upload.AppendOpenAttempt(_attemptId, _chain, _report != null ? _report.Format() : "");
        }

        private AppendLog _localLog;

        private bool LocalLog()
        {
            if (_reportPath == null) return false;
            string path = Path.ChangeExtension(_reportPath, ".log");
            if (_localLog != null && _localLog.FilePath == path) return true;
            if (_localLog != null) _localLog.Dispose();
            _localLog = new AppendLog(path);
            return true;
        }

        private void WriteLocalSoFar()
        {
            if (!LocalLog()) return;
            try { _localLog.Sync(_chain); }
            catch (Exception ex) { Ctx.Log.LogWarning("Run mode: attempt log not written: " + ex.Message); }
        }

        // The end: the last lines, then the report after its marker (the
        // same file text as ever), and the stream is closed.
        private void WriteLocalEnd()
        {
            if (!LocalLog()) return;
            try { _localLog.Finish(_chain, _report != null ? _report.Format() : "", _perfText); }
            catch (Exception ex) { Ctx.Log.LogWarning("Run mode: attempt log not written: " + ex.Message); }
            _localLog.Dispose();
            _localLog = null;
        }

        // Both open streams (this module's .log, the upload module's open file).
        private void CloseLogStreams()
        {
            if (_localLog != null) { _localLog.Dispose(); _localLog = null; }
            if (_upload != null) _upload.CloseOpenLog();
        }

        public override void Shutdown()
        {
            MoveWatch.Uninstall();
            AuditWatch.Uninstall();
            try
            {
                if (!_attemptOpen) return;
                try { EndAttempt("the game closed", "game closed"); }
                catch (Exception ex) { Ctx.Log.LogWarning("Run mode: attempt not closed on shutdown: " + ex.Message); }
            }
            finally { CloseLogStreams(); }   // also for a module disabled after a throw: the host still calls this
        }

        // --- the code on screen ------------------------------------------------------

        private int _subKey = -1;

        /// "F7 STARTS A NEW RUN" / "F7 RESTARTS THE RUN" with the key bound; unbound: no line.
        private static string NextRunLine(HotkeyMap.Binding key, bool newGame)
        {
            string name = key != null ? HotkeyMap.Name(key.Held, key.Key) : "";
            return NotValidWords.NextRun(name, newGame);
        }

        // Without allocating unless it changed (called every frame in run mode).
        private void RebuildSub()
        {
            int bits = (_attemptOpen ? 1 : 0) | (_online ? 2 : 0) | (_offline ? 4 : 0) | (_newGameMode ? 16 : 0);
            // the key that starts the next attempt: the run file's F7 (a new game or the run spot,
            // StartNewGameKey) while official runs are allowed, else the practice file's restart
            HotkeyMap.Binding next = _attemptOpen ? null : Host.Hotkeys.Find(NotValidWords.NextRunKey(OfficialRunsAllowed));
            int nextKey = next == null ? 0 : KeyChord.ClashCode((int)next.Held, (int)next.Key);
            if (bits == _subState && Ctx.Run.Attempt == _subAttempt && Ctx.Run.Flags.Count == _subFlags && nextKey == _subKey) return;
            _subState = bits;
            _subKey = nextKey;
            _subAttempt = Ctx.Run.Attempt;
            _subFlags = Ctx.Run.Flags.Count;
            _codeWhyFull = "";
            // between attempts: what the next one takes, in the runner's words and bound key (audit r3 I-0263)
            if (!_attemptOpen) { _codeSub.text = NextRunLine(next, _newGameMode); return; }
            // A valid run shows the code alone - no run number (author, 2026-12-16,
            // T-0712 round 4, T-0779; online or not is the results' and the
            // receipt's); a flagged one NOT VALID and, under it, the newest
            // reason for the rest of the run (author, 2026-12-13).
            int flags = Ctx.Run.Flags.Count;
            _codeSub.text = NotValidWords.Sub(flags > 0);
            if (flags > 0) _codeWhyFull = NotValidWords.Box(Ctx.Run.Flags[flags - 1], NotValidWords.BoxChars);
        }

        private void EnsureCodeStyles()
        {
            int size = Mathf.Clamp(Mathf.RoundToInt(_codeSize.Value), 16, 120);
            if (_codeStyle != null && _styleSize == size) return;
            _styleSize = size;
            if (_codeStyle == null)
            {
                // Built once (UiKit.Style keeps every style it makes); a size change only resizes.
                _codeStyle = UiKit.Style(GUI.skin.label);
                _codeStyle.fontStyle = FontStyle.Bold;
                _codeStyle.alignment = TextAnchor.MiddleCenter;
                _codeStyle.normal.textColor = Color.white;
                _subStyle = UiKit.Style(GUI.skin.label);
                _subStyle.alignment = TextAnchor.MiddleCenter;
                _subStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
                _subBadStyle = UiKit.Style(_subStyle);
                _subBadStyle.normal.textColor = NotValidRed;
            }
            _codeStyle.fontSize = size;
            _subStyle.fontSize = Mathf.Max(11, size / 3);
            _subBadStyle.fontSize = _subStyle.fontSize;
            if (_boxStyle == null)
            {
                _boxStyle = UiKit.Style(UiKit.WidgetCard);   // the redesign's card
            }
        }

        // Drawn in the scaled screen (T-0318), like the other HUD pieces.
        private UiScale HudUi { get { return Host.Hud.Settings.Scale(); } }

        public override void DrawScreenAlways()
        {
            // Over a loading screen and on the title screen too, in a run (HudGate, T-0779).
            if (!Ctx.Run.Active || !Host.Shows(HudPiece.RunCode)) return;
            // A category without codes still says NOT VALID (T-0740): the two lines alone.
            if (Ctx.Run.Category != null && !Ctx.Run.Category.AntiSplice && _codeWhyFull.Length == 0) return;
            // the fullscreen menu is a window, drawn over this: it draws the box again over its black (I-1505)
            if (_main == null) _main = Host.Find<MainWindowModule>();
            if (_main != null && _main.OverMenu == null) { if (_overMenu == null) _overMenu = CodeOverMenu; _main.OverMenu = _overMenu; }
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try { DrawCodeBox(true); }
            finally { GUI.matrix = outer; }
        }

        private Action _overMenu;
        private float _hudCodeW;   // the box's width as the HUD drew it (DrawCodeBox)

        // The same box, inside the menu's window (whose space is the screen's): painted only, the
        // Edit HUD drag stays with the draw above (the menu is not up while Edit HUD is).
        private void CodeOverMenu()
        {
            if (!Ctx.Run.Active || !Host.Shows(HudPiece.RunCode)) return;
            if (Ctx.Run.Category != null && !Ctx.Run.Category.AntiSplice && _codeWhyFull.Length == 0) return;
            // In pixels, as the menu draws (WinPx at the HUD's scale), never through a scaled GUI.matrix:
            // inside a window the clip is applied before the matrix, so under a scale below 1 a box low or
            // far right on the screen was cut away whole (gotcha 112; T-2544, gone below about 850 of 1080).
            float k = WinPx.K;
            Color tint = GUI.color;
            WinPx.K = HudUi.F;
            GUI.color = Color.white;   // a dimmed menu (a modal box) never dims the code
            try { DrawCodeBox(false); }
            finally { WinPx.K = k; GUI.color = tint; }
        }

        private void DrawCodeBox(bool drag)
        {
            if (!Ctx.Run.Active) return;
            // A category without the anti-splice codes: none on screen
            // (author, 2026-10-02: optional per category). The chain still runs;
            // a run not valid still draws its two NOT VALID lines there (T-0740).
            bool code = Ctx.Run.Category == null || Ctx.Run.Category.AntiSplice;
            bool why = _attemptOpen && _codeWhyFull.Length > 0;
            if (!code && !why) return;
            EnsureCodeStyles();
            float size = _styleSize;
            float codeH = code ? size * 1.25f : 4f;
            float lineH = _subStyle.fontSize * 1.6f;
            // A valid run has no second line (no run number, T-0779): the code alone.
            bool sub = _codeSub.text.Length > 0;
            // ~0.85 em a character (four fitted 3.4 em; six since T-0479). The
            // reason never widens the box (NotValidWords.BoxChars fits the code's width).
            float w = size * 0.85f * AttemptChain.CodeLength + 24f;
            if (sub) w = Mathf.Max(w, CrispText.CalcSize(_subStyle, _codeSub).x + 16f);
            // the menu's copy takes the HUD's width: its pixel font measures a hair apart, and the reason's
            // cut (below) would be measured anew twice a frame
            if (drag) _hudCodeW = w;
            else if (_hudCodeW > 0f) w = _hudCodeW;
            float h = codeH + lineH * ((sub ? 1f : 0f) + (why ? 1f : 0f)) + 8f;
            // The reason is cut to the box's width (a small CodeSize), measured only when it changes.
            if (why && (!ReferenceEquals(_codeWhyFor, _codeWhyFull) || _codeWhyW != w))
            {
                _codeWhyFor = _codeWhyFull;
                _codeWhyW = w;
                if (_whyWidth == null) _whyWidth = WhyWidth;
                _codeWhy.text = TextCut.Ellipsis(_codeWhyFull, w - 12f, _whyWidth);
            }
            float px = _dragging ? _dragX : HudUi.PosX(_codeX.Value);
            float py = _dragging ? _dragY : HudUi.PosY(_codeY.Value);
            float x = px < 0f && !_dragging ? (HudUi.VW - w) * 0.5f : Mathf.Clamp(px, 0f, Mathf.Max(0f, HudUi.VW - w));
            float y = Mathf.Clamp(py, 0f, Mathf.Max(0f, HudUi.VH - h));
            Rect box = new Rect(x, y, w, h);
            if (drag)   // the HUD's draw (the menu's copy draws in pixels: its matrix says nothing of the box)
            {
                HandleCodeDrag(box, w);
                Vector3 tl = GUI.matrix.MultiplyPoint3x4(new Vector3(box.x, box.y, 0f)), br = GUI.matrix.MultiplyPoint3x4(new Vector3(box.xMax, box.yMax, 0f));
                _codeScreen = new Rect(tl.x, tl.y, br.x - tl.x, br.y - tl.y);
                _codeFrame = Time.frameCount;
            }

            WinPx.Box(box, GUIContent.none, _boxStyle);
            if (_dragging || HudEditing) WinPx.Box(box, GUIContent.none, UiKit.Outline);
            if (code) CrispText.Label(new Rect(x, y + 2f, w, size * 1.25f), _codeText, _codeStyle);
            if (sub)
                CrispText.Label(new Rect(x, y + codeH + 2f, w, lineH), _codeSub,
                                  _attemptOpen && Ctx.Run.Flags.Count > 0 ? _subBadStyle : _subStyle);
            if (why) CrispText.Label(new Rect(x + 4f, y + codeH + (sub ? lineH : 2f), w - 8f, lineH), _codeWhy, _subBadStyle);
        }

        private float WhyWidth(string s)
        {
            _measure.text = s;
            return CrispText.CalcSize(_subBadStyle, _measure).x;
        }

        // Moved like every HUD piece: only in Edit HUD (author, 2026-10-11,
        // T-0317: the F2 window alone moves nothing but itself).
        private bool HudEditing
        {
            get { return Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing; }
        }

        private void HandleCodeDrag(Rect box, float w)
        {
            Event e = Event.current;
            if (e == null) return;
            if (_main == null) _main = Host.Find<MainWindowModule>();
            MainWindowModule main = _main;
            if (main == null || !HudEditing)
            {
                if (_dragging) EndCodeDrag(w);
                return;
            }
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !box.Contains(e.mousePosition) || Host.Hud.Settings.Virtual(main.ScreenRect).Contains(e.mousePosition)) return;
                    _dragging = true;
                    _dragOffset = e.mousePosition - new Vector2(box.x, box.y);
                    _dragX = box.x;
                    _dragY = box.y;
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_dragging) return;
                    _dragX = Mathf.Max(0f, e.mousePosition.x - _dragOffset.x);
                    _dragY = Mathf.Max(0f, e.mousePosition.y - _dragOffset.y);
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (!_dragging) return;
                    EndCodeDrag(w);
                    e.Use();
                    break;
            }
        }

        private void EndCodeDrag(float w)
        {
            _dragging = false;
            _codeX.Value = HudUi.ToRefX(Mathf.Clamp(_dragX, 0f, Mathf.Max(0f, HudUi.VW - w)));   // saved in reference pixels (T-0318)
            _codeY.Value = HudUi.ToRefY(Mathf.Max(0f, _dragY));
            Ctx.Log.LogInfo("Run code moved to (" + Mathf.RoundToInt(_codeX.Value) + ", " + Mathf.RoundToInt(_codeY.Value) + ").");
        }
    }
}
