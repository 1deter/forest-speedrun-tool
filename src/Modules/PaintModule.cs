using System;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Paint (T-0219; author, 2026-10-10): hold a key and paint where the
    // crosshair hits, like KSF paint - for lineups and routes while
    // practising. Hold another to erase near the crosshair, press a third
    // to undo the last stroke, CLEAR on Settings > PAINT (asks first).
    //
    // Practice mode (the practice file loaded) only, and never in run mode ("too much if it's
    // allowed in runs"); nothing while a window or a game menu has the
    // mouse. Paint belongs to the selected spot and is saved with it
    // (config/ForestOverlay/paint/<spot id>.txt, its own folder - the spot
    // files and their site sync never see it); with no spot selected it
    // lasts until the game closes.
    //
    // Writes no game state, so not practice-only: it is simply not there
    // outside practice mode.
    // ------------------------------------------------------------------
    public sealed class PaintModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        public override string Id { get { return "paint"; } }
        public override ForestOverlay.Data.Feature Feature { get { return ForestOverlay.Data.Feature.Paint; } }
        public override string DisplayName { get { return "Paint"; } }

        private const float Range = 300f;
        private const float EraseRadius = 0.3f;

        // The swatches (author: 8 presets). Drawn after the image effects,
        // so these are the colours seen.
        public static readonly Color32[] Palette = new Color32[]
        {
            new Color32(240, 60, 60, 235),    // red
            new Color32(255, 145, 30, 235),   // orange
            new Color32(255, 225, 40, 235),   // yellow
            new Color32(60, 220, 80, 235),    // green
            new Color32(50, 220, 240, 235),   // cyan
            new Color32(70, 120, 255, 235),   // blue
            new Color32(180, 90, 255, 235),   // purple
            new Color32(245, 245, 245, 235),  // white
        };

        private ConfigEntry<int> _colourCfg;
        private ConfigEntry<float> _sizeCfg;
        private HotkeyMap.Binding _paintKey, _eraseKey, _undoKey;

        private GameObject _host;
        private PaintDraw _draw;
        private string _folder;

        private readonly PaintSet _session = new PaintSet();
        private PaintSet _spotSet;
        private string _spotId;
        private string _spotName = "";
        private int _savedVersion;

        private bool _painting, _erasing;
        // The aiming cross (author, 2026-10-10: "a small crosshair ... while
        // the paint / eraser binds are held"); 0 none, 1 paint, 2 erase.
        private int _cross;
        private int _erased;
        private int _onSurface;            // this stroke's dots placed on the drawn surface (T-0296)
        private int _onCollider;           // ... of them on a mesh / terrain collider agreeing with it
        private string _probeSaid;         // the probe failure last logged
        private float _offNoticeAt = -100f;
        private bool _fullSaid;

        private PracticeModule _practice;
        private PracticeRunModule _runs;

        public PaintSet Current { get { return _spotSet ?? _session; } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _colourCfg = ctx.Config.Bind("Paint", "Colour", 0, "The paint colour: 0 red, 1 orange, 2 yellow, 3 green, 4 cyan, 5 blue, 6 purple, 7 white.");
            _sizeCfg = ctx.Config.Bind("Paint", "Size", 0.1f, "The paint's width in metres (0.02 - 0.5).");
            DeclareSettings(ctx.Settings);   // Settings > PAINT (T-0470, T-0955)
            _folder = Path.Combine(ctx.ConfigDirectory, "paint");

            _host = new GameObject("ForestOverlay_Paint");
            _host.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(_host);
            _draw = _host.AddComponent<PaintDraw>();
            _draw.Palette = Palette;
            _draw.Source = _session;
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            // Held keys: read in Tick, so their action does nothing.
            map.Add("paint.paint", KeyCode.Mouse3, "Paint (hold)", Nothing);
            map.Add("paint.erase", KeyCode.Mouse4, "Erase paint (hold)", Nothing);
            map.Add("paint.undo", KeyCode.X, "Undo the last paint stroke", UndoKey);
            map.ForLine("paint.undo", delegate { return Active ? null : NoticeRules.LoadGameFirst; }, Undo);   // no aiming needed
            for (int i = 0; i < map.Bindings.Count; i++)
            {
                HotkeyMap.Binding b = map.Bindings[i];
                if (b.Id == "paint.paint") _paintKey = b;
                else if (b.Id == "paint.erase") _eraseKey = b;
                else if (b.Id == "paint.undo") _undoKey = b;
            }
        }

        private static void Nothing() { }

        // --- state ------------------------------------------------------------

        /// Practice mode on, no run mode, in the world.
        private bool Active
        {
            get
            {
                if (_runs == null) _runs = Host.Find<PracticeRunModule>();
                if (_runs == null || !_runs.Enabled) return false;
                if (!Host.FeatureShown(ForestOverlay.Data.Feature.Paint)) return false;   // Overlay features (T-0786)
                if (Ctx.Run != null && Ctx.Run.Active) return false;
                return Ctx.Player.Found && !PlayerRef.AtTitleScreen;
            }
        }

        /// The mouse is the game's (no window, no game menu).
        private bool Aiming { get { return !Host.AnyPanelOpen() && !Cursor.visible; } }

        // A pair only with its held key (T-0777).
        private bool Held(HotkeyMap.Binding b)
        {
            return Host.Hotkeys.IsHeld(b);
        }

        private bool Pressed(HotkeyMap.Binding b)
        {
            return Host.Hotkeys.IsPressed(b);
        }

        private int Colour { get { return Mathf.Clamp(_colourCfg.Value, 0, Palette.Length - 1); } }
        private float Size { get { return PaintSet.ClampSize(_sizeCfg.Value); } }

        public override void Tick()
        {
            FollowSpot();

            bool active = Active;
            _draw.Visible = active;

            bool paintHeld = Held(_paintKey);
            bool eraseHeld = Held(_eraseKey);
            _cross = 0;

            if (!active || !Aiming)
            {
                if (_painting) EndPaint();
                if (_erasing) EndErase();
                // Pressed in the world with practice mode off: say why nothing happens.
                if (!active && Aiming && Ctx.Player.Found && !PlayerRef.AtTitleScreen && (Pressed(_paintKey) || Pressed(_eraseKey)))
                    SayOff();
                return;
            }

            _cross = paintHeld && !eraseHeld ? 1 : eraseHeld && !paintHeld ? 2 : 0;

            if (paintHeld && !eraseHeld) PaintFrame();
            else if (_painting) EndPaint();

            if (eraseHeld && !paintHeld) EraseFrame();
            else if (_erasing) EndErase();
        }

        private void SayOff()
        {
            // At most every 30 s: a side button is often push-to-talk.
            if (Ctx.Run != null && Ctx.Run.Active) return;
            if (Time.unscaledTime - _offNoticeAt < 30f) return;
            _offNoticeAt = Time.unscaledTime;
            Ctx.Notice.Show(NoticeKind.NotDone, "NO PAINT", "practice mode only");
        }

        private void PaintFrame()
        {
            if (!_painting) ReadAgain();
            PaintSet set = Current;
            if (!_painting)
            {
                _painting = true;
                _fullSaid = false;
                _onSurface = 0;
                _onCollider = 0;
                set.BeginStroke(Colour, Size);
            }
            if (set.Full)
            {
                if (!_fullSaid)
                {
                    _fullSaid = true;
                    // mock T-0712-modes.html pf: the key opens Settings on PAINT, MARKS' row lit (T-0784)
                    Ctx.Notice.ShowAt(NoticeKind.NotDone, "PAINT FULL", "clear some first", SettingsModule.TabId, "SETTINGS",
                                      SettingRows.PageOf(SettingRows.PaintMarks), SettingRows.PaintMarks);
                }
                return;
            }
            Vector3 p, n;
            if (PaintDraw.Aim(Ctx.Player.Transform, Range, out p, out n) && set.AddPoint(p, n) && PaintDraw.LastFrom != PaintDraw.AimSource.Collider)
            {
                _onSurface++;
                if (PaintDraw.LastFrom == PaintDraw.AimSource.SurfaceCollider) _onCollider++;
            }
        }

        private void EndPaint()
        {
            _painting = false;
            PaintSet set = Current;
            int dots = set.EndStroke();
            if (dots == 0) return;
            Ctx.Log.LogInfo("Paint: stroke of " + dots + " dot(s), colour " + Colour + ", size " + SizeText(Size) + ", " + _onSurface + " on the drawn surface (" + _onCollider + " on its collider) - " + WhereText() + " (" + set.Count + " in all)");
            string why = SurfaceProbe.Failure;
            if (why != null && why != _probeSaid)
                Ctx.Log.LogWarning("Paint: could not read the drawn surface (" + why + "), aiming at colliders");
            _probeSaid = why;
            Save();
        }

        private void EraseFrame()
        {
            if (!_erasing) ReadAgain();
            _erasing = true;
            Vector3 p, n;
            if (PaintDraw.Aim(Ctx.Player.Transform, Range, out p, out n))
                _erased += Current.EraseNear(p, Mathf.Max(EraseRadius, Size));
        }

        private void EndErase()
        {
            _erasing = false;
            if (_erased == 0) return;
            Ctx.Log.LogInfo("Paint: erased " + _erased + " dot(s) - " + WhereText() + " (" + Current.Count + " left)");
            _erased = 0;
            Save();
        }

        private void UndoKey()
        {
            if (!Active || !Aiming) return;
            Undo();
        }

        private void Undo()
        {
            if (_painting) EndPaint();
            int n = Current.Undo();
            if (n == 0) { Ctx.Notice.Show(NoticeKind.NotDone, "NOTHING TO UNDO", ""); return; }
            Ctx.Log.LogInfo("Paint: undid a stroke of " + n + " dot(s) - " + WhereText() + " (" + Current.Count + " left)");
            Save();
        }

        private void Clear()
        {
            if (_painting) EndPaint();
            int n = Current.Clear();
            if (n == 0) return;
            Ctx.Log.LogInfo("Paint: cleared " + n + " dot(s) - " + WhereText());
            Save();
        }

        private string WhereText()
        {
            return _spotId != null ? "spot '" + _spotId + "'" : "no spot (this session)";
        }

        // --- the selected spot's paint ------------------------------------------

        private void FollowSpot()
        {
            if (_practice == null) _practice = Host.Find<PracticeModule>();
            Segment s = _practice != null ? _practice.SelectedSegment : null;
            string id = s != null && s.Id.Length > 0 ? s.Id : null;
            if (id == _spotId)
            {
                if (s != null) _spotName = s.Name;
                return;
            }

            if (_painting) EndPaint();
            if (_erasing) EndErase();

            _spotId = id;
            _spotName = s != null ? s.Name : "";
            _spotSet = id != null ? Load(id) : null;
            _savedVersion = _spotSet != null ? _spotSet.Version : 0;
            _draw.Source = Current;
        }

        /// The spot's paint could not be read when it was picked: tried again as a stroke begins.
        private void ReadAgain()
        {
            if (!_unread || _spotId == null) return;
            PaintSet read = Load(_spotId);
            if (_unread) return;
            _spotSet = read;
            _savedVersion = read.Version;
            _draw.Source = Current;
        }

        private string PathFor(string id)
        {
            return Path.Combine(_folder, PaintSet.FileNameFor(id));
        }

        private bool _unread;   // the spot's file stands but could not be read: never written over

        private PaintSet Load(string id)
        {
            string path = PathFor(id);
            _unread = false;
            try
            {
                string recovered = SafeFile.RecoverToRead(path);
                if (recovered.Length > 0) Ctx.Log.LogInfo("Paint: " + recovered + " (" + path + ")");
                if (!File.Exists(path)) return new PaintSet();
                int bad;
                PaintSet set = PaintSet.Parse(File.ReadAllText(path, Encoding.UTF8), out bad);
                Ctx.Log.LogInfo("Paint: loaded " + set.Count + " dot(s) for spot '" + id + "'" + (bad > 0 ? ", " + bad + " line(s) unreadable" : ""));
                return set;
            }
            catch (Exception ex)
            {
                _unread = true;
                Ctx.Log.LogWarning("Paint: could not read " + path + ": " + ex.Message);
                return new PaintSet();
            }
        }

        private void Save()
        {
            if (_spotSet == null || _spotId == null) return;   // session paint: never written
            if (_spotSet.Version == _savedVersion) return;
            string path = PathFor(_spotId);
            try
            {
                if (_unread) throw new IOException("this spot's paint file could not be read");
                if (_spotSet.Count == 0)
                {
                    SafeFile.Delete(path);
                }
                else
                {
                    if (!Directory.Exists(_folder)) Directory.CreateDirectory(_folder);
                    SafeFile.WriteAllText(path, _spotSet.ToText(), new UTF8Encoding(false));
                }
                _savedVersion = _spotSet.Version;
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Paint: could not save " + path + ": " + ex.Message);
                Ctx.Notice.Show(NoticeKind.NotDone, "PAINT NOT SAVED", NoticeRules.Grey(ex.Message));
            }
        }

        /// While a paint key is held the crosshair is a dot in the paint colour (white for
        /// erase) with a 1 px black ring (T-0783, mock T-0712-modes.html pt: paint is a held
        /// key in play, not a mode - no title, no key row).
        public override void DrawScreen()
        {
            if (_cross == 0 || Event.current.type != EventType.Repaint) return;
            Matrix4x4 m = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            try
            {
                ModeHud.Sync();
                ModeHud.Dot(_cross == 1 ? (Color)Palette[Colour] : Color.white, 14f);
            }
            finally { GUI.matrix = m; }
        }

        public override void Shutdown()
        {
            if (_painting) EndPaint();
            if (_erasing) EndErase();
            if (_host != null) UnityEngine.Object.Destroy(_host);
        }

        // --- Settings > PAINT (T-0781; the accepted mock docs/mocks/T-0712-practice-settings.html,
        // frames PAINT / clear / nospot): IN THE WORLD - the three keys as caps that open KEYS
        // (T-0776); BRUSH - the eight colours (the picked one framed) and the size (a slider and
        // its typed number); MARKS - the picked spot's paint, its dots counted, CLEAR asking in
        // Settings' removal box (author 2026-12-16: under its own MARKS heading, not BRUSH); a
        // PREVIEW that follows the colour and the size, a column at the right when it fits.

        private static readonly GUIContent PreviewHead = new GUIContent("PREVIEW");
        private static readonly GUIContent[] KeyRowLabels = { new GUIContent("Paint"), new GUIContent("Erase"), new GUIContent("Undo") };
        private static readonly string[] KeyRowIds = { "paint.paint", "paint.erase", "paint.undo" };
        private static readonly bool[] KeyRowHeld = { true, true, false };
        private static readonly GUIContent HoldTag = new GUIContent("HOLD");
        private static readonly GUIContent ColourLabel = new GUIContent("Colour");
        private static readonly GUIContent NoSpotText = new GUIContent("No spot picked");
        private static readonly GUIContent NoDotsText = new GUIContent("No dots");
        private static readonly GUIContent ClearText = new GUIContent("CLEAR");
        private readonly GUIContent _spotShown = new GUIContent("");
        private readonly GUIContent _dotsTag = new GUIContent("");
        // The spot's name cut to its room with "..." (I-0204), so it never runs over its dots tag.
        private readonly GUIContent _spotCutShown = new GUIContent("");
        private readonly CutMemo _spotCut = new CutMemo(), _noDotsCut = new CutMemo();
        private readonly GUIContent _noDotsShown = new GUIContent("");
        private string _noDotsFull = "";
        private readonly GUIContent _spotMeasureC = new GUIContent("");
        private Func<string, float> _spotMeasure;
        private int _spotMeasureSize;

        private float SpotWidth(string s)
        {
            _spotMeasureC.text = s;
            return MenuRows.Width(_spotMeasureC, _spotMeasureSize, false);
        }
        private string _marksFor = "\u0001";
        private int _marksCount = -1;
        private SettingsModule _settings;

        // The preview's width at 1080 (472 px) in the menu's units, and its box's height (300 px).
        private const float PreviewW = ViewsLayout.PreviewW, PreviewBandW = ViewsLayout.PreviewBandW, PreviewH = 222f;
        // The mock's stroke (a cubic from (150,250) through (200,200), (260,230) to (300,170) in a
        // 472 x 300 box), as fractions of the box: worked out once.
        private static readonly Vector2[] Stroke = StrokePoints(28);

        private static Vector2[] StrokePoints(int n)
        {
            Vector2 p0 = new Vector2(150f, 250f), p1 = new Vector2(200f, 200f), p2 = new Vector2(260f, 230f), p3 = new Vector2(300f, 170f);
            Vector2[] pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1), u = 1f - t;
                Vector2 p = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
                pts[i] = new Vector2(p.x / 472f, p.y / 300f);
            }
            return pts;
        }

        // The MARKS row's words: built when the spot or its count changes, not per draw.
        private void RefreshMarks()
        {
            PaintSet set = Current;
            string id = _spotId ?? "";
            if (id == _marksFor && set.Count == _marksCount && (_spotId == null || _spotShown.text == _spotName)) return;
            _marksFor = id;
            _marksCount = set.Count;
            _spotShown.text = _spotId != null ? _spotName : NoSpotText.text;
            _noDotsFull = NoDotsText.text + " on " + _spotName;
            _dotsTag.text = set.Count + (set.Count == 1 ? " DOT" : " DOTS") + (_spotId != null ? "" : ", UNTIL THE GAME CLOSES");
        }

        private static string SizeText(float metres)
        {
            return Mathf.RoundToInt(metres * 100f) + " cm";
        }

        // Settings > PAINT, declared (T-0955): each group's rows at their place; the PREVIEW is
        // the page's aside, beside the rows when it fits, under them otherwise.
        private void DeclareSettings(SettingsRegistry settings)
        {
            settings.Part(this, SettingGroups.PaintKeys, 10, "paint.keys", DrawKeyRows).Shown(HasSettings);
            settings.Part(this, SettingGroups.Brush, 10, "paint.colour", DrawColourRow);
            settings.Claim("paint.size", _sizeCfg);   // its search row (T-0958)
            settings.Slider(this, SettingGroups.Brush, 20, "paint.size", "Size, cm", SizeCm, SetSizeCm,
                            PaintSet.MinSize * 100f, 50f, PaintSet.MaxSize * 100f, 1f, 0, null)
                    .Rows(MenuRows.PageRow.WithSlider(MenuRows.SliderMockW));
            settings.Part(this, SettingGroups.Marks, 10, SettingRows.PaintMarks, DrawMarksRow);
            settings.Aside(this, SettingsPages.Paint, "paint.preview", DrawPreviewAside);
        }

        private RowLook PageLook { get { return MenuRows.PageRow.WithSlider(MenuRows.SliderMockW); } }

        private bool HasSettings()
        {
            if (_settings == null) _settings = Host.Find<SettingsModule>();
            return _settings != null;
        }

        // IN THE WORLD: the three keys as caps that open KEYS (T-0776)
        private float DrawKeyRows(float x, float y, float w)
        {
            RowLook k = PageLook;
            float rx = x + MenuRows.BandPad, rw = w - 2f * MenuRows.BandPad;
            for (int i = 0; i < KeyRowIds.Length; i++)
            {
                MenuRows.RowLine(rx, y, rw);
                MenuRows.Text(new Rect(rx, y, rw - 160f, k.H), KeyRowLabels[i], k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
                if (KeyRowHeld[i])
                {
                    float lw = MenuRows.Width(KeyRowLabels[i], k.Label, false);
                    MenuRows.Text(new Rect(rx + lw + 10f, y + 1f, 60f, k.H), HoldTag, MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
                }
                _settings.DrawKeyCap(rx + rw, y + k.H * 0.5f, KeyRowIds[i]);
                y += k.H;
            }
            return y;
        }

        // Colour: the eight swatches at the right, the picked one framed (no button boxes)
        private float DrawColourRow(float x, float y, float w)
        {
            RowLook k = PageLook;
            float rx = x + MenuRows.BandPad, rw = w - 2f * MenuRows.BandPad;
            MenuRows.RowLine(rx, y, rw);
            MenuRows.Text(new Rect(rx, y, 120f, k.H), ColourLabel, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
            int chosen = Colour;
            const float sw = 19f, sgap = 7.5f;
            float sx = rx + rw - Palette.Length * (sw + sgap) + sgap;
            for (int i = 0; i < Palette.Length; i++)
            {
                Rect r = new Rect(sx, y + (k.H - sw) * 0.5f, sw, sw);
                MenuRows.Fill(r, Palette[i]);
                bool hot = i != chosen && MenuRows.Hot(r);
                if (i == chosen) { Rect f = new Rect(r.x - 3.5f, r.y - 3.5f, sw + 7f, sw + 7f); MenuRows.Frame(f, MenuRows.White); MenuRows.Frame(new Rect(f.x + MenuRows.Px, f.y + MenuRows.Px, f.width - 2f * MenuRows.Px, f.height - 2f * MenuRows.Px), MenuRows.White); }
                else if (hot) MenuRows.Frame(new Rect(r.x - 3.5f, r.y - 3.5f, sw + 7f, sw + 7f), MenuRows.Hover);
                if (MenuRows.Click(r) && i != chosen)
                {
                    _colourCfg.Value = i;
                    chosen = i;
                    Ctx.Log.LogInfo("Paint: colour " + i + " picked (Settings).");
                }
                sx += sw + sgap;
            }
            return y + k.H;
        }

        // Size: a slider and its typed number in cm, as the runner knew it (I-0205; stored in
        // metres as before); a number out of range types red; one write when let go
        private float SizeCm() { return Size * 100f; }
        private void SetSizeCm(float cm)
        {
            _sizeCfg.Value = PaintSet.ClampSize(cm / 100f);
            Ctx.Log.LogInfo("Paint: size " + SizeText(Size) + " (Settings).");
        }

        // MARKS: the picked spot's paint (or this session's, with no spot), its dots, CLEAR
        private float DrawMarksRow(float x, float y, float w)
        {
            RefreshMarks();
            RowLook k = PageLook;
            float rx = x + MenuRows.BandPad, rw = w - 2f * MenuRows.BandPad;
            if (_settings == null) _settings = Host.Find<SettingsModule>();
            LitRow.Mark(Ctx.Lit, SettingRows.PaintMarks, new Rect(x, y, w, k.H));   // the band extent, as every row light; PAINT FULL's row (T-0784)
            MenuRows.RowLine(rx, y, rw);
            if (Current.Count == 0)
            {
                // nothing painted: no spot row with 0 DOTS and a CLEAR that does nothing (T-1009, author QA 2026-12-19 #34)
                // with a spot picked, which one (T-1052), cut to the row
                GUIContent none = NoDotsText;
                if (_spotId != null)
                {
                    _spotMeasureSize = k.Label;
                    if (_spotMeasure == null) _spotMeasure = SpotWidth;
                    if (_noDotsCut.Update(_noDotsFull, rw, k.Label * 1000 + Mathf.RoundToInt(WinPx.K * 100f), _spotMeasure) || _noDotsShown.text != _noDotsCut.Text)
                        _noDotsShown.text = _noDotsCut.Text;
                    none = _noDotsShown;
                }
                MenuRows.Text(new Rect(rx, y, rw, k.H), none, k.Label, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                y += k.H;
            }
            else
            {
                float aw = MenuRows.ActionWidth(ClearText, k.Value);
                float room = rw - aw - 24f;
                if (_spotMeasure == null) _spotMeasure = SpotWidth;
                _spotMeasureSize = k.Label;
                if (_spotCut.Update(_spotShown.text, room * 0.6f, k.Label * 1000 + Mathf.RoundToInt(WinPx.K * 100f), _spotMeasure) || _spotCutShown.text != _spotCut.Text)
                    _spotCutShown.text = _spotCut.Text;
                float nw = Mathf.Min(MenuRows.Width(_spotCutShown, k.Label, false), room * 0.6f);
                MenuRows.Text(new Rect(rx, y, nw + 2f, k.H), _spotCutShown, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
                MenuRows.Text(new Rect(rx + nw + 12f, y + 1f, Mathf.Max(0f, room - nw - 12f), k.H), _dotsTag, MenuRows.BandSize, TextAnchor.MiddleLeft, MenuRows.Grey, true);
                bool can = Current.Count > 0 && _settings != null;
                if (MenuRows.Action(new Rect(rx + rw - aw, y, aw, k.H), ClearText, k.Value, can, TextAnchor.MiddleRight))
                {
                    int n = Current.Count;
                    string what = n + (n == 1 ? " dot" : " dots") + (_spotId != null ? " of " + _spotName : "") + ".";
                    _settings.Ask("Clear the paint?", what, "CLEAR", Clear);
                }
                y += k.H;
            }
            return y;
        }

        // PREVIEW: at the right of the rows when it fits, under them otherwise
        private float DrawPreviewAside(float top, float y, float cw, float wide)
        {
            bool beside = wide >= cw + MenuRows.ColGap + PreviewBandW * 0.75f;
            float px = beside ? cw + MenuRows.ColGap : 0f;
            float pw = beside ? Mathf.Min(PreviewBandW, wide - cw - MenuRows.ColGap) : cw;
            float py = beside ? top : y;
            py = MenuRows.Band(px, py, pw, PreviewHead, beside ? 0f : MenuRows.BandGap);
            DrawPreview(new Rect(px, py, ViewsLayout.FrameWidth(pw), PreviewH));   // as wide as its band (mock .pvb margin 0 -10px)
            return Mathf.Max(y, py + PreviewH);
        }

        private static readonly Color PreviewBg = new Color(0.051f, 0.059f, 0.051f, 1f);
        private static readonly Color PreviewGround = new Color(0.078f, 0.094f, 0.078f, 1f);

        // The preview: a dark box, the mock's ground, a stroke in the picked colour at the
        // picked width (the mock's 9 px at 0.10 m). Fills only: nothing allocates.
        private void DrawPreview(Rect r)
        {
            if (!MenuRows.Repaint) { BlockFrame.Note(r); return; }
            MenuRows.Fill(r, PreviewBg);
            MenuRows.Frame(r, MenuRows.Line);
            // the ground: a trapezoid from the box's bottom edge to 30 % down, in strips
            const int strips = 24;
            float gTop = r.y + r.height * 0.3f, gH = r.yMax - gTop;
            for (int i = 0; i < strips; i++)
            {
                float f0 = i / (float)strips, sy = gTop + gH * f0;
                float half = Mathf.Lerp(105f / 472f, 0.5f, f0 + 0.5f / strips) * r.width;
                float cx = r.x + r.width * (235f / 472f);
                MenuRows.Fill(new Rect(cx - half, sy, half * 2f, gH / strips + 0.5f), PreviewGround);
            }
            float d = Mathf.Clamp(Size * 90f * (r.width / 472f), 1.5f, r.height * 0.3f);
            Color c = Palette[Colour];
            c.a = 1f;
            Vector2 last = Vector2.zero;
            for (int i = 0; i < Stroke.Length; i++)
            {
                Vector2 p = new Vector2(r.x + Stroke[i].x * r.width, r.y + Stroke[i].y * r.height);
                // between the points too, so a thin stroke stays a line
                if (i > 0)
                {
                    int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(last, p) / Mathf.Max(1f, d * 0.4f)), 1, 12);
                    for (int s = 1; s <= steps; s++)
                    {
                        Vector2 q = Vector2.Lerp(last, p, s / (float)steps);
                        MenuRows.Fill(new Rect(q.x - d * 0.5f, q.y - d * 0.5f, d, d), c);
                    }
                }
                else MenuRows.Fill(new Rect(p.x - d * 0.5f, p.y - d * 0.5f, d, d), c);
                last = p;
            }
        }
    }
}
