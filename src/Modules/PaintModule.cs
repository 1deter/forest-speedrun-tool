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
    // to undo the last stroke, Clear all in Settings -> Paint.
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

        /// The size steps, in metres (the - / + buttons).
        private static readonly float[] Sizes = { 0.02f, 0.04f, 0.06f, 0.08f, 0.1f, 0.15f, 0.2f, 0.3f, 0.5f };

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
            ctx.SettingsParts.Register("settings.paint", SettingsFold);   // T-0470
            _colourCfg = ctx.Config.Bind("Paint", "Colour", 0, "The paint colour: 0 red, 1 orange, 2 yellow, 3 green, 4 cyan, 5 blue, 6 purple, 7 white.");
            _sizeCfg = ctx.Config.Bind("Paint", "Size", 0.1f, "The paint's width in metres (0.02 - 0.5).");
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
            Ctx.Notice.Show("Paint works in practice mode.", 4f);
        }

        private void PaintFrame()
        {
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
                    Ctx.Notice.Show("Paint is full (" + PaintSet.MaxDots + " dots). Erase or clear some first.", 5f);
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
            Undo(false);
        }

        /// Returns what happened, for the Settings button's message.
        private string Undo(bool fromButton)
        {
            if (_painting) EndPaint();
            int n = Current.Undo();
            if (n == 0)
            {
                if (!fromButton) Ctx.Notice.Show("Nothing to undo.", 3f);
                return "Nothing to undo.";
            }
            Ctx.Log.LogInfo("Paint: undid a stroke of " + n + " dot(s) - " + WhereText() + " (" + Current.Count + " left)");
            Save();
            return "Took back a stroke of " + n + " dot(s).";
        }

        private string Clear()
        {
            if (_painting) EndPaint();
            int n = Current.Clear();
            if (n == 0) return "No paint to clear.";
            Ctx.Log.LogInfo("Paint: cleared " + n + " dot(s) - " + WhereText());
            Save();
            return "Cleared " + n + " dot(s).";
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

        private string PathFor(string id)
        {
            return Path.Combine(_folder, PaintSet.FileNameFor(id));
        }

        private PaintSet Load(string id)
        {
            string path = PathFor(id);
            try
            {
                string recovered = SafeFile.Recover(path);
                if (recovered.Length > 0) Ctx.Log.LogInfo("Paint: " + recovered + " (" + path + ")");
                if (!File.Exists(path)) return new PaintSet();
                int bad;
                PaintSet set = PaintSet.Parse(File.ReadAllText(path, Encoding.UTF8), out bad);
                Ctx.Log.LogInfo("Paint: loaded " + set.Count + " dot(s) for spot '" + id + "'" + (bad > 0 ? ", " + bad + " line(s) unreadable" : ""));
                return set;
            }
            catch (Exception ex)
            {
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
                if (_spotSet.Count == 0)
                {
                    if (File.Exists(path)) File.Delete(path);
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
                Ctx.Notice.Show("Paint could not be saved: " + ex.Message, 6f);
            }
        }

        private static readonly Color CrossShade = new Color(0f, 0f, 0f, 0.75f);

        /// The aiming cross in the middle of the screen while a paint key is
        /// held: the paint colour (white for erase), a dark edge around it.
        public override void DrawScreen()
        {
            if (_cross == 0 || Event.current.type != EventType.Repaint) return;
            float cx = Mathf.Round(Screen.width * 0.5f), cy = Mathf.Round(Screen.height * 0.5f);
            const float arm = 7f, thick = 2f, gap = 2f;

            Color old = GUI.color;
            GUI.color = CrossShade;
            CrossBars(cx, cy, arm + 2f, thick + 2f, gap - 1f);
            GUI.color = _cross == 1 ? (Color)Palette[Colour] : Color.white;
            CrossBars(cx, cy, arm, thick, gap);
            GUI.color = old;
        }

        private static void CrossBars(float cx, float cy, float arm, float thick, float gap)
        {
            Texture2D t = Texture2D.whiteTexture;
            float h = thick * 0.5f;
            WinPx.DrawTexture(new Rect(cx - gap - arm, cy - h, arm, thick), t);   // left
            WinPx.DrawTexture(new Rect(cx + gap, cy - h, arm, thick), t);         // right
            WinPx.DrawTexture(new Rect(cx - h, cy - gap - arm, thick, arm), t);   // up
            WinPx.DrawTexture(new Rect(cx - h, cy + gap, thick, arm), t);         // down
        }

        public override void Shutdown()
        {
            if (_painting) EndPaint();
            if (_erasing) EndErase();
            if (_host != null) UnityEngine.Object.Destroy(_host);
        }

        // --- Settings -> Paint ----------------------------------------------------

        // The intro names no key: the caps under IN THE WORLD do (I-0177; mock T-0712-practice-settings PAINT).
        private static readonly GUIContent Intro = new GUIContent("Paint on the world while you practise.");
        private static readonly GUIContent InWorldHead = new GUIContent("IN THE WORLD");
        private readonly GUIContent _where = new GUIContent("");
        private readonly GUIContent _sizeLabel = new GUIContent("");
        private readonly GUIContent _message = new GUIContent("");
        private string _whereId = "\u0001";
        private int _whereCount = -1;
        private float _sizeShown = -1f;
        private float _clearArmedAt = -100f;
        private int _messageAt;                    // 1 = under Undo / Clear
        private static readonly GUIContent SavedNote = new GUIContent(
            "Paint is saved with the selected spot and comes back with it. With no spot selected it stays until the game closes.");
        private static readonly GUIContent ColourLabel = new GUIContent("Colour");
        // The keys as caps that follow the bind; a click opens Settings > KEYS at the row (T-0776).
        private static readonly GUIContent[] KeyRowLabels = { new GUIContent("Paint (hold)"), new GUIContent("Erase (hold)"), new GUIContent("Undo") };
        private static readonly string[] KeyRowIds = { "paint.paint", "paint.erase", "paint.undo" };
        private SettingsModule _settings;
        private static readonly GUIContent LookHead = new GUIContent("LOOK");
        private static readonly GUIContent PaintHead = new GUIContent("PAINT");
        private static readonly GUIContent SizeRowText = new GUIContent("Size, cm");
        private static readonly GUIContent UndoRowText = new GUIContent("Last stroke");
        private static readonly GUIContent UndoText = new GUIContent("UNDO");
        private static readonly GUIContent ClearRowText = new GUIContent("All paint");
        private static readonly GUIContent ClearText = new GUIContent("CLEAR");
        private static readonly GUIContent ClearConfirmText = new GUIContent("Click again to clear");
        private static readonly GUIContent SureText = new GUIContent("SURE?");

        private void RefreshTexts()
        {
            PaintSet set = Current;
            string id = _spotId ?? "";
            if (id != _whereId || set.Count != _whereCount)
            {
                _whereId = id;
                _whereCount = set.Count;
                _where.text = _spotId != null
                    ? "Selected spot: " + _spotName + " - " + set.Count + " dot(s)"
                    : "No spot selected - " + set.Count + " dot(s), kept until the game closes";
            }

            float size = Size;
            if (size != _sizeShown)
            {
                _sizeShown = size;
                _sizeLabel.text = Mathf.RoundToInt(size * 100f).ToString();   // the number, no unit (T-0773)
            }
        }

        private static string SizeText(float metres)
        {
            return Mathf.RoundToInt(metres * 100f) + " cm";
        }

        // The Settings tab's Paint fold (Core/SettingsParts).
        private float SettingsFold(float y, float w) { return DrawSettings(new Rect(0f, y, w, 0f)); }

        /// The Paint view of the Settings tab, drawn from the kit (T-0773): band headings, the
        /// keys as caps at the right, the colour swatches and the size on their rows, the
        /// actions as bare capitals.
        public float DrawSettings(Rect area)
        {
            RefreshTexts();
            RowLook k = MenuRows.PageRow;
            float x = area.x, w = area.width;
            float y = area.y;
            y += UiText.DrawDim(x, y, w, Intro) + 8f;

            if (_settings == null) _settings = Host.Find<SettingsModule>();
            if (_settings != null)
            {
                y = MenuRows.Band(x, y, w, InWorldHead, 0f);
                for (int i = 0; i < KeyRowIds.Length; i++)
                {
                    MenuRows.RowLine(x, y, w);
                    MenuRows.Text(new Rect(x, y, w - 160f, k.H), KeyRowLabels[i], k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
                    _settings.DrawKeyCap(x + w - MenuRows.Inset, y + k.H * 0.5f, KeyRowIds[i]);
                    y += k.H;
                }
            }

            y = MenuRows.Band(x, y, w, LookHead, MenuRows.BandGap);
            // Colour: the swatches at the right, the chosen one framed in yellow (no button boxes).
            MenuRows.RowLine(x, y, w);
            MenuRows.Text(new Rect(x, y, 120f, k.H), ColourLabel, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
            int chosen = Colour;
            const float sw = 16f, gap = 8f;
            float sx = x + w - MenuRows.Inset - Palette.Length * (sw + gap) + gap;
            for (int i = 0; i < Palette.Length; i++)
            {
                Rect r = new Rect(sx, y + (k.H - sw) * 0.5f, sw, sw);
                bool hot = MenuRows.Hot(r);
                MenuRows.Fill(new Rect(r.x + 3f, r.y + 3f, sw - 6f, sw - 6f), Palette[i]);
                if (i == chosen) MenuRows.Frame(r, MenuRows.Yellow);
                else if (hot) MenuRows.Frame(r, MenuRows.Hover);
                if (MenuRows.Click(r) && i != chosen) { _colourCfg.Value = i; chosen = i; }
                sx += sw + gap;
            }
            y += k.H;

            // Size: steps, so a click writes the config once (no slider drag); - n + as bare marks.
            int step = EditRowsStep(ref y, x, w, k);
            if (step != 0) StepSize(step);

            y = MenuRows.Band(x, y, w, PaintHead, MenuRows.BandGap);
            if (MenuRows.ActionRow(x, ref y, w, k, UndoRowText, UndoText, true))
            {
                _message.text = Undo(true);
                _messageAt = 1;
            }
            bool armed = Time.unscaledTime - _clearArmedAt < 4f;
            if (MenuRows.ActionRow(x, ref y, w, k, armed ? ClearConfirmText : ClearRowText, armed ? SureText : ClearText, true))
            {
                if (armed)
                {
                    _clearArmedAt = -100f;
                    _message.text = Clear();
                }
                else
                {
                    _clearArmedAt = Time.unscaledTime;
                    _message.text = Current.Count > 0
                        ? "This removes all " + Current.Count + " dot(s) " + (_spotId != null ? "of this spot" : "of this session") + "."
                        : "No paint to clear.";
                }
                _messageAt = 1;
            }
            if (_messageAt == 1 && _message.text.Length > 0) y += UiText.Draw(x, y + 2f, w, _message) + 4f;
            y += UiText.DrawDim(x, y + 6f, w, _where) + 10f;
            y += UiText.DrawDim(x, y, w, SavedNote) + 6f;
            return y;
        }

        private static readonly GUIContent Minus = new GUIContent("-"), Plus = new GUIContent("+");

        // The size row: the label, - n + at the right.
        private int EditRowsStep(ref float y, float x, float w, RowLook k)
        {
            const float bw = 18f, vw = 40f;
            float bx = x + w - MenuRows.Inset - bw * 2f - vw;
            MenuRows.RowLine(x, y, w);
            MenuRows.Text(new Rect(x, y, bx - x - 8f, k.H), SizeRowText, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
            int step = 0;
            if (MenuRows.Action(new Rect(bx, y, bw, k.H), Minus, k.Label, Size > Sizes[0], TextAnchor.MiddleCenter)) step = -1;
            MenuRows.Text(new Rect(bx + bw, y, vw, k.H), _sizeLabel, k.Value, TextAnchor.MiddleCenter, MenuRows.White, true);
            if (MenuRows.Action(new Rect(bx + bw + vw, y, bw, k.H), Plus, k.Label, Size < Sizes[Sizes.Length - 1], TextAnchor.MiddleCenter)) step = 1;
            y += k.H;
            return step;
        }

        private void StepSize(int dir)
        {
            float now = Size;
            int at = 0;
            for (int i = 0; i < Sizes.Length; i++)
                if (Mathf.Abs(Sizes[i] - now) < Mathf.Abs(Sizes[at] - now)) at = i;
            at = Mathf.Clamp(at + dir, 0, Sizes.Length - 1);
            if (Sizes[at] != _sizeCfg.Value) _sizeCfg.Value = Sizes[at];
        }
    }
}
