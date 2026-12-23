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
    //   * The grid snaps x / z (G cycles off, 0.5, 1, 2, 4 m; the mouse
    //     wheel turns it 15 degrees a step - the box takes the grid's turn;
    //     the turn binds, unbound by default since T-0783, still turn it).
    //   * Tab picks what the box becomes: the start, a checkpoint, a new
    //     checkpoint or the end. The segment's zones show in their colours
    //     meanwhile (Game/ZonePreview, the Practice selection). A switch
    //     shows the zone before and after beside the title for a moment,
    //     sliding sideways, with one mark per zone under it (T-0783, mock
    //     frame zD), and jumps the view to a zone that is already drawn,
    //     facing it from outside (T-0778, Data/ZoneSwitch).
    //   * Right click takes back a click, Backspace removes the picked
    //     checkpoint, Enter (a bind) or Esc leaves. The window closes on entering.
    //   * Every key but Esc and the wheel is a bind (T-0776): Settings > KEYS
    //     ZONE EDITOR, with FLY for the view; the key row shows what is bound.
    //   * On screen (T-0783, mock frames z0 / z2 / zD / zn): the zone's name
    //     and its spot at the top centre, a dot and what the next click does
    //     at the crosshair, the key row at the bottom (Core/KeyRow; KEY HINTS
    //     on Settings > GENERAL hides it); the hide key hides all of it but
    //     the dot.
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
        public override bool ModeOn { get { return _active; } }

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

        // The zone editor's binds (Data/KeyModes.Zone), in the order of these constants.
        // T-0783 defaults (mock z0): right click undoes, Backspace removes, the wheel turns;
        // T-0523: R / Shift + R stay the turn binds, the keyboard fallback beside the wheel
        // (Backspace is REMOVE's, so undo has no keyboard default). Stored binds keep loading.
        private const int KPlace = 0, KUndo = 1, KTurnLeft = 2, KTurnRight = 3, KNext = 4, KPrev = 5, KGrid = 6, KRemove = 7, KDone = 8;
        private readonly ModeKeys _keys = new ModeKeys(
            new[] { "zone.place", "zone.undo", "zone.turnLeft", "zone.turnRight", "zone.next", "zone.prev", "zone.grid", "zone.remove", "zone.done" },
            new[] { KeyCode.None, KeyCode.None, KeyCode.LeftShift, KeyCode.None, KeyCode.None, KeyCode.LeftShift, KeyCode.None, KeyCode.None, KeyCode.None },
            new[] { KeyCode.Mouse0, KeyCode.Mouse1, KeyCode.R, KeyCode.R, KeyCode.Tab, KeyCode.Tab, KeyCode.G, KeyCode.Backspace, KeyCode.Return },
            new[]
            {
                "Zone editor: place a corner, then the height", "Zone editor: take back a click",
                "Zone editor: turn the grid left (the mouse wheel turns it too)", "Zone editor: turn the grid right (the mouse wheel turns it too)",
                "Zone editor: next zone", "Zone editor: previous zone",
                "Zone editor: grid size", "Zone editor: remove the picked checkpoint or the start zone",
                "Zone editor: done (leave)",
            });
        private readonly ModeKeys _fly = FlyKeys.Make();

        // On screen (T-0783): the title (the zone, its spot), the crosshair's label, the key row.
        private readonly GUIContent _title = new GUIContent("");
        private readonly ModeTitleDetail _spot = new ModeTitleDetail();   // the spot, cut to the title's room (I-0219)
        private string _spotFull = "";
        private readonly GUIContent _clickLabel = new GUIContent("");
        private float _titleW, _measuredFor = -1f;
        private readonly KeyRow _row = new KeyRow(ZoneEditorLegend.Items + 1);   // ESC DONE first

        // The zone switch (T-0778, idea D in T-0783): until _switchUntil after a switch the
        // neighbours show beside the title, the row sliding in from _switchStep's side.
        private float _switchUntil, _switchStart;
        private int _switchStep = 1;
        private GUIContent[] _zoneNames;     // one per row, rebuilt when the checkpoint count changes
        private float[] _zoneW;
        private int _zoneNamesFor = -1;
        private float _zoneNamesH = -1f;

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
            map.Registering = Feature.Timing;   // EDIT offers it for a timed spot only
            _keys.Register(map);
            _fly.Register(map);
        }

        /// Timing ticked off: the spot is plain, there are no zones to edit (T-1252).
        public override void FeatureTurnedOff(Feature f)
        {
            if (f == Feature.Timing) Leave("Timing turned off");
        }

        // --- entering and leaving -------------------------------------------

        /// The Practice tab's "Edit zones" on a timed segment. Null, or why
        /// not (said where the click was).
        public string Enter(Segment s) { return Enter(s, -1, false); }

        /// On for `s`, opened on `target` (-1 the start, a checkpoint's place, count + 1 the end):
        /// a zone row of Practice > EDIT opens the editor on its own zone (T-1340).
        public string Enter(Segment s, int target) { return Enter(s, target, true); }

        // `fromRow`: opened on a zone of its own, so the view turns to it - the start's too, whose
        // target is -1 as the plain entry's is (T-1421: the start zone stayed behind the camera).
        private string Enter(Segment s, int target, bool fromRow)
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
            _target = target < -1 || target > s.Checkpoints.Count + 1 ? -1 : target;
            _clicks = 0;
            _helpDirty = true;
            Ctx.Practice.Mark("zone editor");
            Host.CloseAllToGame();   // over the pause menu: that menu goes too (T-0809)
            Ctx.Log.LogInfo("Zone editor: on for '" + s.Name + "' (" + s.Id + ").");
            // opened on a zone of its own (a zone row's EDIT IN THE WORLD): the view faces it, as a switch to it does
            {
                bool has;
                Trigger zone = TargetTrigger(out has);
                if (ZoneSwitch.FaceOnEnter(fromRow, has, zone))
                {
                    Transform t = _cam.Camera.transform;
                    Vector3 pos;
                    float pitch, yaw;
                    ZoneSwitch.FacePose(zone, t.position, t.forward, out pos, out pitch, out yaw);
                    _cam.Place(pos, pitch, yaw);
                }
            }
            return null;
        }

        private void Leave(string why)
        {
            if (!_active) return;
            _active = false;
            _clicks = 0;
            _switchUntil = 0f;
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
            if (Host.ModeEscDown() || _keys.Pressed(KDone))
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
                Switched(was, prev);
            }
            if (_keys.Pressed(KGrid))
            {
                _grid = ZoneBuilder.NextGrid(_grid);
                _helpDirty = true;
            }
            bool left = _keys.Pressed(KTurnLeft), right = _keys.Pressed(KTurnRight);
            float wheel = Input.mouseScrollDelta.y;   // the wheel turns the grid (mock z0: SCROLL TURN)
            if (wheel > 0.01f) right = true;
            else if (wheel < -0.01f) left = true;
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
                Refuse("CORNER NOT PLACED", "aim at the ground");
                return;
            }
            if (_clicks == 0) { _a = _point; _clicks = 1; _helpDirty = true; return; }
            if (_clicks == 1) { _b = _point; _clicks = 2; _helpDirty = true; return; }

            float top;
            if (!TopNow(out top))
            {
                Refuse("HEIGHT NOT SET", "look at the box from the side");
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
            // the start zone removed: the clock is back on the first input (T-1340)
            if (_target == -1 && TriggerKinds.RemoveStartZone(_segment))
            {
                _practice.EditedByZoneEditor(_segment);
                Ctx.Log.LogInfo("Zone editor: removed the start zone of '" + _segment.Name + "', the clock starts on the first input.");
                Ctx.Notice.Show(NoticeKind.Happened, "START ZONE REMOVED", "the clock starts on the first input");
                _clicks = 0;
                _helpDirty = true;
                return;
            }
            if (_target < 0 || _target >= n)
            {
                Refuse("NOT REMOVED", _target == -1 ? "the start has no zone" : "the end cannot be removed");
                return;
            }
            _segment.RemoveCheckpoint(_target);
            _practice.EditedByZoneEditor(_segment);
            Ctx.Log.LogInfo("Zone editor: removed checkpoint " + (_target + 1) + " of '" + _segment.Name + "'.");
            if (_target > 0) _target--;
            _clicks = 0;
            _helpDirty = true;
        }

        /// After Tab / Shift+Tab: the neighbours and the marks show, the row slides in from
        /// the side it came from, and the view jumps to the new zone if it is drawn.
        private void Switched(int was, bool back)
        {
            float now = Time.realtimeSinceStartup;
            _switchStep = ZoneSwitch.Step(back);
            _switchStart = now;
            _switchUntil = now + ZoneSwitch.ShowSeconds;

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

        // A click that did nothing says why, as a notice (no block of the editor's own, T-0783).
        private void Refuse(string what, string why)
        {
            Ctx.Notice.Show(NoticeKind.NotDone, what, why);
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

        // --- on screen (T-0783, mock docs/mocks/T-0712-modes.html z0 / z2 / zD / zn) ----------

        public override void DrawScreenAlways()
        {
            if (!_active || _segment == null || Host.AnyPanelOpen()) return;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            ModeHud.Sync();
            // The hide key hides the mode's pieces too; the dot stays to aim by.
            if (!Host.UiVisible) { ModeHud.Dot(Color.white, 10f); return; }
            int cps = _segment.Checkpoints.Count;
            if (_helpDirty)
            {
                _title.text = ZoneEditorLegend.Title(_target, cps);
                _spotFull = _segment.Name ?? "";
                _clickLabel.text = ZoneEditorLegend.ClickAction(_clicks);
                _row.Detail(1 + ZoneEditorLegend.ItemTurn, ModeKeyText.Turn(_gridYaw));
                _row.Detail(1 + ZoneEditorLegend.ItemGrid, ModeKeyText.Grid(ZoneBuilder.GridSizes[_grid]));
                _helpDirty = false;
                _measuredFor = -1f;
            }
            if (_measuredFor != Screen.height)
            {
                _measuredFor = Screen.height;
                _titleW = ModeHud.Width(ModeHud.Title, _title);
            }
            _spot.Fit(_spotFull, _titleW);

            float now = Time.realtimeSinceStartup;
            if (now < _switchUntil) SwitchRow(cps, now);
            else ModeHud.DrawTitle(_title, _titleW, _spot.Shown, _spot.W);

            ModeHud.Dot(Color.white, 10f);
            ModeHud.CrossLabel(_clickLabel);

            if (KeyHints.Zone(Ctx.KeyHints))
            {
                SyncRow();
                _row.Draw(KeyRow.BottomPx);
            }
        }

        // The row's caps follow the binds (by reference: nothing built unless one changed).
        private void SyncRow()
        {
            if (_row.Count > 0 && _rowWords == false)
            {
                _row.Fixed(0, ModeKeyText.EscCap, ModeKeyText.DoneWord);
                for (int i = 0; i < ZoneEditorLegend.Items; i++) _row.Word(1 + i, ZoneEditorLegend.Words[i]);
                _rowWords = true;
            }
            string tr = _keys.Name(KTurnRight), tl = _keys.Name(KTurnLeft);
            if (!ReferenceEquals(tr, _turnR) || !ReferenceEquals(tl, _turnL) || !_turnSet)
            {
                _turnR = tr; _turnL = tl; _turnSet = true;
                _row.Cap(1 + ZoneEditorLegend.ItemTurn, ZoneEditorLegend.TurnCap(tr, tl));
            }
            _row.Bind(1 + ZoneEditorLegend.ItemPlace, _keys.Name(KPlace));
            _row.Bind(1 + ZoneEditorLegend.ItemUndo, _keys.Name(KUndo));
            _row.Bind(1 + ZoneEditorLegend.ItemNext, _keys.Name(KNext));
            _row.Bind(1 + ZoneEditorLegend.ItemPrev, _keys.Name(KPrev));
            _row.Bind(1 + ZoneEditorLegend.ItemGrid, _keys.Name(KGrid));
            _row.Bind(1 + ZoneEditorLegend.ItemRemove, _keys.Name(KRemove));
            string f = _fly.Name(FlyKeys.Forward), l = _fly.Name(FlyKeys.Left), b = _fly.Name(FlyKeys.Back), r = _fly.Name(FlyKeys.Right);
            if (!ReferenceEquals(f, _flyF) || !ReferenceEquals(l, _flyL) || !ReferenceEquals(b, _flyB) || !ReferenceEquals(r, _flyR))
            {
                _flyF = f; _flyL = l; _flyB = b; _flyR = r;
                _row.Cap(1 + ZoneEditorLegend.ItemFly, ModeKeyText.Fly(f, l, b, r));
            }
            _row.Pair(1 + ZoneEditorLegend.ItemUpDown, _fly.Name(FlyKeys.Down), _fly.Name(FlyKeys.Up));
            _row.Bind(1 + ZoneEditorLegend.ItemFast, _fly.Name(FlyKeys.Fast));
        }

        private bool _rowWords, _turnSet;
        private string _turnR, _turnL;
        private string _flyF, _flyL, _flyB, _flyR;

        // The zone switch, idea D (mock zD): the zone before and after, grey, beside the
        // title, the row sliding sideways to the pick; the picked name underlined in yellow;
        // one mark per zone under the title - the pick yellow and taller, the start green,
        // the end red, the rest white, each with a 1 px black edge.
        private void SwitchRow(int cps, float now)
        {
            int count = ZoneSwitch.Count(cps);
            SyncZoneNames(cps, count);
            float s = ModeHud.S, band = ModeHud.TitleBandH;
            int pick = ZoneSwitch.Row(_target);
            int before = ZoneSwitch.Neighbour(pick, count, -1), after = ZoneSwitch.Neighbour(pick, count, 1);
            float gap = Mathf.Round(56f * s), inner = Mathf.Round(16f * s);
            float pickW = _titleW + (_spot.W > 0f ? inner + _spot.W : 0f);
            float slide = ZoneSwitch.SlideAt(_switchStep, 0f, now - _switchStart) * (gap + _zoneW[_switchStep > 0 ? after : before]);
            float x = Mathf.Round((Screen.width - pickW) * 0.5f + slide);

            // the neighbours only where they stay on screen and clear of the tool title (I-0219)
            float room = ModeHud.TitleRoom, edge = Mathf.Round((Screen.width - room) * 0.5f);
            if (x - gap - _zoneW[before] >= edge)
                ModeHud.Outlined(new Rect(x - gap - _zoneW[before], 0f, _zoneW[before] + 4f, band), _zoneNames[before], ModeHud.Word, ModeHud.Grey);
            if (x + pickW + gap + _zoneW[after] <= Screen.width - edge)
                ModeHud.Outlined(new Rect(x + pickW + gap, 0f, _zoneW[after] + 4f, band), _zoneNames[after], ModeHud.Word, ModeHud.Grey);
            ModeHud.Outlined(new Rect(x, 0f, _titleW + 4f, band), _title, ModeHud.Title);
            if (_spot.W > 0f) ModeHud.Outlined(new Rect(x + _titleW + inner, 0f, _spot.W + 4f, band), _spot.Shown, ModeHud.TitleDetail);
            float uy = Mathf.Round(band * 0.5f + 14f * s);
            ModeHud.EdgedBar(new Rect(x, uy, _titleW, Mathf.Max(2f, Mathf.Round(2f * s))), ModeHud.Yellow);

            float mw = Mathf.Round(18f * s), mh = Mathf.Max(2f, Mathf.Round(3f * s)), mg = Mathf.Round(6f * s);
            float mx = Mathf.Round((Screen.width - ZoneSwitch.MarksWidth(count, mw, mg)) * 0.5f), my = band;
            for (int i = 0; i < count; i++)
            {
                int k = ZoneSwitch.Mark(i, pick, count);
                Color c = k == ZoneSwitch.Picked ? ModeHud.Yellow : k == ZoneSwitch.Start ? ModeHud.Green : k == ZoneSwitch.End ? ModeHud.Red : Color.white;
                float h = k == ZoneSwitch.Picked ? Mathf.Round(7f * s) : mh;
                float y = k == ZoneSwitch.Picked ? my - Mathf.Round(2f * s) : my;
                ModeHud.EdgedBar(new Rect(mx + i * (mw + mg), y, mw, h), c);
            }
        }

        /// Every row's name in capitals and its width: rebuilt when the checkpoint count or the
        /// screen height changes, never per frame.
        private void SyncZoneNames(int cps, int count)
        {
            if (cps == _zoneNamesFor && _zoneNamesH == Screen.height) return;
            _zoneNamesFor = cps;
            _zoneNamesH = Screen.height;
            _zoneNames = new GUIContent[count];
            _zoneW = new float[count];
            for (int r = 0; r < count; r++)
            {
                _zoneNames[r] = new GUIContent(ZoneEditorLegend.Title(r - 1, cps));
                _zoneW[r] = ModeHud.Width(ModeHud.Word, _zoneNames[r]);
            }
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
