using System;
using System.Collections;
using System.IO;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // A run-spot category's Play with the run file alone (T-0638; author
    // 2026-12-12, decisions.md *A run-spot category starts from the quick
    // start's Play*; Data/SpotStart).
    //
    // Play (the page's button, Enter, the Start key, the bridge's newrun)
    // reads the category's run spot from the site (/api/spots/<spot>/foseg)
    // once a session per category version and keeps it in
    // config/ForestOverlay/run-starts/; later starts (a reset) take that
    // copy with no request, and so does a start the site cannot answer
    // while the copy is still the category's official save - and
    // loads its game save through the game's own load (Ctx.RunStart, the
    // same path a run spot's Restart took: RunStartLoad), only when the
    // save's SHA-256 is the category's `starthash`. Once in game the run's
    // clock is armed on the spot's segment (its start, its checkpoints, the
    // category's end) and the attempt opens as a run spot's always did
    // (SpotRunStarting / SpotRunReady: the report, the chain's spot line).
    // During an attempt Play is a reset.
    // ------------------------------------------------------------------
    public sealed partial class RunModeModule
    {
        private bool _spotFetching;   // the official spot is being read from the site
        // "<spot>|<category version>|<hash>" read from the site this session: the kept copy is current.
        private readonly System.Collections.Generic.HashSet<string> _spotReadThisSession = new System.Collections.Generic.HashSet<string>();

        // ... and the ones the site did not answer for: an open attempt's reset takes the kept copy.
        private readonly System.Collections.Generic.HashSet<string> _spotSiteDown = new System.Collections.Generic.HashSet<string>();

        private static string SpotKey(RunCategory c) { return c.Spot + "|" + c.Version + "|" + c.StartHash; }

        /// The kept copy of a category's run spot (the site's .foseg, written on a read), for the Runs tab's
        /// own read of the spot's route (OwnRunData.RouteFor, T-2555). The file may not be there.
        public string KeptSpotPath(RunCategory c) { return SpotCachePath(c); }

        private string SpotCachePath(RunCategory c)
        {
            return Path.Combine(Path.Combine(Ctx.ConfigDirectory, "run-starts"), SpotStart.CacheName(c));
        }

        /// Play on a run-spot category: read its official save, then load it.
        /// Null when the read began, else why not (the bridge answers with it).
        private string StartSpotCategory(string how) { return StartSpotCategory(how, Picked); }

        private string StartSpotCategory(string how, RunCategory cat)
        {
            if (!OfficialRunsAllowed)
            {
                Ctx.Log.LogInfo("Run mode: run spot start refused - the practice pack is loaded.");
                if (how != "bridge") Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.PracticeLoaded);
                return "refused: the practice file is loaded (no official run)";
            }
            string blocked = SpotStart.BlockedReason(cat);
            if (blocked != null)
            {
                Ctx.Log.LogInfo("Run mode: run spot start (" + how + ") refused - " + blocked);
                if (SpotStart.HasRunSpot(cat)) NotStarted(blocked);
                return "refused: " + blocked;
            }
            if (Ctx.RunStart == null)
            {
                Ctx.Log.LogWarning("Run start error: no run start (its set-up failed at load; see the lines then).");
                Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.RestartTheGame);
                return "refused: run starts did not set up in this game";
            }
            if (Ctx.RunStart.Busy || _spotStarting || _spotFetching)
            {
                if (how != "bridge") Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.AnotherStart);
                return "refused: a start is already running";
            }

            string head = "Run mode: run spot start (" + how + ") - " + cat.Name + " v" + cat.Version + ", spot " + cat.Spot + ", start state " + cat.StartHash;
            // Read from the site this session (this version): the kept copy is that answer - no request.
            if (_spotReadThisSession.Contains(SpotKey(cat)) || (_attemptOpen && _spotSiteDown.Contains(SpotKey(cat))))
            {
                Segment keptSeg;
                string keptWhy;
                RunPreset kept = ReadKept(cat, out keptSeg, out keptWhy);
                if (kept != null)
                {
                    Ctx.Log.LogInfo(head + (_spotReadThisSession.Contains(SpotKey(cat)) ? " from the copy read this session." : " from the kept copy (the site did not answer this attempt)."));   // log: Run mode
                    LoadSpot(cat, keptSeg, kept);
                    return null;
                }
            }
            string site = _upload != null ? _upload.SiteUrl : null;
            _spotFetching = true;
            if (string.IsNullOrEmpty(site))
            {
                Ctx.Log.LogInfo(head + "; no site address set (Settings) - trying the kept copy.");   // log: Run mode
                SpotRead(cat, how, null, "no site address set (Settings)", 0);
            }
            else
            {
                Ctx.Log.LogInfo(head + "; reading the spot from the site.");   // log: Run mode
                Ctx.Runner.StartCoroutine(FetchSpot(cat, how, SiteSpots.FileUrl(site, cat.Spot, cat.StartHash)));
            }
            return null;
        }

        private IEnumerator FetchSpot(RunCategory cat, string how, string url)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 20f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            if (error == null && code != 200) error = "HTTP " + code;
            SpotRead(cat, how, error == null ? body : null, error, code);
        }

        // The kept copy, if it is still the category's official save; else null and why.
        private RunPreset ReadKept(RunCategory cat, out Segment seg, out string why)
        {
            seg = null;
            why = "no kept copy";
            string detail = "";
            string text = null;
            try
            {
                string path = SpotCachePath(cat);
                SafeFile.Recover(path);   // the game closed while it was saved
                if (File.Exists(path)) text = File.ReadAllText(path);
            }
            catch (Exception ex) { why = ex.Message; }
            RunPreset p = text != null ? SpotStart.Read(text, cat, out seg, out why, out detail) : null;
            if (detail.Length > 0) why += " (" + detail + ")";   // the log's: the notice never shows it (T-2552)
            return p;
        }

        // The site's answer (or why there is none): its copy if it is the
        // official save (kept, and current for this session); else the kept
        // copy if that still is; then the load.
        private void SpotRead(RunCategory cat, string how, string siteText, string siteError, long siteCode)
        {
            _spotFetching = false;
            Segment seg = null;
            string why = siteError, detail = "";
            RunPreset preset = siteText != null ? SpotStart.Read(siteText, cat, out seg, out why, out detail) : null;
            if (preset != null)
            {
                try
                {
                    string path = SpotCachePath(cat);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    SafeFile.WriteAllText(path, siteText, new System.Text.UTF8Encoding(false));
                    _spotReadThisSession.Add(SpotKey(cat));
                }
                catch (Exception ex) { Ctx.Log.LogWarning("Run mode: the run spot's copy was not kept - " + ex.Message); }
                LoadSpot(cat, seg, preset);
                return;
            }
            string keptWhy;
            preset = ReadKept(cat, out seg, out keptWhy);
            if (preset != null)
            {
                Ctx.Log.LogInfo("Run mode: the site's run spot was not used (" + why + (detail.Length > 0 ? ", " + detail : "") + ") - the kept copy is the official save.");
                // The site did not answer: resets take the kept copy without waiting for it again
                // (the attempt's own F7 / Restart; Play from the page asks the site again).
                if (siteText == null) _spotSiteDown.Add(SpotKey(cat));
                LoadSpot(cat, seg, preset);
                return;
            }
            Ctx.Log.LogWarning("Run mode: run spot start (" + how + ") - no official save: " + why + (detail.Length > 0 ? " (" + detail + ")" : "") + "; kept copy: " + keptWhy + ".");
            bool noAddress = _upload == null || string.IsNullOrEmpty(_upload.SiteUrl);
            if (siteError == null) NotStarted(why);
            else if (noAddress) Ctx.Notice.ShowGo(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.NoSpotSave(true, false), SettingsModule.TabId, "Settings");
            else Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.NoSpotSave(false, true, siteCode == 404));
        }

        // What the open attempt loaded (LoadSpot): a death with 'Automatically
        // restart attempt on death' starts the next from it (author,
        // 2026-12-10: a preset-save run restarts from that preset).
        private RunCategory _spotCat;
        private Segment _spotSeg;
        private RunPreset _spotPreset;

        /// The open attempt began from its category's run save (not a new game).
        private bool SpotAttemptOpen
        {
            get { return _attemptOpen && !_spotStarting && !_newGameMode && _spotPreset != null && ReferenceEquals(_runSpot, _spotSeg); }
        }

        // The attempt has ended as a death: the same save again; read anew
        // only when the site has published another version meanwhile (as F7 does).
        private void RestartSpotAfterDeath()
        {
            RunCategory now = RunCategory.Find(_categories, _spotCat.Id);   // the run's own: the page's pick may have moved while it loaded
            Ctx.Log.LogInfo("Run mode: restart on death - " + _spotCat.Name + ", its run save.");
            if (SpotStart.BlockedReason(now) == null && SpotKey(now) != SpotKey(_spotCat)) StartSpotCategory("death", now);
            else LoadSpot(_spotCat, _spotSeg, _spotPreset);
        }

        private void LoadSpot(RunCategory cat, Segment seg, RunPreset preset)
        {
            if (Ctx.RunStart == null || Ctx.RunStart.Busy || _spotStarting)
            {
                Ctx.Log.LogInfo("Run mode: run spot start - " + cat.Name + " not loaded: another start is already running.");
                Ctx.Notice.Show(NoticeKind.NotDone, NoticeRules.RunNotStarted, NoticeRules.AnotherStart);
                return;
            }
            // The pick may have moved while the site answered: start what was asked.
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Run mode: " + menu + ".");
            _newGame = null;
            _newGameMode = false;
            _spotCat = cat;
            _spotSeg = seg;
            _spotPreset = preset;
            _lastPlayedCfg.Value = cat.Id;
            SpotRunStarting(seg);   // an open attempt ends here (a reset)
            _spotIsCategorys = true;
            Ctx.RunStart.Start(preset, delegate(string error) { SpotCategoryLoaded(seg, preset, cat, error); });
        }

        private void SpotCategoryLoaded(Segment seg, RunPreset preset, RunCategory cat, string error)
        {
            if (error == null)
            {
                if (Ctx.Timer != null) Ctx.Timer.ArmRunStart(seg, "run start", false);
                else Ctx.Log.LogWarning("Run mode: no run timer - the run spot's clock is not armed.");
                Ctx.Log.LogInfo("Run mode: the clock starts on the spot's start (" + TriggerText(seg.Start) +
                                ") and the run ends on the event " + cat.EndEvent + ".");
                if (seg.Start.Kind == TriggerKind.Event && seg.Start.EventName == TriggerParser.FirstInput) PrimeFirstInput();
            }
            else NotStarted(error);
            SpotRunReady(seg, preset, error);
        }

        private static string TriggerText(Trigger t)
        {
            return t.Kind == TriggerKind.Event ? "event " + t.EventName : t.Kind.ToString().ToLowerInvariant();
        }
    }
}
