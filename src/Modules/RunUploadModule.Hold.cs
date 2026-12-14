using System;
using System.Collections;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Hold back (T-0292; author, 2026-10-11 / 2026-12-12): one switch. While
    // it is on, every upload - a spot run's bundle, a run mode attempt - goes
    // up marked held: the site checks it but shows it on no list and posts
    // nothing, so a runner can keep a surprise run to themselves. The mark is
    // stamped when the run finishes (a run queued offline keeps it): a
    // bundle's `hold = yes` header, an attempt's "hold" on its start and
    // ?hold=1 on its log, the attempt's outbox file carrying a `.hold`
    // sidecar. Never in the hash-chained log. Turning the switch off (two
    // clicks) shows everything: once no held file waits in either outbox,
    // POST /api/held/release. No time limit, no HUD flag.
    // ------------------------------------------------------------------
    public sealed partial class RunUploadModule
    {
        private const string HoldExt = ".hold";   // beside an outbox attempt file: it was held when it ended

        private ConfigEntry<bool> _hold, _holdRelease;
        private int _heldRuns = -1, _heldAttempts = -1;   // the website's count; -1 = not asked yet
        private bool _holdAskDue = true, _heldAskBusy, _releaseBusy;
        private float _confirmUntil, _nextReleaseTry;
        private int _holdDrawnFrame = -100;
        private string _holdMsg = "";
        private readonly GUIContent _holdText = new GUIContent("");
        private readonly GUIContent _confirmText = new GUIContent("");
        private readonly GUIContent _holdSummary = new GUIContent("");
        private static readonly GUIContent HoldToggleText = new GUIContent(" Hold back my runs");
        private static readonly GUIContent HoldTip = new GUIContent(
            "Your runs still upload (for checking), but stay off the website's lists and Discord until you turn this off.");

        private void InitHold(ConfigFile config)
        {
            _hold = config.Bind("Site", "HoldBack", false,
                "Hold back: runs and run mode attempts still upload, but stay off the website's lists, ranks and Discord until this is turned off.");
            _holdRelease = config.Bind("Site", "HoldReleasePending", false,
                "Hold back was turned off and the held runs are not shown on the website yet (done by itself once they are sent).");
        }

        /// New uploads are held back (the Runs tab's switch).
        public bool HoldBackOn { get { return _hold != null && _hold.Value; } }

        /// "held back" in the upload section's header while on, "" off.
        public GUIContent HoldSummary { get { return _holdSummary; } }

        private int HeldTotal { get { return _heldRuns < 0 ? -1 : _heldRuns + Math.Max(_heldAttempts, 0); } }

        /// The switch; off starts the release (TickHold finishes it once the outboxes hold nothing held).
        public void SetHoldBack(bool on)
        {
            if (_hold.Value == on) return;
            _hold.Value = on;
            _holdRelease.Value = !on;
            _confirmUntil = 0f;
            _nextReleaseTry = 0f;
            _nextText = 0f;
            _holdMsg = "";
            if (on) _holdAskDue = true;
            Ctx.Log.LogInfo("Upload: hold back " + (on ? "on - the next runs and attempts upload marked held." : "off - showing the held runs once they are sent."));
        }

        // Held files still to send: bundles whose header says so, attempt logs with a sidecar.
        private int HeldQueued()
        {
            int n = 0;
            try
            {
                if (Directory.Exists(_pendingDir))
                {
                    string[] files = Directory.GetFiles(_pendingDir, "*" + SegmentBundle.Extension);
                    for (int i = 0; i < files.Length; i++)
                        if (SegmentBundle.IsHeld(ReadHead(files[i]))) n++;
                }
                if (Directory.Exists(_attemptDir))
                    n += Directory.GetFiles(_attemptDir, "*" + AttemptExt + HoldExt).Length;
            }
            catch (Exception) { }
            return n;
        }

        private static string ReadHead(string path)
        {
            using (StreamReader r = new StreamReader(path))
            {
                char[] buf = new char[512];
                int n = r.Read(buf, 0, buf.Length);
                return n > 0 ? new string(buf, 0, n) : "";
            }
        }

        private bool AttemptHeld(string attemptPath) { return File.Exists(attemptPath + HoldExt); }

        private void TickHold()
        {
            if (_hold == null) return;
            string s = _hold.Value ? "held back" : "";
            if (_holdSummary.text != s) _holdSummary.text = s;
            float now = Time.unscaledTime;
            // The held count is asked when the tab opens, never polled.
            if (_hold.Value && _holdAskDue && !_heldAskBusy && Time.frameCount <= _holdDrawnFrame + 2 &&
                !string.IsNullOrEmpty(_token.Value) && !_tokenBad)
            {
                _holdAskDue = false;
                _heldAskBusy = true;
                Ctx.Runner.StartCoroutine(AskHeld());
            }
            if (!_hold.Value && _holdRelease.Value) TickRelease(now);
        }

        private IEnumerator AskHeld()
        {
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SiteProtocol.HeldUrl(SiteProtocol.TrimUrl(_url.Value)), null, null,
                _token.Value, 10f, delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _heldAskBusy = false;
            int runs, attempts;
            if (code == 200 && SiteProtocol.HeldCounts(body, out runs, out attempts))
            {
                _heldRuns = runs; _heldAttempts = attempts;
                _nextText = 0f;
                yield break;
            }
            if (code == 401) _tokenBad = true;
            Ctx.Log.LogWarning("Upload: the held count was not read: " + (error ?? "HTTP " + code) + ".");
        }

        private void TickRelease(float now)
        {
            if (_releaseBusy || _tokenBad || now < _nextReleaseTry) return;
            if (_busy || _attemptBusy || _moveBusy) return;   // a held file may be on its way
            _nextReleaseTry = now + 2f;
            if (HeldQueued() > 0)
            {
                string w = SiteProtocol.HeldWaitingWords + (_enabled.Value || _attemptsOn.Value ? "" : " Uploads are off, so they wait.");
                if (_holdMsg != w) { _holdMsg = w; _nextText = 0f; }
                return;
            }
            if (string.IsNullOrEmpty(_token.Value))   // never uploaded: nothing on the website
            {
                _holdRelease.Value = false;
                _heldRuns = _heldAttempts = 0;
                _holdMsg = SiteProtocol.HeldShownWords(0);
                _nextText = 0f;
                Ctx.Log.LogInfo("Upload: hold back off - nothing was ever uploaded, so nothing to show.");
                return;
            }
            _releaseBusy = true;
            Ctx.Runner.StartCoroutine(Release());
        }

        private IEnumerator Release()
        {
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", SiteProtocol.ReleaseUrl(SiteProtocol.TrimUrl(_url.Value), _postPbs.Value),
                null, null, _token.Value, RequestTimeout, delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _releaseBusy = false;
            _nextText = 0f;
            if (_hold.Value) yield break;   // switched back on meanwhile: SetHoldBack cleared the pending release
            int runs, attempts;
            if (code == 200)
            {
                SiteProtocol.HeldCounts(body, out runs, out attempts);
                _holdRelease.Value = false;
                _heldRuns = _heldAttempts = 0;
                _holdMsg = SiteProtocol.HeldShownWords(runs + attempts);
                ForgetHeldSent();
                Ctx.Log.LogInfo("Upload: held runs shown - " + runs + " run(s) and " + attempts + " attempt(s) are on the website's lists now.");
                yield break;
            }
            if (code == 401) { _tokenBad = true; Ctx.Log.LogWarning("Upload: held runs not shown - token refused (401)."); yield break; }
            _nextReleaseTry = Time.unscaledTime + 30f;
            _holdMsg = "The held runs are not shown yet - the website did not take it. Trying again in a moment.";
            Ctx.Log.LogWarning("Upload: held runs not shown yet: " + (error ?? "HTTP " + code + " " + (SiteProtocol.Field(body, "error") ?? "")).Trim() + "; retry in 30 s.");
        }

        /// The Hold back switch and its line; returns the new y. The legacy Runs
        /// layout calls it under the upload switch, Settings > Network (the
        /// default menu, T-0736) under the Discord posts switch at its left edge `x`.
        public float DrawHold(float y, float w) { return DrawHold(0f, 14f, y, w); }

        /// `x`: the switch's left edge; `lineX`: the held line's, beside the page's notes.
        public float DrawHold(float x, float lineX, float y, float w)
        {
            if (_hold == null) return y;
            if (Time.frameCount > _holdDrawnFrame + 2) _holdAskDue = true;   // the tab just opened: the count is asked again
            _holdDrawnFrame = Time.frameCount;
            float now = Time.unscaledTime;
            if (_hold.Value && now < _confirmUntil)
            {
                if (WinPx.Button(new Rect(x, y, w, 22), _confirmText)) SetHoldBack(false);
                y += 24f;
            }
            else
            {
                Rect r = new Rect(x, y, w, 20);
                bool v = UiKit.Toggle(r, _hold.Value, HoldToggleText);
                UiKit.Hint(r, HoldTip);
                if (v != _hold.Value)
                {
                    if (v) SetHoldBack(true);
                    else
                    {
                        // Always two clicks, as End run mode: the count can be stale (a run
                        // finished and was sent while the tab stayed open), so a "nothing
                        // held" shortcut could show a held run on one click.
                        int n = Math.Max(HeldTotal, 0) + HeldQueued();
                        _confirmUntil = now + 4f;
                        _confirmText.text = SiteProtocol.HeldConfirmWords(n);
                    }
                }
                y += 22f;
            }
            if (_holdText.text.Length > 0) y += UiText.Draw(lineX, y, w - (lineX - x), _holdText) + 2f;
            return y;
        }

        private void RefreshHoldText()
        {
            string t = _hold.Value ? SiteProtocol.HeldStatusWords(HeldTotal) : _holdMsg;
            if (_holdText.text != t) _holdText.text = t;
        }

        // A sent attempt held back reads "held back" in sent.txt (a fourth field); after the release it does not.
        private void ForgetHeldSent()
        {
            try
            {
                if (File.Exists(_sentList))
                {
                    string[] lines = File.ReadAllLines(_sentList);
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string[] p = lines[i].Split('|');
                        sb.Append(p.Length > 3 ? p[0] + "|" + p[1] + "|" + p[2] : lines[i]).Append('\n');
                    }
                    File.WriteAllText(_sentList, sb.ToString(), new UTF8Encoding(false));
                }
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Upload: sent.txt not updated after the release: " + ex.Message); }
            _recentDirty = true;
        }
    }
}
