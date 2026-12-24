using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The pure part of the PREVIEW rig (T-0763 stage 3): the real drawing code renders a
    // fixed sample scene into a small RenderTexture (Core/PreviewRig, Game/PreviewScene);
    // what is decided here - how big the texture is, when a render is needed, a settings
    // signature, where the sample sits and where the camera stands - has no engine in it.
    // The scene is a metre-scale sample: x right, y up, z away from the viewer, built around
    // a base point far from the world (PreviewRig.BaseY); the numbers below are relative to it.
    // ------------------------------------------------------------------
    public static class PreviewRigMath
    {
        // --- the texture ------------------------------------------------------------------
        public const int MinPx = 64, MaxPx = 1024;

        /// The texture's size in pixels for a frame `frameW` x `frameH` window units drawn at
        /// scale `k` (device pixels per unit): the frame's own pixels, clamped, whole numbers.
        public static void TextureSize(float frameW, float frameH, float k, out int w, out int h)
        {
            if (k <= 0f) k = 1f;
            w = Clamp((int)Math.Round(frameW * k));
            h = Clamp((int)Math.Round(frameH * k));
        }

        private static int Clamp(int v) { return v < MinPx ? MinPx : v > MaxPx ? MaxPx : v; }

        // --- the line sizes in the sample ------------------------------------------------------

        /// Texture pixels per setting pixel for the run lines in the preview: the same size the
        /// 2D sample gave (a setting pixel on a 1080p screen is 800/1080 menu unit, a unit is
        /// `texH / frameUnitsH` texture pixels), so the width, outline, soft edge and point
        /// spacing show at the size they have on screen relative to the sample.
        public static float LineScale(float texH, float frameUnitsH)
        {
            if (frameUnitsH <= 0f) frameUnitsH = 1f;
            return texH / frameUnitsH * 800f / 1080f;
        }

        // --- when to render ---------------------------------------------------------------

        /// The low fixed rate: seconds between renders when nothing changed (it keeps the picture
        /// right after a lost texture or a changed screen).
        public const float IdleInterval = 1f;

        /// A render is needed when there is none yet, a setting changed (the signature), or the
        /// idle interval has passed.
        public static bool RenderNeeded(bool haveImage, int signature, int lastSignature, float now, float lastAt, float interval)
        {
            if (!haveImage) return true;
            if (signature != lastSignature) return true;
            return now - lastAt >= interval;
        }

        /// The preview counts as closed when it has not been asked for for this long (seconds).
        public const float CloseAfter = 1.5f;

        public static bool Closed(float now, float lastAsked) { return now - lastAsked > CloseAfter; }

        // --- a signature of the settings a scene shows ----------------------------------------

        /// A cheap hash of the values a preview reads; equal values give an equal signature,
        /// a changed one almost surely a different one. No allocation.
        public struct Signature
        {
            private int _h;

            public static Signature Start(int page) { Signature s; s._h = 17 + page * 31; return s; }
            public void Add(int v) { unchecked { _h = (_h ^ v) * 16777619; } }
            public void Add(bool v) { Add(v ? 1 : 0); }
            public void Add(float v) { Add((int)Math.Round(v * 1000f)); }
            public int Value { get { return _h; } }
        }

        // --- the sample scene (metres; x right, z away) -------------------------------------------

        /// Where the sample's ground ends and the viewer stands (the rig's base is the origin).
        public const float GroundHalfW = 22f, GroundDepth = 40f;

        /// A unit point of the 2D sample path (x right, y down, 0..1) in metres, on the ground.
        public static void PathWorld(float ux, float uy, out float x, out float y, out float z)
        {
            x = (ux - 0.5f) * 30f;
            z = (1f - uy) * 34f;
            y = GhostBody.LineAbove;   // the live lines' height over the feet
        }

        /// The sample path point `i` (the compared run) in metres.
        public static void PathPoint(int i, out float x, out float y, out float z)
        {
            PathWorld(ViewsPreviewMath.PathX[i], ViewsPreviewMath.PathY[i], out x, out y, out z);
        }

        /// The ghost's facing in the sample, degrees (the way the path runs at its point).
        public static float GhostYaw()
        {
            int a = ViewsPreviewMath.GhostAt - 1, b = ViewsPreviewMath.GhostAt + 1;
            float ax, ay, az, bx, by, bz;
            PathPoint(a, out ax, out ay, out az);
            PathPoint(b, out bx, out by, out bz);
            return (float)(Math.Atan2(bx - ax, bz - az) * 180.0 / Math.PI);
        }

        // WORLD: the five sample shapes of ViewsPreviewMath (same order, same distance and
        // size numbers for the filters), laid out as boxes (and one sphere) in front of the viewer.
        public const int WorldSphere = 4;

        /// The centre and the size (a sphere: x is its radius) of world shape `i`, metres.
        public static void WorldShape(int i, out float cx, out float cy, out float cz, out float sx, out float sy, out float sz)
        {
            float rx = ViewsPreviewMath.ShapeRect[i * 4], ry = ViewsPreviewMath.ShapeRect[i * 4 + 1];
            float rw = ViewsPreviewMath.ShapeRect[i * 4 + 2], rh = ViewsPreviewMath.ShapeRect[i * 4 + 3];
            cx = (rx + rw * 0.5f - 0.5f) * 22f;
            cz = (0.95f - (ry + rh * 0.5f)) * 30f;
            sx = rw * 22f * 0.75f;
            sz = rh * 30f * 0.5f;
            sy = Math.Min(sx, sz) * 0.9f;
            cy = sy * 0.5f;
            if (i == WorldSphere) { sx = sz * 0.5f; sy = sx; sz = sx; cy = sx; }
        }

        /// The scenery block of WORLD (it stands between the viewer and the trigger).
        public static readonly float[] WorldBlock = { 3.2f, 2.5f, 3.2f, 4f, 5f, 1.4f };   // centre x y z, size x y z: before most of the trigger, clear of the sphere (T-0833)

        // RUN LINES / REPLAY: the block the compared line passes behind, and the house.
        public const int BlockPathAt = 19;

        /// The scenery block of RUN LINES: just before the path point BlockPathAt, between it and the viewer.
        public static void RunBlock(out float cx, out float cy, out float cz, out float sx, out float sy, out float sz)
        {
            float x, y, z;
            PathPoint(BlockPathAt, out x, out y, out z);
            cx = x; cy = 2f; cz = z - 2.5f; sx = 7f; sy = 4f; sz = 1.2f;
        }

        // --- the viewer -------------------------------------------------------------------------

        public const float Fov = 50f;

        /// REPLAY's first person (T-0982): wider, near the game's own view, so the hand is in it, and
        /// drawn from much closer than the rest of the sample.
        public const float FirstPersonFov = 75f, Near = 0.3f, FirstPersonNear = 0.03f;
        /// It stands further back on the path than the sample's ghost and looks along it to this
        /// point, a little down: the line runs ahead from the feet, the markers and house stand clear.
        public const int FirstPersonAt = 7, FirstPersonLooksAt = 14;
        public const float FirstPersonPitch = 12f;
        /// The hand turned this far (degrees, right) around the eye: the picture is narrower than a
        /// screen and its left edge cut through the lighter (live 2026-12-22, the hand's middle 34
        /// degrees left, the edge at 35.6).
        public const float HandTurn = 11f;

        /// The sample's houses and path are for a body ReplayCamera.DefaultHeight tall; the
        /// game's is GhostBody.Height: the figure, and the third person behind it, are scaled by this.
        public const float FigureScale = ReplayCamera.DefaultHeight / GhostBody.Height;

        /// A fixed viewpoint: position and the point looked at.
        public static void WorldView(out float px, out float py, out float pz, out float tx, out float ty, out float tz)
        {
            px = 0f; py = 5.5f; pz = -11f; tx = 0f; ty = 0.5f; tz = 8f;
        }

        public static void RunLinesView(out float px, out float py, out float pz, out float tx, out float ty, out float tz)
        {
            px = 0f; py = 9f; pz = -12f; tx = 0f; ty = 0f; tz = 10f;
        }

        /// The replay's camera in the sample by its view (ReplayView as an int: 0 first
        /// person, 1 third person, 2 free cam): the real first-person (Data/ReplayCamera) and
        /// third-person (Data/OrbitView) poses for the sample ghost; the free cam is a fixed place. Angles are ReplayCamera's pitch
        /// (down positive) and yaw.
        public static void ReplayView(int view, out float px, out float py, out float pz, out float pitch, out float yaw)
        {
            float gx, gy, gz;
            PathPoint(ViewsPreviewMath.GhostAt, out gx, out gy, out gz);
            GhostPose g;
            g.P = new UnityEngine.Vector3(gx, 0f, gz);
            g.Lag = UnityEngine.Vector3.zero;
            g.Yaw = GhostYaw();
            g.Pitch = 0f;
            g.Eye = ReplayCamera.DefaultEye;
            g.HasLook = false;
            CamPose c;
            if (view == ReplayLook.FirstPerson)
            {
                float tx, ty, tz;
                PathPoint(FirstPersonAt, out gx, out gy, out gz);
                PathPoint(FirstPersonLooksAt, out tx, out ty, out tz);
                g.P = new UnityEngine.Vector3(gx, 0f, gz);
                g.Yaw = (float)(Math.Atan2(tx - gx, tz - gz) * 180.0 / Math.PI);
                g.Pitch = FirstPersonPitch;
                c = ReplayCamera.FirstPerson(g);
            }
            else if (view == ReplayLook.Free)
            {
                c.Position = new UnityEngine.Vector3(gx + 9f, 5f, gz - 10f);
                c.Pitch = 0f; c.Yaw = 0f;
                ReplayCamera.LookAt(c.Position, new UnityEngine.Vector3(gx, 1f, gz + 2f), ref c.Pitch, ref c.Yaw);
            }
            else
            {
                // Third person zoomed out so that the whole ghost shows (it opens closer), around the body's middle, at the sample's scale.
                g.P.y = GhostBody.FeetBelow * FigureScale;
                c = OrbitView.At(g.P, OrbitView.DefaultPitch, g.Yaw, OrbitView.DefaultDistance);
                c.Position = g.P + (c.Position - g.P) * FigureScale;
            }
            px = c.Position.x; py = c.Position.y; pz = c.Position.z;
            pitch = c.Pitch; yaw = c.Yaw;
        }

        /// The sample house of REPLAY (a built box and a placed blueprint beside the ghost's path): centre and size.
        public static void ReplayHouse(int which, out float cx, out float cy, out float cz, out float sx, out float sy, out float sz)
        {
            float x, y, z;
            PathPoint(ViewsPreviewMath.GhostAt + 3, out x, out y, out z);
            if (which == 0) { cx = x + 4.6f; cy = 1.6f; cz = z + 1f; sx = 4.5f; sy = 3.2f; sz = 4f; }
            else { cx = x - 6f; cy = 1f; cz = z + 3f; sx = 2.6f; sy = 2f; sz = 2.6f; }
        }

        /// The path points the replay's event markers stand on.
        public static readonly int[] ReplayEventAt = { 6, 14, 21 };
    }

    /// The Run lines page's settings as the preview reads them (the module fills one, reused).
    public sealed class RunLinesLook
    {
        public float Opacity = 0.9f, WidthPx = 3f;
        public int Behind;
        public bool LiveLine, KeepDone, KeepFailed, BySpeed, AheadOn, Ghost, Figure;
        public float AheadSeconds = 5f;
        public int Marks;                       // MarkSpec.Kind as an int: 0 off, 1 dots, 2 labels
        public List<string> LabelLines;         // the sample label (Data/ViewsPreviewMath.MarkLines)
        public int Extras;                      // how many more lines are on
        public bool On = true;                  // the LINES master tick
    }

    /// The Replay page's settings as the preview reads them.
    public sealed class ReplayLook
    {
        public const int FirstPerson = (int)ReplayView.FirstPerson, ThirdPerson = (int)ReplayView.ThirdPerson, Free = (int)ReplayView.Free;
        public int View;                        // ReplayView as an int
        public bool Figure, Buildings, Events, Line;
        public float Opacity = 0.8f;
    }
}
