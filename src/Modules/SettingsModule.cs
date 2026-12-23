using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Keybinds and global toggles.
    //
    // Rebinding in game rather than only through the .cfg, because the
    // key you want to change is usually the one you just discovered
    // clashes with something - and at that point you are in the game, not
    // in a text editor. Writes go to the same BepInEx ConfigEntry the file
    // exposes, so both routes stay in sync.
    //
    // Capture uses Event.current during OnGUI rather than polling Input,
    // because Input.GetKeyDown cannot see which key was pressed without
    // testing every KeyCode, and Event gives it directly.
    //
    // The tab is pages (T-0748, SettingsModule.Pages); this file keeps the
    // key capture and the plain rows the Developer tab and a key beside its
    // switch still use.
    // ------------------------------------------------------------------
    public sealed partial class SettingsModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        private const float RowHeight = 26f;

        public const string TabId = "settings";
        public override string Id { get { return TabId; } }
        public override string DisplayName { get { return "Settings"; } }
        public override bool HasTab { get { return true; } }
        public override string TabTitle { get { return "Settings"; } }
        public override int TabOrder { get { return TabOrders.Settings; } }


        // Key names: KeyCode.ToString() allocates, and the list asked for
        // one per row on every OnGUI pass.
        // A bind's name ("Shift + \") by its string, which stays the same until the bind changes.
        private readonly Dictionary<string, GUIContent> _keyLabels = new Dictionary<string, GUIContent>();
        // A row waiting with its first key down: "Shift + ..." (T-0777), by that key.
        private readonly Dictionary<int, GUIContent> _waitLabels = new Dictionary<int, GUIContent>();
        private readonly KeyCapture _capture = new KeyCapture();
        private HotkeyMap.Binding _captureFor;
        private int _captureFrom;   // the frame the capture began: a mode row takes a click only after it
        private static readonly GUIContent PressText = new GUIContent("press...");
        private static readonly GUIContent UnboundText = new GUIContent("unbound");
        private HotkeyMap.Binding _promptFor;

        private GUIStyle _labelStyle;
        private GUIStyle _warnStyle;
        private GUIStyle _promptStyle;
        private readonly GUIContent _devPrompt = new GUIContent();
        private readonly GUIContent _rowPrompt = new GUIContent();   // DrawKeyRow's
        private string _promptText = "";
        private bool _messageDev;   // the message is about a developer key (shown in the Developer tab)
        private HotkeyMap.Binding _messageAbout;   // the key it is about (DrawKeyRow shows its own)

        // The key list in groups (T-0263, Data/KeyGroups): each binding's
        // group, worked out once; the developer group is drawn by the
        // Developer tab (DrawDeveloperKeys).
        private int[] _groupOf = new int[0];
        private int _groupsFor = -1;   // the bind list's version (a command line's binds come and go)
        private readonly int[] _groupCount = new int[KeyGroups.Headings.Length];
        // The frame each list's rows were last drawn (0 Settings, 1 Developer,
        // 2 a key beside its switch - DrawKeyRow, T-0322).
        private readonly int[] _rowsDrawnFrame = new int[3];
        // A rebind / reset result, shown in place of the Game input status
        // for a few seconds, then the status comes back (T-0261).
        private const float MessageSeconds = 5f;
        private string _message = "";
        private float _messageUntil;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            DeclareSettings(ctx.Settings);
            // No themes in 1.0 (author, 2026-12-13; decisions.md *No themes in 1.0*): the plain look
            // only. A config on another theme moves to it once, and the two old entries go.
            ConfigEntry<string> theme = ctx.Config.Bind("Window", "Theme", UiPalette.Default.Id, "Replaced: the plain look only (T-0748).");
            ConfigEntry<bool> moved = ctx.Config.Bind("Window", "ThemeMoved", false, "Replaced (T-0748).");
            if (!string.Equals(theme.Value, UiPalette.Default.Id))
                ctx.Log.LogInfo("Settings: theme " + theme.Value + " -> " + UiPalette.Default.Id + " (no themes in 1.0).");
            ctx.Config.Remove(theme.Definition);
            ctx.Config.Remove(moved.Definition);
            ctx.Config.Save();
            UiKit.Apply(UiPalette.Default);
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            map.Add("tab.settings", KeyCode.None, "Open Settings tab", OpenMyTab);
        }

        public override void Tick()
        {
            // Never leave a capture armed once its row is off screen (the
            // tab, the fold or the window gone); it would eat the next key
            // press the moment the row came back. (This was OnPanelToggled,
            // which never fires for a tab.) The row can be in Settings or in
            // the Developer tab (T-0263).
            HotkeyMap.Binding awaiting = Host.Hotkeys.AwaitingRebind;
            if (awaiting != null && Time.frameCount - _rowsDrawnFrame[ListOf(awaiting.Id)] > 2)
                Host.Hotkeys.AwaitingRebind = null;
            // A row disarmed any way (clicked again, ESC, the page left, a reset)
            // drops its half-made capture, so arming it again starts clean.
            if (Host.Hotkeys.AwaitingRebind == null && _captureFor != null) { _captureFor = null; _capture.Reset(); }

            TickPages();
        }

        public override void DrawTab(Rect area)
        {
            EnsureStyles();
            DrawPages(area);
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null) return;

            _labelStyle = UiKit.Style(GUI.skin.label);
            _labelStyle.alignment = TextAnchor.MiddleLeft;

            _warnStyle = UiKit.Style(_labelStyle);
            _warnStyle.normal.textColor = new Color(1f, 0.55f, 0.2f);

            // The prompt is long and was clipping to one line. Wrapping it
            // and measuring the height keeps it readable at any width.
            _promptStyle = UiKit.Style(_warnStyle);
            _promptStyle.wordWrap = true;
            _promptStyle.alignment = TextAnchor.UpperLeft;
        }

