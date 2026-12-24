using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Send a finished run to speedrun.com (T-1010; decisions.md *The send's
    // design*; docs/mocks/T-1010.html rev 2, accepted 2026-12-19).
    //
    // Settings > GENERAL, band SPEEDRUN.COM: the Key row (GET KEY opens
    // speedrun.com's key page, PASTE takes the key from the clipboard;
    // CHECKING, SAVED + x, NOT A SPEEDRUN.COM KEY for clipboard text that
    // is no key, KEY NOT ACCEPTED for one speedrun.com refuses, or NO
    // ANSWER, TRY AGAIN; the key is never drawn) and the Finished runs
    // tick (off by default, grey until a key
    // is saved). Pasting the key also links the account on the website
    // (POST /api/runner/src, option B), so RUNNER's name comes from
    // speedrun.com; the x removes the key from this PC and the link stays.
    //
    // With the tick on and a key saved, a valid official run of a category
    // that follows a speedrun.com one offers SEND TO SRC on the finish panel
    // (its key, RunResultsModule) and SEND TO SPEEDRUN.COM on the run picked
    // in the Runs tab. Both open this box (IMenuBox, drawn by the main
    // window): category, difficulty, time, date and the video link; CTRL V
    // pastes the link, ENTER sends, ESC leaves. speedrun.com has no drafts:
    // a send goes to its moderators. A sent run is kept (speedrun-sent.txt)
    // so the finish panel and the Runs tab say how it stands. While it waits,
    // the Runs tab's EDIT opens the box on it: DEL takes it off speedrun.com,
    // another link sends it again (SrcSendModule.Edit, T-1033 / T-1037;
    // docs/mocks/T-1033.html rev 2).
    //
    // The key is kept in the config ([Site] SpeedrunKey, taken out of
    // problem reports by ProblemRules.RedactConfig), only ever goes to
    // speedrun.com (X-API-Key) and to the website's link call once, and is
    // never drawn or logged. Writes no game state.
    // ------------------------------------------------------------------
    public sealed partial class SrcSendModule : OverlayModule, IMenuBox
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "srcsend"; } }
        public override string DisplayName { get { return "speedrun.com send"; } }

        public const string KeyRowId = "speedrun.key";
        private const float Timeout = 30f;
        private const string SentFile = "speedrun-sent.txt";

        private ConfigEntry<string> _key;
        private ConfigEntry<bool> _send;
        private RunUploadModule _upload;
        private MainWindowModule _main;
        private List<SentRun> _sent = new List<SentRun>();
        private string _sentPath;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _key = ctx.Config.Bind("Site", "SpeedrunKey", "",
                "Your speedrun.com API key (Settings > General > SPEEDRUN.COM: PASTE). It sends finished runs to speedrun.com and " +
                "links your account on the website. Keep it private: it acts for you on speedrun.com. Never in problem reports.");
            _send = ctx.Config.Bind("Site", "SpeedrunSend", false,
                "Offer to send a valid finished run to speedrun.com (the finish panel and the Runs tab). Needs the key. Off by default.");
#if DEV
            ReadStandIn(ctx);
