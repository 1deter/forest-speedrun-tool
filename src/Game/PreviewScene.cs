using System;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The sample scene of Views' live PREVIEW (T-0763 stage 3): the REAL drawing code - the
    // collider / trigger drawing (DebugDrawBehaviour), the run lines and the ghost
    // (RunLineBehaviour), the replay's buildings and markers (ReplayBehaviour) - drawing for our
    // own camera (Core/PreviewRig) into a RenderTexture, at the settings the page has now.
    // Each of those behaviours has a second instance here with Target set: it draws for that
    // camera alone, and the world's copies skip the camera (DrawTarget.ShouldDraw).
    //
    // The sample is a ground, a scenery block (a real depth-writing mesh, so "behind scenery"
    // is the real depth test) and, for WORLD, a few real Box / Sphere colliders, all far from
    // the world (PreviewRig.BaseY up). Geometry and viewpoints: Data/PreviewRigMath (tested).
    //
    // Flow: a page asks every OnGUI (Request: its page, the frame's pixel size, a signature of
    // its settings); the driver (Update) renders when the signature changed, or at the low fixed
    // rate, and releases everything when no page has asked for a moment (the page closed). The
    // image is drawn by Modules/ViewsPreview on Repaint. Anything failing switches it off for
    // the session after one log line (Failed) and the page draws its flat 2D sample instead.
    //
    // The ghost's figure is the player's own model (Game/FigureModel, T-0979), scaled to the sample
    // (PreviewRigMath.FigureScale); with no player, a plain body stands in. The house and the
    // blueprint beside it are the game's own models too (Game/SampleHouses, T-0980).
    // ------------------------------------------------------------------
    public static class PreviewScene
    {
        public const int WorldPage = 0, RunLinesPage = 1, ReplayPage = 2;

        private static readonly PreviewRig Rig = new PreviewRig();
        private static PreviewDriver _driver;

        // what the page asked for
        private static float _frameH = 1f;
        private static string[] _exclude = new string[0];
        private static int _page = -1, _sig, _w = PreviewRigMath.MinPx, _h = PreviewRigMath.MinPx;
        private static float _asked = -100f;
        // what was rendered
        private static int _renderedPage = -1, _renderedSig;
        private static float _renderedAt = -100f;
        private static bool _loggedRender;

        // WORLD's settings (SetWorld), RUN LINES' and REPLAY's looks (the module's own objects)
        private static bool _colliders, _triggers, _wire, _occlude, _limitOn;
        private static float _radius, _maxSize;
        private static RunLinesLook _runLook;
        private static ReplayLook _replayLook;

        // the built scene
        private static bool _built;
        private static GameObject _scene, _colliderRoot, _ground, _block;
        private static Material _groundMat, _blockMat;
        private static DebugDrawBehaviour _draw;
        private static RunLineBehaviour _lines;
        private static readonly FigureModel _figure = new FigureModel(PreviewRig.Layer, false), _hands = new FigureModel(PreviewRig.Layer, true);
        private static readonly SampleHouses _houses = new SampleHouses(PreviewRig.Layer);
        private static ReplayBehaviour _replay;
        private static Transform _sun, _side;
        private static Collider[] _sample;
        private static Vector3[] _refLine, _ownLine, _failLine;
        private static Vector3[][] _extra;

        private static readonly Color GroundFill = new Color(0.078f, 0.094f, 0.078f, 1f);
        private static readonly Color SceneryFill = new Color(0.11f, 0.13f, 0.11f, 1f);
        private static readonly Color SceneryEdge = new Color(0.184f, 0.227f, 0.184f, 1f);

        /// The live preview is off for the session (the page draws the flat sample).
        public static bool Failed { get { return Rig.Failed; } }

        /// The image to draw, when one is ready for `page` at the size asked for.
        public static Texture Image(int page)
        {
            return Rig.HasTexture && _renderedPage == page && Rig.Width == _w && Rig.Height == _h ? Rig.Texture : null;
        }

        /// The figure drawn is the player's model (false: the stand-in, or none yet).
        public static bool FigureReal { get { return _figure.Real; } }

        public static void SetLog(Action<string> log) { PreviewRig.Log = log; }

        public static void SetWorld(bool colliders, bool triggers, bool wire, bool occlude, float radius, bool limitOn, float maxSize, string[] exclude)
        {
            _colliders = colliders; _triggers = triggers; _wire = wire; _occlude = occlude;
            _radius = radius; _limitOn = limitOn; _maxSize = maxSize;
            _exclude = exclude ?? new string[0];
        }

        public static void SetRunLook(RunLinesLook run) { _runLook = run; }
        public static void SetReplayLook(ReplayLook replay) { _replayLook = replay; }

        /// A page asks, from OnGUI each frame: it will be rendered (by the driver) at the frame's
        /// pixel size when `signature` changed. False when the live preview is off.
        public static bool Request(int page, Rect frame, float scale, int signature)
        {
            if (Rig.Failed) return false;
            _asked = Time.unscaledTime;
            _page = page; _sig = signature;
            PreviewRigMath.TextureSize(frame.width, frame.height, scale, out _w, out _h);
            _frameH = frame.height;
            if (!Rig.Ensure()) return false;
            FrameTimer.IgnoreCamera = Rig.Camera;      // the perf monitor does not count our render
            if (_driver == null)
            {
                try { _driver = Rig.Root.AddComponent<PreviewDriver>(); }
                catch (Exception ex) { Rig.Fail("driver: " + ex.GetType().Name + " " + ex.Message); return false; }
            }
            return true;
        }

        /// A point of the sample (metres from its base) in the frame's own units, for a label or a
        /// dot drawn over the image. False when it is behind the camera or there is no image.
        public static bool Project(Vector3 local, Rect frame, out float x, out float y)
        {
            x = 0f; y = 0f;
            Camera c = Rig.Camera;
            if (c == null || !Rig.HasTexture) return false;
            Vector3 s = c.WorldToScreenPoint(PreviewRig.Base + local);
            if (s.z <= 0f) return false;
            x = frame.x + s.x / Rig.Width * frame.width;
            y = frame.y + (1f - s.y / Rig.Height) * frame.height;
            return true;
        }

        public static void Shutdown()
        {
            _figure.Clear();
            _hands.Clear();
            _houses.Clear();
            Rig.Destroy();
            _driver = null;
            if (_groundMat != null) UnityEngine.Object.Destroy(_groundMat);
            if (_blockMat != null) UnityEngine.Object.Destroy(_blockMat);
            _groundMat = null; _blockMat = null;
            _built = false; _scene = null; _renderedPage = -1;
        }

        // --- the driver's tick (Update) --------------------------------------------------------

        internal static void Tick()
        {
            if (Rig.Failed) return;
            float now = Time.unscaledTime;
            try
            {
                if (PreviewRigMath.Closed(now, _asked))
                {
                    Rig.Release();            // the page closed: texture freed, sample hidden
                    _renderedPage = -1;
                    return;
                }
                bool sizeOk = Rig.HasTexture && Rig.Width == _w && Rig.Height == _h;
                bool have = sizeOk && _renderedPage == _page;
                if (!PreviewRigMath.RenderNeeded(have, _sig, _renderedSig, now, _renderedAt, PreviewRigMath.IdleInterval)) return;
                if (!sizeOk)
                {
                    if (!Rig.EnsureTexture(_w, _h)) return;
                    _renderedPage = -1;
                }
                if (!_built && !Build()) return;
                // nothing of ours exists for the game between renders: the sample is switched
                // on for Apply (the colliders are read) and the render, and off again
                _scene.SetActive(true);
                bool ok;
                try { Apply(_page); ok = Rig.Render(); }
                finally { _scene.SetActive(false); }
                if (!ok) return;
                _renderedPage = _page; _renderedSig = _sig; _renderedAt = now;
                if (!_loggedRender)
                {
                    _loggedRender = true;
                    if (PreviewRig.Log != null)
                        PreviewRig.Log("Preview: first live render, " + Rig.Width + "x" + Rig.Height + " px, page " + _page + ".");
                }
            }
            catch (Exception ex) { Rig.Fail("tick: " + ex.GetType().Name + " " + ex.Message); }
        }

        // --- building the sample ---------------------------------------------------------------

        private static Material MakeMaterial(Color c)
        {
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return null;
            Material m = new Material(shader);
            m.hideFlags = HideFlags.HideAndDontSave;
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            m.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            m.SetInt("_ZWrite", 1);
            m.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
            m.SetColor("_Color", c);
            return m;
        }

        private static GameObject Solid(string name, PrimitiveType shape, Material mat, Transform parent)
        {
            GameObject tmp = GameObject.CreatePrimitive(shape);
            Mesh mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(tmp);
            GameObject g = new GameObject(name);
            g.hideFlags = HideFlags.HideAndDontSave;
            g.layer = PreviewRig.Layer;
            g.transform.parent = parent;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        private static Vector3 V(float x, float y, float z) { return PreviewRig.Base + new Vector3(x, y, z); }

        private static Vector3[] PathLine(int n, float[] ux, float[] uy, float shiftUnits)
        {
            Vector3[] v = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float x, y, z;
                PreviewRigMath.PathWorld(ux[i] + shiftUnits, uy[i], out x, out y, out z);
                v[i] = V(x, y, z);
            }
            return v;
        }

        private static Transform SampleLight(float intensity)
        {
            GameObject g = new GameObject("SampleLight");
            g.hideFlags = HideFlags.HideAndDontSave;
            g.transform.SetParent(_scene.transform, false);
            Light l = g.AddComponent<Light>();
            l.type = LightType.Directional;
            l.renderMode = LightRenderMode.ForcePixel;
            l.intensity = intensity;
            l.color = Color.white;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << PreviewRig.Layer;
            return g.transform;
        }

        private static bool Build()
        {
            _groundMat = MakeMaterial(GroundFill);
            _blockMat = MakeMaterial(SceneryFill);
            if (_groundMat == null || _blockMat == null) { Rig.Fail("the shader Hidden/Internal-Colored is missing"); return false; }

            // parts are made inactive and switched on once their Target is set
            _scene = new GameObject("PreviewScene");
            _scene.hideFlags = HideFlags.HideAndDontSave;
            _scene.layer = PreviewRig.Layer;
            _scene.transform.parent = Rig.Root.transform;
            _scene.transform.position = PreviewRig.Base;
            _scene.SetActive(false);

            _ground = Solid("Ground", PrimitiveType.Quad, _groundMat, _scene.transform);
            _ground.transform.localPosition = new Vector3(0f, 0f, PreviewRigMath.GroundDepth * 0.5f - 6f);
            _ground.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _ground.transform.localScale = new Vector3(PreviewRigMath.GroundHalfW * 2f, PreviewRigMath.GroundDepth + 12f, 1f);
            _block = Solid("Scenery", PrimitiveType.Cube, _blockMat, _scene.transform);

            // WORLD: real colliders, the filters' distance and size taken from the sample's numbers
            _colliderRoot = new GameObject("SampleColliders");
            _colliderRoot.hideFlags = HideFlags.HideAndDontSave;
            _colliderRoot.layer = PreviewRig.Layer;
            _colliderRoot.transform.parent = _scene.transform;
            _colliderRoot.transform.localPosition = Vector3.zero;
            _sample = new Collider[ViewsPreviewMath.WorldShapes];
            for (int i = 0; i < _sample.Length; i++)
            {
                float cx, cy, cz, sx, sy, sz;
                PreviewRigMath.WorldShape(i, out cx, out cy, out cz, out sx, out sy, out sz);
                GameObject g = new GameObject(ShapeName(i));
                g.hideFlags = HideFlags.HideAndDontSave;
                g.layer = PreviewRig.Layer;
                g.transform.parent = _colliderRoot.transform;
                g.transform.localPosition = new Vector3(cx, cy, cz);
                if (i == PreviewRigMath.WorldSphere) { SphereCollider s = g.AddComponent<SphereCollider>(); s.radius = sx; _sample[i] = s; }
                else { BoxCollider b = g.AddComponent<BoxCollider>(); b.size = new Vector3(sx, sy, sz); _sample[i] = b; }
                _sample[i].isTrigger = ViewsPreviewMath.ShapeTrigger[i];
            }

            _draw = _scene.AddComponent<DebugDrawBehaviour>();
            _draw.Target = Rig.Camera;
            _draw.Sample = _sample;
            _draw.SampleDistance = ViewsPreviewMath.ShapeDistance;
            _draw.SampleLargest = ViewsPreviewMath.ShapeSize;

            // the run lines: the sample path, the runner's own line and the failed one, the extras
            _lines = _scene.AddComponent<RunLineBehaviour>();
            _lines.Target = Rig.Camera;
            _refLine = PathLine(ViewsPreviewMath.PathPoints, ViewsPreviewMath.PathX, ViewsPreviewMath.PathY, 0f);
            _ownLine = PathLine(ViewsPreviewMath.OwnPoints, ViewsPreviewMath.OwnX, ViewsPreviewMath.OwnY, 0f);
            _failLine = PathLine(ViewsPreviewMath.FailPoints, ViewsPreviewMath.FailX, ViewsPreviewMath.FailY, 0f);
            _extra = new Vector3[RunLineBehaviour.ExtraColours.Length][];
            for (int e = 0; e < _extra.Length; e++)
                _extra[e] = PathLine(ViewsPreviewMath.PathPoints, ViewsPreviewMath.PathX, ViewsPreviewMath.PathY, ViewsPreviewMath.ExtraShift(e));
            _lines.ReferenceLine = _refLine;
            _lines.ReferenceSpeeds = ViewsPreviewMath.PathSpeed;
            float lo, hi;
            SpeedRamp.Range(ViewsPreviewMath.PathSpeed, ViewsPreviewMath.PathPoints, out lo, out hi);
            _lines.SpeedMin = lo; _lines.SpeedMax = hi;
            _lines.CurrentLine = _ownLine;
            _lines.FailedLine = _failLine;
            for (int e = 0; e < _extra.Length; e++) { _lines.ExtraLine[e] = _extra[e]; _lines.ExtraCount[e] = ViewsPreviewMath.PathPoints; }

            // for the figure and the houses (all else here is unlit): from the viewer, so what
            // is looked at is lit in every view, and one from the side for its shape. At
            // 4 and 2 skin, shirt and cabin burnt out to white (live 2026-12-22, 11634c05); at
            // 1 and 0.5 it was too dark again; these were picked by eye in game (T-0979).
            _sun = SampleLight(1.6f);
            _side = SampleLight(0.8f);

            // the replay's sample: a built house and a blueprint beside the path, three event markers
            _replay = _scene.AddComponent<ReplayBehaviour>();
            _replay.Target = Rig.Camera;
            Attempt a = new Attempt();
            for (int k = 0; k < 2; k++)
            {
                float cx, cy, cz, sx, sy, sz;
                PreviewRigMath.ReplayHouse(k, out cx, out cy, out cz, out sx, out sy, out sz);
                RunBuilding b = new RunBuilding();
                b.T = 0f; b.State = k == 0 ? RunBuilding.Built : RunBuilding.Placed; b.Kind = "Sample";
                b.P = V(cx, cy, cz); b.Euler = new Vector3(0f, k == 0 ? 12f : -20f, 0f); b.Center = Vector3.zero; b.Size = new Vector3(sx, sy, sz);
                a.Buildings.Add(b);
            }
            string[] kinds = { RunAudit.Crafted, RunAudit.Story, RunAudit.Kill };
            for (int k = 0; k < kinds.Length; k++)
            {
                float x, y, z;
                PreviewRigMath.PathPoint(PreviewRigMath.ReplayEventAt[k], out x, out y, out z);
                RunEvent ev = new RunEvent();
                ev.T = k + 1f; ev.P = V(x, 0f, z); ev.Kind = kinds[k]; ev.Detail = "";
                a.Events.Add(ev);
            }
            _replay.SetSource(a);
            _replay.Modelled = new bool[2];

            _built = true;
            return true;
        }

        private static string ShapeName(int i)
        {
            return i == 1 ? "CaveTrigger_07" : i == 3 ? "WaterVolume" : "SampleCollider";
        }

        /// The names the page labels (null: none).
        public static string LabelName(int shape) { return shape == 1 || shape == 3 ? ShapeName(shape) : null; }

        /// The centre of world shape `i`, metres, for a label.
        public static Vector3 ShapeTop(int i)
        {
            float cx, cy, cz, sx, sy, sz;
            PreviewRigMath.WorldShape(i, out cx, out cy, out cz, out sx, out sy, out sz);
            return new Vector3(cx, cy * 2f, cz);
        }

        // --- putting the settings on the scene (before each render) --------------------------

        private static void Look(float px, float py, float pz, float tx, float ty, float tz)
        {
            Transform t = Rig.Camera.transform;
            t.position = V(px, py, pz);
            t.LookAt(V(tx, ty, tz));
        }

        private static void Apply(int page)
        {
            bool world = page == WorldPage, run = page == RunLinesPage, rep = page == ReplayPage;
            Rig.Wire = world && _wire;
            _colliderRoot.SetActive(world);
            _draw.enabled = world;
            _lines.enabled = run || rep;
            if (_figure.Root != null) _figure.Root.SetActive(false);   // PutGhost shows it
            if (_hands.Root != null) _hands.Root.SetActive(false);     // the first-person view shows them
            bool eye = rep && _replayLook != null && _replayLook.View == 1;
            Rig.Camera.fieldOfView = eye ? PreviewRigMath.FirstPersonFov : PreviewRigMath.Fov;
            Rig.Camera.nearClipPlane = eye ? PreviewRigMath.FirstPersonNear : PreviewRigMath.Near;
            _replay.enabled = rep;
            _houses.Hide();                          // ApplyReplay shows them

            // the ground stays out of a wireframe render (it would be a mesh of triangles)
            _ground.SetActive(!(world && _wire));
            _blockMat.SetColor("_Color", world && _wire ? SceneryEdge : SceneryFill);

            float px, py, pz, tx, ty, tz;
            if (world)
            {
                _block.SetActive(true);
                _block.transform.localPosition = new Vector3(PreviewRigMath.WorldBlock[0], PreviewRigMath.WorldBlock[1], PreviewRigMath.WorldBlock[2]);
                _block.transform.localScale = new Vector3(PreviewRigMath.WorldBlock[3], PreviewRigMath.WorldBlock[4], PreviewRigMath.WorldBlock[5]);
                _draw.ShowColliders = _colliders; _draw.ShowTriggers = _triggers;
                _draw.Exclude = _exclude; _draw.Radius = _radius; _draw.MaxSize = _limitOn ? _maxSize : 0f; _draw.Occlude = _occlude;
                _draw.RefreshNow();
                _lines.Show = false;
                PreviewRigMath.WorldView(out px, out py, out pz, out tx, out ty, out tz);
                Look(px, py, pz, tx, ty, tz);
            }
            else if (run)
            {
                RunLinesLook l = _runLook;
                float cx, cy, cz, sx, sy, sz;
                PreviewRigMath.RunBlock(out cx, out cy, out cz, out sx, out sy, out sz);
                _block.SetActive(true);
                _block.transform.localPosition = new Vector3(cx, cy, cz);
                _block.transform.localScale = new Vector3(sx, sy, sz);
                if (l != null) ApplyRunLines(l);
                PreviewRigMath.RunLinesView(out px, out py, out pz, out tx, out ty, out tz);
                Look(px, py, pz, tx, ty, tz);
            }
            else
            {
                ReplayLook l = _replayLook;
                _block.SetActive(false);
                if (l != null) ApplyReplay(l);
                float pitch, yaw;
                PreviewRigMath.ReplayView(l != null ? l.View : 0, out px, out py, out pz, out pitch, out yaw);
                Transform t = Rig.Camera.transform;
                t.position = V(px, py, pz);
                t.rotation = Quaternion.Euler(pitch, yaw, 0f);
                if (eye) PutHands(t.position, yaw);
            }
            Quaternion view = Rig.Camera.transform.rotation;
            _sun.rotation = view * Quaternion.Euler(15f, 20f, 0f);
            _side.rotation = view * Quaternion.Euler(35f, -70f, 0f);
        }

        private static void ApplyRunLines(RunLinesLook l)
        {
            RunLineBehaviour r = _lines;
            float op = l.On ? l.Opacity : 0.15f;
            r.Show = true;
            r.Opacity = op; r.ReferenceOpacity = op; r.ExtraOpacity = op; r.GhostOpacity = 1f;
            r.ScaleOverride = PreviewRigMath.LineScale(_h, _frameH);
            r.Width = l.WidthPx; r.Behind = l.Behind;
            r.BySpeed = l.BySpeed;
            int first, last;
            ViewsPreviewMath.AheadRange(ViewsPreviewMath.PathPoints, ViewsPreviewMath.GhostAt, ViewsPreviewMath.PathSeconds, l.AheadSeconds, l.AheadOn, out first, out last);
            r.ReferenceStart = first; r.ReferenceCount = last + 1;
            r.CurrentCount = ViewsPreviewMath.OwnShown(l.LiveLine, l.KeepDone);
            r.FailedCount = l.KeepFailed ? ViewsPreviewMath.FailPoints : 0;
            r.ExtraN = l.Extras < RunLineBehaviour.ExtraColours.Length ? l.Extras : RunLineBehaviour.ExtraColours.Length;
            r.PathCount = 0;
            PutGhost(r, l.Ghost, l.Figure);
        }

        private static void ApplyReplay(ReplayLook l)
        {
            RunLineBehaviour r = _lines;
            float op = l.Opacity;
            r.Show = true;
            r.Opacity = op; r.ReferenceOpacity = op; r.ExtraOpacity = op; r.GhostOpacity = op;
            r.ScaleOverride = PreviewRigMath.LineScale(_h, _frameH);
            r.Width = 3f; r.Behind = RunLineBehaviour.BehindHidden; r.BySpeed = false;
            r.ReferenceStart = 0; r.ReferenceCount = ViewsPreviewMath.PathPoints;
            r.CurrentCount = 0; r.FailedCount = 0; r.ExtraN = 0; r.PathCount = 0;
            PutGhost(r, l.View != 1, l.Figure);     // first person: the camera is the ghost
            ReplayBehaviour b = _replay;
            if (l.Buildings) _houses.Show(_scene.transform, op, b.Modelled);
            b.ShowBuildings = l.Buildings; b.ShowMarkers = l.Events; b.Opacity = op;
        }

        // Solid whatever the opacity, as in the replay itself (PracticeRunModule.TickArms: the
        // runner's own arms are never tinted).
        private static void PutHands(Vector3 at, float yaw)
        {
            _hands.Ensure(_scene.transform);
            _hands.Root.transform.position = at;
            _hands.Root.transform.rotation = Quaternion.Euler(0f, yaw + PreviewRigMath.HandTurn, 0f);
            _hands.Root.transform.localScale = Vector3.one * PreviewRigMath.FigureScale;
            _hands.Root.SetActive(true);
        }

        private static void PutGhost(RunLineBehaviour r, bool on, bool figure)
        {
            float x, y, z;
            PreviewRigMath.PathPoint(ViewsPreviewMath.GhostAt, out x, out y, out z);
            r.HasGhost = on && !figure;
            r.GhostPosition = V(x, 0f, z);
            r.DrawFigure = false;
            r.FigureCount = 0;
            if (!on || !figure) return;
            _figure.Ensure(_scene.transform);
            _figure.Root.transform.position = r.GhostPosition;
            _figure.Root.transform.rotation = Quaternion.Euler(0f, PreviewRigMath.GhostYaw(), 0f);
            _figure.Root.transform.localScale = Vector3.one * PreviewRigMath.FigureScale;
            _figure.Opacity(r.GhostOpacity);
            _figure.Root.SetActive(true);
        }
    }

    /// On the rig's root: runs the scene's tick (render when asked, release when closed).
    public sealed class PreviewDriver : MonoBehaviour
    {
        private void Update()
        {
            try { PreviewScene.Tick(); }
            catch (Exception ex) { Lifecycle.Fail("PreviewDriver.Update", ex); }
        }
    }
}
