using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The zone editor (T-0492; decisions.md *Zone editor mode*): a mode of
    // its own, opened from a timed segment in the Practice tab, in which the
    // zones are drawn in the world instead of typed - Momentum Mod's zone
    // editor is the model.
    //
    //   * The view flies free (its own FreeCamBehaviour; the body is held,
    //     as freecam holds it). A crosshair ray picks the ground.
    //   * A box is three clicks: two ground corners (width and length),
    //     then the height - the view ray on the upright plane through the
    //     footprint's middle. Data/ZoneBuilder does the geometry.
    //   * The grid snaps x / z (G cycles off, 0.5, 1, 2, 4 m; R / Shift+R
    //     turn it 15 degrees - the box takes the grid's turn).
    //   * Tab picks what the box becomes: the start, a checkpoint, a new
    //     checkpoint or the end. The segment's zones show in their colours
    //     meanwhile (Game/ZonePreview, the Practice selection). A switch
    //     shows the zones stacked in a box at the top for a moment, the
    //     lit row sliding to the pick, and jumps the view to a zone that
    //     is already drawn, facing it from outside (T-0778, Data/ZoneSwitch).
    //   * Backspace takes back a click, Delete removes the picked
    //     checkpoint, Enter (a bind) or Esc leaves. The window closes on entering.
    //   * Every key but Esc is a bind (T-0776): Settings > KEYS ZONE EDITOR,
    //     with FLY for the view; the legend shows what is bound.
    //
    // Writes game state (the body held) and edits the segment: practice
    // only, marked; run mode refuses it.
    // ------------------------------------------------------------------
    public sealed class ZoneEditorModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        public override string Id { get { return "zoneeditor"; } }
        public override string DisplayName { get { return "Zone editor"; } }
        public override bool IsPracticeOnly { get { return true; } }
        public override bool HoldsPlayer { get { return _active; } }

        private const float RayLength = 1500f;
        private const float GridStep = 15f;

        private GameObject _host;
        private FreeCamBehaviour _cam;
        private ZoneEditorDraw _draw;
        private PracticeModule _practice;

        private bool _active;
        private Segment _segment;
        private int _target;                 // -1 start, 0..n-1 a checkpoint, n a new checkpoint, n + 1 the end
        private int _clicks;                 // 0, 1 (corner A set), 2 (corners set: height next)
        private Vector3 _a, _b;
        private int _grid = 2;               // ZoneBuilder.GridSizes index: 1 m
        private float _gridYaw;
        private bool _hit;
        private Vector3 _point;
        private bool _helpDirty = true;
        private readonly GUIContent _status = new GUIContent("");
        private readonly GUIContent _clickLabel = new GUIContent("");
        private readonly GUIContent _refusedLabel = new GUIContent("");
        private float _refusedUntil;
        private GUIStyle _capStyle, _rowStyle, _wrapStyle;
        private GUIContent[] _caps, _acts;
        private float[] _capW;
        private readonly string[] _capFrom = new string[ZoneEditorLegend.Keys.Length];   // the names the caps were built from

        // The zone editor's binds (Data/KeyModes.Zone), in the order of these constants.
        private const int KPlace = 0, KUndo = 1, KTurnLeft = 2, KTurnRight = 3, KNext = 4, KPrev = 5, KGrid = 6, KRemove = 7, KDone = 8;
        private readonly ModeKeys _keys = new ModeKeys(
            new[] { "zone.place", "zone.undo", "zone.turnLeft", "zone.turnRight", "zone.next", "zone.prev", "zone.grid", "zone.remove", "zone.done" },
            new[] { KeyCode.None, KeyCode.None, KeyCode.LeftShift, KeyCode.None, KeyCode.None, KeyCode.LeftShift, KeyCode.None, KeyCode.None, KeyCode.None },
            new[] { KeyCode.Mouse0, KeyCode.Backspace, KeyCode.R, KeyCode.R, KeyCode.Tab, KeyCode.Tab, KeyCode.G, KeyCode.Delete, KeyCode.Return },
            new[]
            {
                "Zone editor: place a corner, then the height", "Zone editor: take back a click",
                "Zone editor: turn the grid left", "Zone editor: turn the grid right",
                "Zone editor: next zone", "Zone editor: previous zone",
                "Zone editor: grid size", "Zone editor: remove the picked checkpoint",
                "Zone editor: done (leave)",
            });
        private readonly ModeKeys _fly = FlyKeys.Make();
        // The legend's rows (ZoneEditorLegend.Keys) by bind; the turn row shows LegendPair's
        // bind before it ("Shift + R / R"); next and previous zone are a row each (T-0778);
        // -1 none (WASD: FLY's).
        private static readonly int[] LegendBind = { KPlace, KTurnRight, KGrid, KNext, KPrev, KUndo, KRemove, -1, KDone };
        private static readonly int[] LegendPair = { -1, KTurnLeft, -1, -1, -1, -1, -1, -1, -1 };
        private readonly string[] _pairFrom = new string[ZoneEditorLegend.Keys.Length];

        // The zone switch's box (T-0778): shown until _boxUntil after a switch; the
        // lit row slides from _slideFrom (rows of the window) from _slideStart.
        private float _boxUntil, _slideStart, _slideFrom;
        private GUIContent[] _zoneRows;      // one per row, rebuilt when the checkpoint count changes
        private int _zoneRowsFor = -1;
        private float _boxW, _boxS, _boxForH = -1f;
        private GUIStyle _boxStyle;

        public bool Active { get { return _active; } }

        /// The segment being edited, null when the editor is closed (the
        /// Practice tab draws all its zones meanwhile).
        public Segment EditedSegment { get { return _active ? _segment : null; } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _host = new GameObject("ForestOverlay_ZoneEditor");
            _host.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(_host);
            _cam = _host.AddComponent<FreeCamBehaviour>();
            _cam.Owner = "Zone editor";
            _cam.KeyHeld = _fly.HeldFn;
            _draw = _host.AddComponent<ZoneEditorDraw>();
        }

        public override void RegisterHotkeys(HotkeyMap map)
        {
            _keys.Register(map);
            _fly.Register(map);
        }

        // --- entering and leaving -------------------------------------------

        /// The Practice tab's "Edit zones" on a timed segment. Null, or why
        /// not (said where the click was).
        public string Enter(Segment s)
        {
            if (_active) { Leave("Edit zones again"); return null; }
            if (s == null || !s.IsTimed) return "Pick a timed segment first.";
            if (SegmentLibrary.IsCommunity(s)) return "Community spots are read-only - Duplicate it to edit its zones.";
            if (Ctx.Run.Refuse("zone editor", "the zone editor")) return Ctx.Run.RefusedText("The zone editor");
            if (!Ctx.Player.Found) return "No player - load a game first.";
            Camera main = Camera.main;
            if (main == null) return "No camera to fly.";
            if (!_cam.Begin(main)) return "The zone editor could not take the view: " + _cam.LastReport + ".";

            if (_practice == null) _practice = Host.Find<PracticeModule>();
            _segment = s;
            _active = true;
            _target = -1;
            _clicks = 0;
            _helpDirty = true;
            Ctx.Practice.Mark("zone editor");
            Host.CloseAllPanels();
            Ctx.Log.LogInfo("Zone editor: on for '" + s.Name + "' (" + s.Id + ").");
            return null;
        }

        private void Leave(string why)
        {
            if (!_active) return;
            _active = false;
            _clicks = 0;
            _refusedUntil = 0f;
            _boxUntil = 0f;
            if (_cam != null) _cam.End();
            if (_draw != null)
            {
                _draw.Show = false;
                _draw.HasPoint = _draw.HasBox = _draw.HasTarget = false;
            }
            Ctx.Log.LogInfo("Zone editor: off (" + why + ").");
            _segment = null;
        }

        public override void Shutdown()
        {
            if (_active) Leave("the game closed");
            if (_host != null) Object.Destroy(_host);
        }

        // --- every frame ------------------------------------------------------

        public override void Tick()
        {
            if (!_active) return;
            // The camera torn down under us (a scene load), the segment
            // deleted, or the player gone: nothing left to edit.
            if (!_cam.Active) { Leave("the camera changed"); return; }
            if (Ctx.Run.Refuse("zone editor", "the zone editor")) { Leave("run mode turned on"); return; }
            if (!Ctx.Player.Found || _practice == null || !_practice.Holds(_segment)) { Leave("the segment or the player went away"); return; }

            bool input = !Host.AnyPanelOpen();
            _cam.InputEnabled = input;
            if (input)
            {
                // The editor owns its keys and flies the view (Data/KeyModes).
                Host.Hotkeys.HoldMode(KeyModes.Zone);
                Host.Hotkeys.HoldMode(KeyModes.Fly);
            }
            Aim();
            if (input) Keys();
            if (!_active) return;   // Keys can leave (done, Esc): nothing left to preview
            Preview();
        }

        private void Aim()
        {
            Transform t = _cam.Camera.transform;
            RaycastHit h;
            _hit = Physics.Raycast(t.position, t.forward, out h, RayLength, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (_hit) _point = ZoneBuilder.Snap(h.point, ZoneBuilder.GridSizes[_grid], _gridYaw);
        }

        private void Keys()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || _keys.Pressed(KDone))
            {
                Leave("done");
                return;
            }
            bool next = _keys.Pressed(KNext), prev = _keys.Pressed(KPrev);
            if (next || prev)
            {
                int n = _segment.Checkpoints.Count;
                int was = _target;
                _target = prev ? (_target <= -1 ? n + 1 : _target - 1)
                               : (_target >= n + 1 ? -1 : _target + 1);
                _clicks = 0;
                _helpDirty = true;
                Switched(was);
            }
            if (_keys.Pressed(KGrid))
            {
                _grid = ZoneBuilder.NextGrid(_grid);
                _helpDirty = true;
            }
            bool left = _keys.Pressed(KTurnLeft), right = _keys.Pressed(KTurnRight);
            if (left || right)
            {
                _gridYaw += left ? -GridStep : GridStep;
                _gridYaw = ((_gridYaw % 360f) + 360f) % 360f;
                _helpDirty = true;
            }
            if (_keys.Pressed(KUndo) && _clicks > 0)
            {
                _clicks--;
                _helpDirty = true;
            }
            if (_keys.Pressed(KRemove)) RemoveTarget();
            if (_keys.Pressed(KPlace)) Click();
        }

        private void Click()
        {
            if (_clicks < 2 && !_hit)
            {
                Refuse("Aim at the ground.");
                return;
            }
            if (_clicks == 0) { _a = _point; _clicks = 1; _helpDirty = true; return; }
            if (_clicks == 1) { _b = _point; _clicks = 2; _helpDirty = true; return; }

            float top;
            if (!TopNow(out top))
            {
                Refuse("Look at the box from the side.");
                return;
            }
            Trigger box = ZoneBuilder.Finish(_a, _b, top, _gridYaw);
            string what = Place(box);
            _clicks = 0;
            _helpDirty = true;
            Ctx.Log.LogInfo("Zone editor: " + what + " of '" + _segment.Name + "' is now " + box.Describe() + ".");
        }

        private bool TopNow(out float top)
        {
            Transform t = _cam.Camera.transform;
            Trigger flat = ZoneBuilder.Footprint(_a, _b, _gridYaw);
            Vector3 middle = new Vector3(flat.Position.x, Mathf.Min(_a.y, _b.y), flat.Position.z);
            if (!ZoneBuilder.HeightFromRay(t.position, t.forward, middle, out top)) return false;
            top = ZoneBuilder.SnapHeight(top, ZoneBuilder.GridSizes[_grid]);
            return true;
        }

        /// The box into the picked slot; what it was ("the start", ...).
        private string Place(Trigger box)
        {
            int n = _segment.Checkpoints.Count;
            string what;
            if (_target == -1) { _segment.Start = box; what = "the start"; }
            else if (_target == n + 1) { _segment.End = box; what = "the end"; }
            else if (_target == n)
            {
                _segment.Checkpoints.Add(box);
                what = "checkpoint " + (n + 1);
                _target = n;   // stays on the one just made; Tab goes on to a new one
            }
            else { _segment.Checkpoints[_target] = box; what = "checkpoint " + (_target + 1); }
            _practice.EditedByZoneEditor(_segment);
            return what;
        }

        private void RemoveTarget()
        {
            int n = _segment.Checkpoints.Count;
            if (_target < 0 || _target >= n)
            {
                Refuse("Only a checkpoint can be deleted.");
                return;
            }
            _segment.RemoveCheckpoint(_target);
            _practice.EditedByZoneEditor(_segment);
            Ctx.Log.LogInfo("Zone editor: removed checkpoint " + (_target + 1) + " of '" + _segment.Name + "'.");
            if (_target > 0) _target--;
            _clicks = 0;
            _helpDirty = true;
        }

        /// After Tab / Shift+Tab: the box shows, its lit row slides from the
        /// old zone, and the view jumps to the new zone if it is drawn.
        private void Switched(int was)
        {
            int count = ZoneSwitch.Count(_segment.Checkpoints.Count);
            int first = ZoneSwitch.First(ZoneSwitch.Row(_target), count);
            float now = Time.realtimeSinceStartup;
            _slideFrom = ZoneSwitch.SlideFrom(ZoneSwitch.Row(was), first, count);
            _slideStart = now;
            _boxUntil = now + ZoneSwitch.ShowSeconds;

            string name = ZoneEditorLegend.TargetName(_target, _segment.Checkpoints.Count);
            bool has;
            Trigger zone = TargetTrigger(out has);
            if (!has || !ZoneSwitch.Faceable(zone))
            {
                Ctx.Log.LogInfo("Zone editor: picked " + name + " (not a drawn zone, the view stays).");
                return;
            }
            Transform t = _cam.Camera.transform;
            Vector3 pos;
            float pitch, yaw;
            ZoneSwitch.FacePose(zone, t.position, t.forward, out pos, out pitch, out yaw);
            _cam.Place(pos, pitch, yaw);
            Ctx.Log.LogInfo("Zone editor: picked " + name + ", the view faces it from " +
                            Vector3.Distance(pos, zone.Position).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " m.");
        }

        /// The picked target's trigger; `has` false for a new checkpoint (nothing yet).
        private Trigger TargetTrigger(out bool has)
        {
            int cps = _segment.Checkpoints.Count;
            has = true;
            if (_target == -1) return _segment.Start;
            if (_target == cps + 1) return _segment.End;
            if (_target >= 0 && _target < cps) return _segment.Checkpoints[_target];
            has = false;
            return _segment.Start;
        }

        private void Refuse(string text)
        {
            _refusedLabel.text = text;
            _refusedUntil = Time.realtimeSinceStartup + 2.5f;
        }

        private void Preview()
        {
            if (!_active || _segment == null || _draw == null) return;
            _draw.Show = true;
            _draw.HasPoint = _hit && _clicks < 2;
            _draw.Point = _point;
            _draw.Grid = ZoneBuilder.GridSizes[_grid];
            _draw.GridYaw = _gridYaw;
            _draw.Kind = _target == -1 ? 0 : _target == _segment.Checkpoints.Count + 1 ? 2 : 1;
            _draw.HasBox = false;
            // a new checkpoint has no zone yet
            bool has;
            Trigger picked = TargetTrigger(out has);
            _draw.HasTarget = has && picked.Kind == TriggerKind.Zone;
            if (_draw.HasTarget)
            {
                _draw.TargetIsBox = picked.Shape == ZoneShape.Box;
                _draw.TargetCentre = picked.Position;
                _draw.TargetExtents = picked.Extents;
                _draw.TargetYaw = picked.Yaw;
            }
            if (_clicks == 1 && _hit) SetBox(ZoneBuilder.Footprint(_a, _point, _gridYaw));
            else if (_clicks == 2)
            {
                float top;
                SetBox(TopNow(out top) ? ZoneBuilder.Finish(_a, _b, top, _gridYaw) : ZoneBuilder.Footprint(_a, _b, _gridYaw));
            }
        }

        private void SetBox(Trigger t)
        {
            _draw.HasBox = true;
            _draw.BoxCentre = t.Position;
            _draw.BoxExtents = t.Extents;
            _draw.BoxYaw = t.Yaw;
        }

        // --- on screen --------------------------------------------------------

        public override void DrawScreenAlways()
        {
            if (!_active || _segment == null || Host.AnyPanelOpen()) return;
            if (_helpDirty)
            {
                _status.text = ZoneEditorLegend.Status(_target, _segment.Checkpoints.Count, ZoneBuilder.GridSizes[_grid], _gridYaw);
                _clickLabel.text = ZoneEditorLegend.ClickAction(_clicks);
                _helpDirty = false;
            }
            if (_capStyle == null) BuildStyles();
            SyncCaps();

            // No block behind the legend (author, 2026-12-16; docs/ui-pass.md *In-world
            // modes carry no background blocks*): the caps are dark-filled, the words
            // bare, white with a thin black outline (CrispText), the last row 28 px
            // (scaled from 1080 p, as the replay bar's) from the screen's bottom edge.
            // The status and refusal lines wrap to the column (no text off screen).
            const float rowH = 26f, gap = 10f, labelW = 130f, right = 20f;
            float bottom = Mathf.Round(Screen.height * 28f / 1080f);
            int rows = ZoneEditorLegend.Keys.Length;
            bool refused = Time.realtimeSinceStartup < _refusedUntil;
            float capW = _capW[rows];
            float panelW = capW + gap + labelW;
            float statusH = WrapH(_status, panelW, rowH);
            float refusedH = refused ? WrapH(_refusedLabel, panelW, rowH) : 0f;
            float panelH = rowH * rows + statusH + refusedH;
            float x = Screen.width - panelW - right, y = Screen.height - panelH - bottom;

            Color old = GUI.color;
            if (refused)
            {
                GUI.color = new Color(1f, 0.55f, 0.45f, 1f);
                CrispText.Label(new Rect(x, y, panelW, refusedH), _refusedLabel, _wrapStyle);
                GUI.color = old;
                y += refusedH;
            }
            CrispText.Label(new Rect(x, y, panelW, statusH), _status, _wrapStyle);
            y += statusH;
            Texture2D white = Texture2D.whiteTexture;
            for (int i = 0; i < rows; i++)
            {
                float w = _capW[i], cy = y + 1f, ch = rowH - 4f;
                GUI.color = CapFill;
                WinPx.DrawTexture(new Rect(x, cy, w, ch), white);
                GUI.color = CapEdge;   // a 1 px edge round the fill
                WinPx.DrawTexture(new Rect(x, cy, w, 1f), white);
                WinPx.DrawTexture(new Rect(x, cy + ch - 1f, w, 1f), white);
                WinPx.DrawTexture(new Rect(x, cy + 1f, 1f, ch - 2f), white);
                WinPx.DrawTexture(new Rect(x + w - 1f, cy + 1f, 1f, ch - 2f), white);
                GUI.color = old;
                WinPx.Label(new Rect(x, cy, w, ch), _caps[i], _capStyle);
                CrispText.Label(new Rect(x + capW + gap, y, labelW, rowH - 2f), i == 0 ? _clickLabel : _acts[i], _rowStyle);
                y += rowH;
            }

            if (Time.realtimeSinceStartup < _boxUntil) ZoneBox();
            if (Event.current.type == EventType.Repaint) Crosshair();
        }

        // A wrapped line's height in the legend's column, one row at least.
        private float WrapH(GUIContent c, float width, float rowH)
        {
            if (c.text.Length == 0) return rowH;
            return Mathf.Max(rowH, Mathf.Ceil(CrispText.CalcHeight(_wrapStyle, c, width)) + 4f);
        }

        // The legend's key caps: dark-filled with a thin grey edge (mock T-0712-modes.html).
        private static readonly Color CapFill = new Color(0f, 0f, 0f, 0.78f);
        private static readonly Color CapEdge = new Color(0x99 / 255f, 0x99 / 255f, 0x99 / 255f, 1f);

        // The zone switch's box (T-0778; mock docs/mocks/T-0712-modes.html NEXT ZONE /
        // MANY ZONES): under the top strip, centred; 36 px rows (1080 p), five at most;
        // no block behind it (author, 2026-12-16): the names centred, bare, outlined
        // (CrispText); the picked row a dark fill with a yellow edge, sliding to the pick;
        // with more than five zones an 18 px strip above and below, an outlined chevron
        // in it where more lie.
        private static readonly Color LitFill = new Color(0f, 0f, 0f, 0.72f);
        private static readonly Color LitEdge = new Color(227f / 255f, 195f / 255f, 0f, 1f);
        private static readonly Color RowGrey = new Color(0xcf / 255f, 0xcf / 255f, 0xcf / 255f, 1f);

        private void ZoneBox()
        {
            int cps = _segment.Checkpoints.Count;
            int count = ZoneSwitch.Count(cps);
            SyncZoneRows(cps, count);
            float s = _boxS;
            float rowH = Mathf.Round(36f * s), stripH = Mathf.Round(18f * s), pad = Mathf.Round(20f * s);
            int pick = ZoneSwitch.Row(_target);
            int first = ZoneSwitch.First(pick, count), shown = ZoneSwitch.Shown(count);
            bool strips = ZoneSwitch.HasStrips(count);
            float w = _boxW;
            float x = Mathf.Round((Screen.width - w) * 0.5f), y = Mathf.Round(84f * s);
            Texture2D white = Texture2D.whiteTexture;
            Color old = GUI.color;

            float rows = y + (strips ? stripH : 0f), rowsEnd = rows + rowH * shown;

            // the lit row, sliding; kept to the rows (it may start just outside them)
            float at = ZoneSwitch.SlideAt(_slideFrom, pick - first, Time.realtimeSinceStartup - _slideStart);
            float top = Mathf.Max(rows, rows + at * rowH), bottom = Mathf.Min(rowsEnd, rows + at * rowH + rowH);
            if (bottom > top)
            {
                GUI.color = LitFill;
                WinPx.DrawTexture(new Rect(x, top, w, bottom - top), white);
                GUI.color = LitEdge;
                WinPx.DrawTexture(new Rect(x, top, Mathf.Max(2f, Mathf.Round(3f * s)), bottom - top), white);
            }
            GUI.color = old;

            for (int i = 0; i < shown; i++)
            {
                int r = first + i;
                _boxStyle.normal.textColor = r == pick ? Color.white : RowGrey;
                CrispText.Label(new Rect(x + pad, rows + i * rowH, w - pad * 2f, rowH), _zoneRows[r], _boxStyle);
            }
            if (strips)
            {
                float side = stripH;   // narrow: the list chevron's width
                if (ZoneSwitch.MoreAbove(first)) Chevron.Outlined(x + w * 0.5f, y + stripH * 0.5f, side, Color.white, ChevronDir.Up);
                if (ZoneSwitch.MoreBelow(first, count)) Chevron.Outlined(x + w * 0.5f, rowsEnd + stripH * 0.5f, side, Color.white, ChevronDir.Down);
            }
        }

        /// The rows' names and the box's width: rebuilt when the checkpoint count or the
        /// screen height changes, never per frame.
        private void SyncZoneRows(int cps, int count)
        {
            if (_boxStyle == null || Screen.height != _boxForH)
            {
                _boxForH = Screen.height;
                _boxS = Mathf.Max(0.85f, Screen.height / 1080f);   // as the notices (NoticeView)
                _boxStyle = new GUIStyle();
                _boxStyle.font = UiFont.Font != null ? UiFont.Font : GUI.skin.font;
                _boxStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(17f * _boxS));
                _boxStyle.fontStyle = FontStyle.Bold;
                _boxStyle.alignment = TextAnchor.MiddleCenter;
                _boxStyle.wordWrap = false;
                _boxStyle.clipping = TextClipping.Clip;
                _boxStyle.normal.textColor = Color.white;
                _zoneRowsFor = -1;
            }
            if (cps == _zoneRowsFor) return;
            _zoneRowsFor = cps;
            _zoneRows = new GUIContent[count];
            float widest = 0f;
            for (int r = 0; r < count; r++)
            {
                _zoneRows[r] = new GUIContent(ZoneEditorLegend.TargetName(r - 1, cps).ToUpperInvariant());
                widest = Mathf.Max(widest, _boxStyle.CalcSize(_zoneRows[r]).x);
            }
            _boxW = Mathf.Round(Mathf.Max(300f * _boxS, widest + 40f * _boxS));
        }

        private void BuildStyles()
        {
            _capStyle = UiKit.Style(UiText.Plain);
            _capStyle.wordWrap = false;
            _capStyle.alignment = TextAnchor.MiddleCenter;
            _capStyle.normal.textColor = Color.white;
            _rowStyle = UiKit.Style(UiText.Plain);
            _rowStyle.wordWrap = false;
            _rowStyle.alignment = TextAnchor.MiddleLeft;
            _rowStyle.normal.textColor = Color.white;
            _wrapStyle = UiKit.Style(_rowStyle);
            _wrapStyle.wordWrap = true;
            if (_caps != null) return;
            int n = ZoneEditorLegend.Keys.Length;
            _caps = new GUIContent[n];
            _acts = new GUIContent[n];
            _capW = new float[n + 1];
            for (int i = 0; i < n; i++)
            {
                _caps[i] = new GUIContent(ZoneEditorLegend.Keys[i]);
                _acts[i] = new GUIContent(ZoneEditorLegend.Actions[i]);
            }
        }

        // The caps show the bound keys (T-0776): rebuilt when a bind's name changes (by
        // reference), not per frame; the WASD row names FLY's four keys.
        private string _flyF, _flyL, _flyB, _flyR;

        private void SyncCaps()
        {
            bool changed = false;
            int n = ZoneEditorLegend.Keys.Length;
            for (int i = 0; i < n; i++)
            {
                if (LegendBind[i] < 0) continue;
                string name = _keys.Name(LegendBind[i]);
                string pair = LegendPair[i] < 0 ? null : _keys.Name(LegendPair[i]);
                if (ReferenceEquals(name, _capFrom[i]) && ReferenceEquals(pair, _pairFrom[i])) continue;
                _capFrom[i] = name;
                _pairFrom[i] = pair;
                _caps[i].text = LegendPair[i] < 0 ? ZoneEditorLegend.CapText(name) : ZoneEditorLegend.PairCap(pair, name);
                changed = true;
            }
            string f = _fly.Name(FlyKeys.Forward), l = _fly.Name(FlyKeys.Left), b = _fly.Name(FlyKeys.Back), r = _fly.Name(FlyKeys.Right);
            if (!ReferenceEquals(f, _flyF) || !ReferenceEquals(l, _flyL) || !ReferenceEquals(b, _flyB) || !ReferenceEquals(r, _flyR))
            {
                _flyF = f; _flyL = l; _flyB = b; _flyR = r;
                _caps[ZoneEditorLegend.FlyRow].text = ZoneEditorLegend.FlyCap(f, l, b, r);
                changed = true;
            }
            if (!changed && _capW[n] > 0f) return;
            _capW[n] = 0f;
            for (int i = 0; i < n; i++)
            {
                _capW[i] = Mathf.Max(34f, _capStyle.CalcSize(_caps[i]).x + 14f);
                if (_capW[i] > _capW[n]) _capW[n] = _capW[i];
            }
        }

        // Four white bars with a 1 px black edge (the mock's .xh ring), so the
        // crosshair reads over snow or sky: the black pass first, under them all.
        private static void Crosshair()
        {
            float cx = Mathf.Round(Screen.width * 0.5f), cy = Mathf.Round(Screen.height * 0.5f);
            Texture2D t = Texture2D.whiteTexture;
            Color old = GUI.color;
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 1f : 0f;
                GUI.color = pass == 0 ? Color.black : Color.white;
                WinPx.DrawTexture(new Rect(cx - 8f - g, cy - 1f - g, 6f + 2f * g, 2f + 2f * g), t);
                WinPx.DrawTexture(new Rect(cx + 2f - g, cy - 1f - g, 6f + 2f * g, 2f + 2f * g), t);
                WinPx.DrawTexture(new Rect(cx - 1f - g, cy - 8f - g, 2f + 2f * g, 6f + 2f * g), t);
                WinPx.DrawTexture(new Rect(cx - 1f - g, cy + 2f - g, 2f + 2f * g, 6f + 2f * g), t);
            }
            GUI.color = old;
        }
    }

    // ------------------------------------------------------------------
    // The editor's world lines: the box being drawn (in its target's
    // colour), a patch of the grid around the crosshair's point and a post
    // through it. The segment's own zones are Game/ZonePreview's.
    // ------------------------------------------------------------------
    public sealed class ZoneEditorDraw : MonoBehaviour
    {
        public bool Show, HasPoint, HasBox, HasTarget, TargetIsBox;
        public Vector3 TargetCentre, TargetExtents;
        public float TargetYaw;
        public Vector3 Point, BoxCentre, BoxExtents;
        public float Grid, GridYaw, BoxYaw;
        public int Kind;   // 0 start, 1 checkpoint, 2 end

        private static readonly Color[] Colours =
        {
            new Color(0.38f, 0.78f, 0.45f, 0.95f), new Color(0.95f, 0.72f, 0.26f, 0.95f), new Color(0.88f, 0.34f, 0.34f, 0.95f),
        };
        private static readonly Color GridColour = new Color(1f, 1f, 1f, 0.35f);
        private Material _material;

        private void OnDestroy()
        {
            try { if (_material != null) Object.Destroy(_material); }
            catch (System.Exception ex) { Lifecycle.Fail("ZoneEditorDraw.OnDestroy", ex); }
        }

        private void OnRenderObject()
        {
            try
            {
                if (!Show || !DrawTarget.ShouldDraw()) return;
                if (_material == null)
                {
                    Shader shader = Shader.Find("Hidden/Internal-Colored");
                    if (shader == null) return;
                    _material = new Material(shader);
                    _material.hideFlags = HideFlags.HideAndDontSave;
                    _material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    _material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    _material.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                    _material.SetInt("_ZWrite", 0);
                }
                _material.SetPass(0);
                GL.PushMatrix();
                GL.Begin(GL.LINES);

                if (HasPoint)
                {
                    GL.Color(GridColour);
                    float step = Grid > 0f ? Grid : 1f;
                    const int half = 4;
                    Quaternion r = Quaternion.Euler(0f, GridYaw, 0f);
                    for (int i = -half; i <= half; i++)
                    {
                        Line(Point + r * new Vector3(i * step, 0.05f, -half * step), Point + r * new Vector3(i * step, 0.05f, half * step));
                        Line(Point + r * new Vector3(-half * step, 0.05f, i * step), Point + r * new Vector3(half * step, 0.05f, i * step));
                    }
                    GL.Color(Colours[Mathf.Clamp(Kind, 0, 2)]);
                    Line(Point, Point + Vector3.up * 2f);
                }

                if (HasTarget)
                {
                    // The zone Tab / Delete act on, in white.
                    GL.Color(Color.white);
                    if (TargetIsBox) WireBox(TargetCentre, TargetExtents, TargetYaw);
                    else Line(TargetCentre, TargetCentre + Vector3.up * 4f);
                }

                if (HasBox)
                {
                    GL.Color(Colours[Mathf.Clamp(Kind, 0, 2)]);
                    WireBox(BoxCentre, BoxExtents, BoxYaw);
                }

                GL.End();
                GL.PopMatrix();
            }
            catch (System.Exception ex) { Lifecycle.Fail("ZoneEditorDraw.OnRenderObject", ex); }
        }

        private static void Line(Vector3 a, Vector3 b) { GL.Vertex(a); GL.Vertex(b); }

        // Reused every frame: nothing allocated while drawing (src/CLAUDE.md).
        private static readonly Vector3[] Corners = new Vector3[8];
        private static readonly int[] Edges = { 0, 1, 1, 3, 3, 2, 2, 0, 4, 5, 5, 7, 7, 6, 6, 4, 0, 4, 1, 5, 3, 7, 2, 6 };

        private static void WireBox(Vector3 c, Vector3 e, float yaw)
        {
            Quaternion r = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 8; i++)
                Corners[i] = c + r * new Vector3((i & 4) != 0 ? e.x : -e.x, (i & 2) != 0 ? e.y : -e.y, (i & 1) != 0 ? e.z : -e.z);
            for (int i = 0; i < Edges.Length; i += 2) Line(Corners[Edges[i]], Corners[Edges[i + 1]]);
        }
    }
}
