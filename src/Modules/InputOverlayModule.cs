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
    // Input overlay (T-0302, redone T-0746; author, 2026-12-13): the keys and
    // mouse buttons you press, drawn on the game screen as ONE block shaped
    // like a keyboard (mock docs/mocks/T-0712-edithud.html rev 3b). Each key
    // the runner has sits where it does on a keyboard (Data/KeyBlock), the
    // mouse is M1 / M3 / M2 square tiles flush against the right; keys are
    // faint until held and filled in the pressed colour while held, as the
    // replay viewer draws them. The block is moved and sized as one piece.
    //
    // - It reads the raw keys (Input.GetKey), never the game's actions: what
    //   the fingers did. Action names under the keys are optional text (the
    //   game's default action for the key, Game/GameActions). One addition
    //   (T-1008): a key remap's input held (Settings > KEY REMAPS, the wheel
    //   on Jump) lights the key of the action it performs.
    // - Nothing is drawn while a cursor shows (menus, inventory, the F2
    //   window) - except in Edit HUD, where the block can be placed.
    // - Set up in Edit HUD > Inputs (DrawElementPage); saved in the HUD
    //   profile (@Inputs.*). The old `[Inputs] Layout` entry stays readable:
    //   the first run takes its keys into the key list.
    // - Sampled in Tick (one Input.GetKey per key, no allocation), drawn on
    //   Repaint only from cached contents. Off = nothing sampled or drawn.
    //
    // Writes no game state: not practice-only, available in run mode.
    // ------------------------------------------------------------------
    public sealed class InputOverlayModule : OverlayModule, IHudElement, IHudDrawn
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }

        public override string Id { get { return "inputs"; } }
        public override string DisplayName { get { return "Input overlay"; } }

        private const string SnapId = "inputs";
        private const float EdgeGrab = 6f;       // the frame's grab, as the finish screen's
        private const float DragStartPx = 4f;    // a press that moves less is a click (picks the key)
        private const int LabelBase = 15, NameBase = 10, NameMin = 8;   // the mock's 10 px names (T-0862)
        private const float MinOpacity = 0.1f;
        private const float DefaultOpacity = 0.8f;   // the mock's 80 (T-0835); a saved value stays
        private const float WriteAfter = 0.5f;

        private sealed class Cell
        {
            public BlockCell Spot;
            public KeyCode Code;
            public bool Ok;              // the key name parsed
            public GUIContent Label;
            public GUIContent Action;    // the game's action in small text (null: none)
            public bool Down;            // held this frame
            // A replay (T-0783): the game's actions the key stands for (resolved once), and
            // whether the watched run ever pressed one of them (a cell it never pressed hides).
            public int[] Acts, Signs;
            public int ActN = -1;
            public bool Unused;
            public Rect Rect;            // as last drawn (virtual pixels)
            public int FitSize, NameFitSize;
        }

        // Pressed colours, cycled by the swatch (name, fill, text on it).
        private static readonly string[] ColourNames = { "White", "Yellow", "Green", "Red", "Blue" };
        private static readonly Color[] Colours =
        {
            new Color(1f, 1f, 1f, 0.92f), MenuRows.Yellow, new Color(60f / 255f, 200f / 255f, 90f / 255f, 1f),
            new Color(235f / 255f, 80f / 255f, 60f / 255f, 1f), new Color(90f / 255f, 160f / 255f, 1f, 1f)
        };

        private ConfigEntry<bool> _on, _onlyPressed, _mouseCfg, _namesCfg;
        private ConfigEntry<string> _keysCfg, _layoutCfg;
        private ConfigEntry<float> _pitchCfg, _opacityCfg, _xCfg, _yCfg;
        private ConfigEntry<int> _colourCfg;

        private KeyBlock _block = new KeyBlock();
        private readonly List<Cell> _cells = new List<Cell>();
        private List<string> _keys = new List<string>();
        private string _builtKeys;
        private bool _builtMouse, _builtNames, _builtReady;
        private bool _fitDirty = true;
        private float _fitPitch = -1f;
        private Rect _blockRect;

        private static readonly KeyCode[] AllKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        private readonly int[] _pickActs = new int[InputActionTable.MaxPerKey], _pickSigns = new int[InputActionTable.MaxPerKey];

        // Live values the sliders give while dragged; written after a pause (one config save, not one a frame).
        private float _pitchNow = -1f, _pitchWriteAt, _opacityNow = -1f, _opacityWriteAt;
        private bool _pitchPending, _opacityPending;
        private float Pitch { get { return _pitchNow >= 0f ? _pitchNow : KeyBlock.ClampPitch(_pitchCfg.Value); } }
        private float Opacity { get { return Mathf.Clamp(_opacityNow >= 0f ? _opacityNow : _opacityCfg.Value, MinOpacity, 1f); } }

        // Edit HUD state.
        private bool _capturing;
        private readonly GUIContent _status = new GUIContent("");
        private bool _press, _dragging;
        private Vector2 _pressPos, _dragOffset;
        private float _dragX, _dragY;
        private int _resizing;          // EditRows.FrameEdges: 1 right, 4 left, 2 bottom, 8 top
        private Vector2 _resizeStart;
        private float _resizePitch, _resizeStartPitch, _resizeX, _resizeY, _resizeRight, _resizeBottom, _resizeW, _resizeH;

        private GUIStyle _txt, _txtLit, _nameTxt, _nameLit;
        private int _stylesColour = -1;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _on = ctx.Config.Bind("Inputs", "On", false, "Show the input overlay: the keys and mouse buttons you press, on the game screen.");
            _onlyPressed = ctx.Config.Bind("Inputs", "OnlyPressed", false, "Show a key or button only while it is held (exact, no fade). Edit HUD still shows every key.");
            _keysCfg = ctx.Config.Bind("Inputs", "Keys", "",
                "The keys of the input overlay, by Unity key name, separated by ','. Empty: not set yet (the first run takes the keys of the old Layout, or the game's default keys); '-': none. Set up in Edit HUD.");
            _mouseCfg = ctx.Config.Bind("Inputs", "MouseButtons", true, "Show the mouse buttons (M1, M3, M2) beside the keys.");
            _namesCfg = ctx.Config.Bind("Inputs", "ActionNames", false, "Write the game's action in small text inside each key (Forward, Jump...).");
            _pitchCfg = ctx.Config.Bind("Inputs", "KeySize", KeyBlock.Pitch, "The pitch of the keys in pixels (48 = 100 %). Size the block by its frame in Edit HUD.");
            _opacityCfg = ctx.Config.Bind("Inputs", "Opacity", DefaultOpacity, "How solid the keys not pressed are, 0.1 to 1.");
            _colourCfg = ctx.Config.Bind("Inputs", "PressedColour", 0, "The colour of a held key: 0 White, 1 Yellow, 2 Green, 3 Red, 4 Blue.");
            _xCfg = ctx.Config.Bind("Inputs", "X", -1f, "The block's left edge in pixels (-1 = bottom centre).");
            _yCfg = ctx.Config.Bind("Inputs", "Y", -1f, "The block's top edge in pixels (-1 = bottom centre).");
            // The old layout (T-0302): read once for its keys, kept readable (and in the profile files that hold it).
            _layoutCfg = ctx.Config.Bind("Inputs", "Layout", "",
                "The input overlay's old tiles (before T-0746), read once to take their keys into Keys; not written any more.");
            HudWidgets widgets = Host.Hud.Widgets;
            widgets.AddElement(this);
            DeclareEditRows(ctx.Settings);
            widgets.RegisterProfileEntry(_on, null);
            widgets.RegisterProfileEntry(_onlyPressed, null);
            widgets.RegisterProfileEntry(_keysCfg, null);
            widgets.RegisterProfileEntry(_mouseCfg, null);
            widgets.RegisterProfileEntry(_namesCfg, null);
            widgets.RegisterProfileEntry(_pitchCfg, delegate (object v) { _pitchPending = false; _pitchNow = -1f; _pitchCfg.Value = (float)v; }, ProfileUnit.Size);
            widgets.RegisterProfileEntry(_opacityCfg, delegate (object v) { _opacityPending = false; _opacityNow = -1f; _opacityCfg.Value = (float)v; });
            widgets.RegisterProfileEntry(_colourCfg, null);
            widgets.RegisterProfileX(_xCfg, StoredWidth);
            widgets.RegisterProfileEntry(_yCfg, null, ProfileUnit.Y);
            widgets.RegisterProfileEntry(_layoutCfg, null, ProfileUnit.InputTiles);
        }

        // The block's width in a profile file, by the keys and the size stored there.
        private float StoredWidth(HudProfile p)
        {
            float pitch;
            if (!float.TryParse(p.Get("Inputs.KeySize"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pitch)) pitch = KeyBlock.Pitch;
            string keys = p.Get("Inputs.Keys");
            KeyBlock block = InputKeyList.IsUnset(keys) ? _block : KeyBlock.Build(InputKeyList.Parse(keys), p.Get("Inputs.MouseButtons") != "false");
            return block.IsEmpty ? 0f : block.WidthAt(KeyBlock.ClampPitch(pitch));
        }

        private bool Editing { get { return Host != null && Host.Hud.Widgets != null && Host.Hud.Widgets.Editing; } }

        // --- the key list ------------------------------------------------------------

        // Keys never set (a first run, or a profile from before T-0746): the old layout's keys,
        // else the game's defaults. After the active profile was put in, so the result is written to it.
        private void MigrateIfUnset()
        {
            if (!InputKeyList.IsUnset(_keysCfg.Value)) return;
            InputLayout old = InputLayout.Parse(_layoutCfg.Value);
            List<string> keys = InputKeyList.FromLayout(old);
            string from;
            if (old.Tiles.Count > 0)
            {
                from = "the old layout";
                bool mouse = InputKeyList.LayoutHadMouse(old);
                float ox, oy;
                if (InputKeyList.LayoutOrigin(old, out ox, out oy)) { _xCfg.Value = ox; _yCfg.Value = oy; }
                _mouseCfg.Value = mouse;
            }
            else
            {
                from = "the game's default keys";
                GameActions.Ensure(Ctx.Log);
                keys = InputKeyList.Defaults(GameActions.Ready ? GameActions.Table : null);
            }
            _keysCfg.Value = InputKeyList.Format(keys);
            Ctx.Log.LogInfo("Inputs: keys taken from " + from + ": " + _keysCfg.Value + ".");
        }

        private void CommitKeys()
        {
            _keysCfg.Value = InputKeyList.Format(_keys);
        }

        // Rebuilt when the key list, the mouse tick, the action names or the game's actions changed.
        private void EnsureBuilt()
        {
            bool names = _namesCfg.Value;
            bool ready = names && GameActions.Ready;
            if (_builtKeys != null && _builtKeys == _keysCfg.Value && _builtMouse == _mouseCfg.Value && _builtNames == names && _builtReady == ready) return;
            _builtKeys = _keysCfg.Value;
            _builtMouse = _mouseCfg.Value;
            _builtNames = names;
            _builtReady = ready;
            _keys = InputKeyList.Parse(_builtKeys);
            _block = KeyBlock.Build(_keys, _builtMouse);
            _cells.Clear();
            for (int i = 0; i < _block.Cells.Count; i++)
            {
                Cell c = new Cell();
                c.Spot = _block.Cells[i];
                c.Label = new GUIContent(KeyboardGrid.LabelFor(c.Spot.Key));
                try { c.Code = (KeyCode)Enum.Parse(typeof(KeyCode), c.Spot.Key); c.Ok = true; }
                catch (Exception) { c.Ok = false; }
                if (ready)
                {
                    string word = ActionWord(c.Spot.Key);
                    if (word.Length > 0) c.Action = new GUIContent(word);
                }
                _cells.Add(c);
            }
            _fitDirty = true;
        }

        /// The game's action a key stands for by default, in capitals ("" none or not read).
        private string ActionWord(string key)
        {
            if (!GameActions.Ready) return "";
            int n = GameActions.Table.Resolve(key, _pickActs, _pickSigns);
            if (n <= 0) return "";
            return InputActionTable.Label(GameActions.Table.NameOf(_pickActs[0]), _pickSigns[0]).ToUpperInvariant();
        }

        // --- sampling (Tick) -------------------------------------------------------------

        public override void Tick()
        {
            if (_on == null) return;
            MigrateIfUnset();
            WritePending();
            if (!_on.Value && !ReplayAsks)
            {
                // off, but its Edit HUD page may be open: its KEYS rows need the list and ADD KEY's press (T-0837)
                if (InputKeyList.PageNeedsKeys(false, false, Host.Hud.Widgets != null && Host.Hud.Widgets.IsPicked(this)))
                {
                    EnsureBuilt();
                    if (_capturing) { Host.Hotkeys.HoldCapture(); CaptureKey(); }
                }
                else _capturing = false;
                return;
            }
            bool editing = Editing;
            if (!editing)
            {
                _capturing = false;
                if (_status.text.Length > 0) _status.text = "";   // a closed Edit HUD forgets its message
            }
            else if (_capturing && !Host.Hud.Widgets.IsPicked(this)) _capturing = false;   // its page was left: the next key is not for the block
            if (_capturing) Host.Hotkeys.HoldCapture();
            if (_namesCfg.Value) GameActions.Ensure(Ctx.Log);
            EnsureBuilt();
            bool live = editing || !Cursor.visible;
            if (_capturing) CaptureKey();
            TrackEditorClicks(editing);
            if (ReplayInputs()) return;   // Edit HUD over a replay too: never the live keys (T-0971)
            // a key remap (Settings > KEY REMAPS) lights the key of the action it performs (T-1008)
            if (_controls == null) _controls = Host.Find<GameControlsModule>();
            bool extras = live && !editing && _controls != null && _controls.HasBindings;
            if (extras) { GameActions.Ensure(Ctx.Log); extras = GameActions.Ready; }
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell c = _cells[i];
                bool down = live && c.Ok && Input.GetKey(c.Code);
                if (!down && extras) down = ExtraDown(c);
                // T-0378: a click that runs the editor is not an input
                if (down && editing && ((c.Code == KeyCode.Mouse0 && _editorClick0) || (c.Code == KeyCode.Mouse1 && _editorClick1))) down = false;
                c.Down = down;
            }
        }

        // In a replay (T-0783; ui-pass *For the builders*: "the input overlay shows only the
        // inputs the recorded run pressed, in the viewer's Edit HUD look"): each key lights when
        // the watched run held the game action that key stands for (GameActions.ReplayHeld, set by
        // the replay), and a key whose actions the run never pressed is not drawn. The raw keys
        // are never read while a replay plays (T-0971): no recorded inputs, or the game's actions
        // not read, draws no key. False when no replay plays (then the raw keys as always).
        private bool ReplayInputs()
        {
            if (Ctx.Replay == null || !Ctx.Replay.On) { _replayCells = false; return false; }
            GameActions.Ensure(Ctx.Log);
            Func<int, int, bool> held = GameActions.Ready ? GameActions.ReplayHeld : null;
            Func<int, int, bool> pressed = GameActions.ReplayPressed;
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell c = _cells[i];
                if (held != null) EnsureActs(c);
                bool down, used;
                ReplayKeyMap.Light(held, pressed, c.Acts, c.Signs, c.ActN, out down, out used);
                c.Down = down;
                c.Unused = !used;
            }
            _replayCells = true;
            return true;
        }

        private bool _replayCells;
        private GameControlsModule _controls;

        // The cell's key stands for an action an extra binding holds now.
        private bool ExtraDown(Cell c)
        {
            EnsureActs(c);
            for (int j = 0; j < c.ActN; j++)
                if (_controls.ExtraHeld(GameActions.Table.NameOf(c.Acts[j]), c.Signs[j] < 0)) return true;
            return false;
        }

        // The game actions the cell's key stands for, once per cell (its key does not change while the list does not).
        private static void EnsureActs(Cell c)
        {
            if (c.ActN >= 0) return;
            c.Acts = new int[InputActionTable.MaxPerKey];
            c.Signs = new int[InputActionTable.MaxPerKey];
            c.ActN = Math.Max(0, GameActions.Table.Resolve(c.Spot.Key, c.Acts, c.Signs));
        }

        // A replay with its INPUTS on draws the overlay though Show is off (the replay's own
        // choice, the saved setting untouched, T-0820): the bar's lit word means drawn.
        private bool ReplayAsks
        {
            get { return Ctx.Replay != null && Ctx.Replay.On && Ctx.Replay.Inputs && !Editing; }
        }

        // The sliders' values land in the config after a pause, in one save.
        private void WritePending()
        {
            float now = Time.unscaledTime;
            if (_pitchPending && now >= _pitchWriteAt)
            {
                _pitchPending = false;
                _pitchCfg.Value = _pitchNow;
                _pitchNow = -1f;
                Ctx.Log.LogInfo("Inputs: size " + Mathf.RoundToInt(_pitchCfg.Value / KeyBlock.Pitch * 100f) + "%.");
            }
            if (_opacityPending && now >= _opacityWriteAt)
            {
                _opacityPending = false;
                _opacityCfg.Value = _opacityNow;
                _opacityNow = -1f;
                Ctx.Log.LogInfo("Inputs: opacity " + Mathf.RoundToInt(_opacityCfg.Value * 100f) + "%.");
            }
        }

        // T-0378: in Edit HUD a left / right press that lands on the block or on the F2 window
        // runs the editor (drag, resize, pick); it does not light M1 / M2 until released.
        private bool _editorClick0, _editorClick1;

        private void TrackEditorClicks(bool editing)
        {
            if (!editing) { _editorClick0 = _editorClick1 = false; return; }
            bool d0 = Input.GetMouseButtonDown(0), d1 = Input.GetMouseButtonDown(1);
            if (d0 || d1)
            {
                bool over = OverEditor();
                if (d0) _editorClick0 = over;
                if (d1) _editorClick1 = over;
            }
            if (!Input.GetMouseButton(0) && !_press && _resizing == 0) _editorClick0 = false;
            if (!Input.GetMouseButton(1)) _editorClick1 = false;
        }

        private bool OverEditor()
        {
            float f = Host.Hud.Settings.Ui.F;
            Vector2 p = new Vector2(Input.mousePosition.x / f, (Screen.height - Input.mousePosition.y) / f);
            if (_blockRect.width > 0f && ExpandedBlock().Contains(p)) return true;
            MainWindowModule main = Host.Find<MainWindowModule>();
            return main != null && Host.Hud.Settings.Virtual(main.ScreenRect).Contains(p);
        }

        private Rect ExpandedBlock()
        {
            return new Rect(_blockRect.x - EdgeGrab, _blockRect.y - EdgeGrab, _blockRect.width + 2f * EdgeGrab, _blockRect.height + 2f * EdgeGrab);
        }

        /// "Add key": the next key press becomes a key of the block.
        private void CaptureKey()
        {
            if (!Input.anyKeyDown) return;
            for (int i = 0; i < AllKeys.Length; i++)
            {
                KeyCode k = AllKeys[i];
                if (!Input.GetKeyDown(k)) continue;
                string name = k.ToString();
                if (name.StartsWith("Mouse", StringComparison.Ordinal))
                {
                    // the clicks that run this window: say so, keep waiting (T-0444)
                    SetStatus("Use the Mouse buttons tick.");
                    continue;
                }
                _capturing = false;
                Host.Hotkeys.ReleaseCapture();
                if (k == KeyCode.Escape) { MenuRows.NoteEscUsed(); SetStatus(""); return; }
                Host.Hotkeys.Swallow(k);   // the key only adds itself; its own hotkey waits for the release
                AddKey(name);
                return;
            }
        }

        // --- changes (Edit HUD) ----------------------------------------------------------------

        private void SetStatus(string text)
        {
            _status.text = text;
        }

        private void AddKey(string key)
        {
            int r = InputKeyList.Add(_keys, key);
            if (r == 1) { SetStatus(KeyboardGrid.LabelFor(key) + " is already added."); return; }
            if (r == 2) { SetStatus(InputKeyList.CannotShow(key)); return; }
            if (r == 3) { SetStatus("No room for another key."); return; }
            CommitKeys();
            EnsureBuilt();
            SetStatus("");
            Ctx.Log.LogInfo("Inputs: key " + key + " added.");
        }

        private void RemoveKey(string key)
        {
            if (!InputKeyList.Remove(_keys, key)) return;
            CommitKeys();
            EnsureBuilt();
            SetStatus("");
            Ctx.Log.LogInfo("Inputs: key " + key + " removed.");
        }

        private readonly SecondClick _defaultArm = new SecondClick();

        private bool DefaultsDiffer()
        {
            GameActions.Ensure(Ctx.Log);
            return InputKeyList.DiffersFrom(_keys, InputKeyList.Defaults(GameActions.Ready ? GameActions.Table : null), _mouseCfg.Value);
        }

        private void DefaultKeys()
        {
            GameActions.Ensure(Ctx.Log);
            _keys = InputKeyList.Defaults(GameActions.Ready ? GameActions.Table : null);
            CommitKeys();
            _mouseCfg.Value = true;
            EnsureBuilt();
            SetStatus("");
            Ctx.Log.LogInfo("Inputs: default keys " + _keysCfg.Value + " with the mouse.");
        }

        // --- drawing -----------------------------------------------------------------------------

        private void EnsureStyles()
        {
            int colour = Mathf.Clamp(_colourCfg.Value, 0, Colours.Length - 1);
            if (_txt != null && _stylesColour == colour) return;
            if (_txt == null)
            {
                GUIStyle t = UiKit.Style(GUI.skin.label);
                t.alignment = TextAnchor.MiddleCenter;
                t.fontSize = LabelBase;
                t.fontStyle = FontStyle.Bold;
                t.padding = new RectOffset(0, 0, 0, 0);
                t.wordWrap = false;
                t.clipping = TextClipping.Overflow;
                t.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
                _txt = t;
                _nameTxt = UiKit.Style(t);
                _nameTxt.fontStyle = FontStyle.Normal;
                _nameTxt.fontSize = NameBase;
                _txtLit = UiKit.Style(t);
                _nameLit = UiKit.Style(_nameTxt);
            }
            _stylesColour = colour;
            Color fill = Colours[colour];
            Color on = TextContrast.DarkOn(fill.r, fill.g, fill.b) ? new Color(TextContrast.Dark, TextContrast.Dark, TextContrast.Dark, 1f) : Color.white;
            _txtLit.normal.textColor = on;
            _nameLit.normal.textColor = on;   // solid: at .8 it was 4.1:1 on Red
            _nameTxt.normal.textColor = new Color(1f, 1f, 1f, 0.57f);   // the key text's .6 at the mock's .95
        }

        // Each label sized once per size / key list: the words shrink to stay inside their key.
        private void FitLabels(float scale)
        {
            if (!_fitDirty && _fitPitch == scale) return;
            _fitDirty = false;
            _fitPitch = scale;
            int size = Mathf.Max(6, Mathf.RoundToInt(LabelBase * scale)), nameSize = Mathf.Max(6, Mathf.RoundToInt(NameBase * scale));
            int nameMin = Mathf.Max(6, Mathf.RoundToInt(NameMin * scale));
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell c = _cells[i];
                float avail = Mathf.Max(8f, c.Rect.width - 6f * scale);
                _txt.fontSize = size;
                float f = Mathf.Min(1f, avail / Mathf.Max(1f, _txt.CalcSize(c.Label).x));
                c.FitSize = Mathf.Max(6, Mathf.FloorToInt(size * f));
                c.NameFitSize = nameSize;
                if (c.Action != null)
                {
                    // a name has the tile's width less a pixel each side (the mock's nowrap names), 8 px at least
                    _nameTxt.fontSize = nameSize;
                    float nameAvail = Mathf.Max(8f, c.Rect.width - 2f * scale);
                    float g = Mathf.Min(1f, nameAvail / Mathf.Max(1f, _nameTxt.CalcSize(c.Action).x));
                    c.NameFitSize = Mathf.Max(nameMin, Mathf.FloorToInt(nameSize * g));
                }
            }
        }

        // Square-cornered, crisp drawing (T-0363): a flat colour on the white texture. Whole screen
        // pixels under the HUD's scale, so a border is the same width on every key.
        private static float Fx() { float f = GUI.matrix.m00; return f > 0.01f ? f : 1f; }

        private static Rect SnapRect(Rect r)
        {
            float f = Fx();
            float x0 = Mathf.Round(r.x * f) / f, y0 = Mathf.Round(r.y * f) / f;
            float x1 = Mathf.Round(r.xMax * f) / f, y1 = Mathf.Round(r.yMax * f) / f;
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }

        private static void Flat(Rect r, Color c)
        {
            Color keep = GUI.color;
            GUI.color = new Color(c.r * keep.r, c.g * keep.g, c.b * keep.b, c.a * keep.a);
            WinPx.DrawTexture(SnapRect(r), Texture2D.whiteTexture);
            GUI.color = keep;
        }

        private static readonly float[] _cap = new float[8];

        // A rect already on whole screen pixels (BoxLines.Cap).
        private static void FlatPx(Rect r, Color c)
        {
            Color keep = GUI.color;
            GUI.color = new Color(c.r * keep.r, c.g * keep.g, c.b * keep.b, c.a * keep.a);
            WinPx.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = keep;
        }

        private const float ScreenMargin = 6f;   // the frame's 3 px out + 2 px line, and a pixel to spare
        private static readonly Color IdleEdge = new Color(1f, 1f, 1f, 0.3f), IdleFill = new Color(0f, 0f, 0f, 0.35f);

        /// Where the block sits and how big, this frame (virtual pixels).
        private Rect BlockRect(UiScale ui, float pitch)
        {
            float scale = pitch / KeyBlock.Pitch;
            float w = _block.WidthAt(pitch), h = _block.PixelHeight(pitch, KeyBlock.Gap * scale);
            float x, y;
            if (_resizing != 0) { x = _resizeX; y = _resizeY; }
            else if (_dragging) { x = _dragX; y = _dragY; }
            else if (_xCfg.Value < 0f || _yCfg.Value < 0f) KeyBlock.DefaultOrigin(ui.VW, ui.VH, w, h, out x, out y);
            else { x = ui.PosX(_xCfg.Value, w); y = ui.PosY(_yCfg.Value); }
            if (_resizing == 0 && !_dragging) y = ReplayLift(ui, h, y);
            // Kept ScreenMargin in from every edge, so the dashed frame (drawn
            // outside the block) stays whole: an old layout's origin near the
            // bottom put the taller block flush with it (tester run 36).
            x = Mathf.Clamp(x, ScreenMargin, Mathf.Max(ScreenMargin, ui.VW - w - ScreenMargin));
            y = Mathf.Clamp(y, ScreenMargin, Mathf.Max(ScreenMargin, ui.VH - h - ScreenMargin));
            return new Rect(x, y, w, h);
        }

        // In a replay (T-1601, replacing T-0783's bottom-left place, mock rp .inp: that corner is the
        // game's own lines', author 2026-12-23): the block keeps its own place and is only lifted clear
        // of the room the bar and its key row take - the same room while they are away, so it never
        // moves as they come and go. Nothing is saved here: its place is back when the replay ends.
        private float ReplayLift(UiScale ui, float h, float y)
        {
            ReplayShow r = Ctx.Replay;
            if (r == null || !r.On || r.ClearBottom <= 0f || Editing) return y;
            float f = ui.F > 0f ? ui.F : 1f;
            return KeyBlock.LiftedY(y, h, ui.VH, r.ClearBottom / f);
        }

        public override void DrawScreen()
        {
            if (_on == null || (!_on.Value && !ReplayAsks)) return;
            bool editing = Editing;
            if (!editing) EndGestures();
            // A replay's INPUTS off hides it (T-0783, Core/ReplayShow); a replay's freed cursor does not.
            bool replay = Ctx.Replay != null && Ctx.Replay.On;
            if (!editing && replay && !Ctx.Replay.Inputs) return;
            if (!editing && Cursor.visible && !replay) return;   // a menu's cursor hides the block
            EnsureBuilt();
            if (_cells.Count == 0) { _blockRect = new Rect(); return; }
            bool picked = editing && Host.Hud.Widgets.IsPicked(this);

            Matrix4x4 outer = Host.Hud.Settings.BeginScaled();
            try
            {
                UiKit.Ensure();
                EnsureStyles();
                UiScale ui = Host.Hud.Settings.Scale();
                float pitch = _resizing != 0 ? _resizePitch : Pitch;
                float scale = pitch / KeyBlock.Pitch, gap = KeyBlock.Gap * scale;
                _crossLift = Mathf.Min(gap, CrossLiftMax);
                _blockRect = BlockRect(ui, pitch);
                _drawnFrame = Time.frameCount;
                for (int i = 0; i < _cells.Count; i++)
                {
                    float x, y, w, h;
                    KeyBlock.CellRect(_cells[i].Spot, pitch, gap, out x, out y, out w, out h);
                    _cells[i].Rect = new Rect(_blockRect.x + x, _blockRect.y + y, w, h);
                }
                if (editing)
                {
                    Host.Hud.Widgets.ReportPiece(SnapId, _blockRect);   // the others snap to it (T-0020)
                    EditEvents(ui, picked);
                }
                Event e = Event.current;
                if (e == null || e.type != EventType.Repaint) return;

                FitLabels(scale);
                Color before = GUI.color;
                float opacity = Opacity;
                int colour = Mathf.Clamp(_colourCfg.Value, 0, Colours.Length - 1);
                bool onlyDown = _onlyPressed.Value && !editing;
                bool crossesShown = picked && !_dragging && _resizing == 0;
                for (int i = 0; i < _cells.Count; i++)
                {
                    Cell c = _cells[i];
                    if (onlyDown && !c.Down) continue;   // vanish: nothing on screen while not pressed
                    if (_replayCells && !editing && c.Unused) continue;   // a replay: only what the run pressed
                    GUI.color = new Color(before.r, before.g, before.b, before.a * KeyBlock.Alpha(c.Down, opacity));
                    DrawKey(c, scale, colour, crossesShown);
                }
                GUI.color = before;
                if (picked || _dragging || _resizing != 0) EditRows.DashedFrame(_blockRect);
                if (crossesShown) DrawCrosses(e.mousePosition);   // over the frame: the edge tiles' marks reach past it
            }
            finally { GUI.matrix = outer; }
        }

        private void DrawKey(Cell c, float scale, int colour, bool crosses)
        {
            Rect r = c.Rect;
            // Every edge on a whole screen pixel and the border the same pixels on all four sides
            // (Data/BoxLines.Cap, T-0993): each edge snapped by itself had a 2 px side on one key
            // and a 3 px side on the next.
            float f = Fx();
            BoxLines.Cap(r.x, r.y, r.width, r.height, 1.5f * scale, f, _cap);
            Rect outer = new Rect(_cap[0] / f, _cap[1] / f, (_cap[2] - _cap[0]) / f, (_cap[3] - _cap[1]) / f);
            if (c.Down)
            {
                FlatPx(outer, Colours[colour]);
            }
            else
            {
                FlatPx(outer, IdleEdge);
                FlatPx(new Rect(_cap[4] / f, _cap[5] / f, (_cap[6] - _cap[4]) / f, (_cap[7] - _cap[5]) / f), IdleFill);
            }
            GUIStyle txt = c.Down ? _txtLit : _txt, nameTxt = c.Down ? _nameLit : _nameTxt;
            // with the remove marks showing, the words sit below the mark's part on the tile (T-0847)
            float top = crosses && !c.Spot.Mouse ? Mathf.Max(0f, CrossOf(c).yMax - r.y) : 0f;
            bool names = c.Action != null;
            float ly, lh, ny, nh;
            KeyBlock.LabelBands(r.y, r.height, top, names, out ly, out lh, out ny, out nh);
            txt.fontSize = top > 0f ? Mathf.Max(6, Mathf.Min(c.FitSize, Mathf.FloorToInt(lh * 0.8f))) : c.FitSize;
            CrispText.LabelPlain(new Rect(r.x, ly, r.width, lh), c.Label, txt);
            if (names)
            {
                nameTxt.fontSize = top > 0f ? Mathf.Max(Mathf.Min(c.NameFitSize, Mathf.RoundToInt(NameMin * scale)), Mathf.Min(c.NameFitSize, Mathf.FloorToInt(nh * 0.85f))) : c.NameFitSize;
                CrispText.LabelPlain(new Rect(r.x, ny, r.width, nh), c.Action, nameTxt);
            }
        }

        // --- the remove mark: an x on each key tile while the Inputs page is open (T-0841) ----------
        // the x's size rule (forest-ux I-0253): a third of the short side, 10 px at least;
        // the lift stays inside ExpandedBlock's 6 px
        private const float CrossMin = 10f, CrossLiftMax = 5f;
        private float _crossLift;   // the gap between tiles at this size, at most CrossLiftMax
        private static readonly GUIContent CrossText = new GUIContent("\u00d7");
        private static readonly Color CrossChip = new Color(0f, 0f, 0f, 0.75f);
        private GUIStyle _crossStyle;

        private Rect CrossOf(Cell c)
        {
            float cx, cy, side;
            KeyBlock.CrossRect(c.Rect.x, c.Rect.y, c.Rect.width, c.Rect.height, CrossMin, _crossLift, out cx, out cy, out side);
            return new Rect(cx, cy, side, side);
        }

        private void DrawCrosses(Vector2 mouse)
        {
            if (_crossStyle == null)
            {
                _crossStyle = UiKit.Style(_txt);
                _crossStyle.fontStyle = FontStyle.Bold;
                _crossStyle.alignment = TextAnchor.MiddleCenter;
            }
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell c = _cells[i];
                if (c.Spot.Mouse) continue;   // the Mouse buttons tick switches those
                Rect x = CrossOf(c);
                Flat(x, CrossChip);
                _crossStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(x.height * 0.9f));
                _crossStyle.normal.textColor = x.Contains(mouse) ? Color.white : MenuRows.Grey;
                CrispText.LabelPlain(x, CrossText, _crossStyle);
            }
        }

        /// The key whose x is under `m`, or null.
        private string CrossHit(Vector2 m)
        {
            for (int i = _cells.Count - 1; i >= 0; i--)
                if (!_cells[i].Spot.Mouse && CrossOf(_cells[i]).Contains(m)) return _cells[i].Spot.Key;
            return null;
        }

        // --- the mouse in Edit HUD: drag the block, size it from its frame, click a key ---------------

        private void EndGestures()
        {
            if (_dragging) EndDrag();
            if (_resizing != 0) EndResize();
            _press = false;
        }

        private void EditEvents(UiScale ui, bool picked)
        {
            Event e = Event.current;
            if (e == null) return;
            MainWindowModule main = Host.Find<MainWindowModule>();
            bool overWindow = main != null && Host.Hud.Settings.Virtual(main.ScreenRect).Contains(e.mousePosition);
            Vector2 m = e.mousePosition;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0 || overWindow || _dragging || _resizing != 0 || _press) return;
                    if (picked)
                    {
                        // a key's x removes it at once; ADD KEY / DEFAULT KEYS bring it back (T-0841). It sits
                        // on the tile's corner, over the frame for an edge tile, so it goes before the grab (T-0847)
                        string hit = CrossHit(m);
                        if (hit != null) { RemoveKey(hit); e.Use(); return; }
                        int edges = EditRows.FrameEdges(_blockRect, m, EdgeGrab);
                        if (edges != 0)
                        {
                            _resizing = edges;
                            _resizeStart = m;
                            _resizeStartPitch = _resizePitch = Pitch;
                            _resizeX = _blockRect.x; _resizeY = _blockRect.y;
                            _resizeRight = _blockRect.xMax; _resizeBottom = _blockRect.yMax;
                            _resizeW = _blockRect.width; _resizeH = _blockRect.height;
                            e.Use();
                            return;
                        }
                    }
                    if (!_blockRect.Contains(m)) return;
                    _press = true;
                    _pressPos = m;
                    _dragOffset = m - new Vector2(_blockRect.x, _blockRect.y);
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (_resizing != 0)
                    {
                        _resizePitch = KeyBlock.PitchFromEdges(_resizeStartPitch, _resizeW, _resizeH, _resizing, m.x - _resizeStart.x, m.y - _resizeStart.y);
                        float k = _resizePitch / _resizeStartPitch;
                        float nw = _resizeW * k, nh = _resizeH * k;
                        _resizeX = (_resizing & 4) != 0 ? _resizeRight - nw : _blockRect.x;
                        _resizeY = (_resizing & 8) != 0 ? _resizeBottom - nh : _blockRect.y;
                        e.Use();
                        return;
                    }
                    if (!_press) return;
                    if (!_dragging && (m - _pressPos).sqrMagnitude > DragStartPx * DragStartPx) _dragging = true;
                    if (!_dragging) { e.Use(); return; }
                    float x = Mathf.Clamp(m.x - _dragOffset.x, ScreenMargin, Mathf.Max(ScreenMargin, ui.VW - _blockRect.width - ScreenMargin));
                    float y = Mathf.Clamp(m.y - _dragOffset.y, ScreenMargin, Mathf.Max(ScreenMargin, ui.VH - _blockRect.height - ScreenMargin));
                    Vector2 at = Host.Hud.Widgets.SnapDrag(SnapId, new Rect(x, y, _blockRect.width, _blockRect.height));
                    _dragX = at.x;
                    _dragY = at.y;
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (_resizing != 0) { EndResize(); e.Use(); return; }
                    if (!_press) return;
                    if (_dragging) EndDrag();
                    _press = false;
                    e.Use();
                    break;
            }
        }

        // Written once, on release (a config write saves the whole file).
        private void EndDrag()
        {
            _dragging = false;
            Host.Hud.Widgets.EndSnap();
            UiScale ui = Host.Hud.Settings.Scale();
            ConfigFile c = Ctx.Config;
            bool saveEach = c.SaveOnConfigSet;
            c.SaveOnConfigSet = false;
            _xCfg.Value = Mathf.Round(ui.ToRefX(_dragX, _blockRect.width));
            _yCfg.Value = Mathf.Round(ui.ToRefY(_dragY));
            c.SaveOnConfigSet = saveEach;
            c.Save();
            Ctx.Log.LogInfo("Inputs: block moved to (" + Mathf.RoundToInt(_xCfg.Value) + ", " + Mathf.RoundToInt(_yCfg.Value) + ").");
        }

        private void EndResize()
        {
            _resizing = 0;
            UiScale ui = Host.Hud.Settings.Scale();
            ConfigFile c = Ctx.Config;
            bool saveEach = c.SaveOnConfigSet;
            c.SaveOnConfigSet = false;
            _pitchCfg.Value = _resizePitch;
            _pitchNow = -1f;
            _pitchPending = false;
            _xCfg.Value = Mathf.Round(ui.ToRefX(_resizeX, _block.WidthAt(_resizePitch)));
            _yCfg.Value = Mathf.Round(ui.ToRefY(_resizeY));
            c.SaveOnConfigSet = saveEach;
            c.Save();
            Ctx.Log.LogInfo("Inputs: block sized by its frame to " + Mathf.RoundToInt(_resizePitch / KeyBlock.Pitch * 100f) + "%.");
        }

        // --- the Edit HUD page ---------------------------------------------------------------------

        private static readonly GUIContent ElementTitle = new GUIContent("Inputs");
        private static readonly GUIContent ColourText = new GUIContent("Pressed colour");
        private static readonly GUIContent NamesTip = new GUIContent("The game's action in small text inside each key (Forward, Jump...), for viewers who do not know the bindings. Needs the game's actions to be readable.");
        private static readonly GUIContent OnlyTip = new GUIContent("A key is drawn only while it is held. This window still shows every key so you can place the block.");
        private static readonly GUIContent AddText = new GUIContent("ADD KEY");
        private static readonly GUIContent AddTip = new GUIContent("Press a key: it lands where it sits on a keyboard.");
        private static readonly GUIContent DefaultText = new GUIContent("DEFAULT KEYS");
        private static readonly GUIContent DefaultSureText = new GUIContent("SURE?");
        private static readonly GUIContent DefaultTip = new GUIContent("The keys the game's own bindings use for moving, jumping, sprinting and crouching, and the mouse.");
        private static readonly GUIContent WaitingText = new GUIContent("Press the key to add");
        private static readonly GUIContent CancelText = new GUIContent("ESC CANCELS");
        private static readonly GUIContent NoKeysText = new GUIContent("No keys yet.");
        private readonly GUIContent _sizeShown = new GUIContent(""), _opacityShown = new GUIContent(""), _colourName = new GUIContent("");
        private int _sizeShownFor = -1, _opacityShownFor = -1;

        public int ElementOrder { get { return 3; } }
        public GUIContent ElementName { get { return ElementTitle; } }
        public bool ElementOn { get { return _on.Value; } }
        public GUIContent ElementSummary { get { return GUIContent.none; } }
        public Rect ElementRect { get { return _on != null && _on.Value && _cells.Count > 0 ? _blockRect : new Rect(); } }
        public Rect DrawnRect { get { return Time.frameCount - _drawnFrame <= 1 && _cells.Count > 0 ? _blockRect : new Rect(); } }
        private int _drawnFrame = -10;

        public void SetElementOn(bool on)
        {
            if (_on.Value == on) return;
            _on.Value = on;
            Ctx.Log.LogInfo("Inputs: " + (on ? "on" : "off") + ".");
        }

        public float DrawElementPage(float y, float w)
        {
            return Ctx.Settings.DrawPageAt(SettingsPages.EditInputs, 0f, y, w) + 8f;
        }

        // The Inputs page's rows, declared once (T-0957).
        // Size: 50 % to 200 % of the keys' pitch.
        private float SizeNow() { return Mathf.Clamp01((Pitch / KeyBlock.Pitch - 0.5f) / 1.5f); }
        private GUIContent SizeShownNow()
        {
            int pct = Mathf.RoundToInt(Pitch / KeyBlock.Pitch * 100f);
            if (pct != _sizeShownFor) { _sizeShownFor = pct; _sizeShown.text = pct + "%"; }   // the mock reads 100% (T-0895)
            return _sizeShown;
        }
        private void SetSize(float nsv)
        {
            _pitchNow = KeyBlock.ClampPitch(Mathf.Round(KeyBlock.Pitch * (0.5f + nsv * 1.5f)));
            _pitchPending = true;
            _pitchWriteAt = Time.unscaledTime + WriteAfter;
        }
        // Opacity: 10 % to 100 %.
        private float OpacityNow() { return Mathf.Clamp01((Opacity - MinOpacity) / (1f - MinOpacity)); }
        private GUIContent OpacityShownNow()
        {
            int opPct = Mathf.RoundToInt(Opacity * 100f);
            if (opPct != _opacityShownFor) { _opacityShownFor = opPct; _opacityShown.text = opPct + "%"; }
            return _opacityShown;
        }
        private void SetOpacity(float nov)
        {
            _opacityNow = Mathf.Round((MinOpacity + nov * (1f - MinOpacity)) * 100f) / 100f;
            _opacityPending = true;
            _opacityWriteAt = Time.unscaledTime + WriteAfter;
        }
        private bool NamesNow() { return _namesCfg.Value; }
        private void SetNames(bool names) { if (names != _namesCfg.Value) { _namesCfg.Value = names; Ctx.Log.LogInfo("Inputs: action names " + (names ? "on" : "off") + "."); } }
        // I-0102: ticked before the game's actions can be read (the title screen), the tick changes nothing yet: say so
        private string NamesNote() { return _namesCfg.Value && !GameActions.Ready ? "Names show once a game is loaded" : null; }
        private bool MouseNow() { return _mouseCfg.Value; }
        private void SetMouse(bool mouse) { if (mouse != _mouseCfg.Value) { _mouseCfg.Value = mouse; Ctx.Log.LogInfo("Inputs: mouse buttons " + (mouse ? "on" : "off") + "."); } }
        private bool OnlyNow() { return _onlyPressed.Value; }
        private void SetOnly(bool only) { if (only != _onlyPressed.Value) { _onlyPressed.Value = only; Ctx.Log.LogInfo("Inputs: only-pressed mode " + (only ? "on" : "off") + "."); } }
        private float ColourPart(float x, float y, float w) { return DrawColourRow(y, w); }
        private float KeysPart(float x, float y, float w) { return DrawKeysRow(y, w); }

        private void DeclareEditRows(SettingsRegistry s)
        {
            s.PageBands(SettingsPages.EditInputs, EditRows.BandGap, EditRows.BandGap);
            s.Fraction(this, SettingGroups.InputsTop, 10, "edit.inputs.size", "Size", SizeNow, SizeShownNow, 50f, 200f, SetSize).Rows(MenuRows.SideRow);
            s.Fraction(this, SettingGroups.InputsTop, 20, "edit.inputs.opacity", "Opacity", OpacityNow, OpacityShownNow, MinOpacity * 100f, 100f, SetOpacity).Rows(MenuRows.SideRow);
            s.Part(this, SettingGroups.InputsTop, 30, "edit.inputs.colour", ColourPart);
            s.Tick(this, SettingGroups.InputsTop, 40, "edit.inputs.names", "Action names", NamesNow, SetNames).Rows(MenuRows.SideRow).Tip(NamesTip).TipRect(0f, 4f)
                    .NoteWhen(NamesNote);
            s.Tick(this, SettingGroups.InputsTop, 50, "edit.inputs.mouse", "Mouse buttons", MouseNow, SetMouse).Rows(MenuRows.SideRow);
            s.Tick(this, SettingGroups.InputsTop, 60, "edit.inputs.only", "Only while pressed", OnlyNow, SetOnly).Rows(MenuRows.SideRow).Tip(OnlyTip).TipRect(0f, 4f);
            s.Part(this, SettingGroups.InputsKeys, 10, "edit.inputs.keys", KeysPart);
        }

        // ADD KEY / DEFAULT KEYS, or the key being waited for; then what the page says about the keys.
        private float DrawKeysRow(float y, float w)
        {
            if (_capturing)
            {
                WinPx.Label(new Rect(0f, y, w * 0.6f, EditRows.RowH - 4f), WaitingText, EditRows.Label);
                WinPx.Label(new Rect(w * 0.6f, y, w * 0.4f, EditRows.RowH - 4f), CancelText, EditRows.Label);
                y += EditRows.RowH;
            }
            else
            {
                // the mock's two bare capitals at the row's right (T-0835): DEFAULT KEYS last
                float dw = EditRows.WordWidth(DefaultText), aw = EditRows.WordWidth(AddText);
                // as high as EditRows.Word's own, so SURE? stands level with the word it replaces (I-1325)
                Rect defR = new Rect(w - dw, y, dw, MenuRows.SideRow.H), addR = new Rect(w - dw - 18f - aw, y, aw, MenuRows.SideRow.H);
                if (EditRows.Word(addR.xMax, y, AddText, true))
                {
                    _capturing = true;
                    Host.Hotkeys.HoldCapture();
                    SetStatus("");
                }
                // I-0100: the list is replaced on a second click (a yellow SURE?) when it is not the default one
                float now = Time.unscaledTime;
                if (_defaultArm.Armed(now))
                {
                    MenuRows.Text(defR, DefaultSureText, EditRows.WordSize, TextAnchor.MiddleRight, MenuRows.Yellow, true);
                    if (MenuRows.Click(defR) && _defaultArm.Click(now)) DefaultKeys();
                }
                else if (EditRows.Word(defR.xMax, y, DefaultText, true))
                {
                    if (!DefaultsDiffer()) DefaultKeys();
                    else _defaultArm.Click(now);
                }
                // over the words, never on them: SURE? stands in the word's place, a refused key's reason under it (I-1657)
                UiKit.HintAbove(addR, AddTip);
                UiKit.HintAbove(defR, DefaultTip);
                y += EditRows.RowH;
            }
            if (_keys.Count == 0) y += EditRows.Note(0f, y, w, NoKeysText, false) + 2f;
            if (_status.text.Length > 0) y += EditRows.Note(0f, y, w, _status, false) + 4f;
            return y;
        }

        // The pressed colour: a swatch at the right; a click takes the next of the presets.
        /// The colour's name beside its swatch: the mock shows the swatch alone (author, 2026-12-17, "any feature not
        /// in a mock is cut", T-0920; the held review is T-0919). Off: the name is kept, not drawn.
        private const bool ColourNameShown = false;

        private float DrawColourRow(float y, float w)
        {
            // one row of the kit's height: the label and the colour's name on its centre line, the swatch at the
            // row's end (the mock's 22 x 14 px), the whole row the click (T-0895: the name used to float off the swatch)
            RowLook k = MenuRows.SideRow;
            int colour = Mathf.Clamp(_colourCfg.Value, 0, Colours.Length - 1);
            if (!ReferenceEquals(_colourName.text, ColourNames[colour])) _colourName.text = ColourNames[colour];
            MenuRows.RowLine(0f, y, w);
            Rect row = new Rect(0f, y, w, k.H);
            bool hot = MenuRows.Hot(row);
            const float SwW = 15.6f, SwH = 10f, SwGap = 8f;
            float sx = w - MenuRows.Inset - SwW;
            MenuRows.Text(new Rect(0f, y, sx * 0.5f, k.H), ColourText, k.Label, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : MenuRows.White, false);
            if (ColourNameShown) MenuRows.Text(new Rect(sx * 0.4f, y, sx - SwGap - sx * 0.4f, k.H), _colourName, k.Value, TextAnchor.MiddleRight, MenuRows.Grey, false);
            Rect sw = new Rect(sx, y + (k.H - SwH) * 0.5f, SwW, SwH);
            MenuRows.Fill(new Rect(sw.x - 1f, sw.y - 1f, sw.width + 2f, sw.height + 2f), new Color(1f, 1f, 1f, 0.5f));
            MenuRows.Fill(sw, Colours[colour]);
            if (MenuRows.Click(row))
            {
                colour = (colour + 1) % Colours.Length;
                _colourCfg.Value = colour;
                Ctx.Log.LogInfo("Inputs: pressed colour " + ColourNames[colour].ToLowerInvariant() + ".");
            }
            return y + k.H;
        }
    }
}
