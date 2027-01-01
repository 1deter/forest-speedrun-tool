using System;
using System.IO;
using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The live connection (T-0490, author 2026-11-28). A runner who wants
    // deter to look at their game presses "Let deter see this game" on the
    // Developer tab's Live session fold (the Practice tab until T-0885);
    // the site gives a 6-character code, the runner tells it
    // to deter, and deter's Claude session drives this game over the test
    // bridge (Modules/BridgeModule), relayed through forest.deter.cloud
    // (Data/LiveLink has the contract). The runner never runs a script:
    // the dev drives, with consent, and the runner can stop it any time.
    //
    // While open, every 0.5 s: GET /in -> the bridge's queue; the bridge's
    // new output -> POST /out; a finished `shot` -> POST /file. The bridge
    // is guarded meanwhile (Data/LiveGuard: the game and its engine only,
    // nothing of the machine). A banner with Stop shows on screen the whole
    // time, F2 window open or not, F5 or not.
    //
    // Ends on Stop (the button, the banner, the optional hotkey), the game
    // closing, 30 min with no command (the site's idle), the site saying
    // the session is gone (410 / 404), or run mode starting. Practice only:
    // run mode refuses it, and it marks the session as practice.
    // ------------------------------------------------------------------
    public sealed class LiveLinkModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Dev; } }

        public override string Id { get { return "livelink"; } }
        public override string DisplayName { get { return "Live session"; } }
        public override bool IsPracticeOnly { get { return true; } }

        private const float PollEvery = 0.5f;
        private const float RequestTimeout = 20f;

        private enum Phase { Closed, Opening, Open }

        private Phase _phase = Phase.Closed;
        private string _code;
        private string _secret;
        private string _inUrl, _outUrl;     // built once a session
        private int _idleSeconds = LiveLink.DefaultIdleSeconds;
        private float _lastCommand;
        private float _nextPoll;
        private int _gen;                  // a new session = a new generation; late answers of an old one are dropped
        private int _commands;

        private bool _inFlight, _outFlight, _fileFlight;
        private int _inGen, _outGen, _fileGen, _openGen;
        private string _unsent;            // output the site has not taken yet
        private string _sending;           // the output in the request in flight
        private int _retries;

        private BridgeModule _bridge;
        private RunUploadModule _upload;

        private WebRequest.Done _onOpen, _onIn, _onOut, _onFile, _onClose;

        // UI text, rebuilt when the state changes (never in OnGUI).
        private static readonly GUIContent TextStart = new GUIContent("Let deter see this game");
        private static readonly GUIContent TipStart = new GUIContent(
            "Opens a live session: deter's tools drive this game through forest.deter.cloud - move the player, read and change game " +
            "values, press keys, take screenshots, read the overlay's log. Only the game: nothing else on the PC. A " +
            "code comes up to give deter; it ends on Stop, when the game closes, or after 30 min with nothing. Marks the session as practice.");
        private static readonly GUIContent TextStop = new GUIContent("Stop");
        private static readonly GUIContent TextOpening = new GUIContent("Opening...");
        private readonly GUIContent _rowText = new GUIContent("");
        private readonly GUIContent _statusText = new GUIContent("");
        private readonly GUIContent _bannerText = new GUIContent("");
        private float _bannerW = -1f;      // measured in OnGUI when the text changes
        private GUIStyle _bannerStyle;

        public bool IsOpen { get { return _phase == Phase.Open; } }

        /// The steps panel deter sends (T-0499; Data/LiveSteps, set by the
        /// bridge's `steps` / `step` / `stepsoff`).
        public readonly LiveSteps Steps = new LiveSteps();

        private int _stepsDrawn = -1;       // the Steps.Version the cached text is for
        private float _stepsW = -1f;        // ... and the width
        private float _stepsScale;            // ... and the scale they were measured at
        private GUIContent[] _stepText = new GUIContent[LiveSteps.MaxSteps];
        private float[] _stepH = new float[LiveSteps.MaxSteps];
        private GUIContent[] _buttonText = new GUIContent[LiveSteps.MaxButtons];
        private GUIStyle _stepStyle;
        private string _replyText = "";
        private static readonly GUIContent TextSend = new GUIContent("Send");

        /// Called by the bridge after a new list arrived.
        public void StepsChanged()
        {
            _stepsDrawn = -1;
            _replyText = "";
            Ctx.Log.LogInfo("Live: deter sent a steps panel, " + Steps.Count + " step(s).");
        }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _bridge = Host.Find<BridgeModule>();
            _upload = Host.Find<RunUploadModule>();
            _onOpen = OnOpen;
            _onIn = OnIn;
            _onOut = OnOut;
            _onFile = OnFile;
            _onClose = OnClose;
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("live.stop", KeyCode.None, "Stop the live session with deter", StopKey);
            map.ForLine("live.stop", delegate { return _phase == Phase.Closed ? "no live session is on" : null; }, null);
            // Held key: read each frame, so its action does nothing.
            map.Add("live.click", KeyCode.LeftAlt, "Hold to click the live steps panel (frees the mouse, holds the player still)", Nothing);
            map.Add("live.done", KeyCode.None, "Answer the current live step with its first button (Done)", DoneKey);
            map.Add("live.reply", KeyCode.None, "Type a reply to deter (frees the mouse, holds the player still; Enter sends, Esc cancels)", ReplyKey);
            for (int i = 0; i < map.Bindings.Count; i++)
                if (map.Bindings[i].Id == "live.click") _clickKey = map.Bindings[i];
        }

        // While the steps panel shows the runner plays normally. Holding
        // live.click (default Left Alt) frees the mouse and holds the player,
        // so Done / Can't / Help and the reply box can be clicked; the hold
        // also blocks the game's keys, so a click never swings the held item.
        // While the reply box has focus the hold stays until Enter / Esc even
        // if the key is let go, so typing never leaks (author, 2026-12-01).
        // live.done / live.reply stay as optional unbound keys (T-0499).
        private static void Nothing() { }
        private bool _typing;
        private HotkeyMap.Binding _clickKey;
        private float _hintH;      // measured: a fixed 18 cut the line off (T-2879)
        private string _hintKey;   // the bind's name the hint was built for (by reference)
        private GUIContent _hint;

        private bool ClickKeyHeld
        {
            get
            {
                return Host.Hotkeys.IsHeld(_clickKey);   // a pair only with its held key (T-0777)
            }
        }
        private bool _replyMode, _focusReply;
        private const string ReplyControl = "LiveReply";

        public override bool HoldsPlayer { get { return _phase == Phase.Open && Steps.Active && (_replyMode || _typing || ClickKeyHeld); } }
        public override bool WantsMouse { get { return HoldsPlayer; } }

        private void DoneKey()
        {
            if (_phase != Phase.Open || !Steps.Active) { Ctx.Notice.Show("No live steps panel is open.", 3f); return; }
            Answer(Steps[Steps.Current].Buttons[0]);
        }

        private void ReplyKey()
        {
            if (_phase != Phase.Open || !Steps.Active) { Ctx.Notice.Show("No live steps panel is open.", 3f); return; }
            if (_replyMode) { LeaveReply(); return; }
            _replyMode = true;
            _focusReply = true;
        }

        private void LeaveReply()
        {
            _replyMode = false;
            _typing = false;
            _focusReply = false;
            GUIUtility.keyboardControl = 0;
        }

        private void StopKey()
        {
            if (_phase != Phase.Closed) Stop("Stop key");
        }

        private string BaseUrl
        {
            get
            {
                string u = _upload != null ? _upload.SiteUrl : null;
                return string.IsNullOrEmpty(u) ? SiteProtocol.DefaultUrl : u;
            }
        }

        // ------------------------------------------------------------------
        // Start and stop

        private void OpenSession()
        {
            if (_phase != Phase.Closed) return;
            if (Ctx.Run.Refuse("bridge", "a live session"))
            {
                SetStatus(Ctx.Run.RefusedText("A live session"));
                return;
            }
            if (_bridge == null) { SetStatus("The test bridge is missing, so a live session cannot run."); return; }
            _phase = Phase.Opening;
            _gen++;
            _openGen = _gen;
            SetStatus("");
            Ctx.Log.LogInfo("Live: opening a session at " + BaseUrl + ".");
            Ctx.Runner.StartCoroutine(WebRequest.Send("POST", LiveLink.OpenUrl(BaseUrl), null, null, null, RequestTimeout, _onOpen));
            RebuildText();
        }

        private void OnOpen(long code, string body, string error)
        {
            if (_openGen != _gen || _phase != Phase.Opening) return;
            string c, s, why;
            int idle;
            if (LiveLink.Classify(code) != LiveLink.Answer.Ok)
            {
                _phase = Phase.Closed;
                string reason = code == 0 ? (error ?? "no answer") : "the site answered " + code;
                Ctx.Log.LogInfo("Live: could not open a session - " + reason + ".");
                SetStatus("Could not open a live session: " + reason + ". Try again in a moment.");
                RebuildText();
                return;
            }
            if (!LiveLink.ParseOpen(body, out c, out s, out idle, out why))
            {
                _phase = Phase.Closed;
                Ctx.Log.LogInfo("Live: could not open a session - " + why + ".");
                SetStatus("Could not open a live session: " + why + ".");
                RebuildText();
                return;
            }

            _code = c;
            _secret = s;
            _idleSeconds = idle;
            _inUrl = LiveLink.InUrl(BaseUrl);
            _outUrl = LiveLink.OutUrl(BaseUrl);
            _phase = Phase.Open;
            _lastCommand = Time.unscaledTime;
            _nextPoll = 0f;
            _commands = 0;
            _retries = 0;
            _unsent = _sending = null;
            _inFlight = _outFlight = _fileFlight = false;
            Steps.Clear();
            Ctx.Practice.Mark("live session");
            _bridge.RemoteActive = true;
            Ctx.Log.LogInfo("Live: session open, code " + _code + ", ends after " + (_idleSeconds / 60) + " min with no command.");
            Ctx.Notice.Show("Live session open - give deter the code " + _code + ". Stop ends it.", 8f);
            RebuildText();
        }

        /// Ends the session; `why` goes in the log and on screen.
        private void Stop(string why)
        {
            End(why, true);
        }

        private void End(string why, bool tellSite)
        {
            if (_phase == Phase.Closed) return;
            Phase was = _phase;
            string secret = _secret;
            _phase = Phase.Closed;
            _gen++;
            if (_bridge != null) _bridge.RemoteActive = false;
            _code = _secret = null;
            _unsent = _sending = null;
            Steps.Clear();
            _replyMode = _focusReply = false;
            if (was == Phase.Open && tellSite && secret != null)
                Ctx.Runner.StartCoroutine(WebRequest.Send("POST", LiveLink.CloseUrl(BaseUrl), null, null, secret, RequestTimeout, _onClose));
            Ctx.Log.LogInfo("Live: session ended (" + why + "), " + _commands + " command(s) run.");
            SetStatus("The live session ended: " + why + ".");
            Ctx.Notice.Show("Live session with deter ended (" + why + ").", 6f);
            RebuildText();
        }

        private void OnClose(long code, string body, string error)
        {
            // Nothing to do: the session is over here either way, and the
            // site drops it after its idle time if this did not arrive.
        }

        public override void Shutdown()
        {
            if (_phase != Phase.Open) return;
            // The game is closing: no frame will run a coroutine, so the
            // close request is sent by hand (its first step sends it).
            try
            {
                System.Collections.IEnumerator e = WebRequest.Send("POST", LiveLink.CloseUrl(BaseUrl), null, null, _secret, 5f, _onClose);
                e.MoveNext();
            }
            catch (Exception) { }
            Ctx.Log.LogInfo("Live: session ended (the game closed), " + _commands + " command(s) run.");
            _phase = Phase.Closed;
            if (_bridge != null) _bridge.RemoteActive = false;
        }

        // ------------------------------------------------------------------
        // The relay

        public override void Tick()
        {
            if (_phase != Phase.Open) return;
            float now = Time.unscaledTime;
            if (!Steps.Active) _replyMode = _typing = false;

            if (Ctx.Run.Active) { Stop("run mode started"); return; }
            if (LiveLink.IdleOver(now, _lastCommand, _idleSeconds) && !_bridge.RemoteBusy)
            {
                Stop((_idleSeconds / 60) + " min with no command");
                return;
            }

            if (now < _nextPoll) return;
            _nextPoll = now + PollEvery;

            if (!_inFlight)
            {
                _inFlight = true;
                _inGen = _gen;
                Ctx.Runner.StartCoroutine(WebRequest.Send("GET", _inUrl, null, null, _secret, RequestTimeout, _onIn));
            }

            // A finished screenshot goes up before the output that names
            // it is done, so the reply's close line means the file is there.
            if (!_fileFlight)
            {
                string shot = _bridge.TakeReadyShot();
                if (shot != null) SendShot(shot);
            }

            string fresh = _bridge.TakeRemoteOutput();
            if (fresh != null)
            {
                _unsent = _unsent == null ? fresh : _unsent + fresh;
                _unsent = LiveLink.KeepNewest(_unsent, LiveLink.MaxUnsentBytes);   // bytes, not chars
            }
            if (!_outFlight && !_fileFlight && _unsent != null)
            {
                // At most MaxPostBytes a post (the site caps one at 256 KB);
                // the rest goes on the next polls.
                string rest;
                _sending = LiveLink.NextChunk(_unsent, LiveLink.MaxPostBytes, out rest);
                _unsent = rest;
                _outFlight = true;
                _outGen = _gen;
                Ctx.Runner.StartCoroutine(WebRequest.Send("POST", _outUrl, Encoding.UTF8.GetBytes(_sending),
                                                          "text/plain; charset=utf-8", _secret, RequestTimeout, _onOut));
            }
        }

        private void OnIn(long code, string body, string error)
        {
            if (_inGen != _gen) return;
            _inFlight = false;
            if (_phase != Phase.Open) return;
            if (!Answered(code, error, "reading commands")) return;
            if (string.IsNullOrEmpty(body)) return;
            int n = _bridge.RemoteEnqueue(body);
            if (n > 0)
            {
                _commands += n;
                _lastCommand = Time.unscaledTime;
                RebuildText();
            }
        }

        private void OnOut(long code, string body, string error)
        {
            if (_outGen != _gen) return;
            _outFlight = false;
            if (_phase != Phase.Open) return;
            LiveLink.Answer a = LiveLink.Classify(code);
            if (a == LiveLink.Answer.Retry)
            {
                // Sent again next poll, ahead of anything newer.
                _unsent = _unsent == null ? _sending : _sending + _unsent;
            }
            _sending = null;
            Answered(code, error, "sending output");
        }

        private void SendShot(string path)
        {
            string name = LiveLink.ShotName(Path.GetFileName(path));
            string url = LiveLink.FileUrl(BaseUrl, name);
            byte[] png;
            try
            {
                FileInfo fi = new FileInfo(path);
                if (url == null || fi.Length > LiveLink.MaxFileBytes)
                {
                    Ctx.Log.LogInfo("Live: screenshot " + Path.GetFileName(path) + " not sent (" +
                                    (url == null ? "its name" : "over 4 MB") + ").");
                    return;
                }
                png = File.ReadAllBytes(path);
            }
            catch (Exception ex)
            {
                Ctx.Log.LogInfo("Live: screenshot " + Path.GetFileName(path) + " not sent (" + ex.Message + ").");
                return;
            }
            _fileFlight = true;
            _fileGen = _gen;
            Ctx.Log.LogInfo("Live: sending screenshot " + name + " (" + (png.Length / 1024) + " KB).");
            Ctx.Runner.StartCoroutine(WebRequest.Send("POST", url, png, "image/png", _secret, 60f, _onFile));
        }

        private void OnFile(long code, string body, string error)
        {
            if (_fileGen != _gen) return;
            _fileFlight = false;
            if (_phase != Phase.Open) return;
            Answered(code, error, "sending a screenshot");
        }

        /// True for a 2xx. Ends the session when the site says it is gone
        /// or will never take this; counts the rest as a retry.
        private bool Answered(long code, string error, string what)
        {
            LiveLink.Answer a = LiveLink.Classify(code);
            if (a == LiveLink.Answer.Ok)
            {
                if (_retries > 0)
                {
                    Ctx.Log.LogInfo("Live: the site answers again after " + _retries + " failed request(s).");
                    _retries = 0;
                    SetStatus("");
                }
                return true;
            }
            if (a == LiveLink.Answer.Closed) { End("the site closed it", false); return false; }
            if (a == LiveLink.Answer.TooLarge)
            {
                // That one body is dropped; the session goes on.
                Ctx.Log.LogInfo("Live: " + what + " was too large for the site (413), dropped it.");
                return false;
            }
            if (a == LiveLink.Answer.Refused) { Stop("the site refused " + what + " (" + code + ")"); return false; }
            if (_retries++ == 0)
            {
                Ctx.Log.LogInfo("Live: " + what + " failed (" + (code == 0 ? error ?? "no answer" : "answer " + code) + "), retrying.");
                SetStatus("The site is not answering - retrying.");
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Text

        private void SetStatus(string text)
        {
            _statusText.text = text ?? "";
        }

        private void RebuildText()
        {
            if (_phase == Phase.Open)
            {
                _rowText.text = "Live session with deter - code " + _code + ". Give deter this code; Stop ends it. " +
                                _commands + " command(s) so far.";
                _bannerText.text = "Live session with deter (code " + _code + ")";
            }
            else
            {
                _rowText.text = "";
                _bannerText.text = "";
            }
            _bannerW = -1f;
        }

        // ------------------------------------------------------------------
        // Drawing

        /// The Developer tab's Live session fold (T-0885; was the Practice
        /// tab's row); returns the y after it.
        public float DrawRow(float x, float y, float w)
        {
            if (_phase == Phase.Open)
            {
                Rect stop = new Rect(x, y, 80, 24);
                if (UiKit.PrimaryButton(stop, TextStop)) Stop("Stop pressed");
                float h = Mathf.Max(26f, UiText.Draw(x + 88, y + 2, w - 88, _rowText));
                y += h;
            }
            else
            {
                Rect start = new Rect(x, y, 190, 24);
                GUI.enabled = _phase == Phase.Closed;
                if (WinPx.Button(start, _phase == Phase.Opening ? TextOpening : TextStart)) OpenSession();
                GUI.enabled = true;
                UiKit.Hint(start, TipStart);
                y += 26f;
            }
            y += UiText.Draw(x, y, w, _statusText);
            return y + 4f;
        }

        // The banner: on screen for the whole session, under F5 too (the
        // runner always sees that someone is driving).
        public override void DrawScreenAlways()
        {
            if (_phase != Phase.Open) return;
            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try { DrawBanner(); if (Steps.Active) DrawSteps(); }
            finally { GUI.matrix = outer; }
        }

        private const float StepsW = 400f, StepsPad = 8f;
        private static readonly Color StepNow = new Color(1f, 0.9f, 0.4f);
        private static readonly Color StepDone = new Color(0.6f, 0.9f, 0.6f);
        private static readonly Color StepLater = new Color(0.8f, 0.8f, 0.8f);

        // The steps panel, pinned under the banner: a numbered list, the
        // current step highlighted, its answer buttons and a reply field.
        // The text is rebuilt when the list, the current step, the width,
        // the scale or the click key changes, never per frame.
        private void DrawSteps()
        {
            if (_stepStyle == null)
            {
                _stepStyle = UiKit.Style(GUI.skin.label);
                _stepStyle.alignment = TextAnchor.UpperLeft;
                _stepStyle.wordWrap = true;
            }
            UiScale ui = Host.Hud.Settings.Scale();
            float w = Mathf.Min(StepsW, ui.VW - 16f);
            float inner = w - StepsPad * 2f;
            // The line that says how to click: the bound key's name (nothing when it is unbound).
            string hk = _clickKey != null ? _clickKey.Name : "";
            float scale = GUI.matrix.m00;   // the letters' height in these units is another at each window size
            if (_stepsDrawn != Steps.Version || _stepsW != w || _stepsScale != scale || !ReferenceEquals(_hintKey, hk))
            {
                _stepsDrawn = Steps.Version;
                _stepsW = w;
                _stepsScale = scale;
                _hintKey = hk;
                _hint = new GUIContent("Hold " + hk + " to click");
                _hintH = hk.Length > 0 ? CrispText.CalcHeight(_stepStyle, _hint, inner) + 2f : 0f;
                for (int i = 0; i < Steps.Count; i++)
                {
                    LiveSteps.Step st = Steps[i];
                    string t = (i + 1) + ". " + st.Text + (st.Answer != null ? "  (" + st.Answer + ")" : "");
                    if (_stepText[i] == null) _stepText[i] = new GUIContent(t); else _stepText[i].text = t;
                    _stepH[i] = CrispText.CalcHeight(_stepStyle, _stepText[i], inner) + 2f;
                }
                LiveSteps.Step cur = Steps[Steps.Current];
                for (int b = 0; b < LiveSteps.MaxButtons; b++)
                {
                    string label = b < cur.Buttons.Length ? cur.Buttons[b] : null;
                    if (label == null) { _buttonText[b] = null; continue; }
                    if (_buttonText[b] == null) _buttonText[b] = new GUIContent(label); else _buttonText[b].text = label;
                }
            }

            float listH = 0f;
            for (int i = 0; i < Steps.Count; i++) listH += _stepH[i];
            const float rowH = 26f;
            float h = StepsPad + listH + 4f + rowH + rowH + _hintH + StepsPad;
            Rect box = new Rect(Mathf.Max(0f, (ui.VW - w) * 0.5f), 38f, w, h);
            WinPx.Box(box, GUIContent.none, UiKit.WidgetCard);
            WinPx.Box(box, GUIContent.none, UiKit.Outline);

            float y = box.y + StepsPad;
            for (int i = 0; i < Steps.Count; i++)
            {
                LiveSteps.Step st = Steps[i];
                _stepStyle.normal.textColor = i == Steps.Current ? StepNow : (st.Answer != null ? StepDone : StepLater);
                CrispText.Label(new Rect(box.x + StepsPad, y, inner, _stepH[i]), _stepText[i], _stepStyle);
                y += _stepH[i];
            }
            y += 4f;

            // The current step's answers.
            float bx = box.x + StepsPad;
            for (int b = 0; b < LiveSteps.MaxButtons; b++)
            {
                if (_buttonText[b] == null) continue;
                float bw = Mathf.Max(60f, CrispText.CalcSize(_stepStyle, _buttonText[b]).x + 16f);
                if (WinPx.Button(new Rect(bx, y, bw, rowH - 2f), _buttonText[b])) Answer(Steps[Steps.Current].Buttons[b]);
                bx += bw + 6f;
            }
            y += rowH;

            // An optional typed reply (click the box, or the live.reply key);
            // Enter sends, Esc cancels; the panel already holds the player and
            // frees the cursor.
            float sendW = 56f;
            Event e = Event.current;
            bool typing = _replyMode || GUI.GetNameOfFocusedControl() == ReplyControl;
            if (e.type != EventType.Layout) _typing = GUI.GetNameOfFocusedControl() == ReplyControl;
            if (typing || _typing) Host.Hotkeys.HoldTyping();   // a letter typed here fires no hotkey (author, 2026-12-13)
            if (typing && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape) { LeaveReply(); e.Use(); }
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { SendReply(); e.Use(); }
            }
            GUI.SetNextControlName(ReplyControl);
            _replyText = WinPx.TextField(new Rect(box.x + StepsPad, y, inner - sendW - 6f, rowH - 2f), _replyText, LiveSteps.MaxReply);
            if (_focusReply && e.type == EventType.Repaint) { _focusReply = false; GUI.FocusControl(ReplyControl); }
            if (WinPx.Button(new Rect(box.xMax - StepsPad - sendW, y, sendW, rowH - 2f), TextSend)) SendReply();
            y += rowH;

            if (hk.Length > 0) CrispText.Label(new Rect(box.x + StepsPad, y, inner, _hintH), _hint, _stepStyle);
        }

        private void Answer(string button)
        {
            int n = Steps.Current + 1;
            string line = Steps.Answer(button);
            if (line == null || _bridge == null) return;
            _bridge.RemoteSay(line);
            _lastCommand = Time.unscaledTime;
            Ctx.Log.LogInfo("Live: runner answered step " + n + " with " + button + ".");
        }

        private void SendReply()
        {
            string line = Steps.Reply(_replyText);
            if (line == null || _bridge == null) return;
            _bridge.RemoteSay(line);
            _replyText = "";
            LeaveReply();
            _lastCommand = Time.unscaledTime;
            Ctx.Log.LogInfo("Live: runner sent a typed reply (" + line.Length + " chars).");
        }

        private void DrawBanner()
        {
            if (_bannerStyle == null)
            {
                _bannerStyle = UiKit.Style(GUI.skin.label);
                _bannerStyle.alignment = TextAnchor.MiddleLeft;
                _bannerStyle.normal.textColor = Color.white;
            }
            if (_bannerW < 0f) _bannerW = CrispText.CalcSize(_bannerStyle, _bannerText).x;
            UiScale ui = Host.Hud.Settings.Scale();
            const float stopW = 60f, pad = 8f, h = 30f;
            float w = _bannerW + stopW + pad * 3f;
            Rect box = new Rect(Mathf.Max(0f, (ui.VW - w) * 0.5f), 4f, w, h);
            WinPx.Box(box, GUIContent.none, UiKit.WidgetCard);
            WinPx.Box(box, GUIContent.none, UiKit.Outline);
            CrispText.Label(new Rect(box.x + pad, box.y, _bannerW + 2f, h), _bannerText, _bannerStyle);
            if (UiKit.PrimaryButton(new Rect(box.xMax - pad - stopW, box.y + 4f, stopW, h - 8f), TextStop)) Stop("Stop pressed on the banner");
        }
    }
}
