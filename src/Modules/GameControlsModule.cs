using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Extra game bindings (T-0343, author 2026-10-19): any of the game's
    // actions on one more key, mouse button or wheel direction, beside the
    // game's own bindings (e.g. the wheel to jump). Set in Settings > Game
    // controls (drawn there through Host.Find, like Paint), saved in
    // `[Game controls] Bindings` (Data/ExtraBindings), put into the game's
    // own Rewired maps by Game/ExtraBindingMaps.
    //
    // Not practice-only and never refused in run mode, with no flag: the
    // author counts it the same as macro software (2026-10-19).
    // ------------------------------------------------------------------
    public sealed class GameControlsModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public override string Id { get { return "gamecontrols"; } }
        public override string DisplayName { get { return "Game controls"; } }

        private sealed class Row
        {
            public ExtraBinding B;
            public KeyCode Key;              // the input as a KeyCode (None for the wheel): the hotkey clash
            public HotkeyMap.Binding Clash;  // the overlay hotkey on it when the note was built
            public readonly GUIContent Text = new GUIContent("");   // "Jump = Mouse 4": the log's words
            public readonly GUIContent In = new GUIContent("");     // the row: MOUSE 4 -> JUMP
            public readonly GUIContent Act = new GUIContent("");
            public readonly GUIContent Note = new GUIContent("");
        }

        private sealed class Pick
        {
            public ExtraBindingMaps.ActionInfo A;
            public bool Negative;
            public GUIContent Label;
            public GUIContent Upper;   // the picker's row
            public string Search;   // lower case: label and name
        }

        private ConfigEntry<string> _cfg;
        private List<ExtraBinding> _list = new List<ExtraBinding>();
        private readonly List<Row> _rows = new List<Row>();
        private bool _rowsDirty = true;
        private int _rowsVersion = -1;
        private bool _writing, _pruned;

        // Add: pick an action, then capture its input.
        private readonly List<Pick> _picks = new List<Pick>();
        private readonly List<int> _shown = new List<int>();
        private int _picksFor = -1;
        private bool _picking;
        private string _filter = "", _filterShown;
        private Pick _armed;
        private readonly PickingEnter _pickingEnter = new PickingEnter();
        private int _armedFrame, _eatFrame = -10, _drawnFrame = -10;
        private bool _eatClick;
        private int _escFrame = -1;   // an Esc seen while adding (Settings acts on it; a fallback cancel two frames on)
        private readonly GUIContent _status = new GUIContent("");
        private readonly GUIContent _waiting = new GUIContent("");
        private GUIStyle _failStyle;   // _waiting in the warning colour when set-up failed
        private bool _failed;

        private static KeyCode[] _keys;   // every keyboard KeyCode, polled while capturing

        // Settings > KEY REMAPS (mock docs/mocks/T-0712-settings.html rev 5a, KEY REMAPS and REMAPS: ADDING):
        // no intro, a row per binding (the input, an arrow, the game action) with an x, then a + row with a
        // line under it. Adding: the + row turns yellow and the typed letters narrow the game's actions
        // listed under it; a picked action waits, yellow, for the press. Esc leaves either step.
        // the kit's page rows (T-0773): 44 px, the pair at the label's size
        private const float RowH = MenuRows.RowH, SlotW = 24f;
        private const int ListRows = 8;
        private const int MRowSize = MenuRows.LabelSize;
        private static readonly GUIContent ArrowText = new GUIContent("\u2192");
        private static readonly GUIContent PlusText = new GUIContent("+");
        private static readonly GUIContent DotsText = new GUIContent(RemapWords.WaitingText);
        private static readonly GUIContent NoMatchText = new GUIContent("NO ACTION MATCHES");
        private readonly GUIContent _filterShownText = new GUIContent("");
        private readonly GUIContent _armedText = new GUIContent("");

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _cfg = ctx.Config.Bind("Game controls", "Bindings", "",
                "Extra game bindings, beside the game's own: Action=Input, separated by commas, e.g. " +
                "Jump=WheelUp, Crouch=Mouse3, Vertical-=K. Action is the game's action name (a - picks an axis's " +
                "negative side); Input is a key name, Mouse0..Mouse6, WheelUp or WheelDown. Set them in Settings > Key remaps.");
            Load();
            _cfg.SettingChanged += OnConfigChanged;
        }

        private void OnConfigChanged(object sender, EventArgs e)
        {
            if (_writing) return;
            Load();
        }

        private void Load()
        {
            List<string> skipped = new List<string>();
            _pruned = false;
            _list = ExtraBindings.Parse(_cfg.Value, KeyName, skipped);
            _keysCount = -1;
            for (int i = 0; i < skipped.Count; i++)
                Ctx.Log.LogWarning("Game controls: skipped '" + skipped[i] + "' in [Game controls] Bindings - not Action=Input with a key, Mouse0..Mouse6, WheelUp or WheelDown, or its input is already on another extra binding.");
            ExtraBindingMaps.SetBindings(_list, true, Ctx.Log, OverlayPlugin.PluginGuid);
            _rowsDirty = true;
        }

        private void Save()
        {
            _writing = true;
            try { _cfg.Value = ExtraBindings.Format(_list); }
            finally { _writing = false; }
        }

        /// A keyboard key's KeyCode name, or null (mouse, joystick, None, junk).
        private static string KeyName(string s)
        {
            if (string.IsNullOrEmpty(s) || char.IsDigit(s[0]) || s[0] == '-') return null;
            try
            {
                KeyCode k = (KeyCode)Enum.Parse(typeof(KeyCode), s, true);
                if (k == KeyCode.None || k >= KeyCode.Mouse0 || !Enum.IsDefined(typeof(KeyCode), k)) return null;
                return k.ToString();
            }
            catch (Exception) { return null; }
        }

        private static KeyCode InputKey(ExtraBinding b)
        {
            if (b.Kind == BindInput.Wheel) return KeyCode.None;
            if (b.Kind == BindInput.MouseButton) return KeyCode.Mouse0 + (b.Element - ExtraBindings.FirstButtonElement);
            try { return (KeyCode)Enum.Parse(typeof(KeyCode), b.Input); }
            catch (Exception) { return KeyCode.None; }
        }

        private readonly List<KeyCode> _keysOf = new List<KeyCode>();
        private List<ExtraBinding> _keysFor;
        private int _keysCount = -1;

        /// There is at least one extra binding.
        public bool HasBindings { get { return _list.Count > 0; } }

        /// True while an extra binding on `action` (its side for an axis) is held now, or its wheel
        /// direction turned this frame: the input overlay lights the action's key for it (T-1008,
        /// author QA 2026-12-19 #21: the wheel on Jump did not light Jump). No allocation per call.
        public bool ExtraHeld(string action, bool negative)
        {
            if (_list.Count == 0 || string.IsNullOrEmpty(action)) return false;
            // every change to the list sets _keysCount to -1 (a remove and an add in one visit keep the count)
            if (!ReferenceEquals(_keysFor, _list) || _keysCount != _list.Count)
            {
                _keysOf.Clear();
                for (int i = 0; i < _list.Count; i++) _keysOf.Add(InputKey(_list[i]));
                _keysFor = _list;
                _keysCount = _list.Count;
            }
            if (_keyHeld == null) _keyHeld = KeyHeld;
            return ExtraBindings.Holds(_list, _keyHeld, Input.mouseScrollDelta.y, action, negative);
        }

        private Func<int, bool> _keyHeld;   // cached: no delegate per call
        private bool KeyHeld(int i) { return i < _keysOf.Count && _keysOf[i] != KeyCode.None && Input.GetKey(_keysOf[i]); }

        // --- each frame --------------------------------------------------------------------------

        public override void Tick()
        {
            ExtraBindingMaps.Tick(Ctx.Log, OverlayPlugin.PluginGuid);
            if (!_pruned && Time.frameCount % 30 == 0) PruneAgainstGame();

            bool shown = Time.frameCount - _drawnFrame <= 2;
            if (_armed != null)
            {
                // Never left armed with its fold off screen: it would eat the next press.
                if (!shown) Disarm();
                else if (_escFrame >= 0 && Time.frameCount > _escFrame + 1) { _escFrame = -1; CancelAdd(); }
                else
                {
                    Host.Hotkeys.HoldCapture();
                    PollCapture();
                }
            }
            if (_eatClick && Time.frameCount > _eatFrame + 1 && !Input.GetKey(KeyCode.Mouse0) && !Input.GetKey(KeyCode.Mouse1))
                _eatClick = false;

            if (_picking)
            {
                if (!shown) _picking = false;
                else if (_escFrame >= 0 && Time.frameCount > _escFrame + 1) CancelAdd();
                else Host.Hotkeys.HoldTyping();   // no hotkey fires on a typed letter
            }
            if (!shown) return;
            if (_rowsVersion != ExtraBindingMaps.Version) _rowsDirty = true;
            if (!_rowsDirty && Time.frameCount % 30 == 0)
            {
                // An overlay hotkey moved onto (or off) a bound input: no allocation to check.
                for (int i = 0; i < _rows.Count; i++)
                    if (Host.Hotkeys.Conflict(_rows[i].Key, null) != _rows[i].Clash) { _rowsDirty = true; break; }
            }
            if (_rowsDirty) RebuildRows();
            if (_picksFor != ExtraBindingMaps.Actions.Count) BuildPicks();
            if (_picking && !string.Equals(_filter, _filterShown, StringComparison.Ordinal)) Narrow();
        }

        private void PollCapture()
        {
            bool enterBinds = _pickingEnter.Binds(Time.frameCount, EnterDown(KeyCode.Return) || EnterDown(KeyCode.KeypadEnter));
            float wheel = Input.mouseScrollDelta.y;   // up is positive
            if (wheel != 0f)
            {
                Bind(wheel > 0f ? ExtraBindings.WheelUp : ExtraBindings.WheelDown);
                return;
            }
            if (!Input.anyKeyDown) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // Esc is Settings' to act on (LeaveMenuLevel -> CancelAdd), so the same press does
                // not also step the menu back; if nothing took it by the next frame, it cancels here.
                Host.Hotkeys.Swallow(KeyCode.Escape);
                _escFrame = Time.frameCount;
                return;
            }
            for (KeyCode m = KeyCode.Mouse0; m <= KeyCode.Mouse6; m++)
            {
                if (!Input.GetKeyDown(m)) continue;
                // The click that armed the capture must not bind itself.
                if ((m == KeyCode.Mouse0 || m == KeyCode.Mouse1) && Time.frameCount <= _armedFrame) continue;
                if (m <= KeyCode.Mouse1) _eatClick = true;   // nor click the window under it
                Host.Hotkeys.Swallow(m);
                Bind("Mouse" + (int)(m - KeyCode.Mouse0));
                return;
            }
            if (_keys == null) _keys = KeyboardKeys();
            for (int i = 0; i < _keys.Length; i++)
            {
                if (_keys[i] == KeyCode.Escape || !Input.GetKeyDown(_keys[i])) continue;
                if (!enterBinds && (_keys[i] == KeyCode.Return || _keys[i] == KeyCode.KeypadEnter)) continue;   // the press that picked the action
                Host.Hotkeys.Swallow(_keys[i]);
                Bind(_keys[i].ToString());
                return;
            }
        }

        // Held, or pressed this frame: a press let go within one slow frame shows only the second.
        private static bool EnterDown(KeyCode k) { return Input.GetKey(k) || Input.GetKeyDown(k); }

        private static KeyCode[] KeyboardKeys()
        {
            List<KeyCode> keys = new List<KeyCode>();
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
                if (k != KeyCode.None && k < KeyCode.Mouse0 && !keys.Contains(k)) keys.Add(k);
            return keys.ToArray();
        }

        /// Called by Settings before it draws its page: the press that binds
        /// must not also scroll the page, type into a field or click a button.
        public void CaptureEvents()
        {
            Event e = Event.current;
            if (e == null) return;
            if (_picking && e.type == EventType.KeyDown) { FilterKey(e); return; }
            // the wheel over the action list scrolls the list, not the page: the page's bar runs
            // before the page is drawn and would take every notch (checker, T-1006)
            if (_picking && e.type == EventType.ScrollWheel && GUI.enabled && _pickScrolls
                && _pickScreen.Contains(GUIUtility.GUIToScreenPoint(e.mousePosition)))
            {
                _pickFirst = RowScroll.Wheel(_pickFirst, e.delta.y, _shown.Count, ListRows);
                e.Use();
                return;
            }
            bool capturing = _armed != null || Time.frameCount == _eatFrame;
            if (capturing && (e.type == EventType.ScrollWheel || e.type == EventType.KeyDown)) e.Use();
            if (_eatClick && (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag))
            {
                if (e.type == EventType.MouseUp) _eatClick = false;
                e.Use();
            }
        }

        // The filter is typed in place (no text box): letters narrow, Backspace takes one back,
        // Enter picks the tinted row, the first on screen (T-1050), Esc leaves.
        private bool _filterAll;

        private void FilterKey(Event e)
        {
            // Esc is Settings' to act on (LeaveMenuLevel -> CancelAdd): in the pause menu the game's Esc
            // read comes after this event, and must still see the step open, or it closes the window
            // (tester run 44). If nothing took it two frames on, Tick cancels here.
            if (e.keyCode == KeyCode.Escape) { if (_escFrame < 0) _escFrame = Time.frameCount; return; }
            e.Use();
            MenuRows.CaretKey();
            // Ctrl+A selects the filter; Backspace or a letter then replaces it (T-1005, author QA 2026-12-19 #17)
            if ((e.control || e.command) && e.keyCode == KeyCode.A) { _filterAll = _filter.Length > 0; return; }
            if ((e.control || e.command) && !e.alt) return;   // Ctrl+A's own letter event types nothing (AltGr = Ctrl+Alt still types)
            bool all = _filterAll;
            _filterAll = false;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
            {
                int at = _filterShown != null ? RowScroll.EnterRow(_pickFirst, _shown.Count, ListRows) : -1;
                if (at >= 0) Arm(_picks[_shown[at]], true);
                return;
            }
            if (e.keyCode == KeyCode.Backspace)
            {
                if (all) _filter = "";
                else if (_filter.Length > 0) _filter = _filter.Substring(0, _filter.Length - 1);
                return;
            }
            char c = e.character;
            if (c >= ' ' && c != '\u007f' && (all || _filter.Length < 30)) _filter = all ? c.ToString() : _filter + c;
            else if (all && c == '\0') _filterAll = true;   // Ctrl or Shift alone keeps the selection
        }

        /// Adding a binding is under way (Esc's first level in Settings).
        public bool AddOpen { get { return _picking || _armed != null; } }

        /// Esc: leaves the action list or the wait for the press.
        public void CancelAdd()
        {
            _escFrame = -1;
            if (_armed != null) Disarm();
            else if (!_picking) return;
            _picking = false;
            _status.text = "";
            Ctx.Log.LogInfo("Game controls: adding cancelled.");
        }

        private void Arm(Pick p, bool byEnter)
        {
            _armed = p;
            _armedFrame = Time.frameCount;
            _pickingEnter.Picked(_armedFrame, byEnter);
            _picking = false;
            GUIUtility.keyboardControl = 0;   // the filter field gives the keys back
            _armedText.text = p.Label.text.ToUpperInvariant();   // the picker's words (T-1007)
            _status.text = "";
        }

        private void Disarm()
        {
            _armed = null;
            _escFrame = -1;
            Host.Hotkeys.ReleaseCapture();
        }

        private void Bind(string input)
        {
            Pick p = _armed;
            Disarm();
            _eatFrame = Time.frameCount;
            if (p == null) return;
            ExtraBinding b = ExtraBindings.Make(p.A.Name, p.Negative, input, KeyName);
            string text = p.A.LabelFor(p.Negative) + " = " + ExtraBindings.InputLabel(input);
            if (b == null) { _status.text = input + " cannot be bound."; return; }
            for (int i = 0; i < _list.Count; i++)
                if (_list[i].Same(b)) { _status.text = "Already in the list."; return; }
            ExtraBinding other = ExtraBindings.Clashing(_list, b);
            if (other != null)
            {
                _status.text = ExtraBindings.InputLabel(input) + " already does " + ActionText(other) + ".";
                Ctx.Log.LogInfo("Game controls: refused " + text + " [" + b.Token + "] - " + other.Token + " already on it.");
                return;
            }
            string game = ExtraBindingMaps.GameUses(b, true);
            if (game.Length > 0)
            {
                _status.text = ExtraBindings.InputLabel(input) + " already does " + game + " in the game.";
                Ctx.Log.LogInfo("Game controls: refused " + text + " [" + b.Token + "] - the game has it on " + game + ".");
                return;
            }
            ExtraBindings.AddUnique(_list, b);
            _keysCount = -1;   // ExtraHeld reads the keys again
            Save();
            ExtraBindingMaps.SetBindings(_list, false, Ctx.Log, OverlayPlugin.PluginGuid);
            string where = ExtraBindingMaps.Where(b) ?? "applied when the game's controls are ready";
            Ctx.Log.LogInfo("Game controls: added " + text + " [" + b.Token + "] (" + where + ").");
            _status.text = "";   // the new row says it, and its note carries a clash (T-1068)
            _rowsDirty = true;
        }

        private void Remove(int i)
        {
            if (i < 0 || i >= _list.Count) return;
            ExtraBinding b = _list[i];
            string text = _rows.Count > i ? _rows[i].Text.text : b.Token;
            _list.RemoveAt(i);
            _keysCount = -1;
            Save();
            ExtraBindingMaps.SetBindings(_list, false, Ctx.Log, OverlayPlugin.PluginGuid);
            Ctx.Log.LogInfo("Game controls: removed " + text + " [" + b.Token + "].");
            _status.text = "";   // the row is gone (T-1068)
            _rowsDirty = true;
        }

        // --- texts, built when they change --------------------------------------------------------

        private static string ActionText(ExtraBinding b)
        {
            ExtraBindingMaps.ActionInfo a = ExtraBindingMaps.Find(b.Action);
            return a != null ? RemapWords.Row(a.Name, a.Axis, b.Negative, a.LabelFor(b.Negative)) : b.Action + (b.Negative ? " -" : "");
        }

        /// Once the game's maps are read: drops a saved binding whose input
        /// the game has on a different action. One log line each.
        private void PruneAgainstGame()
        {
            if (_pruned || _list.Count == 0 || !ExtraBindingMaps.Ready) return;
            if (ExtraBindingMaps.Where(_list[0]) == null) return;   // not attached yet
            // Read every entry first: a failed read prunes nothing and is retried.
            string[] uses = new string[_list.Count];
            for (int i = 0; i < _list.Count; i++)
                if (!ExtraBindingMaps.TryGameUses(_list[i], true, out uses[i])) return;
            _pruned = true;
            bool changed = false;
            for (int i = _list.Count - 1; i >= 0; i--)
            {
                string game = uses[i];
                if (game.Length == 0) continue;
                Ctx.Log.LogWarning("Game controls: dropped saved '" + _list[i].Token + "' - the game has " + ExtraBindings.InputLabel(_list[i].Input) + " on " + game + ".");
                _list.RemoveAt(i);
                _keysCount = -1;
                changed = true;
            }
            if (!changed) return;
            Save();
            ExtraBindingMaps.SetBindings(_list, false, Ctx.Log, OverlayPlugin.PluginGuid);
            _rowsDirty = true;
        }

        private string ClashNote(ExtraBinding b, KeyCode key)
        {
            string note = "";
            string game = ExtraBindingMaps.GameUses(b);
            if (game.Length > 0) note = "also " + game + " in the game's controls";
            HotkeyMap.Binding hot = Host.Hotkeys.Conflict(key, null);
            if (hot != null) note += (note.Length > 0 ? "; " : "") + "also the overlay's '" + hot.Description + "' key";
            return note;
        }

        private void RebuildRows()
        {
            _rowsDirty = false;
            _rowsVersion = ExtraBindingMaps.Version;
            while (_rows.Count < _list.Count) _rows.Add(new Row());
            if (_rows.Count > _list.Count) _rows.RemoveRange(_list.Count, _rows.Count - _list.Count);
            for (int i = 0; i < _list.Count; i++)
            {
                ExtraBinding b = _list[i];
                Row r = _rows[i];
                r.B = b;
                r.Key = InputKey(b);
                r.Clash = Host.Hotkeys.Conflict(r.Key, null);
                string action = ActionText(b);   // the picker's words (T-1007)
                r.Text.text = action + " = " + ExtraBindings.InputLabel(b.Input);
                r.In.text = ExtraBindings.InputLabel(b.Input).ToUpperInvariant();
                r.Act.text = action.ToUpperInvariant();
                string where = ExtraBindingMaps.Where(b);
                string note = where != null && where.StartsWith("not ", StringComparison.Ordinal) ? where : "";
                string clash = ClashNote(b, r.Key);
                if (clash.Length > 0) note += (note.Length > 0 ? "; " : "") + clash;
                r.Note.text = note.Length > 0 ? char.ToUpper(note[0]) + note.Substring(1) + "." : "";
            }
            _failed = ExtraBindingMaps.Failed;
            _waiting.text = _failed
                ? "Key remaps are not working: " + ExtraBindingMaps.Status + ". The game's controls are unchanged."
                : ExtraBindingMaps.Ready ? "" : "Waiting for the game's controls...";
        }

        private void BuildPicks()
        {
            _picksFor = ExtraBindingMaps.Actions.Count;
            _picks.Clear();
            for (int i = 0; i < ExtraBindingMaps.Actions.Count; i++)
            {
                ExtraBindingMaps.ActionInfo a = ExtraBindingMaps.Actions[i];
                if (RemapWords.Hidden(a.Category, a.Label)) continue;   // menus, chat, the book's chapters (T-1007)
                AddPick(a, false);
                if (a.Axis) AddPick(a, true);
            }
            _filterShown = null;
            _rowsDirty = true;
        }

        private void AddPick(ExtraBindingMaps.ActionInfo a, bool negative)
        {
            Pick p = new Pick();
            p.A = a;
            p.Negative = negative;
            // plain words, no "(HORIZONTAL -)" after them; the search also takes the game's name and
            // the words a runner types for it ("use", "interact": Take) (T-1007, author QA 2026-12-19 #19)
            string label = a.LabelFor(negative);
            string shown = RemapWords.Row(a.Name, a.Axis, negative, label);
            p.Label = new GUIContent(shown);
            p.Upper = new GUIContent(shown.ToUpperInvariant());
            p.Search = RemapWords.Search(a.Name, a.Axis, negative, label);
            _picks.Add(p);
        }

        private void Narrow()
        {
            _filterShown = _filter;
            _pickFirst = 0;
            _shown.Clear();
            string f = (_filter ?? "").Trim().ToLowerInvariant();
            for (int i = 0; i < _picks.Count; i++)
                if (f.Length == 0 || _picks[i].Search.IndexOf(f, StringComparison.Ordinal) >= 0) _shown.Add(i);
        }

        // --- Settings > Key remaps -------------------------------------------------------------

        /// The page's contents at (x, y), width w; returns the y under them.
        public float DrawSettings(float x, float y, float w)
        {
            x += MenuRows.BandPad; w -= MenuRows.BandPad * 2f;   // `w` is the column's extent; a page with no band keeps its rows in (T-0882)
            _drawnFrame = Time.frameCount;
            if (_waiting.text.Length > 0) y += DrawWaiting(x, y, w) + 8f;

            int remove = -1;
            int n = Mathf.Min(_rows.Count, _list.Count);
            for (int i = 0; i < n; i++)
            {
                Row r = _rows[i];
                MenuRows.RowLine(x, y, w);
                DrawPair(x, y, w - SlotW - 8f, r.In, r.Act, MenuRows.White, MenuRows.White);
                Rect slot = new Rect(x + w - SlotW, y, SlotW, RowH);
                bool sh = MenuRows.Hot(slot) && !AddOpen;
                Icons.Draw(IconKind.Cross, slot.center.x, slot.center.y, 12f, sh ? MenuRows.Hover : MenuRows.Grey);
                if (!AddOpen && MenuRows.Click(slot)) remove = i;
                y += RowH;
                if (r.Note.text.Length > 0) y += UiText.DrawDim(x, y + 2f, w, r.Note) + 6f;
            }
            if (remove >= 0) Remove(remove);

            // the + row (or the adding row in its place), with a line above and under it
            MenuRows.RowLine(x, y, w);
            Rect add = new Rect(x, y, w, RowH);
            if (_armed != null)
            {
                DrawPair(x, y, w, DotsText, _armedText, MenuRows.Yellow, MenuRows.Yellow);
            }
            else if (_picking)
            {
                if (_filterShownText.text != _filter) _filterShownText.text = _filter;
                float fw = MenuRows.Width(_filterShownText, MRowSize, true);
                if (_filterAll) MenuRows.Fill(new Rect(x - 1f, y + 6f, fw + 2f, RowH - 12f), MenuRows.SelectionTint);
                MenuRows.Text(new Rect(x, y, w, RowH), _filterShownText, MRowSize, TextAnchor.MiddleLeft, MenuRows.Yellow, true);
                if (MenuRows.CaretOn) MenuRows.Fill(new Rect(x + fw + 2f, y + 6f, 2f, RowH - 12f), MenuRows.Yellow);   // the caret, blinking (T-1013)
            }
            else
            {
                bool hot = MenuRows.Hot(add);
                MenuRows.Text(add, PlusText, 18, TextAnchor.MiddleCenter, hot ? MenuRows.Hover : MenuRows.White, false);
                if (MenuRows.Click(add))
                {
                    _picking = true;
                    _filter = "";
                    _filterAll = false;
                    _filterShown = null;
                    _status.text = "";
                    Ctx.Log.LogInfo("Game controls: adding - pick the game action.");
                }
            }
            y += RowH;
            MenuRows.RowLine(x, y, w);

            if (_picking) y = DrawPicker(x, y, w);
            if (_status.text.Length > 0) y += UiText.DrawDim(x, y + 6f, w, _status) + 10f;
            return y;
        }

        // "MOUSE 4 -> JUMP" at (x, y): the input, a grey arrow, the action. Returns the drawn width.
        private float DrawPair(float x, float y, float w, GUIContent input, GUIContent action, Color a, Color b)
        {
            float iw = MenuRows.Width(input, MRowSize, true);
            MenuRows.Text(new Rect(x, y, iw + 2f, RowH), input, MRowSize, TextAnchor.MiddleLeft, a, true);
            float ax = x + iw + 12f;
            MenuRows.Text(new Rect(ax, y, 20f, RowH), ArrowText, MRowSize, TextAnchor.MiddleCenter, MenuRows.Grey, false);
            float tx = ax + 32f;
            MenuRows.Text(new Rect(tx, y, Mathf.Max(0f, x + w - tx), RowH), action, MRowSize, TextAnchor.MiddleLeft, b, true);
            return tx - x;
        }

        private float DrawWaiting(float x, float y, float w)
        {
            if (!_failed) return UiText.DrawDim(x, y, w, _waiting);
            if (_failStyle == null) _failStyle = UiKit.Style(UiText.Plain);
            _failStyle.normal.textColor = UiKit.Warn;   // follows a theme change
            return UiText.Draw(x, y, w, _waiting, _failStyle);
        }

        private int _pickFirst;
        private static readonly Color EnterBand = new Color(1f, 1f, 1f, 0.08f);
        private Rect _pickScreen;   // the list in screen points, for CaptureEvents' wheel
        private bool _pickScrolls;
        private const int PickBarId = 0x5e9a;

        // The game's actions that match the typed letters, ListRows at a time: the wheel scrolls them
        // and a bar at the right shows where (T-1006, author QA 2026-12-19 #18: the rest was a
        // bare "+N" he could not reach).
        private float DrawPicker(float x, float y, float w)
        {
            _pickScrolls = false;   // until the list below is drawn
            if (_picks.Count == 0) return y;   // the waiting line above says why
            if (_filterShown == null) return y + RowH;   // the list is built on the next Tick
            if (_shown.Count == 0)
            {
                MenuRows.Text(new Rect(x, y, w, RowH), NoMatchText, MRowSize, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                return y + RowH;
            }
            int count = Mathf.Min(_shown.Count, ListRows);
            bool scrolls = _shown.Count > ListRows;
            float bw = scrolls ? FlatBar.Width + 8f : 0f;
            Rect list = new Rect(x, y, w, count * RowH);
            _pickScrolls = scrolls;
            float px = WinPx.K;
            Vector2 s0 = GUIUtility.GUIToScreenPoint(new Vector2(x * px, y * px));
            _pickScreen = new Rect(s0.x, s0.y, w * px, count * RowH * px);
            // the bar every menu list has (FlatBar.Draw: the wheel one row a notch, drag, a click on the track)
            _pickFirst = scrolls
                ? FlatBar.Draw(PickBarId, new Rect(x + w - FlatBar.Width, y, FlatBar.Width, count * RowH), list, _shown.Count, ListRows, _pickFirst)
                : 0;
            Pick chosen = null;
            for (int i = 0; i < count; i++)
            {
                if (_pickFirst + i >= _shown.Count) break;
                Pick p = _picks[_shown[_pickFirst + i]];
                Rect r = new Rect(x, y, w - bw, RowH);
                bool hot = MenuRows.Hot(r);
                if (i == 0) MenuRows.Fill(r, EnterBand);   // the row Enter takes, tinted as the dropdowns' (T-1050)
                MenuRows.Text(new Rect(x + 16f, y, w - 16f - bw, RowH), p.Upper, MRowSize, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : i == 0 ? MenuRows.White : MenuRows.Dim, false);
                if (MenuRows.Click(r)) chosen = p;
                y += RowH;
            }
            if (chosen != null) Arm(chosen, false);
            return y;
        }
    }
}