#if DEV
        /// The developer keys (dumps, type explorer, TAS, QA; the trajectory
        /// preview's is under its switch, DrawKeyRow) for the
        /// Developer tab's Keys fold (T-0263): the same rows, rebinding and
        /// messages as the runner's keys here. Returns the y under them.
        /// The Developer tab is in the Dev build only (T-0472).
        public float DrawDeveloperKeys(float y, float w)
        {
            EnsureStyles();
            HotkeyMap map = Host.Hotkeys;
            EnsureGroups(map);
            y = DrawPrompt(y, w, map, true, _devPrompt);
            y = DrawBindRows(y, w, map, KeyGroups.Developer);
            if (map.AwaitingRebind != null) CaptureKey(map, true, false);
            return y + 6f;
        }
#endif

        // Which _rowsDrawnFrame a key's row stamps: 0 Settings, 1 Developer, 2 beside its switch.
        private static int ListOf(string id)
        {
            return KeyGroups.BesideSwitch(id) ? 2 : KeyGroups.IsDeveloper(id) ? 1 : 0;
        }

        private void EnsureGroups(HotkeyMap map)
        {
            IList<HotkeyMap.Binding> binds = map.Bindings;
            if (_groupOf.Length == binds.Count && map.Version == _groupsFor) return;
            _groupsFor = map.Version;
            _groupOf = new int[binds.Count];
            for (int g = 0; g < _groupCount.Length; g++) _groupCount[g] = 0;
            for (int i = 0; i < binds.Count; i++)
            {
                _groupOf[i] = KeyGroups.Of(binds[i].Id);
                _groupCount[_groupOf[i]]++;
            }
        }

        /// The capture prompt while one of this list's keys waits for a
        /// press, else the last message about this list; Settings shows the
        /// Game input status when there is none. Returns the y under it.
        private float DrawPrompt(float y, float w, HotkeyMap map, bool dev, GUIContent prompt)
        {
            HotkeyMap.Binding awaiting = map.AwaitingRebind;
            // A key rebound beside its switch has its prompt and result
            // there only, not again in its group's list (T-0322).
            bool beside = ReferenceEquals(prompt, _rowPrompt);
            bool rebinding = awaiting != null && KeyGroups.IsDeveloper(awaiting.Id) == dev
                             && KeyGroups.BesideSwitch(awaiting.Id) == beside;
            if (rebinding)
            {
                if (!ReferenceEquals(_promptFor, awaiting))
                {
                    _promptFor = awaiting;
                    _promptText = "Press a key, or hold one and press another, for: " + awaiting.Description + "      Esc cancels, Backspace unbinds";
                }
                prompt.text = _promptText;
            }
            else
            {
                if (_message.Length > 0 && Time.unscaledTime > _messageUntil) _message = "";
                bool mine = _messageDev == dev
                            && (_messageAbout != null && KeyGroups.BesideSwitch(_messageAbout.Id)) == beside;
                prompt.text = _message.Length > 0 && mine ? _message : (dev ? "" : StatusLine());
            }

            if (prompt.text.Length == 0) return y;
            GUIStyle promptStyle = rebinding ? _promptStyle : _labelStyle;
            float promptW = w - 24f;
            float promptH = Mathf.Max(20f, WinPx.CalcHeight(promptStyle, prompt, promptW));
            WinPx.Label(new Rect(12, y, promptW, promptH), prompt, promptStyle);
            return y + promptH + 4f;
        }

        private void Say(string message)
        {
            Say(message, false);
        }

        private void Say(string message, bool dev)
        {
            Say(message, dev, null);
        }

        private void Say(string message, bool dev, HotkeyMap.Binding about)
        {
            _messageAbout = about;
            _message = message;
            _messageDev = dev;
            _messageUntil = Time.unscaledTime + MessageSeconds;
        }

        // Rebuilt only when the status text changes, not on every OnGUI pass.
        private string _statusSource;
        private string _statusLine = "";

        private string StatusLine()
        {
            string s = Host.InputStatus;
            if (!ReferenceEquals(s, _statusSource))
            {
                _statusSource = s;
                _statusLine = "Game input: " + s;
            }
            return _statusLine;
        }

        // One group's rows, inline in the page (the page scrolls). Returns
        // the y under them.
        private float DrawBindRows(float top, float w, HotkeyMap map, int group)
        {
            IList<HotkeyMap.Binding> binds = map.Bindings;
            bool dev = group == KeyGroups.Developer;
            _rowsDrawnFrame[dev ? 1 : 0] = Time.frameCount;

            float contentW = w - 16f;
            float y = top;

            for (int i = 0; i < binds.Count; i++)
            {
                if (_groupOf[i] != group) continue;
                // Drawn under its feature's switch instead (T-0322).
                if (KeyGroups.BesideSwitch(binds[i].Id)) continue;
                y = DrawBindRow(y, contentW, map, binds[i], dev);
            }

            return y;
        }

        private float DrawBindRow(float y, float contentW, HotkeyMap map, HotkeyMap.Binding b, bool dev)
        {
            WinPx.Label(new Rect(12, y, contentW - 252f, RowHeight), b.Description, _labelStyle);

            HotkeyMap.Binding clash = map.Conflict(b.Held, b.Key, b);
            if (clash != null)
            {
                WinPx.Label(new Rect(contentW - 236f, y, 60f, RowHeight), "clash", _warnStyle);
            }

            bool waiting = map.AwaitingRebind == b;
            GUIContent label = waiting ? WaitLabel(PressText) : (b.Key == KeyCode.None ? UnboundText : KeyLabel(b));

            // Wide enough for the longest key name (KeypadMultiply was cut off).
            if (WinPx.Button(new Rect(contentW - 172f, y + 2f, 124f, RowHeight - 6f), label))
                map.AwaitingRebind = waiting ? null : b;

            if (WinPx.Button(new Rect(contentW - 44f, y + 2f, 40f, RowHeight - 6f), "def"))
            {
                b.SetDefault();
                Say(b.Description + " reset to " + DefaultName(b) + ".", dev, b);
                Ctx.Log.LogInfo("Settings: key '" + b.Description + "' reset to " + DefaultName(b) + ".");
            }
            return y + RowHeight;
        }

        /// One key's row where its feature's switch is (KeyGroups.BesideSwitch,
        /// T-0322: the trajectory preview's under its Experimental switch),
        /// rebound in place; the prompt and the result under it. Draws from
        /// x 0, width w, like DrawDeveloperKeys.
        public float DrawKeyRow(float y, float w, string id)
        {
            EnsureStyles();
            HotkeyMap map = Host.Hotkeys;
            HotkeyMap.Binding b = map.Find(id);
            if (b == null) return y;
            bool dev = KeyGroups.IsDeveloper(id);
            _rowsDrawnFrame[2] = Time.frameCount;
            y = DrawBindRow(y, w - 16f, map, b, dev);
            // The prompt only while this row captures, or its own result.
            HotkeyMap.Binding awaiting = map.AwaitingRebind;
            if (awaiting == b || (awaiting == null && _messageAbout == b && _message.Length > 0))
                y = DrawPrompt(y, w, map, dev, _rowPrompt);
            if (awaiting == b) CaptureKey(map, dev, true);
            return y;
        }

        private GUIContent KeyLabel(HotkeyMap.Binding b)
        {
            string name = b.Name;
            GUIContent c;
            if (!_keyLabels.TryGetValue(name, out c)) _keyLabels[name] = c = new GUIContent(name.ToUpperInvariant());   // a value: capitals (T-0773)
            return c;
        }

        /// A waiting row's text: "Shift + ..." while its first key is down, else `none`.
        private GUIContent WaitLabel(GUIContent none)
        {
            int k = _captureFor != null && ReferenceEquals(_captureFor, Host.Hotkeys.AwaitingRebind) ? _capture.Pending : 0;
            if (k == 0) return none;
            GUIContent c;
            if (!_waitLabels.TryGetValue(k, out c)) _waitLabels[k] = c = new GUIContent(KeyChord.Waiting(((KeyCode)k).ToString()));
            return c;
        }

        private static string DefaultName(HotkeyMap.Binding b)
        {
            return b.Default == KeyCode.None ? "unbound" : HotkeyMap.Name(b.DefaultHeld, b.Default);
        }

        // `dev`: the list drawing this pass; a capture belongs to its row's list.
        // `beside`: drawn by DrawKeyRow; a key beside its switch is captured
        // there only, so it never stays armed with no row on screen.
        // T-0777: the first key down waits ("Shift + ..."); a second key while it
        // is down binds the pair, its release alone binds it single (Data/KeyCapture).
        private void CaptureKey(HotkeyMap map, bool dev, bool beside)
        {
            HotkeyMap.Binding target = map.AwaitingRebind;
            if (KeyGroups.IsDeveloper(target.Id) != dev) return;
            if (KeyGroups.BesideSwitch(target.Id) != beside) return;
            if (!ReferenceEquals(_captureFor, target)) { _captureFor = target; _capture.Reset(); _captureFrom = Time.frameCount; }

            Event e = Event.current;
            // Mouse buttons (middle and the side ones; left / right click the
            // window) never come as key events: polled. Shift, Ctrl, Alt and the
            // like may not come as key events alone either: polled too.
            for (KeyCode m = KeyCode.Mouse2; m <= KeyCode.Mouse6; m++)
                if (Input.GetKeyDown(m) && KeyDown(map, target, m, dev)) return;
            // A mode's key may be a left or right click (T-0776): taken only from a click on
            // the waiting row itself (DrawKeyGroup, ClickBindsMouse); a click anywhere else in
            // the window stays a normal click (I-0175).
            for (int m = KeyChord.RightShift; m <= KeyChord.RightWindows; m++)
                if (Input.GetKeyDown((KeyCode)m) && KeyDown(map, target, (KeyCode)m, dev)) return;

            if (e != null && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape)
                {
                    map.AwaitingRebind = null;
                    _capture.Reset();
                    MenuRows.NoteEscUsed();   // the game reads this press a frame later (T-0451)
                    Say("Rebind cancelled.", dev, target);
                    Ctx.Log.LogInfo("Settings: rebind of '" + target.Description + "' cancelled.");
                    e.Use();
                    return;
                }

                if (e.keyCode == KeyCode.Backspace && _capture.Pending == 0)
                {
                    target.Set(KeyCode.None, KeyCode.None);
                    map.AwaitingRebind = null;
                    map.Swallow(KeyCode.Backspace);
                    Say(target.Description + " unbound.", dev, target);
                    Ctx.Log.LogInfo("Settings: key '" + target.Description + "' unbound.");
                    e.Use();
                    return;
                }

                if (e.keyCode != KeyCode.None)
                {
                    e.Use();
                    if (KeyDown(map, target, e.keyCode, dev)) return;
                }
            }

            // The first key let go with no second: it binds alone.
            int pending = _capture.Pending;
            int single;
            if (pending != 0 && _capture.Poll(Input.GetKey((KeyCode)pending), out single) == KeyCapture.Result.Single)
                Bind(map, target, KeyCode.None, (KeyCode)single, dev);
        }

        /// A waiting mode row (zone editor, replay, fly) binds a left or right click made on
        /// the row itself (I-0175); true when it took the click. Any other click is left alone.
        private bool ClickBindsMouse(HotkeyMap map, HotkeyMap.Binding target, Rect row)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.MouseDown || (e.button != 0 && e.button != 1)) return false;
            if (!KeyModes.IsMode(target.Id) || !ReferenceEquals(_captureFor, target) || Time.frameCount <= _captureFrom) return false;
            if (!MenuRows.Hot(row)) return false;
            e.Use();
            KeyDown(map, target, e.button == 0 ? KeyCode.Mouse0 : KeyCode.Mouse1, false);
            return true;
        }

        // A key down while the row waits; true when it bound the pair.
        private bool KeyDown(HotkeyMap map, HotkeyMap.Binding target, KeyCode code, bool dev)
        {
            int heldNow = 0;
            if (_capture.Pending == 0)
            {
                // A modifier already down when the row was clicked counts as held.
                for (int m = KeyChord.RightShift; m <= KeyChord.RightWindows && heldNow == 0; m++)
                    if (m != (int)code && Input.GetKey((KeyCode)m) && !Input.GetKeyDown((KeyCode)m)) heldNow = m;
            }
            int held, key;
            if (_capture.Down((int)code, heldNow, out held, out key) != KeyCapture.Result.Pair) return false;
            Bind(map, target, (KeyCode)held, (KeyCode)key, dev);
            return true;
        }

        private void Bind(HotkeyMap map, HotkeyMap.Binding target, KeyCode held, KeyCode key, bool dev)
        {
            HotkeyMap.Binding clash = map.Conflict(held, key, target);

            target.Set(held, key);
            map.AwaitingRebind = null;
            _capture.Reset();

            // Stop this same press from also firing the action we just
            // bound it to.
            map.Swallow(key);

            // Bind it anyway and say so, rather than refusing. Two actions
            // on one key is occasionally deliberate, and silently dropping
            // the press would be worse than a warning.
            string name = target.Name;
            Ctx.Log.LogInfo("Settings: key '" + target.Description + "' rebound to " + name
                + (clash == null ? "." : " (also used by '" + clash.Description + "')."));
            Say(clash == null
                ? target.Description + " -> " + name
                : target.Description + " -> " + name + "  (also used by '" + clash.Description + "')", dev, target);
        }
    }
}
