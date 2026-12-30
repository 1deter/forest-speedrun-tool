using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The HUD customiser (docs/ui-redesign.md, T-0018; in the spirit of
    // Momentum Mod's HUD customiser). Every ticked HUD value shows: by
    // default in the COLUMN at the HUD position (drawn by the plugin, the
    // pre-overhaul order, no backing), or FREE - placed anywhere and sized
    // on its own. Each value shows its value only, with the runner's own
    // text before / after it. The changes are part of the active HUD
    // profile (HudWidgets.Profiles, `config/ForestOverlay/hud/<name>.txt`;
    // Data/HudLayout + HudProfile, tested); an empty file is the default look.
    //
    // EDIT MODE (Editing): the main window turns into Edit HUD's list
    // (HudWidgets.Pages, T-0743) and the screen shows an outline on every
    // value (the accent while the values' page is open). Drag a
    // value out of the column to place it; drag a placed value to move it,
    // its corner to resize it; right-click (or its "to column" button) puts
    // it back. The column moves by its grip.
    //
    // - Live changes are in memory; the file is written once per gesture
    //   (on release) or per text edit (when its row closes / Done) - never
    //   per event or keystroke (gotcha 60).
    // - Positions are clamped live to the screen (gotcha 61).
    // - Nothing allocates in OnGUI after the first pass per scale step:
    //   styles are cached by scale quarter, contents are kept; the text
    //   around a value is joined on the HUD's 10 Hz tick (HudBuilder).
    // - Honest labelling is not a value: ON NOW and the practice marker
    //   always close the column (HudLines.Locked).
    // - A value that offers it can be coloured by its trend (T-0023; its
    //   Trend switch here, colours in Settings -> HUD): only the style's
    //   text colour changes around the draw, so the values' own font never
    //   rebuilds for it (gotcha 107).
    // ------------------------------------------------------------------
    public sealed partial class HudWidgets
    {
        private const float CardPad = 8f;
        private const float EdgeGrab = 6f;   // the picked frame's resize grab (T-0743)
        private const float ValueBase = 16f, LabelBase = 11f;
        // Widget values render at one of THREE font sizes - the smallest at or
        // above the value's size - and are scaled down by GUI.matrix, so a
        // large widget stays crisp (T-0022: one 32 px render scaled up to 4.5x
        // looked choppy, author 2026-10-10). A font size per widget scale (up
        // to 96 px bold) once filled Unity's shared dynamic-font texture, which
        // rebuilt every frame and letters flickered out across the whole UI
        // (author's video, 2026-10-05): the values draw with their own font
        // instance (own texture), and only these three sizes.
        private static readonly int[] ValueRenders = { 32, 64, 96 };
        private static Font _valueFont;
        private static bool _valueFontTried;

        // Every printable ASCII glyph, asked of the values' font at each size in
        // use on every repaint (T-0301). A dynamic font keeps only the glyphs
        // asked for lately: Speed going 0.00 -> moving digits -> 0.00 rebuilt
        // its whole texture at 96 px bold, a ~20 ms frame on each start and
        // stop of walking (author: a spike per WASD press). Asked every frame,
        // nothing is ever missing; the call costs nothing once they are in.
        internal static readonly string KeptGlyphs = PrintableAscii();

        private static string PrintableAscii()
        {
            char[] c = new char[127 - 32];
            for (int i = 0; i < c.Length; i++) c[i] = (char)(32 + i);
            return new string(c);
        }

        private static int ValueRenderFor(float size)
        {
            for (int i = 0; i < ValueRenders.Length; i++)
                if (ValueRenders[i] >= size) return ValueRenders[i];
            return ValueRenders[ValueRenders.Length - 1];
        }

        /// Arial as its own dynamic font, so the values' large glyphs never share
        /// the UI's font texture; null (the skin's font) if the OS has no Arial.
        private Font ValueFont()
        {
            if (_valueFontTried) return _valueFont;
            _valueFontTried = true;
            try
            {
                _valueFont = Font.CreateDynamicFontFromOSFont("Arial", ValueRenders[0]);
                if (_valueFont != null) _valueFont.hideFlags = HideFlags.HideAndDontSave;
            }
            catch (Exception ex)
            {
                _valueFont = null;
                if (_log != null) _log.LogWarning("HUD widgets: no font of their own (" + ex.Message + ") - values share the UI's font.");
            }
            return _valueFont;
        }

        private readonly ManualLogSource _log;
        private HudLayout _layout = new HudLayout();
        private readonly bool[] _free = new bool[HudLines.All.Length];
        private readonly bool[] _docked = new bool[HudLines.All.Length];
        private readonly string[] _before = new string[HudLines.All.Length];
        private readonly string[] _after = new string[HudLines.All.Length];
        private readonly bool[] _trendOn = new bool[HudLines.All.Length];
        private int[] _widgetLine = new int[0];

        /// Edit mode: the window shows the value list, the screen the handles.
        public bool Editing;

        /// Bumped when any value's text changes, so HudBuilder rebuilds the shown text.
        public int TextVersion { get; private set; }

        public HudWidgets(ConfigFile config, HudSettings settings, string configDirectory, ManualLogSource log)
        {
            _log = log;
            _config = config;
            _settings = settings;
            _configDir = configDirectory;
            _dir = string.IsNullOrEmpty(configDirectory) ? null : Path.Combine(configDirectory, "hud");
            _activeCfg = config.Bind("HUD", "Profile", HudProfileNames.DefaultName,
                "The HUD profile in use: a file in config/ForestOverlay/hud (pick it in Edit HUD).");
            config.SettingChanged += OnSettingChanged;
            if (settings != null)
            {
                settings.RegisterProfileEntries(this);
                settings.TurnedOn = PlaceNewRunValue;
            }
            // The values Edit HUD's Values tick turned off, to bring back (T-0743): in the profile.
            _valuesOffCfg = config.Bind("HUD", "ValuesTurnedOff", "",
                "The values Edit HUD's Values tick turned off (their keys, comma-separated): ticking it again brings them back.");
            RegisterProfileEntry(_valuesOffCfg, null);
            Rebuild();
        }

        public HudLayout Layout { get { return _layout; } }

        /// Whether line `lineIndex` of HudLines.All is placed on its own (the
        /// column skips it).
        public bool IsFree(int lineIndex)
        {
            return lineIndex >= 0 && lineIndex < _free.Length && _free[lineIndex];
        }

        /// Whether line `lineIndex` is a row of the splits panel (T-0338).
        public bool IsDocked(int lineIndex)
        {
            return lineIndex >= 0 && lineIndex < _docked.Length && _docked[lineIndex];
        }

        /// Whether the column skips line `lineIndex`: placed on its own or
        /// docked in the splits panel.
        public bool LeavesColumn(int lineIndex)
        {
            return HudLayout.LeavesColumn(IsFree(lineIndex), IsDocked(lineIndex), PanelOnScreen);
        }

        /// The frame the splits panel last drew (it sets this): a docked
        /// value shows in the column while the panel is not on screen.
        public int DockHostFrame = -10;
        public bool PanelOnScreen { get { return DockHostFrame >= Time.frameCount - 1; } }

        /// The docked values' HudLines indexes, in the order they were docked.
        public List<int> DockedLines { get { return _dockedLines; } }
        private readonly List<int> _dockedLines = new List<int>();
        private readonly List<string> _dockedKeys = new List<string>();

        /// Whether line `lineIndex` is coloured by its trend (T-0023).
        public bool TrendOn(int lineIndex)
        {
            return lineIndex >= 0 && lineIndex < _trendOn.Length && _trendOn[lineIndex];
        }

        /// The runner's text before / after a value (a rolling number is drawn between them).
        public string BeforeOf(int lineIndex) { return lineIndex < 0 || lineIndex >= _before.Length ? "" : _before[lineIndex]; }
        public string AfterOf(int lineIndex) { return lineIndex < 0 || lineIndex >= _after.Length ? "" : _after[lineIndex]; }

        /// A value as shown: the runner's text around it. Called on the HUD
        /// tick when the value changes, never in OnGUI.
        public string Decorate(int lineIndex, string value)
        {
            if (lineIndex < 0 || lineIndex >= _before.Length) return value;
            return HudLayout.Decorate(_before[lineIndex], value, _after[lineIndex]);
        }

        /// A placed value under its heading (T-0757): the text after it only.
        public string DecorateAfter(int lineIndex, string value)
        {
            if (lineIndex < 0 || lineIndex >= _after.Length) return value;
            return HudLayout.Decorate("", value, _after[lineIndex]);
        }

        // Each value's heading when placed on its own (Data/PlacedRow.Heading),
        // made when the layout changes.
        private readonly GUIContent[] _heads = NewHeads();

        private static GUIContent[] NewHeads()
        {
            GUIContent[] h = new GUIContent[HudLines.All.Length];
            for (int i = 0; i < h.Length; i++) h[i] = new GUIContent("");
            return h;
        }

        // --- file ---------------------------------------------------------------

        /// The layout changed: the active profile's file is written now.
        private void Save()
        {
            SaveProfile();
        }

        private void Rebuild()
        {
            for (int i = 0; i < _free.Length; i++)
            {
                _free[i] = false;
                _docked[i] = false;
                _before[i] = "";
                _after[i] = "";
                _trendOn[i] = false;
            }
            if (_widgetLine.Length != _layout.Widgets.Count)
            {
                _widgetLine = new int[_layout.Widgets.Count];
                _rects = new Rect[_layout.Widgets.Count];
            }
            for (int i = 0; i < _layout.Widgets.Count; i++)
            {
                HudWidgetLayout w = _layout.Widgets[i];
                int line = HudLines.IndexOfKey(w.Key);
                _widgetLine[i] = line;
                if (line < 0) continue;     // a key from a newer version: kept in the file, not drawn
                _free[line] = w.Free;
                _docked[line] = w.Docked;
                _before[line] = w.Before;
                _after[line] = w.After;
                _trendOn[line] = PracticePack.Loaded && w.Trend && HudLines.All[line].Trend;
            }
            for (int i = 0; i < _heads.Length; i++)
            {
                string h = PlacedRow.Heading(_before[i]);
                if (!string.Equals(_heads[i].text, h)) _heads[i].text = h;
            }
            _layout.DockedKeys(_dockedKeys);
            _dockedLines.Clear();
            for (int i = 0; i < _dockedKeys.Count; i++)
            {
                int line = HudLines.IndexOfKey(_dockedKeys[i]);
                if (line >= 0) _dockedLines.Add(line);
            }
            TextVersion++;
        }

        // --- changes ----------------------------------------------------------------

        public void Detach(int lineIndex, float x, float y)
        {
            Detach(lineIndex, x, y, 1f);
        }

        /// Placed on its own at (x, y) in reference pixels, `scale` big (the
        /// splits panel's popped-out timer, T-0336).
        public void Detach(int lineIndex, float x, float y, float scale)
        {
            if (lineIndex < 0 || lineIndex >= HudLines.All.Length || HudLines.All[lineIndex].ConfigKey == null) return;
            _layout.Detach(HudLines.All[lineIndex].ConfigKey, x, y).Scale = HudLayout.ClampScale(scale);
            Rebuild();
            Save();
            if (_log != null) _log.LogInfo("HUD widget '" + HudLines.All[lineIndex].Name + "' placed on its own at (" + Mathf.RoundToInt(x) + ", " + Mathf.RoundToInt(y) + ").");
        }

        /// As above, at (x, y) in the drawn screen.
        public void DetachAt(int lineIndex, float x, float y, float scale)
        {
            Detach(lineIndex, _settings.Ui.ToRefX(x, LeastWidth(scale)), _settings.Ui.ToRefY(y), scale);
        }

        /// A run value ticked on while in the column (HudSettings.TurnedOn):
        /// placed on its own at bottom centre at PlacedRow.NewScale, at the
        /// end of the row of run values already there, the row centred
        /// again (T-0757; author, 2026-12-13, I-0109). Not during a profile
        /// switch (those set the entries, not SetShows).
        private void PlaceNewRunValue(int lineIndex)
        {
            if (lineIndex < 0 || lineIndex >= HudLines.All.Length || !PlacedRow.IsRunValue(HudLines.All[lineIndex])) return;
            if (IsFree(lineIndex) || IsDocked(lineIndex)) return;
            // The run timer has its own place: the splits panel, or popped out under it.
            if (HudLines.All[lineIndex].ConfigKey == "ShowRunTimer") return;
            if (_settings == null) return;
            _settings.Scale();
            UiScale ui = _settings.Ui;
            if (!ui.HasReference) return;
            // A value of the row as drawn: heading, number, card padding
            // (DrawWidget's sizes at NewScale).
            float valueSize = ValueBase * PlacedRow.NewScale;
            float itemW = LeastWidth(PlacedRow.NewScale);
            float itemH = Mathf.Max(9f, Mathf.Round(valueSize * PlacedRow.HeadRatio)) + 4f + valueSize + 7f + CardPad * 2f - 2f;
            float rowY = PlacedRow.RowY(ui.VH, itemH);
            float rowRef = Mathf.Round(ui.ToRefY(rowY));
            List<HudWidgetLayout> row = new List<HudWidgetLayout>();
            for (int i = 0; i < _layout.Widgets.Count; i++)
            {
                HudWidgetLayout w = _layout.Widgets[i];
                int line = HudLines.IndexOfKey(w.Key);
                if (w.Free && line >= 0 && line != lineIndex && PlacedRow.IsRunValue(HudLines.All[line]) && Mathf.Abs(w.Y - rowRef) < 1f) row.Add(w);
            }
            row.Sort(delegate (HudWidgetLayout a, HudWidgetLayout b) { return a.X.CompareTo(b.X); });
            HudWidgetLayout added = _layout.Detach(HudLines.All[lineIndex].ConfigKey, 0f, rowRef);
            added.Scale = PlacedRow.NewScale;
            row.Add(added);
            float[] xs = PlacedRow.Lefts(row.Count, ui.VW, itemW, PlacedRow.Gap);
            for (int k = 0; k < row.Count; k++)
            {
                row[k].X = Mathf.Round(ui.ToRefX(xs[k], itemW));
                row[k].Y = rowRef;
            }
            Rebuild();
            Save();
            if (_log != null) _log.LogInfo("HUD widget '" + HudLines.All[lineIndex].Name + "' placed on its own at bottom centre (" + Mathf.RoundToInt(added.X) + ", " + Mathf.RoundToInt(added.Y) + "), " + row.Count + " in the row.");
        }

        /// A value's width before it is measured (DrawWidget): its narrowest, which most have.
        private static float LeastWidth(float scale) { return Mathf.Round(ValueBase * scale * PlacedRow.MinWidthRatio) + CardPad * 2f; }

        /// The value becomes a row of the splits panel (T-0338).
        public void Dock(int lineIndex)
        {
            if (lineIndex < 0 || lineIndex >= HudLines.All.Length || HudLines.All[lineIndex].ConfigKey == null) return;
            if (!_layout.Dock(HudLines.All[lineIndex].ConfigKey)) return;
            Rebuild();
            Save();
            if (_log != null) _log.LogInfo("HUD widget '" + HudLines.All[lineIndex].Name + "' docked in the splits panel.");
        }

        public void Attach(int lineIndex)
        {
            if (lineIndex < 0 || lineIndex >= HudLines.All.Length) return;
            if (_layout.Attach(HudLines.All[lineIndex].ConfigKey))
            {
                Rebuild();
                Save();
                if (_log != null) _log.LogInfo("HUD widget '" + HudLines.All[lineIndex].Name + "' put back in the column.");
            }
        }

        public void SetTrend(int lineIndex, bool on)
        {
            if (lineIndex < 0 || lineIndex >= HudLines.All.Length || !HudLines.All[lineIndex].Trend) return;
            if (!_layout.SetTrend(HudLines.All[lineIndex].ConfigKey, on)) return;
            Rebuild();
            Save();
            if (_log != null) _log.LogInfo("HUD widget '" + HudLines.All[lineIndex].Name + "' trend colour " + (on ? "on" : "off") + ".");
        }

        private HudWidgetLayout WidgetOf(int lineIndex)
        {
            return lineIndex < 0 ? null : _layout.Find(HudLines.All[lineIndex].ConfigKey);
        }

        // --- styles, by scale quarter ------------------------------------------------------

        private sealed class ScaleStyles
        {
            public GUIStyle Label, Value, Head;
            public float ValueScale, ValueSize, HeadScale, HeadSize;
        }

        private readonly Dictionary<int, ScaleStyles> _styles = new Dictionary<int, ScaleStyles>();

        private ScaleStyles StylesFor(float scale)
        {
            int key = Mathf.RoundToInt(HudLayout.ClampScale(scale) * 4f);
            ScaleStyles s;
            if (_styles.TryGetValue(key, out s)) return s;
            float sc = key / 4f;
            s = new ScaleStyles();
            s.Label = UiKit.Style(GUI.skin.label);
            s.Label.fontSize = Mathf.RoundToInt(LabelBase);
            s.Label.normal.textColor = UiKit.DimColour;
            s.Label.padding = new RectOffset(0, 0, 0, 0);
            s.Label.wordWrap = false;
            s.Value = UiKit.Style(GUI.skin.label);
            s.ValueSize = Mathf.Max(9f, ValueBase * sc);
            int render = ValueRenderFor(s.ValueSize);
            s.ValueScale = s.ValueSize / render;
            Font own = ValueFont();
            if (own != null) s.Value.font = own;
            s.Value.fontSize = render;
            s.Value.fontStyle = FontStyle.Bold;
            s.Value.normal.textColor = UiKit.TextColour;
            s.Value.padding = new RectOffset(0, 0, 0, 0);
            s.Value.wordWrap = false;
            s.Value.alignment = TextAnchor.UpperCenter;
            // The heading (T-0757, mock T-0712-hud PLACED VALUES): small and
            // dim over the number, in the values' own font at one of its
            // three render sizes (never a new size in the UI's shared texture).
            s.Head = UiKit.Style(s.Value);
            if (own != null) s.Head.font = own;
            s.Head.normal.textColor = UiKit.SoftColour;   // lighter than Dim: the mock's #cfcfcf (forest-ux I-0154)
            s.HeadSize = Mathf.Max(9f, Mathf.Round(s.ValueSize * PlacedRow.HeadRatio));
            s.Head.fontSize = ValueRenderFor(s.HeadSize);
            s.HeadScale = s.HeadSize / s.Head.fontSize;
            _styles[key] = s;
            return s;
        }

        private static readonly GUIContent NotShowing = new GUIContent("not showing now");

        // --- drawing the widgets ---------------------------------------------------------------

        private int _dragWidget = -1;      // index into the layout's widgets
        private Vector2 _dragOffset;
        private int _resizeWidget = -1;
        private float _resizeStartScale, _resizeStartW, _resizeAspect;
        private Vector2 _resizeStartMouse;
        private Rect _resizeStartRect;
        private int _resizeEdges;
        private int _pullLine = -1;        // a column value pressed, not yet dragged out
        private Vector2 _pullStart, _pullOffset;
        private Rect[] _rects = new Rect[0];   // each placed value's rect as last drawn

        /// The column as drawn this pass (the plugin sets it): a placed value
        /// dropped on it goes back in (author, 2026-10-10: sliding it back in
        /// is what a runner tries first).
        public Rect ColumnRect;
        /// The frame the column was last drawn in (ColumnRect stays as it was when it is not: a mode, a hidden HUD).
        public int ColumnDrawnFrame = -10;

        /// A placed value is being dragged over the column (the plugin lights it up).
        public bool DropOnColumn { get; private set; }

        private bool OverColumn(Vector2 mouse)
        {
            Rect c = ColumnRect;
            return c.width > 0f && new Rect(c.x - 4f, c.y - 2f, c.width + 8f, c.height + 4f).Contains(mouse);
        }

        /// From the column's draw, in edit mode, for each value it shows: a
        /// press on it and a drag of a few pixels places it on its own
        /// (author, 2026-10-10: "drag a value out to place it anywhere").
        /// The column itself moves by its grip only, so moving it never
        /// pulls values out (the first try's fault, 2026-10-05).
        public void ColumnLineEvent(Rect lineRect, int lineIndex, Rect blocked)
        {
            Event e = Event.current;
            if (!Editing || e == null || e.type != EventType.MouseDown || e.button != 0) return;
            if (_dragWidget >= 0 || _resizeWidget >= 0 || _pullLine >= 0) return;
            if (lineIndex < 0 || HudLines.All[lineIndex].ConfigKey == null) return;
            if (!lineRect.Contains(e.mousePosition) || blocked.Contains(e.mousePosition)) return;
            // A placed value lying over the column takes the press (author,
            // 2026-10-10: the value under it popped out instead).
            for (int i = 0; i < _rects.Length; i++)
                if (_layout.Widgets[i].Free && _rects[i].Contains(e.mousePosition)) return;
            _pullLine = lineIndex;
            _pullStart = e.mousePosition;
            _pullOffset = e.mousePosition - new Vector2(lineRect.x, lineRect.y);
            e.Use();
        }

        /// Draws every placed value; in edit mode also its frame while picked,
        /// and takes the mouse. `blocked`: where the F2 window is (clicks there are its).
        public void Draw(HudBuilder hud, Rect blocked)
        {
            Event e = Event.current;

            // A pressed column value is placed on its own once the mouse has moved.
            if (_pullLine >= 0 && e != null)
            {
                if (!Editing || e.type == EventType.MouseUp) _pullLine = -1;
                else if (e.type == EventType.MouseDrag && (e.mousePosition - _pullStart).sqrMagnitude > 36f)
                {
                    int line = _pullLine;
                    _pullLine = -1;
                    Vector2 at = e.mousePosition - _pullOffset;
                    Detach(line, _settings.Ui.ToRefX(Mathf.Max(0f, at.x - CardPad), LeastWidth(1f)), _settings.Ui.ToRefY(Mathf.Max(0f, at.y - CardPad)));   // saved in reference pixels (T-0318)
                    for (int i = 0; i < _layout.Widgets.Count; i++)
                        if (_widgetLine[i] == line) _dragWidget = i;
                    _dragOffset = _pullOffset + new Vector2(CardPad, CardPad);
                    e.Use();
                }
            }

            // the game's own Options page is open (title or pause menu): a free widget would sit over its rows,
            // so they wait until it closes (T-0711; the docked HUD stays in its corner)
            if (!Editing && ForestOverlay.Game.OptionMenus.MenuOpen) { DrawGuides(e); return; }
            bool any = false;
            for (int i = 0; i < _layout.Widgets.Count; i++)
            {
                int line = _widgetLine[i];
                if (line < 0 || !_layout.Widgets[i].Free) continue;
                if (!any) { UiKit.Ensure(); any = true; }
                DrawWidget(i, line, hud, blocked, e);
            }
            DrawGuides(e);
        }

        private void DrawWidget(int i, int line, HudBuilder hud, Rect blocked, Event e)
        {
            HudWidgetLayout w = _layout.Widgets[i];
            ScaleStyles st = StylesFor(w.Scale);
            if (e != null && e.type == EventType.Repaint && _valueFont != null && st.Value.font == _valueFont)
            {
                _valueFont.RequestCharactersInTexture(KeptGlyphs, st.Value.fontSize, FontStyle.Bold);
                if (st.Head.fontSize != st.Value.fontSize) _valueFont.RequestCharactersInTexture(KeptGlyphs, st.Head.fontSize, FontStyle.Bold);
            }

            // The slots this widget shows (a pinned-items widget has several).
            int slots = 0;
            for (int j = 0; j < hud.Count; j++) if (hud.LineIndex(j) == line) slots++;
            if (slots == 0 && !Editing) return;

            _rects[i] = new Rect();
            float valueH = st.ValueSize + 7f;
            // A small heading over the number, both centred (T-0757, mock
            // T-0712-hud PLACED VALUES); no text before it: the number alone.
            GUIContent head = slots > 0 && line < _heads.Length && _heads[line].text.Length > 0 ? _heads[line] : null;
            float headH = head != null ? st.HeadSize + 4f : 0f;
            float width = 0f, height = headH;
            if (slots == 0)
            {
                width = st.Label.CalcSize(NotShowing).x;
                height = valueH;
            }
            else
            {
                if (head != null) width = st.Head.CalcSize(head).x * st.HeadScale;
                for (int j = 0; j < hud.Count; j++)
                {
                    if (hud.LineIndex(j) != line) continue;
                    width = Mathf.Max(width, st.Value.CalcSize(hud.BareAt(j)).x * st.ValueScale);
                    height += valueH;
                }
                width = Mathf.Max(width, Mathf.Round(st.ValueSize * PlacedRow.MinWidthRatio));
            }
            width += CardPad * 2f;
            height += CardPad * 2f - 2f;

            UiScale ui = _settings.Ui;
            float x = Mathf.Clamp(ui.PosX(w.X, width), 0f, Mathf.Max(0f, ui.VW - width));
            float y = Mathf.Clamp(ui.PosY(w.Y), 0f, Mathf.Max(0f, ui.VH - height));
            Rect rect = new Rect(x, y, width, height);

            if (Editing && e != null)
            {
                HandleEditEvents(i, line, rect, width, blocked, e);
                // Put back in the column by the handler: gone from the list.
                if (i >= _layout.Widgets.Count || _layout.Widgets[i] != w) return;
            }
            // A drag moved it during the handler: draw where it is now.
            if (_dragWidget == i || _resizeWidget == i)
            {
                x = Mathf.Clamp(ui.PosX(w.X, width), 0f, Mathf.Max(0f, ui.VW - width));
                y = Mathf.Clamp(ui.PosY(w.Y), 0f, Mathf.Max(0f, ui.VH - height));
                rect = new Rect(x, y, width, height);
            }
            _rects[i] = rect;

            // No card (author, 2026-10-05: transparent, like Momentum Mod) and no
            // text shadow (author, 2026-10-11, T-0022); the text gets the game's own
            // dark outline instead (T-0335, CrispText.LabelOutlined).
            float cy = rect.y + CardPad - 1f;
            float cx = rect.x + CardPad;
            if (slots == 0)
            {
                CrispText.LabelOutlined(new Rect(cx, cy, width, valueH), NotShowing, st.Label);
            }
            else
            {
                float inner = width - CardPad * 2f;
                if (head != null)
                {
                    Matrix4x4 hm = GUI.matrix;
                    GUIUtility.ScaleAroundPivot(new Vector2(st.HeadScale, st.HeadScale), new Vector2(cx, cy));
                    CrispText.LabelOutlined(new Rect(cx, cy, inner / st.HeadScale, headH / st.HeadScale), head, st.Head);
                    GUI.matrix = hm;
                    cy += headH;
                }
                for (int j = 0; j < hud.Count; j++)
                {
                    if (hud.LineIndex(j) != line) continue;
                    Matrix4x4 m = GUI.matrix;
                    GUIUtility.ScaleAroundPivot(new Vector2(st.ValueScale, st.ValueScale), new Vector2(cx, cy));
                    Rect vr = new Rect(cx, cy, inner / st.ValueScale, valueH / st.ValueScale);
                    int trend = hud.TrendAt(j);
                    RollingNumber roll = hud.RollAt(j);
                    Color tint = hud.TintAt(j);
                    bool coloured = trend >= 0 && _settings != null;
                    if (roll != null) RollDraw.DrawLine(vr, hud.PrefixAt(j), roll, hud.SuffixAt(j), st.Value, Time.unscaledTime, true);
                    else if (coloured || tint.a > 0f)
                    {
                        // The colour only: the glyphs (and the font's texture) stay.
                        Color normal = st.Value.normal.textColor;
                        st.Value.normal.textColor = coloured ? _settings.TrendColour((TrendState)trend) : tint;
                        CrispText.LabelOutlined(vr, hud.BareAt(j), st.Value);
                        st.Value.normal.textColor = normal;
                    }
                    else CrispText.LabelOutlined(vr, hud.BareAt(j), st.Value);
                    GUI.matrix = m;
                    cy += valueH;
                }
            }

            // The values' page open: a dashed frame, sized from any edge or
            // corner; otherwise no frame (T-0743, mock rev 3b).
            if (Editing && (ValuesPicked || _dragWidget == i)) EditRows.DashedFrame(rect);
        }

        private void HandleEditEvents(int i, int line, Rect rect, float width, Rect blocked, Event e)
        {
            HudWidgetLayout w = _layout.Widgets[i];
            int edges = ValuesPicked ? EditRows.FrameEdges(rect, e.mousePosition, EdgeGrab) : 0;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (_dragWidget >= 0 || _resizeWidget >= 0 || blocked.Contains(e.mousePosition)) return;
                    if (!rect.Contains(e.mousePosition) && edges == 0) return;
                    if (e.button == 1)
                    {
                        Attach(line);
                        e.Use();
                        return;
                    }
                    if (e.button != 0) return;
                    if (edges != 0)
                    {
                        _resizeWidget = i;
                        _resizeEdges = edges;
                        _resizeStartScale = w.Scale;
                        _resizeStartW = width;
                        _resizeAspect = rect.height > 0f ? width / rect.height : 1f;
                        _resizeStartRect = rect;
                        _resizeStartMouse = e.mousePosition;
                    }
                    else
                    {
                        _dragWidget = i;
                        _dragOffset = e.mousePosition - new Vector2(rect.x, rect.y);
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (_dragWidget == i)
                    {
                        UiScale ui = _settings.Ui;
                        float dx = Mathf.Clamp(e.mousePosition.x - _dragOffset.x, 0f, Mathf.Max(0f, ui.VW - width));
                        float dy = Mathf.Clamp(e.mousePosition.y - _dragOffset.y, 0f, Mathf.Max(0f, ui.VH - rect.height));
                        Vector2 at = Snap(new Rect(dx, dy, width, rect.height), null, i);
                        w.X = ui.ToRefX(at.x, width);
                        w.Y = ui.ToRefY(at.y);
                        DropOnColumn = OverColumn(e.mousePosition);
                        e.Use();
                    }
                    else if (_resizeWidget == i)
                    {
                        // A side edge sizes by the width, the top or bottom by the height.
                        Vector2 d = e.mousePosition - _resizeStartMouse;
                        float grow = (_resizeEdges & 1) != 0 ? d.x : (_resizeEdges & 4) != 0 ? -d.x
                                   : ((_resizeEdges & 2) != 0 ? d.y : -d.y) * _resizeAspect;
                        w.Scale = HudLayout.ScaleFromDrag(_resizeStartScale, _resizeStartW, _resizeStartW + grow);
                        // The left or top edge follows the mouse: the opposite edge stays put.
                        if (_resizeStartScale > 0f)
                        {
                            UiScale ui = _settings.Ui;
                            float k = w.Scale / _resizeStartScale, now = _resizeStartRect.width * k;
                            // Saved again at every size: the place goes by the width too (UiScale.PosX).
                            w.X = ui.ToRefX((_resizeEdges & 4) != 0 ? Mathf.Max(0f, _resizeStartRect.xMax - now) : _resizeStartRect.x, now);
                            if ((_resizeEdges & 8) != 0) w.Y = ui.ToRefY(Mathf.Max(0f, _resizeStartRect.yMax - _resizeStartRect.height * k));
                        }
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (_dragWidget == i || _resizeWidget == i)
                    {
                        bool moved = _dragWidget == i;
                        _dragWidget = -1;
                        _resizeWidget = -1;
                        DropOnColumn = false;
                        EndSnap();
                        if (moved && OverColumn(e.mousePosition))
                        {
                            Attach(line);   // dropped on the column: back in it
                            e.Use();
                            break;
                        }
                        w.X = Mathf.Round(w.X);
                        w.Y = Mathf.Round(w.Y);
                        Save();   // once per gesture (a resize from the left or top moved it too)
                        if (_log != null)
                            _log.LogInfo("HUD widget '" + HudLines.All[line].Name + "' " + (moved ? "moved to (" + Mathf.RoundToInt(w.X) + ", " + Mathf.RoundToInt(w.Y) + ")" : "scaled to " + w.Scale.ToString("0.##")) + ".");
                        e.Use();
                    }
                    break;
            }
        }

        /// Ends any gesture in flight (the window closed mid-drag) and keeps
        /// a text being typed.
        public void StopEditing()
        {
            EndTyping();
            EditRows.CancelTyping();
            CloseText();
            Editing = false;
            _scannedForEdit = false;
            _renaming = false;
            _profileOpen = false;
            ResetPages();
            // Closed in the middle of a drag: the value stays where it is on screen, so that is saved, as a release does.
            int held = _dragWidget >= 0 ? _dragWidget : _resizeWidget;
            _dragWidget = -1;
            _resizeWidget = -1;
            _pullLine = -1;
            if (held >= 0 && held < _layout.Widgets.Count)
            {
                HudWidgetLayout w = _layout.Widgets[held];
                w.X = Mathf.Round(w.X);
                w.Y = Mathf.Round(w.Y);
                Save();
            }
            DropOnColumn = false;
            EndSnap();
        }

        // --- the text around a value --------------------------------------------------------

        private int _textLine = -1;          // the row whose text fields are open
        private string _beforeEdit = "", _afterEdit = "";
        private bool _textDirty;

        private void OpenText(int lineIndex)
        {
            CloseText();
            _textLine = lineIndex;
            _beforeEdit = _before[lineIndex];
            _afterEdit = _after[lineIndex];
        }

        /// Writes the file once for a whole edit (not per keystroke).
        private void CloseText()
        {
            int line = _textLine;
            _textLine = -1;
            if (!_textDirty || line < 0) return;
            _textDirty = false;
            Save();
            if (_log != null)
                _log.LogInfo("HUD widget '" + HudLines.All[line].Name + "' text: before \"" + _before[line] + "\", after \"" + _after[line] + "\".");
        }

        private void ApplyText()
        {
            if (_textLine < 0) return;
            if (!_layout.SetText(HudLines.All[_textLine].ConfigKey, _beforeEdit, _afterEdit)) return;
            Rebuild();
            _textDirty = true;
        }

        // --- the editor's words (the pages: HudWidgets.Pages) ---------------------------------

        private static readonly GUIContent ResetSureText = new GUIContent("SURE?");
        private static readonly GUIContent ResetTip = new GUIContent(
            "This profile back to the default HUD: the title line alone, the panels, Compact and Text size. " +
            "Click twice; there is no undo.");
    }
}
