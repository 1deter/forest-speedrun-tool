using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Finished runs to forest.deter.cloud (docs/website.md; the author,
    // 2026-09-27: "once the site is live i don't see a reason not to
    // submit the runs automatically").
    //
    // Every finished attempt of a timed segment is written as a small .foseg
    // (the segment + that attempt) to config/ForestOverlay/uploads/pending/
    // first, so a closed game or a site that is down loses nothing; a
    // coroutine sends the pending files oldest first. The first upload
    // registers this install (runner id -> a token kept in the config).
    // A file the site refuses (another route version, ...) moves to
    // uploads/refused/ with the reason beside it; network trouble retries
    // with a growing delay. Answers are sorted by Data/SiteProtocol.
    //
    // No tab of its own: Settings > General draws its switch (T-0748).
    // Writes no game state - not practice-only.
    // ------------------------------------------------------------------
    public sealed partial class RunUploadModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public override string Id { get { return "upload"; } }
        public override string DisplayName { get { return "Run uploads"; } }

        private const float RequestTimeout = 30f;
        // The bundle upload: 30 s plus the bytes at a slow ~1 Mbps line (125 KB/s), so a 16 MB bundle is not cut off.
        private static float BundleTimeout(int bytes) { return RequestTimeout + bytes / 125000f; }
        private const int MaxBundleBytes = RunPack.MaxText;   // of text: it goes packed, about a tenth of that (T-1230)
        private const int MaxPlainBytes = 16 * 1024 * 1024;    // unpacked, to a site from before T-1230 (it takes 20 MB)
        private const int SavedBundleChars = 12 * 1024 * 1024; // saved runs sent together: a bundle this full takes no more (I-0378)

        private ConfigEntry<bool> _enabled;
        private ConfigEntry<bool> _asked;
        private ConfigEntry<string> _url;
        private ConfigEntry<string> _token;
        private ConfigEntry<bool> _moved;
        private ConfigEntry<bool> _postPbs;
        private bool _moveBusy;
        private float _nextMoveCheck;   // TickMove's own look (every 30 s)
        private float _moveRetryAt;     // after a failed move: no request before this
        private int _moveFailures;

        private string _pendingDir, _refusedDir;
        private bool _busy;
        private float _nextTry;
        private int _failures;
        private bool _tokenBad;
        private bool _plainSite;        // it refused a packed run and took the text (T-1230)
        private int _uploaded;
        private string _state = "";
        private string _runnerId = "", _runnerName = "";
        private int _seq;

        /// The Runs module's current segment and its saved .run texts (for
        /// "Upload saved runs"); set by it.
        /// The website's address (Practice runs reads other runners' PBs there).
        public string SiteUrl { get { return _url != null ? _url.Value : null; } }
        /// This install's runner token ("" before its first upload); problem reports send it so the site can name the runner.
        public string SiteToken { get { return _token != null ? _token.Value : ""; } }

        public Func<Segment> CurrentSegment;
        public Func<List<string>> SavedRunTexts;
        /// Who this install uploads as (the Runs module's runner id / name).
        public Func<string> RunnerIdNow;
        public Func<string> RunnerNameNow;
        /// The runner's id before the move to a random one (T-0478), or null.
        public Func<string> PreviousRunnerIdNow;

        /// The website holds this install's runs under the old Steam-id hash
        /// (a token from before T-0478, not moved yet): the next send moves
        /// them first (EnsureMoved).
        public bool HoldsLegacyId { get { return _moved != null && !_moved.Value && !string.IsNullOrEmpty(_token.Value); } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            // Off until the runner says yes once (T-0457, author 2026-11-17:
            // "nothing is sent until the runner says yes once"). New keys,
            // so a saved on from the old defaults does not carry over.
            _enabled = ctx.Config.Bind("Site", "SendRuns", false,
                "Upload each finished timed run to the website (forest.deter.cloud): its path, split times and the runner name.");
            _asked = ctx.Config.Bind("Site", "AskedToSend", false,
                "The one-time question in the F2 window (send runs and attempts to the website?) has been answered.");
            DeclareSettings(ctx.Settings);
            ConfigEntry<bool> oldRuns = ctx.Config.Bind("Site", "UploadRuns", false, "Replaced by Site.SendRuns.");
            ctx.Config.Remove(oldRuns.Definition);
            ctx.Config.Save();
            _url = ctx.Config.Bind("Site", "Url", SiteProtocol.DefaultUrl, "The website's address.");
            _token = ctx.Config.Bind("Site", "Token", "",
                "Given by the website on the first upload; it proves who sent the runs. Keep it private.");
            _linked = ctx.Config.Bind("Site", "LinkedName", "",
                "The linked speedrun.com account's name as the website last said (T-0750); runs carry it in place of the typed name. Empty = not linked.");
            // T-0478: the runner id became random; an install registered
            // under the old Steam-id hash asks the site once to move its
            // runs to the new id. No token yet = nothing to move.
            _moved = ctx.Config.Bind("Site", "RunnerIdMoved", false,
                "The website has moved this install's runs from the old Steam-based runner id to its random one (done once, by itself).");
            BringBackRunner();   // before a missing token reads as a new install (T-1059)
            if (!_moved.Value && string.IsNullOrEmpty(_token.Value)) _moved.Value = true;
            // T-0479: the website's Discord posts of a new PB are the runner's
            // choice (off by default); each run upload says it (SiteProtocol.RunsUrl).
            _postPbs = ctx.Config.Bind("Site", "PostPbsToDiscord", false,
                "When an uploaded run is a new personal best, the website may post it to its Discord channel. Off = never.");

            // T-0953: the performance summary rides with the send answer above (one switch, on
            // by default, told once); it is never sent when runs and attempts are not.
            _perfOn = ctx.Config.Bind("Site", "SendPerformance", true,
                "With sent runs and attempts, add a performance summary: frame times by area, slow frames with where and why, " +
                "load lengths, garbage collections, the PC model and graphics settings. No effect while sending is off.");
            _perfTold = ctx.Config.Bind("Site", "ToldPerformance", false,
                "The runner has been told sent runs carry a performance summary: by the first-start box's Performance data row, or, for a runner who answered the send question before it existed, by a one-time notice at the title screen.");
            _perfRatio = ctx.Config.Bind("Site", "PerfHitchRatio", PerfSummary.DefaultHitchRatio,
                "The performance summary lists a frame as a hitch when it is longer than this many times the median frame of the last " +
                "two seconds (and at least PerfHitchMinMs above it), with its place and cause. The histograms carry every frame time anyway.");
            _perfMin = ctx.Config.Bind("Site", "PerfHitchMinMs", PerfSummary.DefaultHitchMinMs,
                "A hitch is also at least this many ms longer than the median frame (so a 1 ms frame beside a 0.4 ms one is not one).");
            ctx.Perf.HitchRatio = _perfRatio.Value > 1f ? _perfRatio.Value : PerfSummary.DefaultHitchRatio;
            ctx.Perf.HitchMinMs = _perfMin.Value >= 0f ? _perfMin.Value : PerfSummary.DefaultHitchMinMs;

            InitHold(ctx.Config);

            string root = Path.Combine(ctx.ConfigDirectory, "uploads");
            _pendingDir = Path.Combine(root, "pending");
            _refusedDir = Path.Combine(root, "refused");
            _state = _enabled.Value ? "on" : "off";
            DropOldDeleteQueue(root);
            _nextTry = Time.unscaledTime + 8f;   // not in the startup rush
            InitAttempts(ctx.Config, root);
            // One switch for runs and attempts (T-0748, Settings > General): two that disagree
            // (the practice file's old Upload fold set runs alone) become one, off unless both were on.
            if (SendSwitch.NeedsMerge(_enabled.Value, _attemptsOn.Value))
            {
                bool merged = SendSwitch.Merged(_enabled.Value, _attemptsOn.Value);
                Ctx.Log.LogInfo("Upload: runs " + (_enabled.Value ? "on" : "off") + " and attempts " + (_attemptsOn.Value ? "on" : "off") +
                                " are one switch now: " + (merged ? "on" : "off") + ".");
                _enabled.Value = merged;
                _attemptsOn.Value = merged;
                _state = merged ? "on" : "off";
                // Shown once the title screen is up (TickMergeNotice): from here it ran out
                // during the game's first load, unseen (tester run 39).
                _mergeNotice = MergeNoticePending;
            }
        }

        // --- the merge notice: on the title screen, not during the first load ---
        private const float MergeNoticeDelay = 2f;
        private const int MergeNoticePending = 1, MergeNoticeWaiting = 2, MergeNoticeDone = 0;
        private int _mergeNotice;
        private float _mergeNoticeAt;

        private void TickMergeNotice()
        {
            if (_mergeNotice == MergeNoticeDone) return;
            if (_mergeNotice == MergeNoticePending)
            {
                if (!PlayerRef.AtTitleScreen) return;
                _mergeNotice = MergeNoticeWaiting;
                _mergeNoticeAt = Time.unscaledTime + MergeNoticeDelay;   // past the scene's own first frames
                return;
            }
            if (Time.unscaledTime < _mergeNoticeAt) return;
            _mergeNotice = MergeNoticeDone;
            // the switch is GENERAL's Runs row: the key opens Settings there, the row lit (T-0784)
            if (Ctx.Notice != null)
                Ctx.Notice.ShowAt(NoticeKind.Happened, "SENDING RUNS IS OFF", "runs and attempts are one switch now", SettingsModule.TabId, "Settings",
                                  SettingRows.PageOf(SettingRows.Runs), SettingRows.Runs, 10f);
            Ctx.Log.LogInfo("Upload: the one-switch notice is on screen.");
        }

        // --- queueing ---------------------------------------------------------
        /// v0.24.248-267 queued a failed website delete in uploads/deletes.txt
        /// when a spot was deleted in Practice. Practice's Delete is local
        /// only now (T-0265; author 2026-10-10): those are never sent - the
        /// file goes, once.
        private void DropOldDeleteQueue(string root)
        {
            string path = Path.Combine(root, "deletes.txt");
            try
            {
                if (!File.Exists(path)) return;
                File.Delete(path);
                Ctx.Log.LogInfo("Delete: removed the old retry queue uploads/deletes.txt - Practice's Delete no longer deletes from the website.");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Delete: could not remove the old uploads/deletes.txt: " + ex.Message); }
        }


        /// A finished attempt of `segment` (its .run text).
        /// or the run packed in parts (then `runText` is null).
        public void Enqueue(Segment segment, string runText, RunParts parts, string runnerId, string runnerName)
        {
            if (!_enabled.Value || segment == null || !segment.IsTimed || string.IsNullOrEmpty(segment.Id)) return;
            if (parts != null) { Write(segment, parts, runnerId, runnerName); return; }
            List<string> one = new List<string>(1);
            one.Add(runText);
            Write(segment, one, runnerId, runnerName);
        }

        /// Every saved run of `seg` (`texts`: the runner's own, named), queued
        /// as files; the answer says what happened. The site keeps one copy
        /// of each, so pressing twice uploads nothing twice. Practice's Share
        /// row uses it for the selected spot.
        public string EnqueueSavedFor(Segment seg, List<string> texts)
        {
            if (seg == null || !seg.IsTimed) return "pick a timed spot first";
            if (texts == null || texts.Count == 0) return "no saved runs";

            // In bundles of a few, by number and by size, so one big file never hits the size cap.
            int files = 0;
            for (int i = 0; i < texts.Count; )
            {
                int n = SiteProtocol.BundleCount(texts, i, 20, SavedBundleChars);
                Write(seg, texts.GetRange(i, n), null, null);
                files++;
                i += n;
            }
            _nextTry = 0f;
            Ctx.Log.LogInfo("Upload: " + texts.Count + " saved run(s) of '" + seg.Id + "' queued in " + files + " file(s).");
            return SiteProtocol.SavedRunsQueued(texts.Count, seg.Name, SendOn);
        }

        public bool SendOn { get { return _enabled != null && _enabled.Value; } }

        // --- the performance summary's consent (T-0953) -------------------------
        private ConfigEntry<bool> _perfOn, _perfTold;
        private ConfigEntry<float> _perfRatio, _perfMin;

        /// Settings > General's "Performance data" switch (its own, but only ever in effect with a send answer yes).
        public bool PerfSwitch
        {
            get { return _perfOn != null && _perfOn.Value; }
            set
            {
                if (_perfOn == null || _perfOn.Value == value) return;
                _perfOn.Value = value;
                Ctx.Log.LogInfo("Upload: performance data with sent runs " + (value ? "on" : "off") + ".");
            }
        }

        /// A summary is worth keeping now: the switch is on and runs or attempts are sent.
        public bool PerfCollect { get { return PerfSwitch && (SendOn || (_attemptsOn != null && _attemptsOn.Value)); } }

        /// A saved run's summary may go out with it.
        public bool PerfWithRuns { get { return PerfSwitch && SendOn; } }

        /// An attempt log may carry its [perf] section.
        public bool PerfWithAttempts { get { return PerfSwitch && AttemptsOn; } }

        /// A summary is about to be collected (a run or an attempt starts). True when it is collected.
        /// The runner is NOT told here (the clock is about to run): TickPerfNotice does it between runs.
        public bool PerfStarting(bool forAttempts)
        {
            return forAttempts ? PerfWithAttempts : PerfCollect;
        }

        private const float PerfNoticeHold = 10f;
        private float _perfNoticeAt;
        private bool _perfWaiting;   // a summary is queued and the runner is not told yet
        private int _perfQueuedUntold;   // summaries queued since, while the runner was not told

        /// A summary was queued: the notice is due as soon as no clock runs.
        private void PerfQueued() { _perfWaiting = true; if (_perfTold != null && !_perfTold.Value) _perfQueuedUntold++; }

        /// True while a send must wait for the notice (it has a summary, the runner is not told):
        /// shows it now when no clock is running, otherwise the send tries again at the next pump.
        /// The hold is bounded: a log is never held past the end of the NEXT attempt or run (back to
        /// back attempts leave no quiet moment). Then `strip` is true: it goes without its summary,
        /// nothing is sent that the runner was not told about, and the notice still shows later.
        private bool HoldForPerfNotice(bool hasSummary, out bool strip)
        {
            strip = false;
            if (_perfTold == null || !hasSummary) return false;
            // Shown moments ago: the send waits while it is on screen, so the switch can still be used.
            if (_perfTold.Value) return _perfNoticeAt > 0f && Time.unscaledTime < _perfNoticeAt + PerfNoticeHold;
            _perfWaiting = true;
            TickPerfNotice();
            if (_perfTold.Value) return true;   // shown just now: its grace starts
            if (_perfQueuedUntold >= 2) { strip = true; return false; }
            return true;
        }

        /// Once a frame: the one-time notice (config Site.ToldPerformance), only for a runner who
        /// answered the send question before the first-start box carried the performance row (a
        /// new answer sets the flag, Answer); the registry cannot re-ask one row of a box that was
        /// answered, so these runners are told at the first moment collection is on, the runner is not told and no run clock is running (PerfSummary.NoticeDue).
        private void TickPerfNotice()
        {
            if (_perfTold == null || _perfTold.Value) return;
            if (!PerfSummary.NoticeDue(PerfCollect, false, Ctx.Perf.AnyActive, PlayerRef.AtTitleScreen, _perfWaiting)) return;
            _perfTold.Value = true;
            _perfNoticeAt = Time.unscaledTime;
            Ctx.Log.LogInfo("Upload: sent runs now carry a performance summary (told once; Settings > General turns it off).");
            if (Ctx.Notice != null)
                Ctx.Notice.ShowAt(NoticeKind.Happened, PerfSummary.NoticeWhat, PerfSummary.NoticeWhy, SettingsModule.TabId, "Settings",
                                  SettingRows.PageOf(SettingRows.Perf), SettingRows.Perf, 10f);
        }

        /// The website may post this runner's new PBs to Discord (T-0479; Settings > Network).
        public bool PostPbs
        {
            get { return _postPbs != null && _postPbs.Value; }
            set
            {
                if (_postPbs == null || _postPbs.Value == value) return;
                _postPbs.Value = value;
                Ctx.Log.LogInfo("Upload: Discord posts of new personal bests " + (value ? "on" : "off") + ".");
            }
        }
        public bool TokenRefused { get { return _tokenBad; } }

        // --- sign in on the website (T-0652) ---------------------------------

        /// The website knows this install (it has a token): Settings > Network
        /// can sign the runner's browser in.
        /// The website knows this install (a token): it is made on the first upload.
        public bool HasAccount { get { return _token != null && !string.IsNullOrEmpty(_token.Value); } }
        public bool CanSignIn { get { return HasAccount && !_tokenBad; } }
        /// What the last sign-in did, for the Settings line; "" = nothing yet.
        public string SignInStatus { get { return _signInStatus; } }
        private string _signInStatus = "";
        private bool _signInBusy;

        /// Asks the site for a one-time code with the token and opens the
        /// browser on it: the browser is then signed in as this runner (30
        /// days), so their private attempts open there.
        public void SignInOnSite()
        {
            if (_signInBusy || !CanSignIn) return;
            _signInBusy = true;
            _signInStatus = "";   // the browser opening is the answer; only a failure is said (T-1068)
            Ctx.Runner.StartCoroutine(SignIn());
        }

        private IEnumerator SignIn()
        {
            string baseUrl = SiteProtocol.TrimUrl(_url.Value);
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", baseUrl + "/api/runner/signin", null, null, _token.Value, RequestTimeout,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _signInBusy = false;
            string url = code == 200 ? SiteProtocol.SignInUrl(baseUrl, SiteProtocol.Field(body, "code")) : null;
            if (url == null)
            {
                if (code == 401) _tokenBad = true;
                _signInStatus = code == 401 ? "Not opened: the website does not know this install." : "Not opened: the website did not answer.";
                Ctx.Log.LogWarning("Upload: website sign-in not made: " + (error ?? "HTTP " + code + " " + (SiteProtocol.Field(body, "error") ?? "")).Trim() + ".");
                yield break;
            }
            try
            {
                Application.OpenURL(url);
                _signInStatus = "";
                Ctx.Log.LogInfo("Upload: website sign-in opened in the browser.");   // never the code
            }
            catch (Exception ex)
            {
                _signInStatus = "Not opened: the browser did not start.";
                Ctx.Log.LogWarning("Upload: website sign-in not opened - " + ex.Message);
            }
        }
        // --- the speedrun.com link (T-0750, Settings > General; the site's GET /api/runner/src) ---

        /// The linked speedrun.com account's name; "" when not linked or not known yet.
        /// Kept in the config, so a restart and an offline website keep it (T-0750 revise).
        public string LinkedName { get { return _linked != null && _linked.Value != null ? _linked.Value : ""; } }
        private ConfigEntry<string> _linked;
        private bool _linkBusy, _linkWanted;
        private float _linkNext;
        private const float LinkRecheck = 60f;

        /// The website linked this install to a speedrun.com account (the game's key, T-1010): runs carry its name from now.
        public void SetLinkedName(string name)
        {
            if (_linked == null || string.IsNullOrEmpty(name) || name == LinkedName) return;
            _linked.Value = name;
            Ctx.Log.LogInfo("Upload: speedrun.com account linked from the game's key - runs carry its name, " + name + ".");
        }

        /// Settings > General is on screen: the link is asked in the next Tick, at most once a minute
        /// (the runner links in the browser, so the answer can change while the page is open).
        public void WantLink() { _linkWanted = true; }

        private void TickLink()
        {
            if (!_linkWanted) return;
            _linkWanted = false;
            if (_linkBusy || !CanSignIn || Time.unscaledTime < _linkNext) return;
            _linkBusy = true;
            _linkNext = Time.unscaledTime + LinkRecheck;
            Ctx.Runner.StartCoroutine(AskLink());
        }

        private IEnumerator AskLink()
        {
            string baseUrl = SiteProtocol.TrimUrl(_url.Value);
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", baseUrl + "/api/runner/src", null, null, _token.Value, RequestTimeout,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _linkBusy = false;
            string name = code == 200 ? SiteProtocol.LinkedName(body) : null;
            if (name == null)
            {
                if (code == 401) _tokenBad = true;
                Ctx.Log.LogWarning("Upload: speedrun.com link not read: " + (error ?? "HTTP " + code + " " + (SiteProtocol.Field(body, "error") ?? "")).Trim() + ".");
                yield break;
            }
            if (_linked == null || name == LinkedName) yield break;
            _linked.Value = name;
            if (name.Length > 0) Ctx.Log.LogInfo("Upload: speedrun.com account linked - runs carry its name, " + name + ".");
            else Ctx.Log.LogInfo("Upload: no speedrun.com account linked - runs carry the typed name.");
        }

        // --- Delete my runs (T-0748, Settings > General; the site's DELETE /api/runner/data, T-0478) ---

        /// What the last delete did, for its line under the row; "" = nothing yet.
        public string DeleteStatus { get { return _deleteStatus; } }
        private string _deleteStatus = "";
        private bool _deleteBusy;

        /// Drops the last delete's line; one still under way keeps its "Deleting...".
        public void ForgetDeleteStatus()
        {
            if (!_deleteBusy) _deleteStatus = "";
        }

        /// The website knows this install, so it has runs to delete.
        public bool CanDelete { get { return CanSignIn && !_deleteBusy; } }

        /// Removes every run and attempt of this runner from the website.
        public void DeleteMyData()
        {
            if (!CanDelete) return;
            _deleteBusy = true;
            _deleteStatus = "Deleting...";
            Ctx.Log.LogInfo("Upload: deleting this runner's runs and attempts from the website.");
            Ctx.Runner.StartCoroutine(DeleteData());
        }

        private IEnumerator DeleteData()
        {
            string baseUrl = SiteProtocol.TrimUrl(_url.Value);
            while (_busy) yield return null;   // a send on its way could bring a run back; the others wait (Tick)
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("DELETE", baseUrl + "/api/runner/data", null, null, _token.Value, RequestTimeout,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _deleteBusy = false;
            if (code != 200)
            {
                if (code == 401) _tokenBad = true;
                _deleteStatus = code == 401 ? "Not deleted: the website does not know this install." : "Not deleted: the website did not answer.";
                Ctx.Log.LogWarning("Upload: delete of this runner's runs not made: " + (error ?? "HTTP " + code + " " + (SiteProtocol.Field(body, "error") ?? "")).Trim() + ".");
                yield break;
            }
            // What waits for a pause has a deleted run in it: it would bring that back.
            _owed.Clear();
            foreach (string waits in _long) TryDelete(waits);
            _long.Clear();
            long runs = Math.Max(0L, SiteProtocol.Number(body, "runs")), attempts = Math.Max(0L, SiteProtocol.Number(body, "attempts"));
            _deleteStatus = "Deleted: " + runs + (runs == 1 ? " run, " : " runs, ") + attempts + (attempts == 1 ? " attempt." : " attempts.");
            Ctx.Log.LogInfo("Upload: the website deleted " + runs + " runs and " + attempts + " attempts of this runner.");
        }

        /// Runs and edited spots the website took this session: moves with each, so what shows its list reads it again.
        public int SentCount { get { return _uploaded + _spotsSent; } }
        private int _spotsSent;

        /// Queues the runner's edited spot itself, with no run (T-1321): the website changes the spot it
        /// has and never makes one from it. An older edit of it still waiting is replaced. False = not written.
        public bool EnqueueSpot(Segment segment)
        {
            try
            {
                SegmentBundle b = new SegmentBundle();
                b.Segment = segment;
                b.Exported = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
                b.PluginVersion = OverlayPlugin.PluginVersion;
                Directory.CreateDirectory(_pendingDir);
                string tail = SpotMark + Safe(segment.Id) + SegmentBundle.Extension;
                string[] older = Directory.GetFiles(_pendingDir, "*" + tail);
                SafeFile.WriteAllText(Path.Combine(_pendingDir, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "_" + (_seq++).ToString("000") + tail),
                                  b.Write(), new UTF8Encoding(false));
                foreach (string old in older) TryDelete(old);   // once the new one is whole
                DropOwed(Safe(segment.Id));   // an older edit's too: its route is not the spot's any more
                _nextTry = 0f;
                Ctx.Log.LogInfo("Upload: the changes to '" + segment.Id + "' queued for the website.");
                return true;
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Upload: could not queue the changes to '" + segment.Id + "': " + ex.Message);
                return false;
            }
        }
        private const string SpotMark = "_spot_";
        private static bool IsSpotOnly(string bundleText) { return bundleText.IndexOf("\n[attempt]", StringComparison.Ordinal) < 0; }

        /// Queued upload files of one spot.
        public int PendingFor(string segmentId)
        {
            int n = 0;
            try
            {
                string tail = "_" + Safe(segmentId) + SegmentBundle.Extension;
                foreach (string path in Pending())
                    if (PlainName(path).EndsWith(tail, StringComparison.Ordinal)) n++;
            }
            catch (Exception) { }
            return n;
        }

        /// Opens the spot's page on the website (the site's front page for none).
        public void OpenSpot(string segmentId)
        {
            Application.OpenURL(!string.IsNullOrEmpty(segmentId) ? SiteProtocol.SpotUrl(_url.Value, segmentId) : SiteProtocol.TrimUrl(_url.Value));
        }

        private void Write(Segment segment, List<string> runTexts, string runnerId, string runnerName)
        {
            if (!string.IsNullOrEmpty(runnerId)) { _runnerId = runnerId; _runnerName = runnerName ?? ""; }
            try
            {
                SegmentBundle b = NewBundle(segment);
                bool perf = PerfWithRuns, anyPerf = false;
                for (int i = 0; i < runTexts.Count; i++)
                {
                    // Nothing perf goes out unless the runner's switch and send answer both say so.
                    string t = perf ? runTexts[i] : PerfSummary.Strip(runTexts[i]);
                    if (perf && PerfSummary.Has(t)) anyPerf = true;
                    b.Attempts.Add(t);
                }
                SafeFile.WriteAllText(NewPending(segment.Id), b.Write(), new UTF8Encoding(false));   // a full disk queues no half run
                _nextTry = 0f;
                if (anyPerf) PerfQueued();
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Upload: could not queue a run of '" + segment.Id + "': " + ex.Message);
            }
        }

        private SegmentBundle NewBundle(Segment segment)
        {
            SegmentBundle b = new SegmentBundle();
            b.Segment = segment;
            b.Hold = HoldBackOn;   // stamped when the run finishes: a run queued offline keeps it (T-0292)
            b.Exported = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            b.PluginVersion = OverlayPlugin.PluginVersion;
            return b;
        }

        private string NewPending(string segmentId)
        {
            Directory.CreateDirectory(_pendingDir);
            return Path.Combine(_pendingDir, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "_" + (_seq++).ToString("000") + "_" +
                                             Safe(segmentId) + SegmentBundle.Extension);
        }

        /// A run packed while it was played: queued packed (T-1234).
        private void Write(Segment segment, RunParts run, string runnerId, string runnerName)
        {
            if (!string.IsNullOrEmpty(runnerId)) { _runnerId = runnerId; _runnerName = runnerName ?? ""; }
            try
            {
                RunParts up = run.In(NewBundle(segment));
                if (!PerfWithRuns) up.Tail = PerfSummary.Strip(up.Tail);
                RunParts.WriteFile(NewPending(segment.Id) + AttemptStore.PackedSuffix, up.Pieces());
                _nextTry = 0f;
                if (PerfSummary.Has(up.Tail)) PerfQueued();
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Upload: could not queue a run of '" + segment.Id + "': " + ex.Message);
            }
        }

        // --- sending ------------------------------------------------------------

        private const float EmptyQueueRecheck = 60f;

        public override void Tick()
        {
            TickMergeNotice();
            TickPerfNotice();
            TickAttempts();
            TickHold();
            TickMove();
            TickLink();
            TickKept();
            if (_busy || _deleting || _deleteBusy || !_enabled.Value || _tokenBad) return;
            if ((_owed.Count > 0 || _longWaits) && NobodyPlays)
            {
                if (_owed.Count > 0)
                {
                    StateOwed one = _owed[0];
                    _owed.RemoveAt(0);
                    _busy = true;
                    Go(SendState(one), "start state of " + one.Spot);
                    return;
                }
                _longWaits = false;
                _nextTry = 0f;
            }
            if (Time.unscaledTime < _nextTry) return;
            _nextTry = Time.unscaledTime + 5f;
            string next = Oldest();
            // An empty queue is listed again in a minute, not every 5 s (a
            // folder listing is garbage): every file written here sets
            // _nextTry back to 0, so a new run still goes at once.
            if (next == null) { _nextTry = Time.unscaledTime + EmptyQueueRecheck; return; }
            _busy = true;
            Go(Pump(next), Path.GetFileName(next));
        }

        // --- a spot's start state, sent when nobody plays (T-2651) ------------------------
        // A start state is some hundred KB of text: adding it to a bundle, and that bundle's own send, cost a frame
        // of 35 to 39 ms each on the main thread, some 25 s after a finish, with the runner playing on. No
        // worker thread: decisions.md *Saved runs are packed* (T-0612). So they wait for a pause, a window of
        // ours, a load or the title screen, and never fall into an official attempt. Owed ones are not kept
        // over a restart of the game: the site asks again at the spot's next run.

        private sealed class StateOwed { public string Spot, Text, Id, Again; public RunParts Parts; }   // Again: the bundle with the state, once made
        private readonly List<StateOwed> _owed = new List<StateOwed>();
        private readonly List<string> _long = new List<string>();   // queued files with a start state in them
        private bool _longWaits;   // only such ones are queued: Tick looks for a pause, not in the folder

        private bool NobodyPlays
        {
            get
            {
                if (Ctx.Run.Active && Ctx.Run.AttemptOpen) return false;
                return Host.AnyPanelOpen() || PlayerRef.AtTitleScreen || PackPace.Free;
            }
        }

        // A bundle with a start state goes no further now: somebody plays, or a delete waits for this send.
        private bool Stops { get { return !NobodyPlays || _deleting || _deleteBusy; } }

        // One bundle per spot is enough, the newest (its route is the spot's now): the site wants the state, it has the runs.
        private void OweState(string path, string text, RunParts parts)
        {
            // after NewPending's time and number (and EnqueueSpot's mark)
            string spot = Path.GetFileNameWithoutExtension(PlainName(path));
            if (spot.Length > 20) spot = spot.Substring(19);
            spot = spot.Substring(spot.StartsWith(SpotMark, StringComparison.Ordinal) ? SpotMark.Length : 1);
            DropOwed(spot);
            _owed.Add(new StateOwed { Spot = spot, Text = text, Parts = parts });
        }

        private void DropOwed(string spot)
        {
            for (int i = _owed.Count - 1; i >= 0; i--) if (_owed[i].Spot == spot) _owed.RemoveAt(i);
        }

        // A queued bundle with a start state in it, told by its size or its first lines: one of before a restart of the game too.
        private static bool HasState(string text, RunParts parts)
        {
            if (parts != null) return parts.PackedHead != null && RunPack.TextLength(parts.PackedHead) > LongHead;
            return text.IndexOf("\n[startstate]", 0, Math.Min(text.Length, LongHead), StringComparison.Ordinal) >= 0;
        }

        private const int LongHead = 64 * 1024;   // a spot's lines and a run's header are a few KB

        private IEnumerator SendState(StateOwed one)
        {
            RunParts parts = one.Parts;
            if (one.Again == null)
            {
                string head = parts != null ? parts.Head : null;
                At("the start state added");
                one.Again = WithStartState(parts != null ? parts.Head : one.Text, out one.Id);
                if (one.Again == null) { _busy = false; yield break; }
                if (parts != null)
                {
                    // The state goes in front of the attempt, so the recording still follows its header.
                    parts.Head = one.Again;
                    RunPack work = RunPack.Packing(Encoding.UTF8.GetBytes(one.Again));
                    IEnumerator steps = InSteps(work);
                    while (steps.MoveNext())
                    {
                        if (_deleting || _deleteBusy)
                        {
                            // Owed as before; the delete takes it along if it is its spot's.
                            parts.Head = head;
                            one.Again = null;
                            _owed.Insert(0, one);
                            _busy = false;
                            yield break;
                        }
                        yield return null;
                    }
                    parts.PackedHead = work.Result;
                }
                if (Stops) { _owed.Insert(0, one); _busy = false; yield break; }   // the pause is over: written in the next one
            }
            At("the start state queued");
            string queued = QueueStartState(one.Id, one.Again, parts);
            if (queued != null) _long.Add(queued);
            _busy = false;
        }

        private string _at = "";   // the part of a send at work, for the Dev build's line

        [System.Diagnostics.Conditional("DEV")]
        private void At(string part) { _at = part; }

        private void Go(IEnumerator send, string name)
        {
#if DEV
            send = Longest(send, name);
#endif
            Ctx.Runner.StartCoroutine(send);
        }

#if DEV
        // A send's longest stretch in one frame, said once it ends; the frame's number stands beside FrameTimer's
        // Spikes. A request counts only up to its own first wait.
        private IEnumerator Longest(IEnumerator send, string name)
        {
            double most = 0.0;
            int frame = 0;
            string part = "";
            for (;;)
            {
                long from = System.Diagnostics.Stopwatch.GetTimestamp();
                bool more = send.MoveNext();
                double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                if (ms > most) { most = ms; frame = Time.frameCount; part = _at; }
                if (!more) break;
                yield return send.Current;
            }
            Ctx.Log.LogInfo("Upload: " + name + ": the longest step " + most.ToString("0.0") + " ms (frame " + frame + ", " + part + ")" + (NobodyPlays ? ", nobody played at its end." : "."));
        }
#endif

        private string Oldest()
        {
            List<string> files = Pending();
            if (files.Count == 0) { _long.Clear(); return null; }
            files.Sort(StringComparer.Ordinal);
            for (int i = 0; i < files.Count; i++)
                if (!_long.Contains(files[i]) || NobodyPlays) return files[i];
            _longWaits = true;
            return null;
        }

        // A queued upload is a bundle's text, or, of a run packed while it was played, `<name>.foseg.fpk`.
        private static bool IsPacked(string path) { return path.EndsWith(AttemptStore.PackedSuffix, StringComparison.OrdinalIgnoreCase); }

        private static string PlainName(string path)
        {
            string name = Path.GetFileName(path);
            return IsPacked(name) ? name.Substring(0, name.Length - AttemptStore.PackedSuffix.Length) : name;
        }

        private List<string> Pending()
        {
            List<string> files = new List<string>();
            if (!Directory.Exists(_pendingDir)) return files;
            files.AddRange(Directory.GetFiles(_pendingDir, "*" + SegmentBundle.Extension));
            files.AddRange(Directory.GetFiles(_pendingDir, "*" + SegmentBundle.Extension + AttemptStore.PackedSuffix));
            return files;
        }

        public int PendingCount { get { return Pending().Count; } }

        private IEnumerator Pump(string path)
        {
            // One of the two: a bundle's text, or a run in parts, of which only the small ones are looked at.
            string text = null;
            RunParts parts = null;
            At("read");
            try
            {
                if (!IsPacked(path)) text = File.ReadAllText(path);
                else if ((parts = RunParts.Open(File.ReadAllBytes(path))) == null) throw new FormatException("a damaged packed run");
            }
            catch (FormatException ex) { Refuse(path, ex.Message); _busy = false; yield break; }
            catch (Exception ex) { Ctx.Log.LogWarning("Upload: cannot read " + Path.GetFileName(path) + ": " + ex.Message); _busy = false; yield break; }
            bool isLong = HasState(text, parts);
            if (isLong && !_long.Contains(path)) _long.Add(path);
            if (isLong && Stops) { _nextTry = 0f; _busy = false; yield break; }   // it stays queued: Oldest leaves it for a pause
            if (parts != null)
            {
                RunPack head = RunPack.Unpacking(parts.PackedHead, RunPack.MaxText);
                IEnumerator steps = InSteps(head);
                while (steps.MoveNext() && !(isLong && Stops)) yield return null;
                if (isLong && Stops) { _nextTry = 0f; _busy = false; yield break; }   // the pause ended meanwhile: again in the next one
                if (head.Error != null) { Refuse(path, head.Error); _busy = false; yield break; }
                At("the header");
                parts.HeadIs(head.Result);
            }
            At("before the send");
            // Queued with its summary, then the runner turned the switch off: it does not go.
            if (!PerfWithRuns) StripPerf(ref text, parts);
            // Not told yet: the notice first (the runner can switch off before it goes), the send at the next pump.
            bool stripPerf;
            if (HoldForPerfNotice(PerfSummary.Has(parts != null ? parts.Tail : text), out stripPerf)) { _busy = false; yield break; }
            if (stripPerf) StripPerf(ref text, parts);

            string baseUrl = SiteProtocol.TrimUrl(_url.Value);

            if (string.IsNullOrEmpty(_token.Value))
            {
                bool ok = false;
                yield return Ctx.Runner.StartCoroutine(Register(baseUrl, parts != null ? parts.Head : text, delegate(bool r) { ok = r; }));
                if (!ok) { _busy = false; yield break; }
            }

            if (text != null && text.Length > MaxBundleBytes)
            {
                // A long run with much fighting: it goes without what only a replay shows (its
                // enemies, bodies, bombs and sounds) rather than not at all (T-1176). The file on disk keeps them.
                string bare = ActorSet.StripActors(text);
                if (bare.Length < text.Length && bare.Length <= MaxBundleBytes)
                {
                    Ctx.Log.LogInfo("Upload: " + Path.GetFileName(path) + " is larger than " + (MaxBundleBytes >> 20) + " MB with its enemies, bodies, bombs and sounds (" +
                                    (text.Length >> 10) + " KB) - sent without them (" + (bare.Length >> 10) + " KB); the saved run keeps them.");
                    text = bare;
                }
            }
            long size = parts != null ? parts.TextLength : text.Length;
            int most = parts != null ? RunPack.MaxRun : MaxBundleBytes;
            if (size > most) { Refuse(path, "larger than " + (most >> 20) + " MB"); _busy = false; yield break; }
            // The site moves the runner to the random id first; runs queued
            // under the old Steam-id hash go under it (T-0478) - a .run text
            // is not chained, so the line can change.
            if (HoldsLegacyId)
            {
                bool moved = false;
                yield return Ctx.Runner.StartCoroutine(EnsureMoved(delegate(bool r) { moved = r; }));
                if (!moved) { _nextTry = Time.unscaledTime + 30f; _busy = false; yield break; }
            }
            if (PreviousRunnerIdNow != null && RunnerIdNow != null)
            {
                if (parts != null) parts.Head = AttemptOwners.Restamp(parts.Head, PreviousRunnerIdNow(), RunnerIdNow());
                else text = AttemptOwners.Restamp(text, PreviousRunnerIdNow(), RunnerIdNow());
            }

            long code = 0; string body = null, error = null;
            string name = Path.GetFileName(path);
            bool spotOnly = parts == null && IsSpotOnly(text);   // a run in parts has no text here
            byte[] small = null;
            if (!_plainSite)
            {
                RunPack work = parts == null ? RunPack.Packing(Encoding.UTF8.GetBytes(text))
                             : parts.PackedHead == null ? RunPack.Packing(Encoding.UTF8.GetBytes(parts.Head)) : null;
                if (work != null)
                {
                    IEnumerator steps = InSteps(work);
                    while (steps.MoveNext() && !(isLong && Stops)) yield return null;
                }
                if (isLong && Stops) { _nextTry = 0f; _busy = false; yield break; }
                if (parts != null && work != null) parts.PackedHead = work.Result;
                At("joined");
                small = parts != null ? parts.Packed() : work.Result;
            }
            At("the send");
            bool packed = small != null;
            if (packed)
            {
                yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", SiteProtocol.RunsUrl(baseUrl, _postPbs.Value), small,
                    RunPack.ContentType, _token.Value, BundleTimeout(small.Length),
                    delegate(long c, string b, string e) { code = c; body = b; error = e; }));
                // A site from before packed uploads reads it as a text that is no segment file: the text then.
                if (code == 400 && size <= MaxPlainBytes) packed = false;
                else Ctx.Log.LogInfo("Upload: " + name + " sent packed, " + (size >> 10) + " KB as " + (small.Length >> 10) + " KB.");
            }
            if (!packed)
            {
                if (text == null) text = Encoding.UTF8.GetString(RunPack.Unpack(small ?? parts.Packed(), RunPack.MaxRun));
                yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", SiteProtocol.RunsUrl(baseUrl, _postPbs.Value), Encoding.UTF8.GetBytes(text),
                    "text/plain; charset=utf-8", _token.Value, BundleTimeout(text.Length),
                    delegate(long c, string b, string e) { code = c; body = b; error = e; }));
                if (small != null && SiteProtocol.Classify(code) == UploadOutcome.Done && !_plainSite)
                {
                    _plainSite = true;
                    Ctx.Log.LogInfo("Upload: this website takes no packed runs yet - sent as text until the game restarts.");
                }
            }

            At("the answer");
            switch (SiteProtocol.Classify(code))
            {
                case UploadOutcome.Done:
                    TryDelete(path);
                    _failures = 0;
                    if (spotOnly)
                    {
                        _spotsSent++;
                        _nextTry = 0f;
                        Ctx.Log.LogInfo("Upload: " + name + " -> the website has the spot's changes" + Skipped(body) + ".");
                        if (SiteProtocol.Field(body, "startstate") == "wanted")
                        {
                            OweState(path, text, null);   // at once with the window open, where a spot is edited
                        }
                        break;
                    }
                    int added = SiteProtocol.Ids(body, "added").Count, existing = SiteProtocol.Ids(body, "existing").Count;
                    _uploaded += added;
                    _nextTry = 0f;
                    if (HoldBackOn) _holdAskDue = true;   // the held count changed (T-0292)
                    _state = "uploaded " + _uploaded + " run(s) this session (" + DateTime.Now.ToString("HH:mm") + ")";
                    Ctx.Log.LogInfo("Upload: " + name + " -> " + added + " new, " + existing + " already on the site" +
                                    Skipped(body) + ".");
                    if (SiteProtocol.Field(body, "startstate") == "wanted")
                        OweState(path, text, parts);
                    break;
                case UploadOutcome.Refused:
                    if (spotOnly)   // no run to keep: the next edit sends the spot again
                    {
                        TryDelete(path);
                        _nextTry = 0f;
                        Ctx.Log.LogWarning("Upload: " + name + " - the website did not take the spot's changes: HTTP " + code + ", " +
                                           (SiteProtocol.Field(body, "error") ?? body) + ".");
                        break;
                    }
                    Refuse(path, "HTTP " + code + ": " + (SiteProtocol.Field(body, "error") ?? body));
                    _nextTry = 0f;
                    break;
                case UploadOutcome.TokenBad:
                    _tokenBad = true;
                    _state = "the site does not know this install's token - clear Token in the config to register again";
                    Ctx.Log.LogWarning("Upload: token refused (401); uploads paused. " + PendingCount + " run file(s) wait.");
                    break;
                default:
                    _failures++;
                    float wait = SiteProtocol.RetryDelay(_failures);
                    _nextTry = Time.unscaledTime + wait;
                    _state = "site not reachable (" + (error ?? "HTTP " + code) + ") - retrying in " + Mathf.RoundToInt(wait) + " s; " +
                             PendingCount + " run file(s) wait";
                    Ctx.Log.LogWarning("Upload: " + name + " not sent: " + (error ?? "HTTP " + code) + "; retry in " + Mathf.RoundToInt(wait) + " s.");
                    break;
            }
            _busy = false;
        }

        /// Packs or unpacks a little each frame.
        private static IEnumerator InSteps(RunPack work)
        {
            for (;;)
            {
                double ms = PackPace.Take();
                if (ms > 0 && work.Go(ms)) yield break;
                yield return null;
            }
        }

        private static void StripPerf(ref string text, RunParts parts)
        {
            if (parts != null) parts.Tail = PerfSummary.Strip(parts.Tail);
            else text = PerfSummary.Strip(text);
        }

        /// The site keeps a runner spot's start state so a download restores
        /// it (T-0194); it asks for one its route has a hash for but no data.
        /// The same bundle goes again with the state - its runs come back
        /// "already on the site" - once: a bundle that carried one is never
        /// re-sent (SiteProtocol.StartStateResend).
        private string WithStartState(string bundleText, out string segmentId)
        {
            segmentId = null;
            try
            {
                string why;
                SegmentBundle b = SegmentBundle.Parse(bundleText, out why, null);
                if (b == null) return null;
                segmentId = b.Segment.Id;
                string state = Ctx.StartStates != null ? Ctx.StartStates.ReadStartStateText(b.Segment) : null;
                string again = SiteProtocol.StartStateResend(bundleText, state, out why);
                if (again == null) Ctx.Log.LogInfo("Upload: the site has no start state for '" + segmentId + "' - not sent: " + why + ".");
                return again;
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Upload: start state not queued: " + ex.Message);
                return null;
            }
        }

        /// The queued file; null when it could not be written.
        private string QueueStartState(string segmentId, string again, RunParts parts)
        {
            try
            {
                string to = NewPending(segmentId) + (parts != null ? AttemptStore.PackedSuffix : "");
                if (parts == null) SafeFile.WriteAllText(to, again, new UTF8Encoding(false));
                else File.WriteAllBytes(to, parts.Packed());
                _nextTry = 0f;
                Ctx.Log.LogInfo("Upload: the site has no start state for '" + segmentId + "' - queued it.");
                return to;
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Upload: start state not queued: " + ex.Message);
                return null;
            }
        }

        private bool _registering;

        private IEnumerator Register(string baseUrl, string bundleText, Action<bool> done)
        {
            // One at a time: a run, an attempt's start and its log each register when there is no token,
            // and the website answers a second registration of the same id with 409.
            while (_registering) yield return null;
            if (!string.IsNullOrEmpty(_token.Value)) { done(true); yield break; }
            if (_tokenBad) { done(false); yield break; }

            string id = RunnerIdNow != null ? RunnerIdNow() : _runnerId;
            string name = RunnerNameNow != null ? RunnerNameNow() : _runnerName;
            if (string.IsNullOrEmpty(id)) { id = _runnerId; name = _runnerName; }
            if (string.IsNullOrEmpty(id))
            {
                // After a restart: the runner stamped on the queued run.
                int a = bundleText.IndexOf("\n[attempt]", StringComparison.Ordinal);
                if (a < 0 || !SiteProtocol.RunnerOf(bundleText.Substring(a), out id, out name))
                {
                    _state = "waiting for a finished run to register with";
                    done(false);
                    yield break;
                }
            }

            long code = 0; string body = null, error = null;
            _registering = true;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", baseUrl + "/api/register",
                Encoding.UTF8.GetBytes(SiteProtocol.RegisterBody(id, name)), "application/json", null, RequestTimeout,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _registering = false;

            string token = code == 200 ? SiteProtocol.Field(body, "token") : null;
            if (!string.IsNullOrEmpty(token))
            {
                TakeToken(token);
                _moved.Value = true;   // registered under the random id: nothing to move (T-0478)
                Ctx.Log.LogInfo("Upload: registered on " + baseUrl + " as '" + name + "' (" + id + ").");
                done(true);
                yield break;
            }

            if (code == 409)
            {
                _tokenBad = true;
                _state = "this runner is registered on the site already (a lost token?) - the site's admin can reset it";
                Ctx.Log.LogWarning("Upload: runner " + id + " is registered already (409); uploads paused.");
            }
            else
            {
                _failures++;
                float wait = SiteProtocol.RetryDelay(_failures);
                _nextTry = Time.unscaledTime + wait;
                _state = "could not register (" + (error ?? "HTTP " + code) + ") - retrying in " + Mathf.RoundToInt(wait) + " s";
                Ctx.Log.LogWarning("Upload: register failed: " + (error ?? "HTTP " + code + " " + body) + ".");
            }
            done(false);
        }

        // --- the move off the Steam-id hash (T-0478) ----------------------------

        // New attempts carry the random id from the start (RunTimerModule),
        // so every send - a run bundle, an attempt's start, its log - makes
        // the move first (EnsureMoved); only an attempt log from before,
        // naming the old id, goes before the move (PumpAttempt). With a send
        // switched on and the outbox empty, TickMove makes it unasked, so
        // the boards show the runner under the new id - also with both
        // sends off (author, 2026-12-12, T-0651): the request carries only
        // the new random id, and it takes the Steam-linked one off the site.
        private void TickMove()
        {
            if (!HoldsLegacyId || _moveBusy || _busy || _attemptBusy || _tokenBad) return;
            if (Time.unscaledTime < _nextMoveCheck || Time.unscaledTime < _moveRetryAt) return;
            _nextMoveCheck = Time.unscaledTime + 30f;   // a folder listing: not every frame
            if (_attemptsOn.Value && OldestAttempt() != null) return;   // its logs first: they may name the old id
            Ctx.Runner.StartCoroutine(EnsureMoved(delegate(bool r) { }));
        }

        /// The move, or the one already on its way; `done(true)` once the
        /// site has the runner under the random id (or nothing to move).
        private IEnumerator EnsureMoved(Action<bool> done)
        {
            while (_moveBusy) yield return null;
            if (!HoldsLegacyId) { done(true); yield break; }
            // After a failure the sends wait for the retry time, then try
            // again themselves (each send backs off on a false).
            if (Time.unscaledTime < _moveRetryAt) { done(false); yield break; }
            _moveBusy = true;
            yield return Ctx.Runner.StartCoroutine(MoveRunnerId());
            done(!HoldsLegacyId);
        }

        private IEnumerator MoveRunnerId()
        {
            string baseUrl = SiteProtocol.TrimUrl(_url.Value);
            string to = NewRunnerId != null ? NewRunnerId() : null;
            if (string.IsNullOrEmpty(to)) { _moveBusy = false; _moveRetryAt = Time.unscaledTime + 60f; yield break; }
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", baseUrl + "/api/runner/rekey",
                Encoding.UTF8.GetBytes(SiteProtocol.RekeyBody(to)), "application/json", _token.Value, RequestTimeout,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _moveBusy = false;
            if (code == 200)
            {
                _moved.Value = true;
                _moveFailures = 0;
                Ctx.Log.LogInfo("Upload: the website moved this install's runs to its random runner id " + to + " (no longer Steam-based).");
                yield break;
            }
            if (code == 401) { _tokenBad = true; Ctx.Log.LogWarning("Upload: runner id not moved - token refused (401)."); yield break; }
            if (code == 409 && NewRunnerIdTaken != null)
            {
                NewRunnerIdTaken();   // a fresh random id; the next try sends it
                Ctx.Log.LogWarning("Upload: the random runner id " + to + " is taken on the website - made a new one.");
                yield break;
            }
            // Not reachable, or a site from before the move (404): later, with
            // the uploads' growing wait. Sends wait for it (they would carry
            // the new id, which the site does not know yet).
            _moveFailures++;
            float wait = SiteProtocol.RetryDelay(_moveFailures);
            _moveRetryAt = Time.unscaledTime + wait;
            Ctx.Log.LogWarning("Upload: runner id not moved yet: " + (error ?? "HTTP " + code + " " + (SiteProtocol.Field(body, "error") ?? "")).Trim() +
                               "; retry in " + Mathf.RoundToInt(wait) + " s.");
        }

        /// The id the website holds this runner's rows under: the old
        /// Steam-id hash until the move (T-0651; a board's "you", the own
        /// spot), else the random one. Never stamped on anything.
        public string SiteRunnerId()
        {
            string previous = HoldsLegacyId && PreviousRunnerIdNow != null ? PreviousRunnerIdNow() : null;
            if (!string.IsNullOrEmpty(previous)) return previous;
            return RunnerIdNow != null ? RunnerIdNow() : null;
        }

        /// The install's random runner id (RunTimerModule), and a new one when the site says it is taken.
        public Func<string> NewRunnerId;
        public Action NewRunnerIdTaken;

        private void Refuse(string path, string why)
        {
            string name = Path.GetFileName(path);
            try
            {
                Directory.CreateDirectory(_refusedDir);
                string to = Path.Combine(_refusedDir, name);
                if (File.Exists(to)) File.Delete(to);
                File.Move(path, to);
                File.WriteAllText(to + ".txt", why + "\n");
            }
            catch (Exception) { TryDelete(path); }
            _state = "the site refused a run: " + why;
            Ctx.Log.LogWarning("Upload: " + name + " refused - " + why + " (moved to uploads/refused).");
        }

        private static string Skipped(string body)
        {
            int k = body != null ? body.IndexOf("\"skipped\":[\"", StringComparison.Ordinal) : -1;
            return k < 0 ? "" : ", some skipped: " + body.Substring(k + 11, Math.Min(200, body.Length - k - 11));
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); } catch (Exception) { }
        }

        private static string Safe(string id)
        {
            StringBuilder sb = new StringBuilder(id.Length);
            for (int i = 0; i < id.Length; i++) sb.Append(char.IsLetterOrDigit(id[i]) || id[i] == '-' ? id[i] : '_');
            return sb.ToString();
        }

        // --- deleting the runner's own spot from the site (Practice: ON SITE, ONLINE's DELETE) ------

        private bool _deleting;
        public bool Deleting { get { return _deleting; } }

        /// Asks the site to remove a spot - only its owner's token can
        /// (the runner who first uploaded on it). Its queued uploads go with
        /// it; a refusal keeps them.
        public void DeleteFromSite(string segmentId, Action<string> report) { DeleteFromSite(segmentId, report, null); }

        /// `done`: after the last report, true when the spot is not on the website (any more).
        public void DeleteFromSite(string segmentId, Action<string> report, Action<bool> done)
        {
            if (_deleting) { report("Still deleting."); if (done != null) done(false); return; }
            if (string.IsNullOrEmpty(_token.Value)) { report("Not on the website."); if (done != null) done(true); return; }
            _deleting = true;
            report("Deleting...");
            Ctx.Runner.StartCoroutine(SendDelete(segmentId, report, done));
        }

        /// A spot is off the website (its id): what shows it lets go.
        public Action<string> SpotGone;

        private IEnumerator SendDelete(string segmentId, Action<string> report, Action<bool> done)
        {
            while (_busy) yield return null;   // a send on its way could bring it back; the others wait (Tick)
            string baseUrl = SiteProtocol.TrimUrl(_url.Value);
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("DELETE", SiteProtocol.DeleteSpotUrl(baseUrl, segmentId), null,
                null, _token.Value, RequestTimeout, delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _deleting = false;
            if (code == 401) _tokenBad = true;
            bool gone = code == 200 || code == 404;
            int dropped = gone ? DropPending(segmentId) : 0;   // or the next send would bring it straight back
            if (gone) DropOwed(Safe(segmentId));
            string text = SiteProtocol.DeleteSpotMessage(code, body, error);
            report(text);   // the dropped queue files are the log's (T-1068)
            Ctx.Log.LogInfo("Delete: '" + segmentId + "' on " + baseUrl + " - " + (code == 0 ? error : "HTTP " + code) +
                            (dropped > 0 ? ", " + dropped + " queued file(s) dropped" : "") + ": " + text);
            if (gone && SpotGone != null) SpotGone(segmentId);
            if (done != null) done(gone);
        }

        /// Deletes the queued upload files of one segment; how many.
        private int DropPending(string segmentId)
        {
            int n = 0;
            try
            {
                string tail = "_" + Safe(segmentId) + SegmentBundle.Extension;
                foreach (string path in Pending())
                    if (PlainName(path).EndsWith(tail, StringComparison.Ordinal)) { TryDelete(path); n++; }
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Delete: could not clear the upload queue of '" + segmentId + "': " + ex.Message); }
            return n;
        }

        // --- the Runs tab's section ---------------------------------------------------

        private readonly GUIContent _stateText = new GUIContent("");
        private float _nextText;

        /// The state line (RefreshText keeps it current), for the Runs tab.
        public GUIContent StatusContent { get { return _stateText; } }

        /// Called from the Runs tab's Tick-side refresh; never allocates in draw.
        public void RefreshText()
        {
            if (Time.unscaledTime < _nextText) return;
            _nextText = Time.unscaledTime + 0.5f;
            int pending = PendingCount;
            string s = !_enabled.Value ? "Website uploads are off."
                     : "Website: " + _state + (pending > 0 && !_state.Contains("wait") ? " - " + pending + " run file(s) to send" : "");
            if (_stateText.text != s) _stateText.text = s;
            RefreshHoldText();
        }

        // --- Settings > GENERAL's SENDS TO THE WEBSITE rows and the first-start box's Runs (T-0954) ---

        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.Tick(this, SettingGroups.Sends, SettingRows.RunsOrder, SettingRows.Runs, "Runs", SendNow, SetUploads)
                    .NoteWhen(SendNote)   // what is queued or held, only when there is something to say
                    .Ask(AskBoxes.FirstStart, SettingRows.RunsAskOrder, "Runs", "OTHERS SEE NAME, TIMES, ROUTE", "my runs", StillAsks, Answer);
            // hold back: on at once, off on a second click that says how many runs it shows
            settings.Tick(this, SettingGroups.Sends, 20, "site.holdBack", "Hold back runs", HoldNow, HoldSet)
                    .Shown(HoldRowShown).Waiting(HoldWaits, HoldWords)
                    .Note("Still sent, kept off the lists and Discord.")   // T-0736's note, kept short
                    .NoteWhen(HoldNote);
            // T-0953: the performance summary rides with the send question (the first-start box
            // shows it beside Runs, on as it is; Settings keeps the switch while sending is on).
            // Its id is SettingRows.Perf, so a notice can light it.
            settings.Tick(this, SettingGroups.Sends, SettingRows.PerfOrder, SettingRows.Perf, "Performance data", PerfSwitchNow, PerfSwitchSet)
                    .Shown(SendNow)
                    .Note("Frame times, stutters and PC model, with each run.")
                    .AskBeside(AskBoxes.FirstStart, SettingRows.PerfAskOrder, SettingRows.Runs, "Performance data", "performance data");
            settings.Tick(this, SettingGroups.Sends, 40, "site.postPbs", "Personal bests to Discord", PbsNow, PbsSet);   // logs itself
            // the mock's plain DELETE, not drawn until something was sent (I-0137, as OPEN since T-1343);
            // greyed with a refused token, the reason under it; the typed-phrase box is the Settings tab's (DeleteAsked)
            settings.ActionWord(this, SettingGroups.Sends, 50, "site.delete", "Delete the runs from the website", "DELETE", CanDeleteNow, AskDelete)
                    .Shown(HasAccountNow)
                    .NoteWhen(DeleteNote);
        }

        /// Set by the Settings tab: opens its box, where the phrase is typed before DeleteMyData runs.
        public Action DeleteAsked;

        private bool CanDeleteNow() { return CanDelete && DeleteAsked != null; }
        private void AskDelete() { if (DeleteAsked != null) DeleteAsked(); }
        private bool HasAccountNow() { return HasAccount; }
        private string DeleteNote()
        {
            if (_deleteStatus.Length == 0 && _tokenBad) return "The website does not know this install.";
            return _deleteStatus;
        }

        private bool SendNow() { return SendOn; }
        private bool StillAsks() { return NeedsAnswer; }
        private string SendNote()
        {
            if (!SendOn) return null;
            string st = _stateText.text;
            return string.Equals(st, "Website: on") ? null : st;
        }
        private bool HoldNow() { return HoldBackOn; }
        private void HoldSet(bool on) { HoldClicked(); }
        private bool HoldRowShown()
        {
            if (!SendOn) return false;
            HoldShown();
            return true;
        }
        private bool HoldWaits() { return HoldConfirming; }
        private GUIContent HoldWords() { return _confirmText; }
        private string HoldNote() { return _holdText.text; }
        private bool PerfSwitchNow() { return PerfSwitch; }
        private void PerfSwitchSet(bool on) { PerfSwitch = on; }   // logs itself
        private bool PbsNow() { return PostPbs; }
        private void PbsSet(bool on) { PostPbs = on; }

        // --- the one-time question (T-0457) ------------------------------------------

        /// Not answered yet: the F2 window shows the question instead of its tabs.
        public bool NeedsAnswer { get { return _asked != null && !_asked.Value; } }

        /// The runner's answer: yes turns both sends on, no leaves both off.
        public void Answer(bool yes)
        {
            _asked.Value = true;
            // the box carried the performance row beside this question: that told the runner
            // (the title-screen notice is only for a runner who answered before the row existed)
            if (_perfTold != null) _perfTold.Value = true;
            _enabled.Value = yes;
            _attemptsOn.Value = yes;
            _tokenBad = false;
            _nextTry = 0f;
            _nextAttemptTry = 0f;
            _nextText = 0f;
            _state = yes ? "on" : "off";
            Ctx.Log.LogInfo("Upload: one-time question answered - " +
                            (yes ? "finished runs and run attempts are sent to the website." : "no runs or attempts are sent to the website."));
        }

        /// The Runs tab's Upload switch (T-0545 slice 2): finished runs and
        /// run attempts together, as the one-time question sets them, and a
        /// switch used by hand answers that question too.
        public void SetUploads(bool on)
        {
            if (_enabled.Value == on && _attemptsOn.Value == on) return;
            MarkAsked();
            _enabled.Value = on;
            _attemptsOn.Value = on;
            _tokenBad = false;
            _nextTry = 0f;
            _nextAttemptTry = 0f;
            _nextText = 0f;
            if (on) _state = "on";
            Ctx.Log.LogInfo("Upload: sending finished runs and run attempts to the website " + (on ? "on" : "off") + " (the Runs tab).");
        }

        // --- the bridge's switches (T-0500) --------------------------------------

        private readonly SwitchMemory _bridgeUploads = new SwitchMemory();
        private readonly SwitchMemory _bridgeAsked = new SwitchMemory();

        /// "runs on, attempts off": the two website sends. Bridge `uploads`.
        public string BridgeUploadsText() { return BridgeSetup.UploadsText(_enabled.Value, _attemptsOn.Value); }

        /// Sets both sends (the one-time question is left as it is). The
        /// first change of the session keeps the runner's values for
        /// `uploads restore`. Answers "<before> -> <after>".
        public string BridgeSetUploads(bool on)
        {
            _bridgeUploads.Remember(_enabled.Value, _attemptsOn.Value);
            return ApplyUploads(on, on, "set");
        }

        /// Puts back the values the session's first `uploads on|off` replaced.
        public string BridgeRestoreUploads()
        {
            bool[] was;
            if (!_bridgeUploads.TryTake(out was)) return "nothing to restore (no uploads on|off in this game session)";
            return ApplyUploads(was[0], was[1], "restored");
        }

        private string ApplyUploads(bool runs, bool attempts, string how)
        {
            string before = BridgeUploadsText();
            _enabled.Value = runs;
            _attemptsOn.Value = attempts;
            _tokenBad = false;
            _nextTry = 0f;
            _nextAttemptTry = 0f;
            _nextText = 0f;
            if (runs) _state = "on";
            string answer = before + " -> " + BridgeUploadsText();
            Ctx.Log.LogInfo("Upload: bridge " + how + " website uploads: " + answer + ".");
            return answer;
        }

        /// The one-time send question's value, "on" = answered. Bridge `asked`.
        public bool BridgeAsked { get { return _asked.Value; } }

        /// Sets AskedToSend (off shows the T-0498 dialog again); the first
        /// change of the session is kept for `asked restore`. Answers the old value.
        public string BridgeSetAsked(bool asked)
        {
            _bridgeAsked.Remember(_asked.Value);
            return ApplyAsked(asked, "set");
        }

        public string BridgeRestoreAsked()
        {
            bool[] was;
            if (!_bridgeAsked.TryTake(out was)) return "nothing to restore (no asked on|off in this game session)";
            return ApplyAsked(was[0], "restored");
        }

        private string ApplyAsked(bool asked, string how)
        {
            bool before = _asked.Value;
            _asked.Value = asked;
            string answer = BridgeSetup.SwitchAnswer("asked", before, asked);
            Ctx.Log.LogInfo("Upload: bridge " + how + " the one-time send question: " + answer + ".");
            return answer;
        }

        /// A switch ticked by hand answers the question too.
        private void MarkAsked()
        {
            if (!_asked.Value) _asked.Value = true;
        }

        private string _hostName, _hostFor;
        private string HostName()
        {
            if (_hostFor != _url.Value)
            {
                _hostFor = _url.Value;
                string u = SiteProtocol.TrimUrl(_url.Value);
                int s = u.IndexOf("://", StringComparison.Ordinal);
                _hostName = s >= 0 ? u.Substring(s + 3) : u;
            }
            return _hostName;
        }
    }
}