#endif
            _upload = Host.Find<RunUploadModule>();
            _main = Host.Find<MainWindowModule>();
            if (_main != null) _main.MenuBox = this;
            _results = Host.Find<RunResultsModule>();
            if (_results != null) { _results.Src = this; FinishedRun = _results.FinishedForSrc; }
            _sentPath = Path.Combine(ctx.ConfigDirectory, SentFile);
            LoadSent();
            DeclareSettings(ctx.Settings);
            if (KeySaved) Ctx.Log.LogInfo("SrcSend: a speedrun.com key is saved; sending finished runs " + (_send.Value ? "on" : "off") + ".");
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // F8: free in the game (docs/game-notes.md *The default bindings*: no F-key) and in both files
            // (the mock's F6 is the practice file's Save spot); a Settings > KEYS row like every key.
            // Timing's, as the finish screen is (T-1253); the box itself also opens from the Runs tab.
            map.Registering = ForestOverlay.Data.Feature.Timing;
            map.Add("run.resultsSrc", KeyCode.F8, "Finish screen: send the run to speedrun.com", FinishKey);
            map.Registering = Feature;
            // what the key leaves unsaid (the command line's `do`)
            map.ForLine("run.resultsSrc", delegate
            {
                RunToSend run = FinishedRun != null ? FinishedRun() : null;
                if (run != null) return SentOf(run.AttemptId) != null ? "it was sent already" : null;
                if (_results == null || !_results.Showing) return "no finished run on screen";
                return _send != null && !_send.Value ? "sending to speedrun.com is off" : !KeySaved ? "no speedrun.com key saved" : "this run can't be sent";
            }, null);
            _finishBinding = map.Find("run.resultsSrc");
        }

        private HotkeyMap.Binding _finishBinding;
        private RunResultsModule _results;

        /// The run the finish panel shows when it can be sent (set by RunResultsModule), else null.
        public Func<RunToSend> FinishedRun;

        // The finish panel's key: the box alone over the game for the run it shows (not one already sent: SENT TO SRC).
        private void FinishKey()
        {
            RunToSend run = FinishedRun != null ? FinishedRun() : null;
            if (run == null || _boxOpen) return;
            if (SentOf(run.AttemptId) != null) { Ctx.Log.LogInfo("SrcSend: finish key - this run was sent already (the Runs tab sends again)."); return; }
            Open(run, true);
        }

        /// The finish panel key's binding (its cap shows the bound key).
        public HotkeyMap.Binding FinishBinding { get { return _finishBinding; } }

        public bool KeySaved { get { return _key != null && !string.IsNullOrEmpty(_key.Value); } }
        public bool SendOn { get { return _send != null && _send.Value && KeySaved; } }

        public override void Tick()
        {
            // the window went (F2, a closed pause menu): the box goes with it; a send under way still records its answer
            if (_boxOpen && _main != null && !_main.PanelOpen)
            {
                _boxOpen = false;
                GiveUpLink();
                Ctx.Log.LogInfo("SrcSend: box closed with the window.");
            }
            TickLink();
            TickStatus();
            TickAlerts();
        }

        // --- the sent runs -----------------------------------------------------------

        private bool _sentUnread;   // the file is there but could not be read: read before it is written over

        private void LoadSent()
        {
            _sentUnread = false;
            try
            {
                SafeFile.Recover(_sentPath);
                if (File.Exists(_sentPath)) _sent.InsertRange(0, SentRuns.Parse(File.ReadAllText(_sentPath, Encoding.UTF8)));   // before any sent since: the newest wins
            }
            catch (Exception ex) { _sentUnread = true; Ctx.Log.LogWarning("SrcSend: the sent runs file not read - " + ex.Message); }
        }

        private void SaveSent()
        {
            if (_sentUnread) { LoadSent(); if (_sentUnread) return; }
            try { SafeFile.WriteAllText(_sentPath, SentRuns.Write(_sent), new UTF8Encoding(false)); }
            catch (Exception ex) { Ctx.Log.LogWarning("SrcSend: the sent runs file not written - " + ex.Message); }
        }

        /// The last send of an attempt, or null.
        public SentRun SentOf(string attemptId) { return SentRuns.Find(_sent, attemptId); }

        // --- a status read when the Runs tab shows a sent run (at most every 10 minutes a run) ---

        private string _statusWanted;
        private bool _statusBusy;
        private const long StatusEveryMs = 10L * 60L * 1000L;

        /// The Runs tab shows this attempt picked: its state on speedrun.com is read when it may have changed.
        public void WantStatus(string attemptId)
        {
            SentRun r = SentOf(attemptId);
            if (r == null || (r.Status != SrcSend.Waiting && r.Status != SrcSend.Rejected)) return;   // a moderator can change a rejection too
            if (NowMs() - r.CheckedMs < StatusEveryMs) return;
            _statusWanted = attemptId;
        }

        private void TickStatus()
        {
            if (_statusWanted == null || _statusBusy) return;
            SentRun r = SentOf(_statusWanted);
            _statusWanted = null;
            if (r == null) return;
            _statusBusy = true;
            r.CheckedMs = NowMs();
            Ctx.Runner.StartCoroutine(ReadStatus(r, true));
        }

        // `shown`: for the Runs tab, which says how the run stands, so no notice about it is owed.
        private IEnumerator ReadStatus(SentRun r, bool shown)
        {
            long code = 0; string body = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SrcSend.RunUrl(r.SrcRunId), null, null, null, Timeout,
                delegate(long c, string b, string e) { code = c; body = b; }));
            _statusBusy = false;
            string status, reason;
            if (r.Status == SrcSend.Deleted || _sending.Contains(r.AttemptId)) yield break;   // deleted while this was read
            if (SrcEdit.Gone(code, body)) { Forget(r, r.LinkNext); yield break; }
            if (code != 200 || !SrcSend.ReadStatus(body, out status, out reason))
            {
                Ctx.Log.LogWarning("SrcSend: run " + r.SrcRunId + "'s state on speedrun.com not read (HTTP " + code + ").");
                yield break;
            }
            Stands(r, status, reason, body, shown);
        }

        private static long NowMs() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }

        // --- the key: PASTE checks it with speedrun.com, saves it, links the account on the website ---

        private enum KeyState { None, Checking, Saved, Bad, Refused, NoAnswer }
        private KeyState _keyState;
        private bool _linkTried;

        private KeyState KeyNow
        {
            get
            {
                if (_keyState == KeyState.Checking || _keyState == KeyState.Bad || _keyState == KeyState.Refused || _keyState == KeyState.NoAnswer) return _keyState;
                return KeySaved ? KeyState.Saved : KeyState.None;
            }
        }

        private void PasteKey()
        {
            if (_keyState == KeyState.Checking) return;
            string key = (GUIUtility.systemCopyBuffer ?? "").Trim();
            if (!SrcSend.LooksLikeKey(key))
            {
                _keyState = KeyState.Bad;
                Ctx.Log.LogInfo("SrcSend: PASTE - the clipboard holds no speedrun.com key.");   // never what it holds
                return;
            }
            _keyState = KeyState.Checking;
            Ctx.Log.LogInfo("SrcSend: PASTE - checking the key with speedrun.com.");
            Ctx.Runner.StartCoroutine(CheckKey(key));
        }

        private IEnumerator CheckKey(string key)
        {
            long code = 0; string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SrcSend.ProfileUrl, null, null, null, Timeout,
                new[] { SrcSend.KeyHeader, key }, null, delegate(long c, string b, string e, string h) { code = c; body = b; error = e; }));
            string name = code == 200 ? SrcSend.ProfileName(body) : null;
            if (name == null)
            {
                bool refused = SrcSend.KeyRefused(code, body);
                _keyState = refused ? KeyState.Refused : KeyState.NoAnswer;
                Ctx.Log.LogWarning("SrcSend: the key was not saved - " + (refused ? "speedrun.com does not know it" : "no answer from speedrun.com (" + (error ?? "HTTP " + code) + ")") + ".");
                yield break;
            }
            _key.Value = key;
            _keyState = KeyState.Saved;
            _linkTried = false;
            Ctx.Log.LogInfo("SrcSend: key saved, speedrun.com account " + name + ".");
            Link();
        }

        private void RemoveKey()
        {
            if (!KeySaved) return;
            _key.Value = "";
            _keyState = KeyState.None;
            Ctx.Log.LogInfo("SrcSend: key removed from this PC (the account link on the website stays).");
        }

        private void GetKey()
        {
            try
            {
                Application.OpenURL(SrcSend.KeyPage);
                Ctx.Log.LogInfo("SrcSend: GET KEY - speedrun.com's key page opened in the browser.");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("SrcSend: GET KEY - the browser did not open: " + ex.Message); }
        }

        // The link on the website: once a key is saved and the website knows this install (a runner who
        // sends nothing to the website yet is linked once its first send makes the account).
        private bool _linkBusy;

        private void TickLink()
        {
            if (_linkTried || _linkBusy || !KeySaved || _upload == null || !_upload.CanSignIn) return;
            if (_upload.LinkedName.Length > 0) { _linkTried = true; return; }
            Link();
        }

        private void Link()
        {
            if (_linkBusy || !KeySaved || _upload == null || !_upload.CanSignIn) return;
            _linkTried = true;
            _linkBusy = true;
            Ctx.Runner.StartCoroutine(LinkOnSite(_key.Value));
        }

        private IEnumerator LinkOnSite(string key)
        {
            string url = SiteProtocol.TrimUrl(_upload.SiteUrl) + "/api/runner/src";
            byte[] body = Encoding.UTF8.GetBytes("{\"key\":" + JsonLite.Quote(key) + "}");
            long code = 0; string answer = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", url, body, "application/json", _upload.SiteToken, Timeout,
                delegate(long c, string b, string e) { code = c; answer = b; error = e; }));
            _linkBusy = false;
            string name = code == 200 ? SiteProtocol.Field(answer, "name") : null;
            if (string.IsNullOrEmpty(name))
            {
                Ctx.Log.LogWarning("SrcSend: account not linked on the website - " + (error ?? "HTTP " + code + " " + (SiteProtocol.Field(answer, "error") ?? "")).Trim() + ".");
                yield break;
            }
            _upload.SetLinkedName(name);
        }

        // --- Settings > GENERAL, band SPEEDRUN.COM (mock rev 2: b0..b4) ---

        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.Part(this, SettingGroups.Speedrun, 10, KeyRowId, DrawKeyRow);
            settings.Tick(this, SettingGroups.Speedrun, 20, "speedrun.send", "Finished runs", SendTickNow, SetSend)
                    .Off(NoKey);
        }

        private bool NoKey() { return !KeySaved; }
        private bool SendTickNow() { return _send.Value && KeySaved; }

        private void SetSend(bool on)
        {
            if (!KeySaved || _send.Value == on) return;
            _send.Value = on;
            Ctx.Log.LogInfo("SrcSend: sending finished runs to speedrun.com " + (on ? "on" : "off") + ".");
        }

        private static readonly GUIContent KeyText = new GUIContent("Key");
        private static readonly GUIContent GetKeyText = new GUIContent("GET KEY");
        private static readonly GUIContent PasteText = new GUIContent("PASTE");
        private static readonly GUIContent CheckingText = new GUIContent("CHECKING");
        private static readonly GUIContent SavedText = new GUIContent("SAVED");
        private static readonly GUIContent NotKeyText = new GUIContent("NOT A SPEEDRUN.COM KEY");
        // a key speedrun.com refuses (401/403), apart from NotKeyText (PC tester, PR 95)
        private static readonly GUIContent RefusedText = new GUIContent("KEY NOT ACCEPTED");
        private static readonly GUIContent NoAnswerText = new GUIContent("NO ANSWER, TRY AGAIN");
        private static readonly GUIContent CrossText = new GUIContent("\u00d7");

        // The Key row: its label, then at the right what the state has (the mock's 30 px between words).
        private float DrawKeyRow(float x, float y, float w)
        {
            RowLook k = MenuRows.PageRow;
            float rx = x + k.Pad, rw = w - k.Pad * 2f, h = k.H;
            MenuRows.RowLine(rx, y, rw);
            KeyState s = KeyNow;
            bool bad = s == KeyState.Bad || s == KeyState.Refused || s == KeyState.NoAnswer;
            MenuRows.Text(new Rect(rx, y, rw * 0.4f, h), KeyText, k.Label, TextAnchor.MiddleLeft, bad ? MenuRows.Red : MenuRows.White, false);
            float right = rx + rw;
            switch (s)
            {
                case KeyState.Checking:
                    Grey(right, y, h, CheckingText);
                    break;
                case KeyState.Saved:
                {
                    float xw = MenuRows.Width(CrossText, 19, false) + 4f;
                    Rect xr = new Rect(right - xw, y, xw, h);
                    if (MenuRows.Action(xr, CrossText, 19, true, TextAnchor.MiddleRight, MenuRows.Grey, MenuRows.Hover, false)) RemoveKey();
                    Grey(right - xw - 16f, y, h, SavedText);
                    break;
                }
                default:
                {
                    float pw = MenuRows.ActionWidth(PasteText, k.Value);
                    if (MenuRows.Action(new Rect(right - pw, y, pw, h), PasteText, k.Value, true, TextAnchor.MiddleRight)) PasteKey();
                    float lx = right - pw - 22f;
                    if (bad)
                    {
                        GUIContent why = s == KeyState.Bad ? NotKeyText : s == KeyState.Refused ? RefusedText : NoAnswerText;
                        float ww = MenuRows.Width(why, MenuRows.BandSize, true) + 2f;
                        MenuRows.Text(new Rect(lx - ww, y, ww, h), why, MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Red, true);
                    }
                    else
                    {
                        float gw = MenuRows.ActionWidth(GetKeyText, k.Value);
                        if (MenuRows.Action(new Rect(lx - gw, y, gw, h), GetKeyText, k.Value, true, TextAnchor.MiddleRight)) GetKey();
                    }
                    break;
                }
            }
            return y + h;
        }

        private static void Grey(float right, float y, float h, GUIContent c)
        {
            float w = MenuRows.Width(c, MenuRows.BandSize, false) + 2f;
            MenuRows.Text(new Rect(right - w, y, w, h), c, MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Grey, false);
        }
    }
}
