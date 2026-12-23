using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The send box (docs/mocks/T-1010.html rev 2: SEND BOX .. NOT SENT: KEY, and the Runs tab's SEND BOX):
    // the first-start / delete box's form, drawn by the main window in the menu's units (1.35 px a unit at
    // 1080p), alone over the game from the finish panel's key or over the menu from the Runs tab.
    public sealed partial class SrcSendModule
    {
        /// What one send is about: the run, as the finish panel or the Runs tab knows it.
        public sealed class RunToSend
        {
            public string AttemptId = "";
            public string Source = "";        // RunCategory.Source
            public string Category = "";      // its name, as the box shows it
            public string Difficulty = "";    // "" = no row
            public long TimerMs;
            public string Time = "";          // as the panel shows it
            public string Day = "";           // yyyy-MM-dd, UTC
        }

        private readonly SrcBox _box = new SrcBox();
        private RunToSend _run;
        private bool _boxOpen, _boxAlone;

        public bool BoxOpen { get { return _boxOpen; } }
        public bool BoxAlone { get { return _boxOpen && _boxAlone; } }

        /// Whether a run can be offered the send: the tick, the key, a speedrun.com category, a valid run.
        public bool Offers(string source, bool valid) { return SrcSend.Offered(_send != null && _send.Value, KeySaved, source, valid); }

        /// Opens the box for `run`; `alone`: from the finish panel's key, over the game (the window opens, paused).
        public void Open(RunToSend run, bool alone)
        {
            if (_boxOpen || run == null) return;
            if (!Offers(run.Source, true))
            {
                Ctx.Log.LogInfo("SrcSend: the box not opened - " + (!KeySaved ? "no key saved" : !_send.Value ? "sending is off" : "not a speedrun.com category") + ".");
                return;
            }
            // F2 closed the box with this run's send under way: it opens on that send, not to make a second one
            bool sending = _sending.Contains(run.AttemptId);
            if (sending && (_run == null || _run.AttemptId != run.AttemptId))
            {
                Ctx.Log.LogInfo("SrcSend: the box not opened - this run is being sent.");
                return;
            }
            if (!sending)
            {
                _run = run;
                SentRun before = SentOf(run.AttemptId);
                _box.Reset(before != null ? before.Video : "");   // SEND AGAIN: the old link in it
            }
            _boxOpen = true;
            _boxAlone = alone;
            _built = -1;
            Ctx.Log.LogInfo("SrcSend: box opened (" + (alone ? "the finish panel" : "the Runs tab") + ") for " + run.Category + " " + run.Time + ".");
            if (alone && _main != null)
            {
                _main.OpenForBox();
                if (!_main.PanelOpen)
                {
                    _boxOpen = false;
                    Ctx.Log.LogInfo("SrcSend: box closed - the window could not open here.");
                }
            }
        }

        public bool LeaveBox(string by)
        {
            if (!_boxOpen) return false;
            if (!_box.CanLeave) return false;   // BACK waits while sending (mock SENDING)
            _boxOpen = false;
            Ctx.Log.LogInfo("SrcSend: box closed (" + by + ")" + (_box.State == SrcBoxState.Sent ? "." : ", nothing sent."));
            return true;
        }

        // BACK's click: as ESC; alone, the window goes with it (and the pause F2's open made).
        private void Back(string by)
        {
            bool alone = _boxAlone;
            if (LeaveBox(by) && alone && _main != null) _main.CloseForBox(by);
        }

        public void BoxKeys()
        {
            if (!_boxOpen) return;
            Event e = Event.current;
            if (e == null) return;
            // IMGUI's own paste command (Ctrl V / Cmd V turned into one), and the key itself
            if ((e.type == EventType.ValidateCommand || e.type == EventType.ExecuteCommand) && e.commandName == "Paste")
            {
                if (e.type == EventType.ExecuteCommand) PasteLink();
                e.Use();
                return;
            }
            if (e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.V && (e.control || e.command)) { e.Use(); PasteLink(); return; }
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.Use(); Enter(); }
        }

        private void PasteLink()
        {
            if (!_box.Paste(GUIUtility.systemCopyBuffer)) return;
            Ctx.Log.LogInfo("SrcSend: CTRL V - " + (_box.State == SrcBoxState.Link ? "the video link " + SrcSend.ShownLink(_box.Video) : "not a link") + ".");
        }

        private void Enter()
        {
            switch (_box.State)
            {
                case SrcBoxState.Link:
                case SrcBoxState.NotSent:
                    Send();
                    break;
                case SrcBoxState.Sent:
                    OpenSent();
                    break;
                case SrcBoxState.KeyBad:
                    ToSettings();
                    break;
            }
        }

        private void OpenSent()
        {
            string url = SrcSend.RunPage(_box.RunId, _box.Weblink);
            if (url.Length == 0) return;
            try { Application.OpenURL(url); Ctx.Log.LogInfo("SrcSend: the sent run opened on speedrun.com."); }
            catch (Exception ex) { Ctx.Log.LogWarning("SrcSend: the sent run not opened - " + ex.Message); }
        }

        // A key speedrun.com no longer takes: Settings, on the Key row (mock NOT SENT: KEY).
        private void ToSettings()
        {
            _boxOpen = false;
            Ctx.Log.LogInfo("SrcSend: box closed - to Settings for the key.");
            if (_main != null) _main.OpenTabAt(SettingsModule.TabId, Ctx.Settings.PageOf(KeyRowId), KeyRowId);
        }

        // --- the send: the game, the category's variables, then POST /runs ---

        private readonly List<string> _sending = new List<string>();   // the attempts whose send has no answer yet
        private string _gameAnswer;
        private readonly Dictionary<string, string> _varAnswers = new Dictionary<string, string>();

        private void Send()
        {
            if (_run == null || !KeySaved || !_box.Begin()) return;
            Ctx.Log.LogInfo("SrcSend: sending " + _run.Category + " " + _run.Time + " to speedrun.com.");
            _sending.Add(_run.AttemptId);
            Ctx.Runner.StartCoroutine(SendNow(_run, _box.Video, _key.Value));
        }

        private IEnumerator SendNow(RunToSend run, string video, string key)
        {
            string cat, value;
            SrcSend.SplitSource(run.Source, out cat, out value);
            long code = 0; string body = null, error = null;
            if (_gameAnswer == null)
            {
                yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SrcSend.GameUrl, null, null, null, Timeout,
                    delegate(long c, string b, string e) { code = c; body = b; error = e; }));
                if (code == 200) _gameAnswer = body;
            }
            string vars;
            if (value.Length > 0 && !_varAnswers.TryGetValue(cat, out vars))
            {
                code = 0; body = null;
                yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SrcSend.VariablesUrl(cat), null, null, null, Timeout,
                    delegate(long c, string b, string e) { code = c; body = b; error = e; }));
                if (code == 200) _varAnswers[cat] = body;
            }
            _varAnswers.TryGetValue(cat, out vars);
            string why;
            SrcSend.Plan plan = SrcSend.Resolve(run.Source, _gameAnswer, vars, out why);
            if (plan == null)
            {
                bool none = why == "no answer";
                Done(run, video, new SrcSend.Answer { Kind = none ? SrcSend.Outcome.NoAnswer : SrcSend.Outcome.Refused, Reason = none ? SrcSend.NoAnswerWords : why });
                yield break;
            }
            byte[] post = Encoding.UTF8.GetBytes(SrcSend.Body(plan, run.TimerMs, run.Day, video));
            code = 0; body = null; error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("POST", SrcSend.RunsUrl, post, "application/json", null, Timeout,
                new[] { SrcSend.KeyHeader, key }, null, delegate(long c, string b, string e, string h) { code = c; body = b; error = e; }));
            Done(run, video, SrcSend.Read(code, body, error));
        }

        private void Done(RunToSend run, string video, SrcSend.Answer a)
        {
            _sending.Remove(run.AttemptId);
            if (ReferenceEquals(run, _run)) _box.Answered(a);
            if (a.Kind == SrcSend.Outcome.Sent)
            {
                _sent.Add(new SentRun { AttemptId = run.AttemptId, SrcRunId = a.RunId, Weblink = a.Weblink, Status = SrcSend.Waiting, Video = video, CheckedMs = NowMs() });
                SaveSent();
                Ctx.Log.LogInfo("SrcSend: sent - speedrun.com run " + a.RunId + ", awaiting verification.");
            }
            else Ctx.Log.LogWarning("SrcSend: not sent - " + a.Reason + ".");
            // a key speedrun.com no longer takes is dropped, so Settings and a restart say so (checker, T-1010)
            if (a.Kind == SrcSend.Outcome.KeyBad && KeySaved)
            {
                _key.Value = "";
                _keyState = KeyState.Refused;
                Ctx.Log.LogInfo("SrcSend: the key speedrun.com refused was removed from this PC.");
            }
        }

        // --- drawing, in the menu's units (the mock's px / 1.35) ---

        private const float K = 1.35f;
        private const float BoxW = 760f / K, Pad = 32f / K, TitleH = 28f / K, TitleGap = 14f / K, RowH = 44f / K,
                            AnsGap = 18f / K, AnsH = 22f / K, FootGap = 26f / K, FootH = 22f / K;
        private static readonly Color Dimmed = new Color(0.79f, 0.79f, 0.79f, 1f);    // the mock's #c9c9c9
        private static readonly Color CapDim = new Color(0.47f, 0.47f, 0.47f, 1f);    // #777
        private static readonly Color Off = new Color(0.33f, 0.33f, 0.33f, 1f);       // #555
        private static readonly Color Shade = new Color(0f, 0f, 0f, 0.72f);

        private static readonly GUIContent SendTitle = new GUIContent("Send to speedrun.com"), SentTitle = new GUIContent("Sent to speedrun.com");
        private static readonly GUIContent NoDraft = new GUIContent("NO DRAFT, GOES TO VERIFICATION"), Awaiting = new GUIContent("AWAITING VERIFICATION");
        private static readonly GUIContent CategoryL = new GUIContent("Category"), DifficultyL = new GUIContent("Difficulty"), TimeL = new GUIContent("Time"),
                                           DateL = new GUIContent("Date"), VideoL = new GUIContent("Video");
        private static readonly GUIContent CtrlV = new GUIContent("CTRL V"), Enter_ = new GUIContent("ENTER"), Esc = new GUIContent("ESC");
        private static readonly GUIContent BackW = new GUIContent("BACK"), SendW = new GUIContent("SEND"), SendingW = new GUIContent("SENDING"),
                                           TryW = new GUIContent("TRY AGAIN"), OpenW = new GUIContent("OPEN ON SPEEDRUN.COM"), SettingsW = new GUIContent("SETTINGS");
        private static readonly GUIContent NotLinkW = new GUIContent("NOT A LINK"), NotSentW = new GUIContent("NOT SENT"), Caret = new GUIContent("|");

        private readonly GUIContent _cat = new GUIContent(""), _diff = new GUIContent(""), _time = new GUIContent(""), _day = new GUIContent(""),
                                    _link = new GUIContent(""), _reason = new GUIContent("");
        private int _built = -1;
        private float _builtK, _builtW;

        private float _reasonH = AnsH;

        // The texts when the box's state, the scale or the width changes; `iw`: the box's inner width.
        private void Build(float iw)
        {
            float linkRoom = iw * 0.6f;
            if (_built == _box.Version && _builtK == WinPx.K && _builtW == linkRoom) return;
            _built = _box.Version; _builtK = WinPx.K; _builtW = linkRoom;
            _cat.text = _run != null ? _run.Category.ToUpperInvariant() : "";
            _diff.text = _run != null ? _run.Difficulty.ToUpperInvariant() : "";
            _time.text = _run != null ? _run.Time : "";
            _day.text = _run != null ? _run.Day : "";
            string shown = _box.State == SrcBoxState.NotLink ? _box.Pasted : SrcSend.ShownLink(_box.Video);
            _link.text = SrcSend.CutStart(shown, linkRoom, LinkWidth);
            // the reason cut to the two lines it may take beside NOT SENT
            float room = iw - (MenuRows.Width(NotSentW, 13, true) + 2f) - 12f;
            string reason = _box.Reason ?? "";
            _reason.text = reason;
            GUIStyle wrap = MenuRows.Wrap(12);
            float one = WinPx.CalcHeight(wrap, Caret, room), two = one * 2f + 1f;
            while (reason.Length > 4 && WinPx.CalcHeight(wrap, _reason, room) > two)
            {
                reason = reason.Substring(0, reason.Length - 4).TrimEnd();
                _reason.text = reason + "...";
            }
            _reasonH = Mathf.Max(AnsH, WinPx.CalcHeight(wrap, _reason, room));
        }

        private float LinkWidth(string s) { _measure.text = s; return MenuRows.Width(_measure, 13, true); }
        private readonly GUIContent _measure = new GUIContent("");

        private float BoxHeight(int rows, bool answer)
        {
            return Pad + TitleH + TitleGap + rows * RowH + (answer ? AnsGap + AnsH : 0f) + FootGap + FootH + Pad;
        }

        public void DrawBox(float w, float h)
        {
            if (!_boxOpen) return;
            SrcBoxState s = _box.State;
            bool sent = s == SrcBoxState.Sent, sending = s == SrcBoxState.Sending;
            bool answer = s == SrcBoxState.NotSent || s == SrcBoxState.KeyBad;
            bool diff = _run != null && _run.Difficulty.Length > 0;
            int rows = diff ? 5 : 4;
            float bw = Mathf.Min(BoxW, w - 20f);
            Build(bw - Pad * 2f);
            float bh = BoxHeight(rows, answer) + (answer ? _reasonH - AnsH : 0f);
            float bx = Mathf.Floor((w - bw) * 0.5f), by = Mathf.Floor(Mathf.Min(h * 250f / 1080f, Mathf.Max(0f, h - bh - 8f)));
            Rect box = new Rect(bx, by, bw, bh);

            MenuRows.Fill(new Rect(0f, 0f, w, h), Shade);
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);
            float x = bx + Pad, iw = bw - Pad * 2f, right = x + iw, y = by + Pad;

            // the title, and beside it no draft / AWAITING VERIFICATION
            GUIContent title = sent ? SentTitle : SendTitle;
            float tw = MenuRows.Width(title, 18, false) + 2f;
            MenuRows.Text(new Rect(x, y, tw, TitleH), title, 18, TextAnchor.MiddleLeft, MenuRows.White, false);
            GUIContent tag = sent ? Awaiting : NoDraft;
            MenuRows.Text(new Rect(x + tw + 16f / K, y + 2f, iw - tw, TitleH), tag, MenuRows.BandSize, TextAnchor.MiddleLeft, sent ? MenuRows.Yellow : MenuRows.Grey, true);
            y += TitleH + TitleGap;

            Color label = sent ? Dimmed : MenuRows.White;
            y = Row(x, y, iw, CategoryL, _cat, label, true);
            if (diff) y = Row(x, y, iw, DifficultyL, _diff, label, false);
            y = Row(x, y, iw, TimeL, _time, label, false);
            y = Row(x, y, iw, DateL, _day, label, false);
            y = VideoRow(x, y, iw, s, label);

            if (answer)
            {
                y += AnsGap;
                float nw = MenuRows.Width(NotSentW, 13, true) + 2f;
                MenuRows.Text(new Rect(x, y, nw, AnsH), NotSentW, 13, TextAnchor.MiddleLeft, MenuRows.Red, true);
                // speedrun.com's words, two lines at most (mock NOT SENT), wrapped beside NOT SENT
                MenuRows.TextWrapped(new Rect(x + nw + 12f, y + 2f, iw - nw - 12f, _reasonH), _reason, 12, Dimmed);
                y += _reasonH;
            }

            // the foot: ESC BACK at the left (waits while sending), the action at the right
            y += FootGap;
            float cy = y + FootH * 0.5f;
            float kw = MenuRows.Width(Esc, MenuRows.CapSize, false) + 12f, bwd = MenuRows.Width(BackW, 13, false) + 2f;
            Rect back = new Rect(x, y - 4f, kw + 10f + bwd, FootH + 8f);
            Color bt = sending ? Off : MenuRows.Hot(back) ? MenuRows.Hover : MenuRows.White;
            MenuRows.KeyCap(x, cy, Esc, bt, MenuRows.CapSize);
            MenuRows.Text(new Rect(x + kw + 10f, y, bwd, FootH), BackW, 13, TextAnchor.MiddleLeft, bt, false);
            if (!sending && MenuRows.Click(back)) Back("BACK");

            if (sending)
            {
                float sw = MenuRows.Width(SendingW, 13, true) + 2f;
                MenuRows.Text(new Rect(right - sw, y, sw, FootH), SendingW, 13, TextAnchor.MiddleRight, Dimmed, true);
                return;
            }
            GUIContent act = sent ? OpenW : s == SrcBoxState.NotSent ? TryW : s == SrcBoxState.KeyBad ? SettingsW : SendW;
            bool live = s != SrcBoxState.NoLink && s != SrcBoxState.NotLink;
            bool yellow = s == SrcBoxState.Link || s == SrcBoxState.NotSent;
            float ew = MenuRows.Width(Enter_, MenuRows.CapSize, false) + 12f, aw = MenuRows.Width(act, 13, true) + 2f;
            Rect go = new Rect(right - aw - 12f - ew, y - 4f, aw + 12f + ew, FootH + 8f);
            bool hot = live && MenuRows.Hot(go);
            Color at = !live ? Off : hot ? MenuRows.Hover : yellow ? MenuRows.Yellow : MenuRows.White;
            MenuRows.KeyCap(go.x, cy, Enter_, at, MenuRows.CapSize);
            MenuRows.Text(new Rect(go.x + ew + 12f, y, aw, FootH), act, 13, TextAnchor.MiddleLeft, at, true);
            if (live && MenuRows.Click(go)) Enter();
        }

        // A row: the label left, its value dim at the right (capitals), a rule above but the first's.
        private float Row(float x, float y, float w, GUIContent l, GUIContent v, Color label, bool first)
        {
            if (!first) MenuRows.Fill(new Rect(x, y, w, MenuRows.Px), MenuRows.Line);
            MenuRows.Text(new Rect(x, y, w * 0.4f, RowH), l, MenuRows.LabelSize, TextAnchor.MiddleLeft, label, false);
            MenuRows.Text(new Rect(x + w * 0.3f, y, w * 0.7f, RowH), v, 13, TextAnchor.MiddleRight, Dimmed, false);
            return y + RowH;
        }

        // The Video row: PASTE with its cap; the link white with the yellow caret and a dim CTRL V; NOT A LINK red.
        private float VideoRow(float x, float y, float w, SrcBoxState s, Color label)
        {
            MenuRows.Fill(new Rect(x, y, w, MenuRows.Px), MenuRows.Line);
            bool bad = s == SrcBoxState.NotLink;
            MenuRows.Text(new Rect(x, y, w * 0.3f, RowH), VideoL, MenuRows.LabelSize, TextAnchor.MiddleLeft, bad ? MenuRows.Red : label, false);
            float right = x + w, cy = y + RowH * 0.5f;
            if (s == SrcBoxState.NoLink)
            {
                float pw = MenuRows.Width(PasteText, 13, true) + 2f, kw = MenuRows.Width(CtrlV, MenuRows.CapSize, false) + 12f;
                Rect r = new Rect(right - pw - 9f - kw, y, pw + 9f + kw, RowH);
                bool hot = MenuRows.Hot(r);
                MenuRows.KeyCap(r.x, cy, CtrlV, hot ? MenuRows.Hover : Dimmed, MenuRows.CapSize);
                MenuRows.Text(new Rect(right - pw, y, pw, RowH), PasteText, 13, TextAnchor.MiddleRight, hot ? MenuRows.Hover : MenuRows.White, true);
                if (MenuRows.Click(r)) PasteLink();
                return y + RowH;
            }
            bool done = s == SrcBoxState.Sent || s == SrcBoxState.Sending;
            float cw = done ? 0f : MenuRows.Width(Caret, 13, false) + 1f;
            float lw = MenuRows.Width(_link, 13, true) + 2f;
            if (!done) MenuRows.Text(new Rect(right - cw, y, cw, RowH), Caret, 13, TextAnchor.MiddleLeft, MenuRows.Yellow, false);
            Color lc = bad ? MenuRows.Red : s == SrcBoxState.Sent ? Dimmed : MenuRows.White;
            MenuRows.Text(new Rect(right - cw - lw, y, lw, RowH), _link, 13, TextAnchor.MiddleRight, lc, !bad);
            float lx = right - cw - lw;
            if (bad)
            {
                float ww = MenuRows.Width(NotLinkW, MenuRows.BandSize, true) + 2f;
                MenuRows.Text(new Rect(lx - 13f - ww, y, ww, RowH), NotLinkW, MenuRows.BandSize, TextAnchor.MiddleRight, MenuRows.Red, true);
            }
            else if (!done)
            {
                // a dim CTRL V beside a pasted link (mock rev 1a): it replaces it; a click on it too, the mouse being free
                float kw = MenuRows.Width(CtrlV, MenuRows.CapSize, false) + 12f;
                Rect r = new Rect(lx - 10f - kw, y, kw, RowH);
                MenuRows.KeyCap(r.x, cy, CtrlV, MenuRows.Hot(r) ? MenuRows.Hover : CapDim, MenuRows.CapSize);
                if (MenuRows.Click(r)) PasteLink();
            }
            return y + RowH;
        }
    }
}
