using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's own option menus: every < > setting as a dropdown
    // (T-0588; decisions.md *Game menu < > settings become dropdowns*,
    // docs/mocks/T-0588.html rev 6, T-0780; the facts: docs/game-notes.md
    // *The game's option menus*, IL + bridge 2026-12-13).
    //
    // BOXLESS (T-0780): while the module draws a row, the game's own
    // pieces of it are switched off (Behaviour.enabled = false, set again
    // each draw): the BG sprite (its collider stays on), the value label
    // PopupLABEL_SWITCH (since T-0879 every label of the row but its name)
    // and the Bwd / Fwd arrow textures; they come back
    // when the module stops drawing, the menu closes or on Uninstall.
    // The arrows' colliders stay on (no collider member of theirs is
    // confirmed): a press where a switched-off arrow is, is taken and
    // does nothing (OnHiddenArrow).
    // NOT YET PROVED LIVE (forest-tester): that a disabled NGUI widget
    // stops drawing and the game re-enables none of them.
    // SLIDERS (T-0996): the game's 11 UISlider rows keep the game's slider
    // as the input (collider, click, drag, keys, pad); its track, fill,
    // default ticks, number label and box are switched off each draw and
    // the module draws ours over Foreground's screen rectangle from
    // UISlider.value. A typed number sets UISlider.value on the shown page
    // (it stores through MenuOptions.OnChange; a hidden page's set does
    // not). Facts: docs/game-notes.md *The game's option menus*.
    // The slider's collider is about half as high as the bar and ends 5%
    // short of it (189.66 x 20.62 under 200 x 40): WidenGrip makes it the
    // bar's length (and 4% left of it) by the row's height (T-1294).
    // ONE SPRITE STAYS ON (T-1341): NGUI takes a collider's depth from the
    // enabled widgets under it. With all of the slider's off it is int.Max
    // (live) and the pause menu's pointer hits nothing, so the track
    // (Slider/Background) is made clear instead of switched off.
    //
    // WHICH ROWS: every UIPopupList that a TheForest.UI.ToggleUIPopupList-
    // Selection (the arrows) targets, under the MenuOptions instance that
    // is enabled (one prefab, in the title screen and in the pause menu;
    // Postfixes on MenuOptions.OnEnable / OnDisable hold it). A row's box
    // is its child "BG" (a UISprite): its worldCorners through the UI
    // camera give the screen rect.
    //
    // OPEN: a press anywhere on a row as it is lit (RowOf: its name to
    // its right edge), or Enter on the row the pointer or
    // the key navigation is on, read in the UICamera.Update prefix
    // (Game/MenuShield calls PressBeforeUi first), so the game never sees
    // that press: a two-choice row flips on the spot, the others ask the
    // module (Modules/OptionMenusModule) to open its list at the box.
    // PICK: UIPopupList.value = a string taken from items - the arrows'
    // own path (onChange -> MenuOptions.OnChange; saved at BACK).
    // While the list is open MenuShield shields the game's menus
    // (ListOpen). Esc / the pad's Back close the list first (EscTaken).
    // NOT CONFIRMED (a bridge check, not built on): the gamepad's A for
    // open / pick - Up / Down / Enter / Esc work from the keyboard.
    // ------------------------------------------------------------------
    public static class OptionMenus
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private sealed class Row
        {
            public Component Popup, Box;
            public Transform Holder;
            public string Name, Title;
            public bool Swatch;
            public Component Label;      // the row's name label (a UILabel), when the row is renamed
            public string OriginalTitle; // the game's text of that label, put back on Uninstall
            public Component Bwd, Fwd;   // the arrow widgets (UITexture), null when the row has none
            public Component[] ValueLabels; // every UILabel under the row but its name (OptionRows.IsValueText, T-0879): the game's value text
            public Component LabelW;     // the name label as a widget with worldCorners, null when it has none
            public bool FwdPrevious;     // the right arrow's _direction is Previous (right = towards index 0)
            public bool ArrowsLogged;
            public string LastSeen;      // the label text last read, the reference compared (no string compare per frame)
        }

        private static Harmony _harmony;
        private static ManualLogSource _log;
        private static Type _toggleType, _spriteType, _camType, _labelType;
        private static FieldInfo _target, _items, _direction;
        private static readonly List<Behaviour> _hidden = new List<Behaviour>();   // the game's pieces we switched off
        private static PropertyInfo _value, _corners, _labelText;
        private static Func<object, string> _getLabel;
        private static Action<object, string> _setLabel;
        private static readonly List<Collider> _shut = new List<Collider>();   // the Language list's collider, off while ours owns the row
        private static Func<object, List<string>> _getItems;
        private static Func<object, string> _getValue;
        private static Func<object, Vector3[]> _getCorners;
        private static bool _shutOn;
        private static int _alive = -100;
        private static MemberInfo _hovered, _selected, _scheme;
        private static object _controller;
        private static Component _menu;
        private static readonly List<Row> Rows = new List<Row>();

        private sealed class SliderRow
        {
            public Component Slider, Bar, Box;   // the UISlider; Slider/Foreground (the bar's rectangle); BG
            public Component[] Pieces;           // everything of the game's we switch off
            public Transform Holder, DefaultMark;
            public GameSliders.Spec Spec;
            public float Default = float.NaN;    // the game's default tick across the bar, once read
            public bool DefaultRead;
            public Component Track;              // Slider/Background: clear, not off, while we draw (T-1341)
            public Color TrackColor;             // the game's own, put back by RestoreSliders
            public bool TrackClear;
            public BoxCollider Grip;             // the slider's own collider (what NGUI's click hits)
            public Vector3 GripCenter, GripSize; // as the game made it, put back by RestoreSliders
            public Component Number;             // the game's own number of a row that shows none (switched off by the game); null = it shows one
            public float NumberFor;
            public string NumberText;
        }

        private static readonly List<SliderRow> Sliders = new List<SliderRow>();
        private static Type _sliderType;
        private static PropertyInfo _sliderValue;
        private static Func<object, float> _getSlider;
        private static Func<object, Color> _getColor;      // UISprite.color
        private static Action<object, Color> _setColor;
        private static float[] _x = new float[0], _y = new float[0], _w = new float[0], _h = new float[0];
        private static bool[] _on = new bool[0];
        private static Component _camHandler;
        private static Camera _cam;
        private static bool _titlesOn;
        // the game's title per row name, captured once and never overwritten (the menu's rows are rebuilt on each open)
        private static readonly Dictionary<string, string> KeptTitles = new Dictionary<string, string>();
        private static int _pending = -1, _pendingFrame = -100, _escFrame = -100, _escClosed = -100, _rowsTried = -100;
        private static Func<bool> _popupOpen;   // UIPopupList.isOpen, bound once (no boxing per frame)
        private static bool _escAsked;

        /// "on" / why not (the bridge reads it).
        public static string Status = "not installed";

        /// Set by the module: whether its list is open (or about to open).
        public static Func<bool> ListIsOpen;

        /// Set by the module: whether a slider's number is being typed (T-1038: Esc then ends
        /// the typing, not the Options page).
        public static Func<bool> NumberTyping;

        /// True while a list is open: MenuShield keeps the game's menus shut.
        public static bool ListOpen
        {
            get
            {
                if (!Alive()) { _pending = -1; return false; }   // a dead module must never leave the shield up
                return ListIsOpen != null && ListIsOpen();
            }
        }

        /// Called by the module on every draw: the proof it is alive (a module that threw is disabled without Shutdown).
        public static void Heartbeat() { _alive = Time.frameCount; }

        private static bool Alive()
        {
            bool alive = OptionRows.Fresh(_alive, Time.frameCount, 3);
            if (alive != _shutOn && _shut.Count > 0) SyncShut(alive);
            if (alive != _titlesOn)
            {
                // the module stopped drawing: the game's own row titles show (and its ON / OFF choices); drawing again renames them
                _titlesOn = alive;
                if (!alive) { for (int i = 0; i < Rows.Count; i++) { RestoreTitle(Rows[i]); Rows[i].LastSeen = null; } RestoreSliders(); UnboostSwatch(); FreeTintArt(); ShowGamePieces(); }
            }
            return alive;
        }

        // The Language list's collider follows the module: off while ours draws the row, on again when
        // it stops (a stale heartbeat), so the game's own list works then.
        private static void SyncShut(bool alive)
        {
            _shutOn = alive;
            for (int i = 0; i < _shut.Count; i++) if (_shut[i] != null) _shut[i].enabled = !alive;
        }

        /// True while an overlay window is open (set by MenuShield): the option menus under it are left alone.
        public static bool OverlayWindow;

        /// A module shuts the game's menus out without a window (the freecam at the title): the rows stay
        /// drawn, a press is not theirs (I-0576).
        public static bool ShutOut;

        /// True while an option menu is enabled (title or pause menu).
        public static bool MenuOpen { get { return _menu != null; } }

        public static int Count { get { EnsureRows(); return Rows.Count; } }

        public static void Install(ManualLogSource log, string harmonyId)
        {
            if (_harmony != null) return;
            _log = log;
            try
            {
                Type menu = GameBridge.FindGameType("MenuOptions");
                Type popup = GameBridge.FindGameType("UIPopupList");
                _toggleType = GameBridge.FindGameType("TheForest.UI.ToggleUIPopupListSelection");
                _spriteType = GameBridge.FindGameType("UISprite");
                _camType = GameBridge.FindGameType("UICamera");
                _labelType = GameBridge.FindGameType("UILabel");
                _sliderType = GameBridge.FindGameType("UISlider");
                _sliderValue = _sliderType == null ? null : _sliderType.GetProperty("value", Any);
                if (_sliderValue != null && _sliderValue.CanRead && _sliderValue.CanWrite && _sliderValue.PropertyType == typeof(float))
                    _getSlider = FastField.InstanceProperty<float>(_sliderValue);
                else _sliderValue = null;
                _labelText = _labelType == null ? null : _labelType.GetProperty("text", Any);
                if (_labelText != null && _labelText.CanRead && _labelText.CanWrite)
                {
                    _getLabel = FastField.InstanceProperty<string>(_labelText);
                    _setLabel = FastField.InstancePropertySetter<string>(_labelText);
                }
                MethodInfo on = menu == null ? null : menu.GetMethod("OnEnable", Any, null, Type.EmptyTypes, null);
                MethodInfo off = menu == null ? null : menu.GetMethod("OnDisable", Any, null, Type.EmptyTypes, null);
                _target = _toggleType == null ? null : _toggleType.GetField("_target", Any);
                _direction = _toggleType == null ? null : _toggleType.GetField("_direction", Any);
                _items = popup == null ? null : popup.GetField("items", Any);
                _value = popup == null ? null : popup.GetProperty("value", Any);
                if (popup != null)
                {
                    FieldInfo openF = popup.GetField("isOpen", Any);
                    PropertyInfo openP = openF == null ? popup.GetProperty("isOpen", Any) : null;
                    if (openF != null && openF.IsStatic && openF.FieldType == typeof(bool)) _popupOpen = FastField.Static<bool>(openF);
                    else if (openP != null && openP.PropertyType == typeof(bool)) _popupOpen = FastField.StaticProperty<bool>(openP);
                }
                _corners = _spriteType == null ? null : _spriteType.GetProperty("worldCorners", Any);
                PropertyInfo color = _spriteType == null ? null : _spriteType.GetProperty("color", Any);
                if (color != null && color.CanRead && color.CanWrite && color.PropertyType == typeof(Color))
                {
                    _getColor = FastField.InstanceProperty<Color>(color);
                    _setColor = FastField.InstancePropertySetter<Color>(color);
                }
                if (_getColor == null || _setColor == null)
                {
                    _setColor = null;
                    log.LogWarning("OptionMenus: UISprite.color not found - the sliders may take no mouse in the pause menu.");
                }
                if (_camType != null)
                {
                    _hovered = (MemberInfo)_camType.GetProperty("hoveredObject", Any) ?? _camType.GetField("hoveredObject", Any);
                    _selected = (MemberInfo)_camType.GetProperty("selectedObject", Any) ?? _camType.GetField("selectedObject", Any);
                    PropertyInfo sp = _camType.GetProperty("currentScheme", Any);
                    FieldInfo sf = sp == null ? _camType.GetField("currentScheme", Any) : null;
                    Type st = sp != null ? sp.PropertyType : sf != null ? sf.FieldType : null;
                    if (st != null && st.IsEnum && Enum.IsDefined(st, "Controller")) { _scheme = (MemberInfo)sp ?? sf; _controller = Enum.Parse(st, "Controller"); }
                    else log.LogWarning("OptionMenus: UICamera.currentScheme not found - a pad's first step after the mouse may light no row.");
                }
                if (on == null || off == null || _target == null || _items == null || _value == null || _corners == null || _camType == null)
                {
                    Status = "the game's option menu members not found - the < > settings stay arrows";
                    log.LogWarning("OptionMenus: " + Status + ".");
                    return;
                }
                _getItems = FastField.Instance<List<string>>(_items);
                _getValue = FastField.InstanceProperty<string>(_value);
                _getCorners = FastField.InstanceProperty<Vector3[]>(_corners);
                _harmony = new Harmony(harmonyId + ".optionmenus");
                _harmony.Patch(on, postfix: Hook("EnablePostfix"));
                _harmony.Patch(off, postfix: Hook("DisablePostfix"));
                Status = "on";
            }
            catch (Exception ex) { Status = "could not patch: " + ex.Message; log.LogWarning("OptionMenus: could not patch the game's option menu: " + ex.Message); }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            _menu = null;
            for (int i = 0; i < Rows.Count; i++) RestoreTitle(Rows[i]);
            UnboostSwatch();
            FreeTintArt();
            ShowGamePieces();
            Rows.Clear();
            ClearSliders();
            OpenShut();
        }

        /// The Language list's collider back on: the game's own list works again.
        private static void OpenShut()
        {
            for (int i = 0; i < _shut.Count; i++) if (_shut[i] != null) _shut[i].enabled = true;
            _shut.Clear();
            _shutOn = false;
        }

        private static void RestoreTitle(Row r)
        {
            if (r.Title == null || r.Label == null || r.OriginalTitle == null || _setLabel == null) return;
            try { _setLabel(r.Label, r.OriginalTitle); } catch (Exception) { }
        }

        private static HarmonyMethod Hook(string name)
        {
            return new HarmonyMethod(typeof(OptionMenus).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        private static void EnablePostfix(object __instance)
        {
            ShowGamePieces();
            _menu = __instance as Component;
            Rows.Clear();
            ClearSliders();
            _rowsTried = -100;
            _pending = -1;
        }

        private static void DisablePostfix(object __instance)
        {
            if (!ReferenceEquals(_menu, __instance)) return;
            _menu = null;
            UnboostSwatch();   // the swatch's colour is the game's again once Options closes
            FreeTintArt();
            ShowGamePieces();
            Rows.Clear();
            ClearSliders();
            _pending = -1;
        }

        // The rows, found once per menu (the menu's children exist by OnEnable; a miss is tried again next frame).
        private static void EnsureRows()
        {
            if (_menu == null || Rows.Count > 0 || _rowsTried == Time.frameCount) return;
            _rowsTried = Time.frameCount;
            _valuePaths = "";
            _shut.RemoveAll(IsGone);   // a menu instance that was destroyed took its collider with it
            try
            {
                string kept;
                Component[] arrows = _menu.GetComponentsInChildren(_toggleType, true);
                for (int a = 0; a < arrows.Length; a++)
                {
                    Component popup = _target.GetValue(arrows[a]) as Component;
                    if (popup == null) continue;
                    bool dup = false;
                    for (int r = 0; r < Rows.Count; r++) if (ReferenceEquals(Rows[r].Popup, popup)) { dup = true; break; }
                    if (dup) continue;
                    Transform holder = popup.transform.parent;
                    Transform bg = holder == null ? null : holder.Find("BG");
                    Component box = bg == null ? null : bg.GetComponent(_spriteType);
                    if (box == null) continue;
                    Row row = new Row { Popup = popup, Box = box, Holder = holder, Name = OptionRows.Name(holder.name) };
                    row.Swatch = OptionRows.IsSwatchRow(holder.name, holder.Find("Cube") != null);
                    row.Title = OptionRows.Title(holder.name);
                    if (row.Title != null && _getLabel != null)
                    {
                        Transform lt = holder.Find("Label");
                        row.Label = lt == null ? null : lt.GetComponent(_labelType);
                        if (row.Label != null) row.OriginalTitle = OptionRows.GameTitle(KeptTitles.TryGetValue(row.Name, out kept) ? kept : null, _getLabel(row.Label), row.Title);
                        if (row.OriginalTitle != null) KeptTitles[row.Name] = row.OriginalTitle;
                    }
                    // the arrows the game draws either side of the value: only these are covered on a swatch row
                    Transform bt = holder.Find("Bwd"), ft = holder.Find("Fwd");
                    Type wt = _corners == null ? null : _corners.DeclaringType;
                    row.Bwd = bt == null || wt == null ? null : bt.GetComponent(wt);
                    row.Fwd = ft == null || wt == null ? null : ft.GetComponent(wt);
                    // which way the right arrow steps (game-notes: Previous on 35 rows, Next on 9): the two words
                    // of a two-choice row read in the arrows' order, left to right
                    Component fwdToggle = ft == null ? null : ft.GetComponent(_toggleType);
                    object dir = fwdToggle == null || _direction == null ? null : _direction.GetValue(fwdToggle);
                    row.FwdPrevious = dir != null && string.Equals(dir.ToString(), "Previous", StringComparison.Ordinal);
                    row.ValueLabels = ValueTexts(holder);
                    Transform nt = holder.Find("Label");
                    row.LabelW = nt == null || wt == null ? null : nt.GetComponent(wt);
                    // LANGUAGE's own Popup List has its collider on (NGUI's list): ours owns the row, so it is off (T-0701)
                    if (string.Equals(row.Name, "Language", StringComparison.OrdinalIgnoreCase))
                    {
                        Collider c = popup.GetComponent<Collider>();
                        if (c != null && c.enabled) { c.enabled = false; if (!_shut.Contains(c)) _shut.Add(c); _shutOn = true; }
                    }
                    Rows.Add(row);
                }
                FindSliders();
                int n = Rows.Count;
                _x = new float[n]; _y = new float[n]; _w = new float[n]; _h = new float[n]; _on = new bool[n];
                if (n > 0) _log.LogInfo("OptionMenus: " + n + " settings of the game's option menu are dropdowns; their value text, hidden while drawn: " + (_valuePaths.Length > 0 ? _valuePaths : "none found") + ".");
            }
            catch (Exception ex) { _log.LogWarning("OptionMenus: could not read the option menu's rows: " + ex.Message); }
        }

        private static bool IsGone(Collider c) { return c == null; }

        // The menu's UISlider rows (T-0996): one per known setting (GameSliders.Find), the game's pieces named once.
        private static void FindSliders()
        {
            ClearSliders();
            if (_sliderType == null || _sliderValue == null || _spriteType == null) return;
            Component[] all = _menu.GetComponentsInChildren(_sliderType, true);
            string names = "";
            for (int a = 0; a < all.Length; a++)
            {
                Transform holder = all[a].transform.parent;
                GameSliders.Spec spec = holder == null ? null : GameSliders.Find(holder.name);
                if (spec == null) continue;
                Transform fg = all[a].transform.Find("Foreground"), bg = holder.Find("BG");
                Component bar = fg == null ? null : fg.GetComponent(_spriteType);
                if (bar == null) continue;
                SliderRow s = new SliderRow { Slider = all[a], Bar = bar, Holder = holder, Spec = spec };
                s.Box = bg == null ? null : bg.GetComponent(_spriteType);
                List<Component> pieces = new List<Component>();
                pieces.Add(bar);
                Transform t = all[a].transform.Find("Background");
                s.Track = t == null ? null : t.GetComponent(_spriteType);
                if (s.Track != null && _setColor == null) pieces.Add(s.Track);
                t = all[a].transform.Find("Thumb");   // hidden on the rows read live; CONTROLS' rows were not read, so off here too
                if (t != null) { Component c = t.GetComponent(_spriteType); if (c != null) pieces.Add(c); }
                s.DefaultMark = holder.Find("defaultTop");
                string[] marks = { "defaultTop", "defaultBot" };
                for (int m = 0; m < marks.Length; m++)
                {
                    t = holder.Find(marks[m]);
                    Component c = t == null ? null : t.GetComponent(_spriteType);
                    if (c != null) pieces.Add(c);
                }
                if (s.Box != null) pieces.Add(s.Box);
                Component[] v = ValueTexts(holder);
                for (int k = 0; k < v.Length; k++) pieces.Add(v[k]);
                for (int k = 0; k < v.Length; k++) if (s.Number == null && !v[k].gameObject.activeSelf) s.Number = v[k];
                for (int k = 0; k < v.Length; k++) if (v[k].gameObject.activeSelf) s.Number = null;
                s.Pieces = pieces.ToArray();
                s.Grip = all[a].GetComponent<BoxCollider>();
                if (s.Grip != null) { s.GripCenter = s.Grip.center; s.GripSize = s.Grip.size; }
                Sliders.Add(s);
                names += (names.Length > 0 ? ", " : "") + spec.Key;
            }
            if (Sliders.Count > 0) _log.LogInfo("OptionMenus: " + Sliders.Count + " slider rows of the game's option menu are drawn in our slider style (the game's slider stays the input): " + names + ".");
        }

        public static int SliderCount { get { EnsureRows(); return Sliders.Count; } }

        public static GameSliders.Spec SliderSpec(int i) { return i >= 0 && i < Sliders.Count ? Sliders[i].Spec : null; }

        /// Whether slider row i is on screen now (its page is shown).
        public static bool SliderShown(int i)
        {
            if (i < 0 || i >= Sliders.Count) return false;
            SliderRow s = Sliders[i];
            return s.Slider != null && s.Bar != null && s.Slider.gameObject.activeInHierarchy && s.Bar.gameObject.activeInHierarchy;
        }

        /// UISlider.value of row i, 0..1.
        public static float SliderValue(int i)
        {
            try { return i >= 0 && i < Sliders.Count ? _getSlider(Sliders[i].Slider) : 0f; }
            catch (Exception) { return 0f; }
        }

        /// The game's bar (Slider/Foreground) of row i on screen, IMGUI pixels (top left).
        public static bool SliderBar(int i, out Rect bar)
        {
            bar = new Rect();
            if (!SliderShown(i)) return false;
            Camera cam = Cam();
            return cam != null && RectOf(cam, Sliders[i].Bar, out bar);
        }

        /// The row's box (BG) on screen, IMGUI pixels; false when it has none.
        public static bool SliderBox(int i, out Rect box)
        {
            box = new Rect();
            if (!SliderShown(i) || Sliders[i].Box == null) return false;
            Camera cam = Cam();
            return cam != null && RectOf(cam, Sliders[i].Box, out box);
        }

        /// The area over row i's bar that takes a press, IMGUI pixels: the row lights there.
        public static bool SliderGrip(int i, out Rect grip)
        {
            Rect bar, box;
            grip = new Rect();
            if (!SliderBar(i, out bar)) return false;
            if (!SliderBox(i, out box)) box = bar;
            float x0, x1, y0, y1;
            GameSliders.Grip(bar.x, bar.xMax, bar.y, bar.yMax, box.y, box.yMax, out x0, out x1, out y0, out y1);
            grip = new Rect(x0, y0, x1 - x0, y1 - y0);
            return true;
        }

        /// The same area as the game's own collider of the slider (T-1294). Called while the row is drawn: a page's
        /// places are only right once it shows; written when it differs.
        public static void WidenGrip(int i)
        {
            if (!SliderShown(i)) return;
            SliderRow s = Sliders[i];
            if (s.Grip == null) return;
            try
            {
                Vector3[] b = _getCorners(s.Bar);   // bottom left, top left, top right, bottom right
                if (b == null || b.Length < 4) return;
                Transform t = s.Grip.transform;
                Vector3 b0 = t.InverseTransformPoint(b[0]), b2 = t.InverseTransformPoint(b[2]);
                Vector3 r0 = b0, r2 = b2;
                Vector3[] r = s.Box == null ? null : _getCorners(s.Box);
                if (r != null && r.Length > 3) { r0 = t.InverseTransformPoint(r[0]); r2 = t.InverseTransformPoint(r[2]); }
                float x0, x1, y0, y1;
                GameSliders.Grip(b0.x, b2.x, b0.y, b2.y, r0.y, r2.y, out x0, out x1, out y0, out y1);
                if (x1 - x0 < 1f || y1 - y0 < 1f) return;   // not laid out yet
                Vector3 centre = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, s.GripCenter.z);
                Vector3 size = new Vector3(x1 - x0, y1 - y0, s.GripSize.z);
                if ((s.Grip.center - centre).sqrMagnitude < 0.01f && (s.Grip.size - size).sqrMagnitude < 0.01f) return;
                s.Grip.center = centre;
                s.Grip.size = size;
                if (_gripSaid) return;
                _gripSaid = true;
                _log.LogInfo("OptionMenus: a slider takes a press anywhere over its bar: " + s.Spec.Key + " " +
                             s.GripSize.x.ToString("0") + " x " + s.GripSize.y.ToString("0") + " -> " + size.x.ToString("0") + " x " + size.y.ToString("0") + " (first of the menu's sliders).");
            }
            catch (Exception ex)
            {
                s.Grip = null;   // the game's own area stays for this row
                _log.LogWarning("OptionMenus: could not widen " + s.Spec.Key + "'s slider: " + ex.Message);
            }
        }

        private static bool _gripSaid, _shutSaid;

        /// The overlay takes row i's presses itself (its track drawn shorter than the game's bar, I-1534): the
        /// slider's collider takes none (no width), so NGUI's press, which maps over the game's bar, never comes.
        /// The keys and a pad still step the slider. RestoreSliders puts the collider back.
        public static void ShutGrip(int i)
        {
            if (!SliderShown(i)) return;
            SliderRow s = Sliders[i];
            if (s.Grip == null) return;
            try
            {
                Vector3 size = new Vector3(0f, 0f, s.GripSize.z);
                if ((s.Grip.size - size).sqrMagnitude < 0.01f) return;
                s.Grip.size = size;
                if (_shutSaid) return;
                _shutSaid = true;
                _log.LogInfo("OptionMenus: " + s.Spec.Key + "'s slider is pressed through the overlay's shorter track (first of the menu's sliders).");
            }
            catch (Exception ex)
            {
                s.Grip = null;
                _log.LogWarning("OptionMenus: could not take " + s.Spec.Key + "'s presses: " + ex.Message);
            }
        }

        private static void ClearSliders() { RestoreSliders(); Sliders.Clear(); }

        // The sliders' colliders and tracks as the game made them (Uninstall, the menu closing, the module gone).
        private static void RestoreSliders()
        {
            for (int i = 0; i < Sliders.Count; i++)
            {
                SliderRow s = Sliders[i];
                if (s.Grip != null) { s.Grip.center = s.GripCenter; s.Grip.size = s.GripSize; }
                if (!s.TrackClear) continue;
                s.TrackClear = false;
                try { if (s.Track != null) _setColor(s.Track, s.TrackColor); }
                catch (Exception) { }
            }
        }

        /// The game's default tick across the bar (0..1) read from its defaultTop sprite, else the table's; NaN for none.
        public static float SliderDefault(int i)
        {
            if (i < 0 || i >= Sliders.Count) return float.NaN;
            SliderRow s = Sliders[i];
            if (!s.Spec.HasDefault) return float.NaN;
            if (!s.DefaultRead && s.DefaultMark != null && SliderShown(i))
            {
                try
                {
                    Component mark = s.DefaultMark.GetComponent(_spriteType);
                    Vector3[] m = mark == null ? null : _getCorners(mark), b = _getCorners(s.Bar);
                    if (m != null && b != null && m.Length > 3 && b.Length > 3)
                    {
                        // along the bar's own left-to-right axis (corner 0 to 3), perspective-free
                        Vector3 axis = b[3] - b[0], mid = (m[0] + m[2]) * 0.5f - b[0];
                        float len = Vector3.Dot(axis, axis);
                        if (len > 1e-8f)
                        {
                            float f = Mathf.Clamp01(Vector3.Dot(mid, axis) / len);
                            s.Default = f;
                            _log.LogInfo("OptionMenus: " + s.Spec.Key + " default tick read at " + f.ToString("0.00") + " across the bar (the table has " + s.Spec.Default.ToString("0.00") + ").");
                        }
                    }
                }
                catch (Exception) { }
                s.DefaultRead = true;
            }
            return float.IsNaN(s.Default) ? s.Spec.Default : s.Default;
        }

        /// Clears the game's track and switches off its fill, ticks, number and box of slider row i (set again each draw).
        public static void HideSlider(int i)
        {
            if (i < 0 || i >= Sliders.Count) return;
            Component[] p = Sliders[i].Pieces;
            for (int k = 0; k < p.Length; k++) Off(p[k]);
            ClearTrack(Sliders[i]);
        }

        // The track on but clear: it draws nothing and gives the slider's collider its depth (T-1341).
        private static void ClearTrack(SliderRow s)
        {
            if (s.Track == null || _setColor == null) return;
            try
            {
                Color now = _getColor(s.Track);
                if (now.a <= 0f) return;   // clear already: the usual draw
                s.TrackColor = now;
                s.TrackClear = true;
                now.a = 0f;
                _setColor(s.Track, now);
            }
            catch (Exception ex)
            {
                Off(s.Track);
                s.Track = null;
                _log.LogWarning("OptionMenus: could not clear " + s.Spec.Key + "'s track: " + ex.Message);
            }
        }

        /// Sets slider row i from a typed number's value (0..1): only on its shown page, where the set stores
        /// through MenuOptions.OnChange (a hidden page's does not). False when nothing was written.
        public static bool SetSlider(int i, float value, string how) { return SetSlider(i, value, how, true); }

        /// The same; `say` false writes no log line (a drag sets it every frame, its end is logged).
        public static bool SetSlider(int i, float value, string how, bool say)
        {
            if (!SliderShown(i)) return false;
            try
            {
                if (Mathf.Abs(_getSlider(Sliders[i].Slider) - value) < 0.0005f) return false;
                _sliderValue.SetValue(Sliders[i].Slider, value, null);
                if (say) _log.LogInfo("OptionMenus: " + Sliders[i].Spec.Key + " -> " + GameSliders.Text(Sliders[i].Spec, value) + " (" + how + ")");
                return true;
            }
            catch (Exception ex) { _log.LogWarning("OptionMenus: could not set " + Sliders[i].Spec.Key + ": " + ex.Message); return false; }
        }

        /// Whether row i is on screen now.
        public static bool Shown(int i)
        {
            if (i < 0 || i >= Rows.Count) return false;
            Row r = Rows[i];
            return r.Popup != null && r.Box != null && r.Popup.gameObject.activeInHierarchy && r.Box.gameObject.activeInHierarchy;
        }

        /// Row i's box on screen, in IMGUI pixels (top left). False when it has none now.
        public static bool BoxOf(int i, out Rect box)
        {
            box = new Rect();
            if (!Shown(i)) return false;
            Camera cam = Cam();
            if (cam == null) return false;
            Vector3[] c = _getCorners(Rows[i].Box);
            if (c == null || c.Length < 3) return false;
            Vector3 a = cam.WorldToScreenPoint(c[0]), b = cam.WorldToScreenPoint(c[2]);
            float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
            box = new Rect(x0, Screen.height - y1, x1 - x0, y1 - y0);
            return true;
        }

        private static Camera Cam()
        {
            if (_cam != null) return _cam;
            try
            {
                Component handler = _camType.GetProperty("eventHandler", Any) == null ? null : _camType.GetProperty("eventHandler", Any).GetValue(null, null) as Component;
                if (handler == null) return null;
                _camHandler = handler;
                _cam = handler.GetComponent<Camera>();
            }
            catch (Exception) { }
            return _cam;
        }

        /// The screen rects (IMGUI pixels) of row i's own < and > arrow widgets. False when the row has none
        /// or they are not shown: nothing is drawn over the row then (logged once).
        public static bool ArrowsOf(int i, out Rect bwd, out Rect fwd)
        {
            bwd = new Rect(); fwd = new Rect();
            if (!Shown(i)) return false;
            Row r = Rows[i];
            Camera cam = Cam();
            if (cam == null) return false;
            if (r.Bwd == null || r.Fwd == null)
            {
                if (!r.ArrowsLogged) { r.ArrowsLogged = true; _log.LogInfo("OptionMenus: " + r.Name + " has no Bwd / Fwd arrow found, its look is left to the game."); }
                return false;
            }
            if (!r.Bwd.gameObject.activeInHierarchy || !r.Fwd.gameObject.activeInHierarchy) return false;
            return RectOf(cam, r.Bwd, out bwd) && RectOf(cam, r.Fwd, out fwd);
        }

        private static bool RectOf(Camera cam, Component w, out Rect box)
        {
            box = new Rect();
            Vector3[] c = _getCorners(w);
            if (c == null || c.Length < 3) return false;
            Vector3 a = cam.WorldToScreenPoint(c[0]), b = cam.WorldToScreenPoint(c[2]);
            float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
            box = new Rect(x0, Screen.height - y1, x1 - x0, y1 - y0);
            return true;
        }

        /// Row i as the overlay draws it, in IMGUI pixels: from its name label's left (the box's left
        /// when the label has no measurable widget) to the box's right edge, as high as the box.
        public static bool RowOf(int i, out Rect row)
        {
            row = new Rect();
            Rect box;
            if (!BoxOf(i, out box)) return false;
            float left = box.x;
            Component lw = Rows[i].LabelW;
            Camera cam = Cam();
            Rect lr;
            if (lw != null && cam != null && lw.gameObject.activeInHierarchy && RectOf(cam, lw, out lr) && lr.x < box.x) left = lr.x;
            row = new Rect(left, box.y, box.xMax - left, box.height);
            return true;
        }

        /// The choice drawn first (at the left) of a two-choice row: the arrows' own order, so the
        /// row reads as the < > did (OFF before ON on the game's ON / OFF rows).
        public static int FirstWord(int i) { return i >= 0 && i < Rows.Count ? OptionRows.FirstWord(Rows[i].FwdPrevious) : 0; }

        /// Switches off the game's own box, value text and arrows of row i while the overlay draws
        /// the row (checked each draw: the game may switch one on again).
        public static void HideGamePieces(int i)
        {
            if (i < 0 || i >= Rows.Count) return;
            Row r = Rows[i];
            Off(r.Box);
            Component[] v = r.ValueLabels;
            for (int k = 0; v != null && k < v.Length; k++) Off(v[k]);
            Off(r.Bwd);
            Off(r.Fwd);
        }

        private static void Off(Component c)
        {
            Behaviour b = c as Behaviour;
            if (b == null || !b.enabled) return;
            b.enabled = false;
            if (!_hidden.Contains(b)) { _hidden.Add(b); return; }
            // switched off by us before and on again without ShowGamePieces: the game did it (T-0879's question)
            if (!_backOnSaid) { _backOnSaid = true; _log.LogInfo("OptionMenus: the game switched " + b.name + " (" + b.GetType().Name + ") back on - switched off again at the next draw, so it may still show (T-0879)."); }
        }

        /// For the run's recording of the menu (Game/UiWatch): the game's piece is off only because our row is drawn over it.
        public static bool Covers(Behaviour piece) { return piece != null && _hidden.Contains(piece); }

        /// The same for a slider's track, which we make clear instead; `own` = the game's colour of it.
        public static bool Cleared(Component piece, out Color own)
        {
            for (int i = 0; i < Sliders.Count; i++)
                if (Sliders[i].TrackClear && ReferenceEquals(Sliders[i].Track, piece)) { own = Sliders[i].TrackColor; return true; }
            own = Color.clear;
            return false;
        }

        /// Also for the recording: the numbers we draw where the game shows none (contrast, brightness), each as the
        /// game's own switched-off label for it. Those on screen now.
        public static void Numbers(List<Component> into)
        {
            for (int i = 0; i < Sliders.Count; i++) if (Sliders[i].Number != null && NumberDrawn(i)) into.Add(Sliders[i].Number);
        }

        private static bool NumberDrawn(int i) { return GameSliders.ShowNumber && SliderShown(i) && _hidden.Contains(Sliders[i].Bar as Behaviour); }

        /// One of those: its text and how far it stands from the label's place, right of the row's box (the game's bar
        /// goes to the box's end there). False for any other piece, and while it is not drawn.
        public static bool Number(Component piece, out string text, out Vector3 away)
        {
            text = null;
            away = Vector3.zero;
            for (int i = 0; i < Sliders.Count; i++)
            {
                SliderRow s = Sliders[i];
                if (s.Number == null || !ReferenceEquals(s.Number, piece)) continue;
                if (!NumberDrawn(i)) return false;
                float v = _getSlider(s.Slider);
                if (s.NumberText == null || s.NumberFor != v) { s.NumberFor = v; s.NumberText = GameSliders.Text(s.Spec, v); }
                text = s.NumberText;
                Vector3[] label = _getCorners(piece), row = _getCorners(s.Box != null ? s.Box : s.Bar);   // bottom left, top left, top right, bottom right
                if (label == null || row == null || label.Length < 4 || row.Length < 4) return true;
                Vector3 along = row[3] - row[0];
                if (along.sqrMagnitude < 1e-12f) return true;
                away = along * (1.02f + Vector3.Dot(row[0] - label[0], along) / along.sqrMagnitude);
                return true;
            }
            return false;
        }

        /// What a row's value is called in our drawing of it, where that is not the game's word (WINDOW MODE); else `game`.
        public static string Shown(Component label, string game)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                Row r = Rows[i];
                if (r.Title == null || r.ValueLabels == null || r.ValueLabels.Length == 0 || !ReferenceEquals(r.ValueLabels[0], label)) continue;
                return Covers(label as Behaviour) ? OptionRows.DisplayText(r.Name, Index(i), game) : game;
            }
            return game;
        }

        /// The colour of the tint row's two cubes, which no interface piece shows, as text for that row's box
        /// (OptionRows.SwatchText); null for any other piece, and while they are not drawn.
        public static string SwatchOf(Component box)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                Row r = Rows[i];
                if (!r.Swatch || r.Holder == null || !ReferenceEquals(r.Box, box)) continue;
                for (int j = 0; j < 2; j++)
                {
                    if (_seenOn[j] == null || !_seenOn[j].transform.IsChildOf(r.Holder))
                    {
                        Transform t = r.Holder.Find(j == 0 ? "Cube" : "Cube (1)");
                        _seenOn[j] = t == null ? null : t.GetComponent<Renderer>();
                    }
                    if (_seenOn[j] == null || !_seenOn[j].enabled || !_seenOn[j].gameObject.activeInHierarchy) return null;
                }
                Material full = _seenOn[0].sharedMaterial, faint = _seenOn[1].sharedMaterial;   // never .material (TintPictures)
                if (full == null || faint == null || !full.HasProperty(TintId) || !faint.HasProperty(TintId)) return null;
                Color c = full.GetColor(TintId);
                c.a = faint.GetColor(TintId).a;
                if (_seenText == null || c != _seenColour) { _seenColour = c; _seenText = OptionRows.SwatchText(c.r, c.g, c.b, c.a); }
                return _seenText;
            }
            return null;
        }

        private static readonly Renderer[] _seenOn = new Renderer[2];
        private static Color _seenColour;
        private static string _seenText;

        private static bool _backOnSaid;
        private static string _valuePaths = "";

        // The row's value text: every UILabel under it but its name (T-0879), named once in the log.
        private static Component[] ValueTexts(Transform holder)
        {
            if (_labelType == null) return new Component[0];
            Component[] all = holder.GetComponentsInChildren(_labelType, true);
            List<Component> keep = new List<Component>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                string path = PathUnder(all[i].transform, holder);
                if (!OptionRows.IsValueText(path)) continue;
                keep.Add(all[i]);
                // the kinds of label path, once each, for the one log line of the menu (what the prefab holds)
                if (("|" + _valuePaths.Replace(", ", "|") + "|").IndexOf("|" + path + "|", StringComparison.Ordinal) < 0)
                    _valuePaths += (_valuePaths.Length > 0 ? ", " : "") + path;
            }
            return keep.ToArray();
        }

        private static string PathUnder(Transform t, Transform root)
        {
            string p = t.name;
            for (Transform u = t.parent; u != null && u != root; u = u.parent) p = u.name + "/" + p;
            return p;
        }

        /// The game's pieces back on: the module stopped drawing, the menu closed, or Uninstall.
        private static void ShowGamePieces()
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                try { if (_hidden[i] != null) _hidden[i].enabled = true; }
                catch (Exception) { }
            }
            _hidden.Clear();
        }

        /// Whether row i shows a colour swatch under its value (our box stays off it).
        public static bool Swatch(int i) { return i >= 0 && i < Rows.Count && Rows[i].Swatch; }

        // The ghost tint swatch's two menu-only materials (GhostClearColorMenu on Cube, GhostClearAlphaMenu on
        // Cube (1)): the ghost shader draws their _TintColor about ten times darker (game-notes), so while our
        // module draws the menu their colour is raised by OptionRows.SwatchBoost and put back after (T-0710).
        private static readonly int TintId = Shader.PropertyToID("_TintColor");
        private static readonly Material[] _swMat = new Material[2];
        private static readonly Color[] _swWas = new Color[2], _swSet = new Color[2];
        private static bool _swLogged;

        /// Raises row i's swatch cubes' tint (a swatch row only; called while the row is drawn). The game's own
        /// SetGhostTint writes the plain colour on a pick: that is seen as a change and boosted again.
        public static void BoostSwatch(int i)
        {
            if (i < 0 || i >= Rows.Count || !Rows[i].Swatch || Rows[i].Holder == null) return;
            Transform h = Rows[i].Holder;
            for (int j = 0; j < 2; j++)
            {
                if (_swMat[j] == null)
                {
                    Transform t = h.Find(j == 0 ? "Cube" : "Cube (1)");
                    Renderer rd = t == null ? null : t.GetComponent<Renderer>();
                    Material m = rd == null ? null : rd.sharedMaterial;
                    if (m == null || !m.HasProperty(TintId))
                    {
                        if (!_swLogged) { _swLogged = true; _log.LogInfo("OptionMenus: the ghost tint swatch has no _TintColor material, left as the game draws it."); }
                        continue;
                    }
                    _swMat[j] = m;
                    _swSet[j] = new Color(-1f, -1f, -1f, -1f);
                }
                Color now = _swMat[j].GetColor(TintId);
                if (now == _swSet[j]) continue;
                _swWas[j] = now;
                _swSet[j] = new Color(OptionRows.Boost(now.r), OptionRows.Boost(now.g), OptionRows.Boost(now.b), now.a);
                _swMat[j].SetColor(TintId, _swSet[j]);
                if (j == 0) _log.LogInfo("OptionMenus: ghost tint swatch raised x" + OptionRows.SwatchBoost + " (" + now + " -> " + _swSet[j] + ").");
            }
        }

        /// The swatch materials back to the game's colour: Options closes (OnDisable), the module stops drawing, or Uninstall.
        private static void UnboostSwatch()
        {
            for (int j = 0; j < 2; j++)
            {
                Material m = _swMat[j];
                _swMat[j] = null;
                if (m == null) continue;
                try { if (m.GetColor(TintId) == _swSet[j]) m.SetColor(TintId, _swWas[j]); } catch (Exception) { }
            }
        }

        private static Texture2D[] _tintPics;   // the open tint list's pictures (made per open, destroyed at the next / on close)
        private static string _picWhy;          // the last reason the pictures could not be made (logged once per reason)
        private static bool _picLogged;

        /// The tint list's pictures for swatch row `row`: per GhostTint index the game's own two cubes in that tint,
        /// rendered by us now (Game/TintPictures, T-1030; the colour follows the world's light, so it is made each
        /// time the list opens). Null when a piece is missing: the list then shows TINT 1-4 as words.
        public static object[] TintArt(int row)
        {
            FreeTintArt();
            if (row < 0 || row >= Rows.Count || !Rows[row].Swatch || Rows[row].Holder == null) return null;
            TintColours();
            if (_tintCol == null) return null;
            string why;
            Texture2D[] t = TintPictures.Make(Rows[row].Holder, _tintCol, out why);
            if (t == null)
            {
                if (why != _picWhy) { _picWhy = why; _log.LogInfo("OptionMenus: the tint pictures could not be made (" + why + "); the tint list shows TINT 1-4."); }
                return null;
            }
            _picWhy = null;
            _tintPics = t;
            if (!_picLogged) { _picLogged = true; _log.LogInfo("OptionMenus: the tint list's pictures are made from the game's cube (" + t.Length + " tints), again at each open."); }
            object[] art = new object[t.Length];
            for (int i = 0; i < t.Length; i++) art[i] = t[i];
            return art;
        }

        /// The tint pictures destroyed (the list closed, the menu closed, Uninstall).
        public static void FreeTintArt()
        {
            TintPictures.Free(_tintPics);
            _tintPics = null;
        }

        private static Color[] _tintCol;      // GhostTints as the game holds them (float channels), once read

        private static int[] _tints;          // the four ghost tints as 0xRRGGBB, once read
        private static int _tintTried = -999; // the frame of the last failed read (tried again a second later)
        private static bool _tintLogged;

        /// The game's ghost building tints as 0xRRGGBB by GhostTint index, or null while unknown (T-0710).
        /// PlayerPreferences.Instance.Prefabs.GhostTints (fallback the static Prefabs.Instance), a Color[]:
        /// what SetGhostTint puts on the swatch cubes' _TintColor, which the ghost shader draws about ten
        /// times darker (IL + live, 2026-12-13, game-notes). Read once; reflection only until it succeeds.
        public static int[] TintColours()
        {
            if (_tints != null) return _tints;
            if (Time.frameCount - _tintTried < 60) return null;
            _tintTried = Time.frameCount;
            try
            {
                object prefabs = null;
                Type prefs = GameBridge.FindGameType("PlayerPreferences");
                object inst = prefs == null ? null : MemberValue(prefs, null, "Instance");
                if (inst != null) prefabs = MemberValue(inst.GetType(), inst, "Prefabs");
                if (prefabs == null)
                {
                    Type pt = GameBridge.FindGameType("TheForest.Utils.Prefabs");
                    prefabs = pt == null ? null : MemberValue(pt, null, "Instance");
                }
                Color[] c = prefabs == null ? null : MemberValue(prefabs.GetType(), prefabs, "GhostTints") as Color[];
                if (c == null || c.Length == 0)
                {
                    if (!_tintLogged) { _tintLogged = true; _log.LogInfo("OptionMenus: the ghost tint colours could not be read yet; the tint list shows TINT 1-4."); }
                    return null;
                }
                int[] rgb = new int[c.Length];
                for (int i = 0; i < c.Length; i++) rgb[i] = OptionRows.Rgb(c[i].r, c[i].g, c[i].b);
                _tints = rgb;
                _tintCol = c;
                _log.LogInfo("OptionMenus: ghost tint colours read (" + rgb.Length + ").");
                return _tints;
            }
            catch (Exception ex)
            {
                if (!_tintLogged) { _tintLogged = true; _log.LogWarning("OptionMenus: reading the ghost tint colours failed: " + ex.Message); }
                return null;
            }
        }

        // A field or property by name (instance when obj is set, else static); null when there is none.
        private static object MemberValue(Type t, object obj, string name)
        {
            BindingFlags f = (obj == null ? BindingFlags.Static : BindingFlags.Instance) | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo fi = t.GetField(name, f);
            if (fi != null) return fi.GetValue(obj);
            PropertyInfo pi = t.GetProperty(name, f);
            return pi != null && pi.GetIndexParameters().Length == 0 ? pi.GetValue(obj, null) : null;
        }

        /// Keeps a renamed row's name label (WINDOW MODE) as ours: the game's translation puts its own text
        /// back on a language change or when the menu is enabled, so this is checked while the row is drawn
        /// and set again when it differs (a string compare, no allocation while it holds).
        public static void KeepTitle(int i)
        {
            if (i < 0 || i >= Rows.Count) return;
            Row r = Rows[i];
            if (r.Title == null || r.Label == null || _getLabel == null) return;
            try
            {
                // a bound getter, no reflection per repaint; the label's text only changes when the game rewrites it
                string now = _getLabel(r.Label);
                if (ReferenceEquals(now, r.LastSeen) || string.Equals(now, r.Title)) { r.LastSeen = now; return; }
                _setLabel(r.Label, r.Title);
                r.LastSeen = r.Title;
            }
            catch (Exception ex) { _log.LogWarning("OptionMenus: could not rename " + r.Name + ": " + ex.Message); r.Title = null; }
        }

        public static string Name(int i) { return i >= 0 && i < Rows.Count ? Rows[i].Name : "?"; }

        public static List<string> Items(int i)
        {
            return i >= 0 && i < Rows.Count ? _getItems(Rows[i].Popup) : null;
        }

        public static int ChoiceCount(int i) { List<string> l = Items(i); return l == null ? 0 : l.Count; }

        /// The row's current choice (the game's text), null when none.
        public static string Value(int i)
        {
            return i >= 0 && i < Rows.Count ? _getValue(Rows[i].Popup) : null;
        }

        /// The row's current choice's index in its list, -1 for none.
        public static int Index(int i)
        {
            List<string> items = Items(i);
            string v = Value(i);
            return items == null || v == null ? -1 : items.IndexOf(v);
        }

        /// Picks a choice of the row's own list - what an arrow click sets.
        public static bool Set(int i, int index, string how)
        {
            List<string> items = Items(i);
            if (items == null || index < 0 || index >= items.Count) return false;
            if (index == Index(i)) return false;
            try { _value.SetValue(Rows[i].Popup, items[index], null); }
            catch (Exception ex) { _log.LogWarning("OptionMenus: could not set " + Rows[i].Name + ": " + ex.Message); return false; }
            _log.LogInfo("OptionMenus: " + Rows[i].Name + " -> " + items[index] + " (" + how + ")");
            return true;
        }

        /// The row a point (IMGUI pixels) is on (from its name to its right edge, as it is lit), -1 for none.
        public static int RowAt(float px, float py)
        {
            EnsureRows();
            int n = Rows.Count;
            for (int i = 0; i < n; i++)
            {
                Rect b;
                bool ok = RowOf(i, out b);   // the whole lit row, its name label too (as the module lights it)
                _on[i] = ok; _x[i] = b.x; _y[i] = b.y; _w[i] = b.width; _h[i] = b.height;
            }
            return OptionRows.RowAt(_x, _y, _w, _h, _on, n, px, py);
        }

        /// The row the key navigation (or the pointer) is on, -1 for none.
        private static int FocusedRow()
        {
            GameObject go = FocusObject();
            return go == null ? -1 : HolderOf(go);
        }

        // The key focus (UICamera.selectedObject); with none, what the game has hovered: a pad's step leaves
        // the first empty and is on the second (docs/game-notes.md *Gamepad maps*). One answer for the row
        // that is lit and the row Enter / A acts on.
        private static GameObject FocusObject()
        {
            GameObject go = Focused(_selected);
            return go != null ? go : Focused(_hovered);
        }

        /// KeyTarget's numbers from here on are sliders.
        public const int SliderTarget = 1000;

        /// What the key focus, a pad or the pointer is on: a < > row's index, SliderTarget + a slider's, -1 for
        /// neither. The module lights it (Data/FocusLight). Once per repaint, no allocation.
        public static int KeyTarget()
        {
            if (_menu == null) return -1;
            GameObject go = FocusObject();
            if (go == null) return -1;
            int row = HolderOf(go);
            if (row >= 0) return row;
            for (int i = 0; i < Sliders.Count; i++)
                if (Sliders[i].Holder != null && go.transform.IsChildOf(Sliders[i].Holder)) return SliderTarget + i;
            return -1;
        }

        /// The game's own word that the keys or a pad steer its menus now, not the mouse
        /// (UICamera.currentScheme, read live as Controller after a pad's step, 2026-12-24). False when unknown.
        public static bool PadSteers()
        {
            if (_scheme == null || _controller == null) return false;
            try { return _controller.Equals(_scheme is PropertyInfo ? ((PropertyInfo)_scheme).GetValue(null, null) : ((FieldInfo)_scheme).GetValue(null)); }
            catch (Exception) { return false; }
        }

        private static int HolderOf(GameObject go)
        {
            for (int i = 0; i < Rows.Count; i++)
                if (Rows[i].Holder != null && go.transform.IsChildOf(Rows[i].Holder)) return i;
            return -1;
        }

        private static GameObject Focused(MemberInfo m)
        {
            try
            {
                if (m == null) return null;
                return (m is PropertyInfo ? ((PropertyInfo)m).GetValue(null, null) : ((FieldInfo)m).GetValue(null)) as GameObject;
            }
            catch (Exception) { return null; }
        }

        /// Called first in UICamera.Update (Game/MenuShield) while the game's menus are not shielded:
        /// true when this frame's press / Enter opened a row, so the game never sees it.
        public static bool PressBeforeUi()
        {
            if (_menu == null) return false;
            if (!Alive()) { _pending = -1; return false; }   // the module is not drawing: the game gets every press
            bool left = UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.RightArrow);
            if (left)
            {
                // Left / Right do nothing on a row we own (decisions.md); the pad is left as it is (unconfirmed)
                try { EnsureRows(); if (FocusedRow() >= 0) return true; }
                catch (Exception) { }
                return false;
            }
            bool press = UnityEngine.Input.GetMouseButtonDown(0), pad = false;
            bool enter = !press && (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter));
            if (!press && !enter) { PadInput.Poll(_log); pad = PadInput.Peek == PadKey.Accept; }   // A opens a row as Enter does (T-0700)
            if (!press && !enter && !pad) return false;
            if (NguiPopupOpen()) return false;   // NGUI's own list (LANGUAGE) is over the rows: the press is its own
            try
            {
                EnsureRows();
                if (Rows.Count == 0) return false;
                float mx = UnityEngine.Input.mousePosition.x, my = Screen.height - UnityEngine.Input.mousePosition.y;
                int i = press ? RowAt(mx, my) : FocusedRow();
                // a press where a switched-off arrow is does nothing: its collider is still the game's (T-0780)
                if (i < 0 && press) return OnHiddenArrow(mx, my);
                if (i < 0 || !Shown(i)) return false;
                List<string> items = Items(i);
                if (items == null || items.Count < 2) return false;
                if (OptionRows.IsFlip(items.Count)) Set(i, OptionRows.Flipped(Index(i), items.Count), press ? "click" : pad ? "A" : "Enter");
                else { _pending = i; _pendingFrame = Time.frameCount; }
                if (pad) PadInput.Take();
                return true;
            }
            catch (Exception ex) { _log.LogWarning("OptionMenus: could not open a row: " + ex.Message); return false; }
        }

        // True when (px, py) is on the < or > of a row whose arrows are switched off now.
        private static bool OnHiddenArrow(float px, float py)
        {
            Vector2 p = new Vector2(px, py);
            for (int i = 0; i < Rows.Count; i++)
            {
                Behaviour b = Rows[i].Bwd as Behaviour, f = Rows[i].Fwd as Behaviour;
                if (b == null || f == null || b.enabled || f.enabled) continue;
                Rect br, fr;
                if (ArrowsOf(i, out br, out fr) && (br.Contains(p) || fr.Contains(p))) return true;
            }
            return false;
        }

        /// The row waiting for its list (set by PressBeforeUi); read once.
        public static int TakePending()
        {
            int i = _pending;
            _pending = -1;
            return i;
        }

        /// True while a list is waiting to open this frame (the shield stays up).
        public static bool PendingOpen
        {
            get
            {
                if (_pending < 0) return false;
                // a press nobody served within a frame or two is dropped: never a dead menu (the shield goes with it)
                if (!Alive() || !OptionRows.Fresh(_pendingFrame, Time.frameCount, 2)) { _pending = -1; return false; }
                return true;
            }
        }

        /// True while NGUI's own popup list (the LANGUAGE row) is open: our boxes are not drawn over it.
        public static bool NguiPopupOpen()
        {
            try
            {
                return _popupOpen != null && _popupOpen();
            }
            catch (Exception) { return false; }
        }

        /// The module closed its list, or ended a typed slider number (T-1038), on an Esc key event: the game reads the same Esc a frame later
        /// (the pause menu's read follows Rewired), and must not take it for its own.
        public static void NoteEscClosed() { _escClosed = Time.frameCount; }

        /// Esc / Back while a list is open or a number is typed belongs to us: the game's own read says no.
        public static bool EscTaken()
        {
            bool typing = NumberTyping != null && Alive() && NumberTyping();
            if (!OptionRows.EscOurs(ListOpen, typing, _escFrame == Time.frameCount, _escClosed, Time.frameCount)) return false;
            _escClosed = -100;
            _escFrame = Time.frameCount;
            _escAsked = true;
            return true;
        }

        /// Read once by the module: Esc asked the list to close (or the typed number to end).
        public static bool TakeEsc()
        {
            bool a = _escAsked;
            _escAsked = false;
            return a;
        }

        /// The rows' count and visible count for the bridge.
        public static string Describe()
        {
            int shown = 0;
            for (int i = 0; i < Rows.Count; i++) if (Shown(i)) shown++;
            return Status + "; menu " + (_menu != null ? "open" : "closed") + "; " + Rows.Count + " rows, " + shown + " shown";
        }
    }
}
