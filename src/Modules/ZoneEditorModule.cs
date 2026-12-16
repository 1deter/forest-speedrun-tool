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
    //     meanwhile (Game/ZonePreview, the Practice selection).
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
        private GUIStyle _capStyle, _rowStyle;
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
        // The legend's rows (ZoneEditorLegend.Keys) by bind; a pair row (turn, zone) shows
        // LegendPair's bind before it ("Shift + Tab / Tab"); -1 none (WASD: FLY's).
        private static readonly int[] LegendBind = { KPlace, KTurnRight, KGrid, KNext, KUndo, KRemove, -1, KDone };
        private static readonly int[] LegendPair = { -1, KTurnLeft, -1, KPrev, -1, -1, -1, -1 };
        private readonly string[] _pairFrom = new string[ZoneEditorLegend.Keys.Length];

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
                _target = prev ? (_target <= -1 ? n + 1 : _target - 1)
                               : (_target >= n + 1 ? -1 : _target + 1);
                _clicks = 0;
                _helpDirty = true;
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
            int cps = _segment.Checkpoints.Count;
            // a new checkpoint (_target == cps) has no zone yet
            Trigger picked = _target == -1 ? _segment.Start : _target == cps + 1 ? _segment.End : _target < cps ? _segment.Checkpoints[_target] : _segment.Start;
            _draw.HasTarget = _target != cps && picked.Kind == TriggerKind.Zone;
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

            const float rowH = 26f, gap = 10f, pad = 8f, labelW = 130f;
            int rows = ZoneEditorLegend.Keys.Length;
            bool refused = Time.realtimeSinceStartup < _refusedUntil;
            float capW = _capW[rows];
            float panelW = pad * 2f + capW + gap + labelW;
            float panelH = pad * 2f + rowH * (rows + 1) + (refused ? rowH : 0f);
            float px = Screen.width - panelW - 20f, py = Screen.height - panelH - 20f;

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            WinPx.DrawTexture(new Rect(px, py, panelW, panelH), Texture2D.whiteTexture);
            GUI.color = old;

            float y = py + pad, x = px + pad;
            if (refused)
            {
                GUI.color = new Color(1f, 0.55f, 0.45f, 1f);
                WinPx.Label(new Rect(x, y, panelW - pad * 2f, rowH), _refusedLabel, _rowStyle);
                GUI.color = old;
                y += rowH;
            }
            WinPx.Label(new Rect(x, y, panelW - pad * 2f, rowH), _status, _rowStyle);
            y += rowH;
            for (int i = 0; i < rows; i++)
            {
                float w = _capW[i];
                GUI.color = new Color(1f, 1f, 1f, 0.9f);
                WinPx.DrawTexture(new Rect(x, y + 1f, w, rowH - 4f), Texture2D.whiteTexture);
                GUI.color = new Color(0.1f, 0.1f, 0.1f, 1f);
                WinPx.DrawTexture(new Rect(x + 1f, y + 2f, w - 2f, rowH - 6f), Texture2D.whiteTexture);
                GUI.color = old;
                WinPx.Label(new Rect(x, y + 1f, w, rowH - 4f), _caps[i], _capStyle);
                WinPx.Label(new Rect(x + capW + gap, y, labelW, rowH - 2f), i == 0 ? _clickLabel : _acts[i], _rowStyle);
                y += rowH;
            }

            if (Event.current.type == EventType.Repaint) Crosshair();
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

        private static void Crosshair()
        {
            float cx = Mathf.Round(Screen.width * 0.5f), cy = Mathf.Round(Screen.height * 0.5f);
            Texture2D t = Texture2D.whiteTexture;
            WinPx.DrawTexture(new Rect(cx - 8f, cy - 1f, 6f, 2f), t);
            WinPx.DrawTexture(new Rect(cx + 2f, cy - 1f, 6f, 2f), t);
            WinPx.DrawTexture(new Rect(cx - 1f, cy - 8f, 2f, 6f), t);
            WinPx.DrawTexture(new Rect(cx - 1f, cy + 2f, 2f, 6f), t);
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
