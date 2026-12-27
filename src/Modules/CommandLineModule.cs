using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The typed command line (T-1441; mock docs/mocks/
    // T-0713-command-line.html rev 2, decisions.md *The command line*): `/`
    // opens one bar in the middle of the screen over whatever is there, the
    // game going on behind it. Enter runs the line and closes it, Shift +
    // Enter keeps it open; Esc clears, then closes.
    //
    // It is a panel of the host's, so the mouse is free, the player held and
    // the game's input off as with the menu, and it needs the pause menu in
    // a run. What is typed is Data/CommandSession's; what can be typed is
    // Ctx.Commands (Core/CommandSet), each command declared by its module.
    // This file reads the keys, draws, and has the commands that belong to no
    // other module: open, set, do (every key's action by name, T-2192), hud and rebind (T-2196).
    // ------------------------------------------------------------------
    public sealed partial class CommandLineModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "commandline"; } }
        public override string DisplayName { get { return "Command line"; } }
        public override bool HasPanel { get { return true; } }

        private CommandSession _s;
        private MainWindowModule _window;
        private bool _windowWas;
        private bool _ready;              // drawn once since it opened: the `/` that opened it is over
        private string _run;              // the line Enter gave, run on the next Tick
        private bool _stay;
        private bool _uiWasHidden;        // all UI was hidden until this line opened
        private readonly List<CommandOutcome> _outcomes = new List<CommandOutcome>();

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _s = new CommandSession(ctx.Commands.Reader) { KeyOf = KeyOf };
            _window = Host.Find<MainWindowModule>();
            ctx.Commands.CloseLine = delegate { if (PanelOpen) TogglePanel(); };
            ctx.Commands.LineOpen = delegate { return PanelOpen; };
            Host.InputGoesFirst(this, TakeInput);
            ctx.Commands.Add(this, 10, new CommandDef
            {
                Name = "open", Does = "Open a menu tab or page", Keywords = "tab menu page", Examples = new[] { "open settings", "open settings keys" },
                Args = delegate { return new List<CommandArg> { CommandArg.Of("tab", TabNames) }; },
                Run = Open,
            });
            ctx.Commands.Add(this, 20, new CommandDef
            {
                Name = "set", Does = "Change a setting", Keywords = "setting option config", Examples = new[] { "set timer backdrop 80" },
                Args = SetArgs, Run = Set,
            });
            ctx.Commands.Add(this, 25, new CommandDef
            {
                Name = "do", Does = "Do what a key does", Keywords = "action key press hotkey", Examples = new[] { "do next comparison" },
                Args = delegate { return new List<CommandArg> { new CommandArg("action", ArgKind.Pick) { Values = ActionNames } }; },
                Run = DoAction,
            });
            DeclareOwn(ctx.Commands);
            DeclareHudAndKeys(ctx.Commands);
            ctx.Commands.AddFound(this, 20, delegate(string q) { return CommandReader.FoundRows("do", false, q, ActionNames(), 3); });
            ctx.Commands.AddFound(this, 30, delegate(string q) { return CommandReader.FoundRows("set", true, q, SettingValues(), 3); });
            ctx.Commands.AddFound(this, 35, delegate(string q) { return CommandReader.FoundRows("hud", false, q, Host.Hud.Widgets.TypedNames(Host, false), 2); });
            ctx.Commands.AddFound(this, 40, delegate(string q) { return CommandReader.FoundRows("open", false, q, TabNames(), 2); });
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // the id is the old search menu's, so a key a runner put on it stays
            map.Add("panel.search", KeyCode.Slash, "Open the command line", Toggle);
            LoadOwn();
        }

        private void Toggle()
        {
            if (!PanelOpen && _window != null && _window.HoldsTheScreen) return;
            TogglePanel();
        }

        public override void OnPanelToggled(bool open)
        {
            _ready = false;
            if (!open) return;
            _uiWasHidden = Host.ShownForWindowFrame == Time.frameCount;
            _windowWas = _window != null && _window.PanelOpen;
            _s.Open();
            Ctx.Log.LogInfo("Command line: opened.");
        }

        public override void Tick()
        {
            if (PanelOpen)
            {
                // the menu opened over it (F2, a notice's key): one of the two has the keys
                bool window = _window != null && _window.PanelOpen;
                if (window && !_windowWas) { TogglePanel(); return; }
                _windowWas = window;
                Host.Hotkeys.HoldTyping();
                if (_valuesSeen != Ctx.Commands.ValuesVersion) { _valuesSeen = Ctx.Commands.ValuesVersion; _s.Refresh(); }
                MenuRows.NoteEscUsed();   // the game reads an Esc a frame later; it is this line's
            }
            if (_run != null)
            {
                string line = _run;
                _run = null;
                Execute(line, true);
            }
            // lines on keys, pressed since the last tick: run here, not in the middle of the keys' own list
            for (int i = 0; i < _pressed.Count; i++) RunPressed(_pressed[i]);
            _pressed.Clear();
            if (_helpFor != null) ShowHelp();
        }

        private int _valuesSeen;
        private readonly List<string> _pressed = new List<string>();

        // --- running a line -------------------------------------------------------------------

        // `typed`: the runner entered it (and Enter twice for a wiping one); else it came from its key.
        private void Execute(string line, bool typed)
        {
            _outcomes.Clear();
            bool ok = CommandRunner.Run(line, Ctx.Commands.Reader, typed, _outcomes);
            string said = "";
            bool here = _stay && PanelOpen;   // a command that went to the game or to a tab closed the line
            for (int i = 0; i < _outcomes.Count; i++)
            {
                CommandOutcome o = _outcomes[i];
                if (o.Silent) continue;
                said += (said.Length > 0 ? "  \u00b7  " : "") + o.What + (o.Why.Length > 0 ? ", " + o.Why : "");
                if (!here) Ctx.Notice.Show(o.Ok ? NoticeKind.Happened : NoticeKind.NotDone, o.What, o.Why);
            }
            Ctx.Log.LogInfo("Command line: " + (ok ? "ran " : "not done: ") + (typed ? "" : "(its key) ") + line + (said.Length > 0 ? " (" + said + ")" : ""));
            if (typed) _s.Ran(line, ok, said);
        }

        // --- open and set ---------------------------------------------------------------------

        private const string EditHud = "Edit HUD";

        private List<CommandValue> TabNames()
        {
            List<CommandValue> l = new List<CommandValue>();
            List<OverlayModule> tabs = Host.Tabs();
            for (int i = 0; i < tabs.Count; i++)
            {
                l.Add(new CommandValue(tabs[i].TabTitle, ""));
                string[] pages = tabs[i].PageNames();
                for (int k = 0; pages != null && k < pages.Length; k++) if (pages[k] != null) l.Add(new CommandValue(PageName(tabs[i], pages[k]), ""));
            }
            l.Add(new CommandValue(EditHud, ""));
            return l;
        }

        private static string PageName(OverlayModule tab, string page) { return tab.TabTitle + " " + page; }

        private CommandOutcome Open(IList<string> a)
        {
            if (_window == null) return CommandOutcome.Not("TAB NOT OPENED", "no menu");
            Ctx.Commands.CloseLine();   // Shift + Enter: the tab takes the screen, whether the menu was open or not
            if (a[0] == EditHud) { _window.BeginHudEdit(); return CommandOutcome.Quiet; }
            List<OverlayModule> tabs = Host.Tabs();
            for (int i = 0; i < tabs.Count; i++)
            {
                if (string.Equals(tabs[i].TabTitle, a[0], StringComparison.OrdinalIgnoreCase)) { _window.OpenAt(tabs[i]); break; }
                string[] pages = tabs[i].PageNames();
                int at = -1;
                for (int k = 0; pages != null && k < pages.Length && at < 0; k++)
                    if (pages[k] != null && string.Equals(PageName(tabs[i], pages[k]), a[0], StringComparison.OrdinalIgnoreCase)) at = k;
                if (at < 0) continue;
                tabs[i].ShowPage(at);
                _window.OpenAt(tabs[i]);
                break;
            }
            return CommandOutcome.Quiet;   // the tab is on screen, or the host has said why not
        }

        // --- do ---------------------------------------------------------------------------------

        private bool Offered(HotkeyMap.Binding b)
        {
            return b.Action != null && KeyActions.Offers(b.Id, b.Key != KeyCode.None) && Host.Hotkeys.Shown(b);
        }

        // What the keys do, each with its key at the right.
        private List<CommandValue> ActionNames()
        {
            IList<HotkeyMap.Binding> all = Host.Hotkeys.Bindings;
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < all.Count; i++)
                if (Offered(all[i])) l.Add(new CommandValue(KeyActions.Name(all[i].Id, all[i].Description), all[i].Key != KeyCode.None ? all[i].Name : ""));
            return l;
        }

        private CommandOutcome DoAction(IList<string> a)
        {
            const string not = "NOT DONE";
            IList<HotkeyMap.Binding> all = Host.Hotkeys.Bindings;
            HotkeyMap.Binding b = null;
            for (int i = 0; i < all.Count && b == null; i++)
                if (Offered(all[i]) && CommandReader.SameName(KeyActions.Name(all[i].Id, all[i].Description), a[0])) b = all[i];
            if (b == null) return CommandOutcome.Not(not, "it is not there now");
            // as its key (T-1102): Esc leaves a replay first
            if (HotkeyGate.Restarts(b.Id) && Host.Hotkeys.RestartsHeld) return CommandOutcome.Not(not, "leave the replay first");
            string why = b.NotNow != null ? b.NotNow() : null;
            if (why != null) return CommandOutcome.Not(not, why);
            if (KeyActions.TakesScreen(b.Id)) Host.CloseAllToGame();
            // opening the line has shown the hidden UI already: the key's other half
            if (_uiWasHidden && b.Id == "ui.toggleAll") { _uiWasHidden = false; return CommandOutcome.Quiet; }
            if (b.Id == "ui.toggleAll" && PanelOpen) TogglePanel();   // Shift + Enter: hidden with the rest, it would hold the keys unseen
            try { (b.Typed ?? b.Action)(); }
            catch (Exception ex)   // that key's module, not this command
            {
                Ctx.Log.LogError("Command line: do " + b.Id + " threw: " + ex);
                return CommandOutcome.Not(not, "it failed, see the log");
            }
            return CommandOutcome.Quiet;   // it is on screen, or the feature has said why not
        }

        /// Every setting its page draws now, by the name `set` knows it under.
        private List<KeyValuePair<string, Setting>> Settings()
        {
            SettingsRegistry reg = Ctx.Settings;
            SettingsModule tab = Host.Find<SettingsModule>();
            List<Setting> shown = new List<Setting>();
            List<string> names = new List<string>();
            for (int i = 0; i < reg.SettingCount; i++)
            {
                Setting s = reg.SettingAt(i);
                int page = s.Def.Group.Page;
                if (!SettingNames.Offers(page) || string.IsNullOrEmpty(s.Def.Label) || !reg.HoldsValue(s)) continue;
                if (tab != null && tab.OnSettingsPage(s) ? !tab.OffersSearchRow(s) : !reg.IsShown(s) || !Host.FeatureShown(SettingNames.PageFeature(page))) continue;
                shown.Add(s);
                names.Add(SettingNames.Of(s.Def.Group, s.Def.Label));
            }
            List<KeyValuePair<string, Setting>> l = new List<KeyValuePair<string, Setting>>();
            for (int i = 0; i < shown.Count; i++) l.Add(new KeyValuePair<string, Setting>(SettingNames.Apart(names, i, shown[i].Def.Group.Heading), shown[i]));
            return l;
        }

        private List<CommandValue> SettingValues()
        {
            List<KeyValuePair<string, Setting>> all = Settings();
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < all.Count; i++) l.Add(new CommandValue(all[i].Key, Ctx.Settings.ValueText(all[i].Value).ToUpperInvariant()));
            return l;
        }

        private Setting SettingNamed(string name)
        {
            List<KeyValuePair<string, Setting>> all = Settings();
            for (int i = 0; i < all.Count; i++) if (string.Equals(all[i].Key, name, StringComparison.OrdinalIgnoreCase)) return all[i].Value;
            return null;
        }

        private List<CommandArg> SetArgs(IList<string> words)
        {
            Setting s = words.Count > 1 ? SettingNamed(words[1]) : null;
            return new List<CommandArg>
            {
                CommandArg.Of("setting", SettingValues),
                s != null ? ValueArg(s) : new CommandArg("value", ArgKind.Text) { Hint = "Pick the setting first" },
            };
        }

        private CommandArg ValueArg(Setting s)
        {
            string now = Ctx.Settings.ValueText(s);
            CommandArg a;
            switch (s.Def.Kind)
            {
                case SettingKind.Tick:
                    a = CommandArg.Switch(now == "on", false);
                    a.Name = "value";
                    return a;
                case SettingKind.Choice:
                    string[] words = new string[s.Words.Length];
                    for (int i = 0; i < words.Length; i++) words[i] = s.Words[i].text;
                    return CommandArg.Words("value", words, now);
                default:
                    bool fraction = s.Def.Kind == SettingKind.Fraction;
                    a = CommandArg.Num("value", fraction ? s.ShownMin : s.Min, fraction ? s.ShownMax : s.Max, false);
                    a.Now = now;
                    return a;
            }
        }

        private CommandOutcome Set(IList<string> a)
        {
            const string not = "SETTING NOT CHANGED";
            Setting s = SettingNamed(a[0]);
            if (s == null) return CommandOutcome.Not(not, "it is not there now");
            if (Ctx.Settings.IsHeld(s)) return CommandOutcome.Not(not, "greyed out on its page now");
            string was = Ctx.Settings.ValueText(s).ToUpperInvariant();
            string why = Ctx.Settings.SetText(s, a[1]);
            if (why != null) return CommandOutcome.Not(not, why);
            string now = Ctx.Settings.ValueText(s).ToUpperInvariant();
            return CommandOutcome.Done(a[0].ToUpperInvariant() + "  " + (was == now ? now : was + " > " + now));
        }

        // --- keys and the mouse ---------------------------------------------------------------

        // Host.InputTaken: every key and click while the line is open, before whatever is behind it.
        private bool TakeInput()
        {
            Event e = Event.current;
            _held.Poll(Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter), Input.GetKey(KeyCode.Escape));
            if (!PanelOpen)
            {
                // the press that closed the line, still held: repeated, or let go, it would answer the box behind
                if (e.type == EventType.MouseDown) { _held.MousePress(false); return false; }
                if (e.type == EventType.MouseUp && _held.MouseRelease()) { e.Use(); return true; }
                if (e.type != EventType.KeyDown) return false;
                bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n' || e.character == '\r';
                if (!_held.Swallows(enter, e.keyCode == KeyCode.Escape)) return false;
                e.Use();
                return true;
            }
            float was = WinPx.K;
            WinPx.K = Screen.height / 1080f;
            try { Keys(e); if (PanelOpen) Mouse(e); }
            finally { WinPx.K = was; }
            return true;
        }

        private void Keys(Event e)
        {
            if (e.type != EventType.KeyDown) return;
            KeyCode k = e.keyCode;
            bool ctrl = (e.modifiers & (EventModifiers.Control | EventModifiers.Command)) != 0, alt = (e.modifiers & EventModifiers.Alt) != 0;
            char c = e.character;
            e.Use();
            if (!_ready) return;
            _blinkFrom = Time.unscaledTime;
            switch (k)
            {
                case KeyCode.Escape: if (_held.Esc() && !_s.Escape()) TogglePanel(); return;
                case KeyCode.Return:
                case KeyCode.KeypadEnter: if (_held.Enter()) Enter(e.shift); return;
                case KeyCode.Tab: _s.Accept(); return;
                case KeyCode.UpArrow: _s.Move(-1); return;
                case KeyCode.DownArrow: _s.Move(1); return;
                case KeyCode.LeftArrow: _s.Left(ctrl); return;
                case KeyCode.RightArrow: _s.Right(ctrl); return;
                case KeyCode.Home: _s.Home(); return;
                case KeyCode.End: _s.End(); return;
                case KeyCode.Backspace: _s.Backspace(ctrl); return;
                case KeyCode.Delete: _s.Delete(ctrl); return;
            }
            if (ctrl && !alt)   // Ctrl + Alt is AltGr: it types
            {
                if (k == KeyCode.A) _s.SelectAll();
                else if (k == KeyCode.C) { if (_s.Edit.Text.Length > 0) GUIUtility.systemCopyBuffer = _s.Edit.Text; }
                else if (k == KeyCode.V) _s.Type(GUIUtility.systemCopyBuffer);
                return;
            }
            if (c >= ' ') _s.Type(c.ToString());
        }

        private readonly LineHeldKeys _held = new LineHeldKeys();

        private void Enter(bool stay)
        {
            string line = _s.Enter();
            if (line == null) return;
            _run = line;
            _stay = stay;
            if (!stay) TogglePanel();
        }

        private void Mouse(Event e)
        {
            if (e.type == EventType.ScrollWheel)
            {
                if (e.delta.y != 0f) _s.Wheel(e.delta.y > 0f);
                e.Use();
                return;
            }
            if (e.type != EventType.MouseDown && e.type != EventType.MouseUp && e.type != EventType.MouseDrag) return;
            Vector2 at = GUIUtility.GUIToScreenPoint(e.mousePosition) / WinPx.K;   // from inside any window
            bool down = e.type == EventType.MouseDown && e.button == 0;
            if (e.type == EventType.MouseDown) _held.MousePress(true);
            else if (e.type == EventType.MouseUp) _held.MouseRelease();
            e.Use();
            if (!down) return;
            if (!new Rect(_x, Top, BarW, _h).Contains(at)) { TogglePanel(); return; }
            _blinkFrom = Time.unscaledTime;
            if (at.y < Top + InputH) { _s.CaretTo(LetterAt(at.x - _x - PadX - PromptW + _scroll)); return; }
            for (int i = 0; i < _hits.Count; i++)
                if (at.y >= _hits[i].Y && at.y < _hits[i].Y + RowH) { _s.Accept(_hits[i].Row); return; }
        }

        private int LetterAt(float x)
        {
            string t = _s.Edit.Text;
            int i = 0;
            while (i < t.Length && (Wide(t.Substring(0, i), InputSize) + Wide(t.Substring(0, i + 1), InputSize)) * 0.5f < x) i++;
            return i;
        }

        // --- drawing --------------------------------------------------------------------------
        // Laid out once per change, in the mock's own pixels (1080 of them to the screen's height).

        private const float Top = 170f, BarW = 860f, PadX = 22f, PromptW = 30f, InputH = 62f, HintH = 38f, RowH = 36f, HeadH = 30f, MoreH = 26f, KeysH = 44f, ListFoot = 8f, Gap = 30f;
        private const int InputSize = 28, RowSize = 20, SideSize = 17, SmallSize = 15;

        // the mock's own colours; Solid is not the mock's: the panel over the menu, where the page's words showed through 0.88 (I-1608)
        private static readonly Color Back = new Color(0f, 0f, 0f, 0.88f), Solid = Color.black, LineCol = new Color(0.169f, 0.169f, 0.169f, 1f), Grey = new Color(0.541f, 0.541f, 0.541f, 1f),
                                      Dim = new Color(0.788f, 0.788f, 0.788f, 1f), GhostCol = new Color(0.561f, 0.561f, 0.561f, 1f), Red = new Color(1f, 0.416f, 0.353f, 1f);

        private struct Cell { public Rect R; public GUIContent Text; public int Size; public TextAnchor At; public Color Col; public bool Bold; }
        private struct Hit { public float Y; public int Row; }

        private readonly List<Cell> _cells = new List<Cell>();
        private readonly List<Hit> _hits = new List<Hit>();
        private readonly List<Rect> _marks = new List<Rect>();   // the red lines under wrong words, in the text's own x
        private readonly GUIContent _text = new GUIContent(""), _ghost = new GUIContent("");
        private float _x, _h, _keysY, _scroll, _caretX, _textW, _blinkFrom;
        private int _laidFor = -1, _laidW;
        private float _laidK;
        private GUI.WindowFunction _draw;
        private Func<string, float> _sideWide, _rowWide;
        private readonly GUIContent _probe = new GUIContent("");

        // spaces at the end count too, whatever the font's own measure does with them
        private float Wide(string s, int size)
        {
            if (s.Length == 0) return 0f;
            _probe.text = s + ".";
            float w = MenuRows.Width(_probe, size, false);
            _probe.text = ".";
            return w - MenuRows.Width(_probe, size, false);
        }

        public override void DrawPanel(int windowId)
        {
            Event e = Event.current;
            float k = Screen.height / 1080f;
            WinPx.K = k;
            Rect px;
            try
            {
                if (_s.Version != _laidFor || k != _laidK || Screen.width != _laidW) LayOut(k);
                px = WinPx.Px(new Rect(_x, Top, BarW, _h));
            }
            finally { WinPx.K = 1f; }
            if (_draw == null) _draw = Draw;
            GUI.Window(windowId, px, _draw, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(windowId);
            if (e.type == EventType.Repaint) _ready = true;
        }

        private float Put(float x, float y, float w, float h, string text, int size, Color c, bool bold)
        {
            GUIContent t = new GUIContent(text);
            _cells.Add(new Cell { R = new Rect(x, y, w, h), Text = t, Size = size, At = TextAnchor.MiddleLeft, Col = c, Bold = bold });
            return MenuRows.Width(t, size, bold);
        }

        private void Measure(ref Func<string, float> wide, int size) { if (wide == null) wide = delegate(string s) { return Wide(s, size); }; }

        // A line of the runner's own can be longer than the bar.
        private string Cut(string text, float x, ref Func<string, float> wide, int size)
        {
            Measure(ref wide, size);
            return TextCut.EllipsisOr(text, BarW - PadX - x, wide, "");
        }

        // Grey words at the right edge, cut to the room left of them.
        private void PutRight(float used, float y, float h, string text, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            float room = BarW - PadX * 2f - used - Gap;
            Measure(ref _sideWide, SideSize);
            _cells.Add(new Cell { R = new Rect(BarW - PadX - room, y, room, h), Text = new GUIContent(TextCut.EllipsisOr(text, room, _sideWide, "")), Size = SideSize, At = TextAnchor.MiddleRight, Col = c });
        }

        private static string HeadOf(RowGroup g, int examples)
        {
            switch (g)
            {
                case RowGroup.Recent: return "RECENT";
                case RowGroup.Found: return "FOUND";
                case RowGroup.Game: return "GAME CONSOLE";
                case RowGroup.Example: return examples > 1 ? "EXAMPLES" : "EXAMPLE";
                default: return "COMMANDS";
            }
        }

        private static Color Shade(HintLook l) { return l == HintLook.Red ? Red : l == HintLook.White ? Color.white : l == HintLook.Yellow ? MenuRows.Yellow : Grey; }

        private void LayOut(float k)
        {
            _laidFor = _s.Version;
            _laidK = k;
            _laidW = Screen.width;
            _cells.Clear();
            _hits.Clear();
            _marks.Clear();
            _x = (Screen.width / k - BarW) * 0.5f;
            string t = _s.Edit.Text;
            _text.text = t;
            _ghost.text = _s.Ghost;
            _textW = Wide(t, InputSize);
            _caretX = Wide(t.Substring(0, _s.Edit.Caret), InputSize);
            float field = BarW - PadX * 2f - PromptW;
            // the caret stays in the field, and no empty room opens at the end of a long line
            _scroll = Mathf.Clamp(_scroll, _caretX - field + 3f, _caretX);
            _scroll = Mathf.Max(0f, Mathf.Min(_scroll, _textW - field + 3f));
            int past = 0;
            for (int i = 0; i < _s.Faults.Count; i++)
            {
                CommandFault f = _s.Faults[i];
                if (f.Start < past || f.End > t.Length) continue;
                float from = Wide(t.Substring(0, f.Start), InputSize);
                _marks.Add(new Rect(from, 0f, Wide(t.Substring(0, f.End), InputSize) - from, 2f));
                past = f.End;
            }

            float y = InputH, x = PadX;
            for (int i = 0; i < _s.Hint.Count; i++) x += Put(x, y, 0f, HintH, Cut(_s.Hint[i].Text, x, ref _sideWide, SideSize), SideSize, Shade(_s.Hint[i].Look), false);
            PutRight(x - PadX, y, HintH, _s.HintRight, _s.HintRightWhite ? Color.white : Grey);
            y += HintH;
            y = LayList(y);
            _keysY = y;
            LayKeys(y);
            _h = y + KeysH;
        }

        private float LayList(float y)
        {
            for (int i = 0; i < _s.HelpArgs.Count; i++, y += RowH)
                PutRight(Put(PadX, y, 0f, RowH, _s.HelpArgs[i].Text, RowSize, Color.white, false), y, RowH, _s.HelpArgs[i].Info, Grey);
            List<CommandRow> rows = _s.Rows;
            if (rows.Count == 0) return _s.HelpArgs.Count > 0 ? y + ListFoot : y;
            if (_s.First > 0) { Put(PadX, y, 0f, MoreH, _s.First + " ABOVE", SmallSize, Grey, true); y += MoreH; }
            int to = Math.Min(rows.Count, _s.First + _s.Shown);
            bool blank = _s.Edit.Text.Length == 0;
            for (int i = _s.First; i < to; i++)
            {
                CommandRow r = rows[i];
                // a typed word's own commands need no heading; what was found, the game's and an empty line's do
                bool headed = r.Group != RowGroup.Value && (blank || r.Group != RowGroup.Command);
                if (headed && (i == _s.First || rows[i - 1].Group != r.Group))
                {
                    Put(PadX, y + 2f, 0f, HeadH, HeadOf(r.Group, rows.Count), SmallSize, Grey, true);
                    y += HeadH;
                }
                float w = Put(PadX, y, 0f, RowH, Cut(r.Label, PadX, ref _rowWide, RowSize), RowSize, i == _s.Sel ? MenuRows.Yellow : Dim, false);
                if (r.Args.Length > 0) w += 12f + Put(PadX + w + 12f, y, 0f, RowH, r.Args, SideSize, Grey, false);
                PutRight(w, y, RowH, r.Info, Grey);
                _hits.Add(new Hit { Y = Top + y, Row = i });
                y += RowH;
            }
            if (_s.Below > 0) { Put(PadX, y, 0f, MoreH, _s.Below + " MORE", SmallSize, Grey, true); y += MoreH; }
            return y + ListFoot;
        }

        private void LayKeys(float y)
        {
            float x = PadX;
            if (_s.Rows.Count > 0) { x = KeyWords(x, y, "TAB", "Complete", true); x = KeyWords(x, y, "\u2191 \u2193", "Pick", true); }
            x = KeyWords(x, y, "ENTER", "Run", _s.CanRun);
            KeyWords(x, y, "SHIFT + ENTER", "Run, stay", _s.CanRun);
        }

        private float KeyWords(float x, float y, string key, string does, bool on)
        {
            // a key's name is never under 11 px (1024x768 drew ENTER at 10.7, round 20)
            x += Put(x, y, 0f, KeysH, key, MenuRows.CapPx(SmallSize), on ? Color.white : Grey, true) + 8f;
            return x + Put(x, y, 0f, KeysH, does, SmallSize, on ? Color.white : Grey, false) + 26f;
        }

        private void Draw(int id)
        {
            if (Host.InputTaken() || !MenuRows.Repaint) return;
            WinPx.K = _laidK;
            try
            {
                // over the menu its bright words would show through the mock's 0.88 (I-1608): solid there
                MenuRows.Fill(new Rect(0f, 0f, BarW, _h), _window != null && _window.PanelOpen ? Solid : Back);
                MenuRows.Fill(new Rect(0f, InputH - MenuRows.Px, BarW, MenuRows.Px), LineCol);
                MenuRows.Fill(new Rect(0f, _keysY, BarW, MenuRows.Px), LineCol);
                MenuRows.Text(new Rect(PadX, 0f, PromptW, InputH), ">", InputSize, TextAnchor.MiddleLeft, MenuRows.Yellow, true);
                WinPx.BeginGroup(new Rect(PadX + PromptW, 0f, BarW - PadX * 2f - PromptW, InputH));
                try { DrawInput(); }
                finally { WinPx.EndGroup(); }
                for (int i = 0; i < _cells.Count; i++)
                {
                    Cell c = _cells[i];
                    MenuRows.Text(c.R, c.Text, c.Size, c.At, c.Col, c.Bold);
                }
            }
            finally { WinPx.K = 1f; }
        }

        private void DrawInput()
        {
            float mid = InputH * 0.5f;
            if (_s.Edit.AllSelected) MenuRows.Fill(new Rect(-_scroll, mid - 17f, _textW, 34f), new Color(MenuRows.Yellow.r, MenuRows.Yellow.g, MenuRows.Yellow.b, 0.35f));
            MenuRows.Text(new Rect(-_scroll, 0f, 0f, InputH), _text, InputSize, TextAnchor.MiddleLeft, Color.white, false);
            if (_ghost.text.Length > 0) MenuRows.Text(new Rect(_textW - _scroll, 0f, 0f, InputH), _ghost, InputSize, TextAnchor.MiddleLeft, GhostCol, false);
            for (int i = 0; i < _marks.Count; i++) MenuRows.Fill(new Rect(_marks[i].x - _scroll, mid + 18f, _marks[i].width, 2f), Red);
            if (Mathf.Repeat(Time.unscaledTime - _blinkFrom, 1f) < 0.5f) MenuRows.Fill(new Rect(_caretX - _scroll, mid - 17f, 2f, 34f), MenuRows.Yellow);
        }
    }
}
