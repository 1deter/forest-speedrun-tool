using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The PREVIEW frame of Views' pages (T-0763 stage 2; mock
    // docs/mocks/T-0712-views.html rev 4: a sample scene that follows each
    // change at once, as Edit HUD's live view does).
    //
    // Stage 3 (the author's call, 2026-12-17): the preview is the REAL drawing code -
    // Game/DebugViews' collider and run-line drawing, Game/ReplayDraw's buildings and
    // markers - rendered by our own camera into a RenderTexture (Core/PreviewRig,
    // Game/PreviewScene) and drawn in the frame; only the checkpoint dot, the labels
    // over it and the shape names are drawn here (they are menu-style text in the
    // game as well, T-0384). Each page tells the scene its settings and a signature of
    // them (Data/PreviewRigMath) and the scene renders when it changed.
    //
    // The 2D sample below is the FALLBACK, drawn when the live preview is off for the
    // session (a failure, logged once with "Preview:"): a flat sample scene with the
    // same colours (the very constants the world drawing uses), the same width setting
    // (1080p pixels -> menu units), the same opacity, the same faint share behind
    // scenery, the same speed ramp (Data/SpeedRamp) and the same checkpoint choice
    // (Data/MarkSpec). Its geometry is a fixed sample (Data/ViewsPreviewMath).
    // The ghost's FIGURE there is a flat stand-in (DrawFigure); in the live preview it is
    // the player's own model (Game/FigureModel, T-0979), or a stand-in with no player.
    //
    // The 2D one is drawn in two passes: the shapes as one GL triangle batch (PreviewCanvas), then
    // the texts over it (a text draw cannot sit inside an open GL batch).
    // ------------------------------------------------------------------

    /// GL triangles into a frame of the menu, in the frame's own units (0..w, 0..h),
    /// clipped to it. The window's scale and offsets are as the Map tab draws its overlay.
    public static class PreviewCanvas
    {
        private static Material _mat;
        private static bool _on;
        private static float _ox, _oy, _k, _sh, _w, _h;
        // Strip scratch: the offset points of a ribbon (no allocation per frame).
        private const int StripMax = 64;
        private static readonly float[] Lx = new float[StripMax], Ly = new float[StripMax], Rx = new float[StripMax], Ry = new float[StripMax];

        public static float Width { get { return _w; } }
        public static float Height { get { return _h; } }

        /// Opens a batch in `frame` (window units); false when this is not a Repaint or the
        /// shader is missing (the frame stays empty).
        public static bool Begin(Rect frame)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return false;
            if (_mat == null)
            {
                Shader shader = Shader.Find("Hidden/Internal-Colored");
                if (shader == null) return false;
                _mat = new Material(shader);
                _mat.hideFlags = HideFlags.HideAndDontSave;
                _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                _mat.SetInt("_ZWrite", 0);
                _mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            _k = WinPx.K;
            Vector2 o = UiKit.Unclip(WinPx.Px(frame).position);
            _ox = o.x; _oy = o.y; _sh = Screen.height;
            _w = frame.width; _h = frame.height;
            GL.PushMatrix();
            _mat.SetPass(0);
            GL.LoadPixelMatrix();
            GL.Begin(GL.TRIANGLES);
            _on = true;
            return true;
        }

        public static void End()
        {
            if (!_on) return;
            _on = false;
            GL.End();
            GL.PopMatrix();
        }

        private static void V(float x, float y)
        {
            GL.Vertex3(_ox + x * _k, _sh - (_oy + y * _k), 0f);
        }

        private static float Cx(float x) { return x < 0f ? 0f : x > _w ? _w : x; }
        private static float Cy(float y) { return y < 0f ? 0f : y > _h ? _h : y; }

        public static void Fill(float x, float y, float w, float h, Color c)
        {
            float x0 = Cx(x), y0 = Cy(y), x1 = Cx(x + w), y1 = Cy(y + h);
            if (x1 <= x0 || y1 <= y0 || c.a <= 0f) return;
            GL.Color(c);
            V(x0, y0); V(x1, y0); V(x1, y1);
            V(x0, y0); V(x1, y1); V(x0, y1);
        }

        /// A rectangle's outline `t` thick, inside the rect.
        public static void Outline(float x, float y, float w, float h, float t, Color c)
        {
            Fill(x, y, w, t, c); Fill(x, y + h - t, w, t, c);
            Fill(x, y + t, t, h - 2f * t, c); Fill(x + w - t, y + t, t, h - 2f * t, c);
        }

        /// A convex quad.
        public static void Quad(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color col)
        {
            if (col.a <= 0f) return;
            GL.Color(col);
            V(Cx(ax), Cy(ay)); V(Cx(bx), Cy(by)); V(Cx(cx), Cy(cy));
            V(Cx(ax), Cy(ay)); V(Cx(cx), Cy(cy)); V(Cx(dx), Cy(dy));
        }

        /// One straight line `w` wide (square ends), clipped to the frame.
        public static void Line(float ax, float ay, float bx, float by, float w, Color c)
        {
            if (c.a <= 0f) return;
            if (!MapGeometry.ClipSegment(ref ax, ref ay, ref bx, ref by, 0f, 0f, _w, _h)) return;
            float dx = bx - ax, dy = by - ay;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f) return;
            float nx = -dy / len * w * 0.5f, ny = dx / len * w * 0.5f;
            GL.Color(c);
            V(ax + nx, ay + ny); V(bx + nx, by + ny); V(bx - nx, by - ny);
            V(ax + nx, ay + ny); V(bx - nx, by - ny); V(ax - nx, ay - ny);
        }

        public static void Disc(float cx, float cy, float r, Color c)
        {
            if (c.a <= 0f || r <= 0f) return;
            GL.Color(c);
            const int n = 14;
            float px = cx + r, py = cy;
            for (int i = 1; i <= n; i++)
            {
                float a = i * (Mathf.PI * 2f / n);
                float x = cx + Mathf.Cos(a) * r, y = cy + Mathf.Sin(a) * r;
                V(Cx(cx), Cy(cy)); V(Cx(px), Cy(py)); V(Cx(x), Cy(y));
                px = x; py = y;
            }
        }

        /// Sets up a ribbon along `n` points (frame units, shifted by `shiftX`), `w` wide, with
        /// shared corners so a piece with alpha has no brighter joints (as the world's mesh).
        public static int Strip(float[] xs, float[] ys, int from, int n, float shiftX, float w)
        {
            if (n > StripMax) n = StripMax;
            float hw = w * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int a = i > 0 ? i - 1 : i, b = i < n - 1 ? i + 1 : i;
                float dx = (xs[from + b] - xs[from + a]) * _w, dy = (ys[from + b] - ys[from + a]) * _h;
                float len = Mathf.Sqrt(dx * dx + dy * dy);
                if (len < 0.0001f) { dx = 0f; dy = -1f; len = 1f; }
                float nx = -dy / len * hw, ny = dx / len * hw;
                float px = xs[from + i] * _w + shiftX * _w, py = ys[from + i] * _h;
                Lx[i] = px + nx; Ly[i] = py + ny; Rx[i] = px - nx; Ry[i] = py - ny;
            }
            return n;
        }

        /// The piece i..i+1 of the last Strip.
        public static void StripPiece(int i, Color c)
        {
            if (c.a <= 0f) return;
            Quad(Lx[i], Ly[i], Lx[i + 1], Ly[i + 1], Rx[i + 1], Ry[i + 1], Rx[i], Ry[i], c);
        }
    }

    public static class ViewsPreview
    {
        private static readonly Color GroundFill = new Color(0.078f, 0.094f, 0.078f, 1f);
        private static readonly Color GroundEdge = new Color(0.165f, 0.2f, 0.165f, 1f);
        private static readonly Color SceneryFill = new Color(0.11f, 0.13f, 0.11f, 1f);
        private static readonly Color SceneryEdge = new Color(0.184f, 0.227f, 0.184f, 1f);
        private static readonly Color Label = new Color(1f, 1f, 1f, 0.78f);
        private static readonly GUIContent _probe = new GUIContent("");   // a label line measured (no allocation per frame)
        private static readonly Color Caption = new Color(1f, 1f, 1f, 0.45f);
        private const int TextSize = 10;

        /// The frame behind a preview: the near-black box with its hairline edge.
        public static void Backdrop(Rect r)
        {
            MenuRows.Fill(r, new Color(0.051f, 0.059f, 0.051f, 1f));
            MenuRows.Frame(r, MenuRows.Line);
        }

        private static void Ground()
        {
            float w = PreviewCanvas.Width, h = PreviewCanvas.Height;
            PreviewCanvas.Quad(0f, h, w, h, w * 0.70f, h * 0.40f, w * 0.32f, h * 0.40f, GroundFill);
            PreviewCanvas.Fill(w * 0.32f, h * 0.40f, w * 0.38f, 1f, GroundEdge);
        }

        private static void Block(float[] r, int at, bool wire)
        {
            float w = PreviewCanvas.Width, h = PreviewCanvas.Height;
            float x = r[at] * w, y = r[at + 1] * h, bw = r[at + 2] * w, bh = r[at + 3] * h;
            if (!wire) PreviewCanvas.Fill(x, y, bw, bh, SceneryFill);
            PreviewCanvas.Outline(x, y, bw, bh, 1f, SceneryEdge);
        }

        private static Color Alpha(Color c, float a) { c.a *= Mathf.Clamp01(a); return c; }

        // --- WORLD ----------------------------------------------------------------------------

        private static readonly float[] WorldScenery = { 0.61f, 0.46f, 0.22f, 0.38f };   // over half the trigger (T-0833)
        private static readonly string[] ShapeNames = { null, "CaveTrigger_07", null, "WaterVolume", null };

        /// Colliders (green) and triggers (orange) as the world drawing colours them, the scenery
        /// hiding what is behind it unless "behind scenery" is SHOWN, the draw distance and the size
        /// limit keeping or dropping the sample shapes, WIREFRAME outlining the scenery.
        public static void World(Rect frame, bool colliders, bool triggers, bool wire, bool occlude, float radius, bool limitOn, float maxSize, string[] exclude)
        {
            Backdrop(frame);
            PreviewScene.SetWorld(colliders, triggers, wire, occlude, radius, limitOn, maxSize, exclude);
            PreviewRigMath.Signature sg = PreviewRigMath.Signature.Start(PreviewScene.WorldPage);
            sg.Add(colliders); sg.Add(triggers); sg.Add(wire); sg.Add(occlude); sg.Add(radius); sg.Add(limitOn); sg.Add(maxSize);
            if (exclude != null) for (int i = 0; i < exclude.Length; i++) sg.Add(exclude[i] == null ? 0 : exclude[i].GetHashCode());
            if (Live(PreviewScene.WorldPage, frame, sg.Value))
            {
                for (int i = 0; i < ViewsPreviewMath.WorldShapes; i++)
                {
                    string name = PreviewScene.LabelName(i);
                    float lx, ly;
                    if (name == null || !ViewsPreviewMath.WorldShown(i, colliders, triggers, radius, limitOn, maxSize)) continue;
                    if (!PreviewScene.Project(PreviewScene.ShapeTop(i), frame, out lx, out ly)) continue;
                    MenuRows.Text(new Rect(lx, ly - 14f, 150f, 14f), name, TextSize, TextAnchor.MiddleLeft,
                        ViewsPreviewMath.ShapeTrigger[i] ? DebugDrawBehaviour.TriggerColour : Label, false);
                }
                Caption_(frame, "A sample scene, drawn by the real code");
                return;
            }
            World2D(frame, colliders, triggers, wire, occlude, radius, limitOn, maxSize);
        }

        /// The live image of `page` in `frame` (nothing yet for the first frame or two): false when the
        /// live preview is off and the page draws its flat sample.
        private static bool Live(int page, Rect frame, int signature)
        {
            if (!PreviewScene.Request(page, frame, WinPx.K, signature)) return false;
            Texture t = PreviewScene.Image(page);
            if (t != null && MenuRows.Repaint) WinPx.DrawTexture(frame, t);
            return true;
        }

        private static void World2D(Rect frame, bool colliders, bool triggers, bool wire, bool occlude, float radius, bool limitOn, float maxSize)
        {
            if (!PreviewCanvas.Begin(frame)) return;
            Ground();
            float w = PreviewCanvas.Width, h = PreviewCanvas.Height;
            if (!occlude) Block(WorldScenery, 0, wire);
            for (int i = 0; i < ViewsPreviewMath.WorldShapes; i++)
            {
                if (!ViewsPreviewMath.WorldShown(i, colliders, triggers, radius, limitOn, maxSize)) continue;
                float x = ViewsPreviewMath.ShapeRect[i * 4] * w, y = ViewsPreviewMath.ShapeRect[i * 4 + 1] * h;
                float bw = ViewsPreviewMath.ShapeRect[i * 4 + 2] * w, bh = ViewsPreviewMath.ShapeRect[i * 4 + 3] * h;
                Color c = ViewsPreviewMath.ShapeTrigger[i] ? DebugDrawBehaviour.TriggerColour : DebugDrawBehaviour.SolidColour;
                // a box wire: the front face, the back face shifted up and right, the four edges
                float d = Mathf.Min(bw, bh) * 0.22f;
                PreviewCanvas.Outline(x, y + d, bw - d, bh - d, 1.5f, c);
                PreviewCanvas.Outline(x + d, y, bw - d, bh - d, 1.5f, Alpha(c, 0.7f));
                PreviewCanvas.Line(x, y + d, x + d, y, 1.5f, Alpha(c, 0.7f));
                PreviewCanvas.Line(x + bw - d, y + d, x + bw, y, 1.5f, Alpha(c, 0.7f));
                PreviewCanvas.Line(x, y + bh, x + d, y + bh - d, 1.5f, Alpha(c, 0.7f));
                PreviewCanvas.Line(x + bw - d, y + bh, x + bw, y + bh - d, 1.5f, Alpha(c, 0.7f));
            }
            if (occlude) Block(WorldScenery, 0, wire);
            PreviewCanvas.End();
            for (int i = 0; i < ViewsPreviewMath.WorldShapes; i++)
            {
                if (ShapeNames[i] == null || !ViewsPreviewMath.WorldShown(i, colliders, triggers, radius, limitOn, maxSize)) continue;
                float x = frame.x + ViewsPreviewMath.ShapeRect[i * 4] * frame.width, y = frame.y + ViewsPreviewMath.ShapeRect[i * 4 + 1] * frame.height;
                MenuRows.Text(new Rect(x, y - 16f, 150f, 14f), ShapeNames[i], TextSize, TextAnchor.MiddleLeft,
                    ViewsPreviewMath.ShapeTrigger[i] ? DebugDrawBehaviour.TriggerColour : Label, false);
            }
            Caption_(frame, "A sample scene");
        }

        private static void Caption_(Rect frame, string text)
        {
            MenuRows.Text(new Rect(frame.x + 8f, frame.yMax - 18f, frame.width - 16f, 14f), text, TextSize, TextAnchor.MiddleLeft, Caption, false);
        }

        // --- RUN LINES ------------------------------------------------------------------------

        /// The compared line (blue, or along its length by speed), this run's line (yellow), the red
        /// one, the extra lines, the ghost and the checkpoint dots and labels, behind the sample
        /// scenery as the setting says, at the width and opacity set.
        public static void RunLines(Rect frame, RunLinesLook look)
        {
            Backdrop(frame);
            PreviewScene.SetRunLook(look);
            PreviewRigMath.Signature sg = PreviewRigMath.Signature.Start(PreviewScene.RunLinesPage);
            sg.Add(look.Opacity); sg.Add(look.WidthPx); sg.Add(look.Behind); sg.Add(look.LiveLine); sg.Add(look.KeepDone);
            sg.Add(look.KeepFailed); sg.Add(look.BySpeed); sg.Add(look.AheadOn); sg.Add(look.AheadSeconds); sg.Add(look.Ghost);
            sg.Add(look.Figure); sg.Add(look.Extras); sg.Add(look.On);
            if (Live(PreviewScene.RunLinesPage, frame, sg.Value))
            {
                // the checkpoint dot and its label are menu-style drawing in the game too (T-0384)
                int first, last;
                ViewsPreviewMath.AheadRange(ViewsPreviewMath.PathPoints, ViewsPreviewMath.GhostAt, ViewsPreviewMath.PathSeconds, look.AheadSeconds, look.AheadOn, out first, out last);
                int ck = ViewsPreviewMath.CheckAt;
                float cx, cy, cz, dx, dy;
                PreviewRigMath.PathPoint(ck, out cx, out cy, out cz);
                if (look.Marks > 0 && ck >= first && ck <= last && PreviewScene.Project(new Vector3(cx, cy, cz), frame, out dx, out dy))
                {
                    float op = look.On ? look.Opacity : 0.15f;
                    if (PreviewCanvas.Begin(frame))
                    {
                        PreviewCanvas.Disc(dx - frame.x, dy - frame.y, 6.5f, Alpha(Color.black, 0.85f * op));
                        PreviewCanvas.Disc(dx - frame.x, dy - frame.y, 4.5f, Alpha(Color.white, op));
                        PreviewCanvas.End();
                    }
                    if (look.Marks == 2 && look.LabelLines != null)
                    {
                        float lx = dx + 10f, ly = dy - 8f;
                        // the ghost (figure or marker, both DefaultHeight tall) stands near the dot: the label goes right of it where they would meet
                        if (look.Ghost)
                        {
                            float gx, gz, fx, fy, hx, hy, gyy;
                            PreviewRigMath.PathPoint(ViewsPreviewMath.GhostAt, out gx, out gyy, out gz);
                            if (PreviewScene.Project(new Vector3(gx, 0f, gz), frame, out fx, out fy)
                                && PreviewScene.Project(new Vector3(gx, ReplayCamera.DefaultHeight, gz), frame, out hx, out hy))
                            {
                                float half = Mathf.Abs(fy - hy) * 0.3f, lw = 0f;
                                for (int i = 0; i < look.LabelLines.Count; i++) { _probe.text = look.LabelLines[i]; lw = Mathf.Max(lw, MenuRows.Width(_probe, TextSize, false)); }
                                lx = ViewsPreviewMath.LabelClear(lx, ly, lw, look.LabelLines.Count * 13f, fx - half, Mathf.Min(fy, hy), fx + half, Mathf.Max(fy, hy), 4f);
                            }
                        }
                        for (int i = 0; i < look.LabelLines.Count; i++)
                            MenuRows.Text(new Rect(lx, ly + i * 13f, frame.xMax - lx - 2f, 13f), look.LabelLines[i], TextSize, TextAnchor.MiddleLeft, Alpha(Label, op + 0.2f), false);
                    }
                }
                Caption_(frame, look.On ? "A sample scene, the line behind a block" : "Run lines are off");
                return;
            }
            RunLines2D(frame, look);
        }

        private static void RunLines2D(Rect frame, RunLinesLook look)
        {
            if (!PreviewCanvas.Begin(frame)) return;
            Ground();
            float w = PreviewCanvas.Width, h = PreviewCanvas.Height;
            Block(ViewsPreviewMath.Scenery, 0, false);
            float lw = ViewsPreviewMath.WidthUnits(look.WidthPx);
            float op = look.On ? look.Opacity : 0.15f;
            float[] px = ViewsPreviewMath.PathX, py = ViewsPreviewMath.PathY;
            int first, last;
            ViewsPreviewMath.AheadRange(ViewsPreviewMath.PathPoints, ViewsPreviewMath.GhostAt, ViewsPreviewMath.PathSeconds, look.AheadSeconds, look.AheadOn, out first, out last);

            // the extra lines: the compared line's shape, shifted, each in its own colour
            int extras = look.Extras < RunLineBehaviour.ExtraColours.Length ? look.Extras : RunLineBehaviour.ExtraColours.Length;
            for (int e = 0; e < extras; e++)
            {
                int n = PreviewCanvas.Strip(px, py, 0, ViewsPreviewMath.PathPoints, ViewsPreviewMath.ExtraShift(e), lw);
                Color c = RunLineBehaviour.ExtraColours[e];
                for (int i = 0; i + 1 < n; i++)
                    PreviewCanvas.StripPiece(i, Alpha(c, ViewsPreviewMath.LineAlpha(op, ViewsPreviewMath.BehindScenery(px[i], py[i], px[i + 1], py[i + 1]), look.Behind, RunLineBehaviour.FaintShare)));
            }

            // the compared line
            {
                int n = PreviewCanvas.Strip(px, py, 0, ViewsPreviewMath.PathPoints, 0f, lw);
                for (int i = first; i < last && i + 1 < n; i++)
                {
                    Color c = RunLineBehaviour.ReferenceColour;
                    if (look.BySpeed)
                    {
                        float r, g, b;
                        SpeedRamp.Colour(ViewsPreviewMath.PathBucket[i], out r, out g, out b);
                        c = new Color(r, g, b, c.a);
                    }
                    PreviewCanvas.StripPiece(i, Alpha(c, ViewsPreviewMath.LineAlpha(op, ViewsPreviewMath.BehindScenery(px[i], py[i], px[i + 1], py[i + 1]), look.Behind, RunLineBehaviour.FaintShare)));
                }
            }

            // the last run that failed (red) and this run's own line (yellow)
            if (look.KeepFailed)
            {
                int n = PreviewCanvas.Strip(ViewsPreviewMath.FailX, ViewsPreviewMath.FailY, 0, ViewsPreviewMath.FailPoints, 0f, lw);
                for (int i = 0; i + 1 < n; i++) PreviewCanvas.StripPiece(i, Alpha(RunLineBehaviour.FailedColour, op));
            }
            int own = ViewsPreviewMath.OwnShown(look.LiveLine, look.KeepDone);
            if (own > 1)
            {
                int n = PreviewCanvas.Strip(ViewsPreviewMath.OwnX, ViewsPreviewMath.OwnY, 0, own, 0f, lw);
                for (int i = 0; i + 1 < n; i++) PreviewCanvas.StripPiece(i, Alpha(RunLineBehaviour.CurrentColour, op));
            }

            // checkpoint dot, the ghost
            int ck = ViewsPreviewMath.CheckAt;
            if (look.Marks > 0 && ck >= first && ck <= last)
                PreviewCanvas.Disc(px[ck] * w, py[ck] * h, 4.5f, Alpha(Color.white, op));
            if (look.Ghost)
                PreviewCanvas.Disc(px[ViewsPreviewMath.GhostAt] * w, py[ViewsPreviewMath.GhostAt] * h, 3.5f + lw * 0.5f, RunLineBehaviour.GhostColour);
            PreviewCanvas.End();

            if (look.Marks == 2 && look.LabelLines != null && ck >= first && ck <= last)
            {
                float lx = frame.x + px[ck] * w + 10f, ly = frame.y + py[ck] * h - 8f;
                for (int i = 0; i < look.LabelLines.Count; i++)
                    MenuRows.Text(new Rect(lx, ly + i * 13f, frame.xMax - lx - 2f, 13f), look.LabelLines[i], TextSize, TextAnchor.MiddleLeft, Alpha(Label, op + 0.2f), false);
            }
            Caption_(frame, look.On ? "A sample scene, the line behind a block" : "Run lines are off");
        }

        // --- REPLAY ---------------------------------------------------------------------------

        private static readonly float[] ReplayHouse = { 0.64f, 0.46f, 0.24f, 0.22f };

        /// The replay's camera (the ghost's size and place by view), the ghost's look, the opacity it
        /// shares with the buildings and markers, the buildings and the event markers.
        public static void Replay(Rect frame, ReplayLook look)
        {
            Backdrop(frame);
            PreviewScene.SetReplayLook(look);
            PreviewRigMath.Signature sg = PreviewRigMath.Signature.Start(PreviewScene.ReplayPage);
            sg.Add(look.View); sg.Add(look.Figure); sg.Add(look.Buildings); sg.Add(look.Events); sg.Add(look.Line); sg.Add(look.Opacity);
            if (Live(PreviewScene.ReplayPage, frame, sg.Value))
            {
                Caption_(frame, look.View == ReplayLook.FirstPerson ? "First person: the camera is the ghost"
                              : look.Figure && !PreviewScene.FigureReal ? "A sample scene (the figure is a stand-in)"
                              : "A sample scene, drawn by the real code");
                return;
            }
            Replay2D(frame, look);
        }

        private static void Replay2D(Rect frame, ReplayLook look)
        {
            if (!PreviewCanvas.Begin(frame)) return;
            Ground();
            float w = PreviewCanvas.Width, h = PreviewCanvas.Height;
            float[] px = ViewsPreviewMath.PathX, py = ViewsPreviewMath.PathY;
            if (look.Buildings)
            {
                float x = ReplayHouse[0] * w, y = ReplayHouse[1] * h, bw = ReplayHouse[2] * w, bh = ReplayHouse[3] * h;
                PreviewCanvas.Fill(x, y, bw, bh, Alpha(ReplayBehaviour.BuiltColour, 0.5f));
                PreviewCanvas.Outline(x, y, bw, bh, 1.5f, ReplayBehaviour.BuiltColour);
                PreviewCanvas.Quad(x - 6f, y, x + bw * 0.5f, y - bh * 0.4f, x + bw * 0.5f, y - bh * 0.4f, x + bw + 6f, y, Alpha(ReplayBehaviour.BuiltColour, 0.7f));
                PreviewCanvas.Outline(x - 60f, y + bh * 0.45f, 36f, bh * 0.55f, 1.5f, Alpha(ReplayBehaviour.PlacedColour, look.Opacity));
            }
            // the comparison line under the ghost, faint
            if (look.Line)
            {
                int n = PreviewCanvas.Strip(px, py, 0, ViewsPreviewMath.PathPoints, 0f, 2.5f);
                for (int i = 0; i + 1 < n; i++) PreviewCanvas.StripPiece(i, Alpha(RunLineBehaviour.ReferenceColour, look.Opacity * 0.6f));
            }
            if (look.Events)
            {
                PreviewCanvas.Disc(px[6] * w, py[6] * h, 4f, Alpha(ReplayBehaviour.GroupColour("items"), look.Opacity));
                PreviewCanvas.Disc(px[14] * w, py[14] * h, 4f, Alpha(ReplayBehaviour.GroupColour("progress"), look.Opacity));
                PreviewCanvas.Disc(px[21] * w, py[21] * h, 4f, Alpha(ReplayBehaviour.GroupColour("fights"), look.Opacity));
            }
            float fx, fy, fs; bool shown;
            ViewsPreviewMath.ReplayFigure(look.View, out fx, out fy, out fs, out shown);
            if (shown)
            {
                if (look.Figure) DrawFigure(fx * w, fy * h, fs, new Color(0.91f, 0.91f, 0.91f, 1f));   // solid, as in a replay
                else DrawMarker(fx * w, fy * h - 8f * fs, fs, Alpha(RunLineBehaviour.GhostColour, look.Opacity));
            }
            PreviewCanvas.End();
            Caption_(frame, shown ? "A sample scene (the figure is a stand-in)" : "First person: the camera is the ghost");
        }

        /// The ghost as a marker: a disc and the way it faces.
        private static void DrawMarker(float x, float y, float scale, Color c)
        {
            float r = 7f * scale;
            PreviewCanvas.Disc(x, y, r, c);
            PreviewCanvas.Quad(x - r * 0.6f, y - r * 1.0f, x + r * 0.6f, y - r * 1.0f, x, y - r * 1.9f, x, y - r * 1.9f, c);
        }

        /// The ghost's figure as a flat stand-in (head, body, arms, legs) at a scale of the
        /// sample's size: this sample is lines and fills only. `x`, `y` are the feet.
        private static void DrawFigure(float x, float y, float scale, Color c)
        {
            float s = scale * 0.8f;
            PreviewCanvas.Disc(x, y - 74f * s, 9f * s, c);
            PreviewCanvas.Fill(x - 11f * s, y - 63f * s, 22f * s, 34f * s, c);
            PreviewCanvas.Fill(x - 19f * s, y - 61f * s, 7f * s, 30f * s, c);
            PreviewCanvas.Fill(x + 12f * s, y - 61f * s, 7f * s, 30f * s, c);
            PreviewCanvas.Fill(x - 10f * s, y - 29f * s, 9f * s, 30f * s, c);
            PreviewCanvas.Fill(x + 1f * s, y - 29f * s, 9f * s, 30f * s, c);
        }
    }
}
