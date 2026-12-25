using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The PREVIEW frame's sample scenes of Views (T-0763 stage 2): the pure part -
    // the sample geometry in unit coordinates (x right, y down, 0..1 of the
    // frame), which shapes a setting keeps, how a line's opacity and width map,
    // the sample label. The drawing (Modules/ViewsPreview)
    // only turns these into triangles with the same colours the world drawing
    // uses; nothing here knows the game.
    // ------------------------------------------------------------------
    public static class ViewsPreviewMath
    {
        // --- the compared run's sample line -----------------------------------------------
        public const int PathPoints = 28;
        /// The sample run's length: the line's "next seconds" are read against it.
        public const float PathSeconds = 42f;
        public const int GhostAt = 11, CheckAt = 16;
        public static readonly float[] PathX = new float[PathPoints], PathY = new float[PathPoints];
        public static readonly int[] PathBucket = new int[PathPoints];
        /// The sample run's speed at each point (m/s), what PathBucket is read from (the real line colours by these).
        public static readonly float[] PathSpeed = new float[PathPoints];
        /// The scenery block the line passes behind (unit rect: x, y, w, h).
        public static readonly float[] Scenery = { 0.50f, 0.50f, 0.22f, 0.17f };

        public const int OwnPoints = 12, FailPoints = 9;
        public static readonly float[] OwnX = new float[OwnPoints], OwnY = new float[OwnPoints];

        /// Points of the sample run's own line the preview draws (T-1002): the line kept after the
        /// finish is whole; the live line alone is the run as it goes, cut part way. Neither: none.
        public const int OwnLivePoints = 7;
        public static int OwnShown(bool liveLine, bool keepDone)
        {
            return keepDone ? OwnPoints : liveLine ? OwnLivePoints : 0;
        }
        public static readonly float[] FailX = new float[FailPoints], FailY = new float[FailPoints];

        static ViewsPreviewMath()
        {
            // two cubics: the mock's "M150 520 C170 430 300 400 270 320 C255 270 235 240 240 215" (472 x 520)
            Cubic(PathX, PathY, 0, PathPoints, 150f, 520f, 170f, 430f, 300f, 400f, 270f, 320f, 255f, 270f, 235f, 240f, 240f, 215f, 472f, 520f);
            Cubic(OwnX, OwnY, 0, OwnPoints, 210f, 520f, 215f, 450f, 250f, 420f, 245f, 380f, 245f, 380f, 245f, 380f, 245f, 380f, 472f, 520f);
            Cubic(FailX, FailY, 0, FailPoints, 90f, 520f, 90f, 470f, 110f, 440f, 130f, 410f, 130f, 410f, 130f, 410f, 130f, 410f, 472f, 520f);
            float[] speeds = PathSpeed;
            for (int i = 0; i < PathPoints; i++)
            {
                float t = i / (float)(PathPoints - 1);
                // slow off the start, fast in the middle, a dip at the checkpoint, slowing again
                speeds[i] = 3.5f + 5.5f * (float)System.Math.Sin(t * System.Math.PI) - (i >= CheckAt - 1 && i <= CheckAt + 1 ? 2f : 0f);
            }
            float lo, hi;
            SpeedRamp.Range(speeds, PathPoints, out lo, out hi);
            for (int i = 0; i < PathPoints; i++) PathBucket[i] = SpeedRamp.Bucket(speeds[i], lo, hi);
        }

        // Two joined cubic Beziers sampled to `n` points, scaled to the unit square.
        private static void Cubic(float[] xs, float[] ys, int from, int n,
            float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3,
            float x4, float y4, float x5, float y5, float x6, float y6, float w, float h)
        {
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1) * 2f;
                float px, py;
                if (t <= 1f) Bez(t, x0, y0, x1, y1, x2, y2, x3, y3, out px, out py);
                else Bez(t - 1f, x3, y3, x4, y4, x5, y5, x6, y6, out px, out py);
                xs[from + i] = px / w; ys[from + i] = py / h;
            }
        }

        private static void Bez(float t, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, out float x, out float y)
        {
            float u = 1f - t, a = u * u * u, b = 3f * u * u * t, c = 3f * u * t * t, d = t * t * t;
            x = a * x0 + b * x1 + c * x2 + d * x3;
            y = a * y0 + b * y1 + c * y2 + d * y3;
        }

        /// The points of the compared line that are drawn: all of them, or - "next seconds
        /// only" - from the ghost on for `ahead` seconds of the sample run.
        public static void AheadRange(int count, int ghost, float duration, float ahead, bool on, out int first, out int last)
        {
            first = 0; last = count - 1;
            if (!on || count < 2) return;
            float per = duration / (count - 1);
            if (per <= 0f) return;
            first = ghost < 0 ? 0 : ghost > count - 1 ? count - 1 : ghost;
            int span = (int)System.Math.Ceiling(ahead / per);
            if (span < 1) span = 1;
            last = first + span;
            if (last > count - 1) last = count - 1;
        }

        public const int BehindHidden = 0, BehindFaint = 1, BehindThrough = 2;

        /// The alpha a line piece is drawn with: the opacity, and behind scenery by the setting
        /// (hidden: none; faint: `faintShare` of it; through: all).
        public static float LineAlpha(float opacity, bool behindScenery, int behind, float faintShare)
        {
            if (!behindScenery) return opacity;
            if (behind == BehindHidden) return 0f;
            return behind == BehindFaint ? opacity * faintShare : opacity;
        }

        /// A piece between two points is behind the scenery when either end is inside it.
        public static bool BehindScenery(float ax, float ay, float bx, float by)
        {
            return In(Scenery, ax, ay) || In(Scenery, bx, by);
        }

        private static bool In(float[] r, float x, float y) { return x >= r[0] && x <= r[0] + r[2] && y >= r[1] && y <= r[1] + r[3]; }

        /// A line's width setting (pixels on a 1080p screen) in menu units (800 high).
        public static float WidthUnits(float px1080)
        {
            float u = px1080 * 800f / 1080f;
            return u < 1f ? 1f : u;
        }

        /// A sideways shift (unit x) of the n-th extra line, so the lines can be told apart.
        public static float ExtraShift(int n) { return ((n & 1) == 0 ? 1f : -1f) * 0.045f * (1 + n / 2); }

        // --- the checkpoint label's sample text ---------------------------------------------

        /// The label a checkpoint would carry, as lines of sample text (a real run's numbers
        /// are not known here): time 0:18.2, delta -0.4, segment 6.1, speed 5.2 m/s, a stat 100.
        /// Built when the choice changes, not per frame.
        public static void MarkLines(MarkSpec spec, List<string> into)
        {
            into.Clear();
            if (spec == null || !spec.Labels) return;
            string line = "", stats = "";
            if (spec.Time) line = Add(line, "0:18.2");
            if (spec.Delta) line = Add(line, "-0.4");
            if (spec.Segment) line = Add(line, "6.1");
            if (spec.Speed) line = Add(line, "5.2 m/s");
            for (int i = 0; i < spec.Channels.Count; i++) stats = Add(stats, MarkSpec.StatName(spec.Channels[i]) + " 100");
            if (!spec.Wrap)
            {
                string all = line;
                if (stats.Length > 0) all = Add(all, stats);
                if (all.Length > 0) into.Add(all);
                return;
            }
            if (spec.JoinStats && line.Length > 0) { line = Add(line, stats); stats = ""; }
            if (line.Length > 0) into.Add(line);
            if (stats.Length > 0) into.Add(stats);
        }

        private static string Add(string a, string b)
        {
            if (b.Length == 0) return a;
            return a.Length == 0 ? b : a + MarkLabels.Gap + b;
        }

        // --- WORLD's sample shapes ----------------------------------------------------------
        // x, y, w, h (unit), distance (m), size (m), trigger (1) or collider (0)
        public const int WorldShapes = 5;
        public static readonly float[] ShapeRect =
        {
            0.13f, 0.48f, 0.26f, 0.29f,    // collider, near
            0.46f, 0.56f, 0.30f, 0.21f,    // trigger: left of the right edge, so its label fits (T-0833)
            0.55f, 0.37f, 0.22f, 0.15f,    // collider, far
            0.03f, 0.20f, 0.30f, 0.18f,    // collider, far and big
            0.40f, 0.78f, 0.20f, 0.12f,    // collider, nearest, small
        };
        // the trigger sits inside the default draw distance (30 m) and size limit (40 m), so it shows at first (T-0824)
        public static readonly float[] ShapeDistance = { 22f, 26f, 85f, 110f, 9f };
        public static readonly float[] ShapeSize = { 11f, 26f, 14f, 140f, 3f };
        public static readonly bool[] ShapeTrigger = { false, true, false, false, false };

        /// Whether a sample shape is drawn: its kind is on, it is within the draw distance and
        /// (with the limit on) not bigger than the size limit.
        public static bool WorldShown(int shape, bool colliders, bool triggers, float radius, bool limitOn, float maxSize)
        {
            if (shape < 0 || shape >= WorldShapes) return false;
            if (ShapeTrigger[shape] ? !triggers : !colliders) return false;
            if (ShapeDistance[shape] > radius) return false;
            if (limitOn && ShapeSize[shape] > maxSize) return false;
            return true;
        }

        // --- REPLAY's sample figure ---------------------------------------------------------

        /// Where the ghost sits in the sample and how big it is, by the camera (ReplayView as
        /// an int: 0 first person, 1 third person, 2 free cam). First person has no figure
        /// (the camera is inside it).
        public static void ReplayFigure(int view, out float x, out float y, out float scale, out bool shown)
        {
            shown = true;
            switch (view)
            {
                case ReplayLook.FirstPerson: x = 0.5f; y = 0.9f; scale = 0f; shown = false; break;
                case ReplayLook.Free: x = 0.62f; y = 0.70f; scale = 0.9f; break;
                default: x = 0.45f; y = 0.93f; scale = 1.9f; break;
            }
        }

        /// The checkpoint label's left edge kept off the figure (RUN LINES preview: it stood on the
        /// label's first digit, tester 2026-12-25): a label at `lx` .. `lx + lw`, `ly` .. `ly + lh` that meets
        /// the figure's box moves to `gap` right of it; else it stays.
        public static float LabelClear(float lx, float ly, float lw, float lh, float figL, float figT, float figR, float figB, float gap)
        {
            if (figR <= figL || figB <= figT) return lx;
            bool meets = lx < figR && figL < lx + lw && ly < figB && figT < ly + lh;
            return meets ? figR + gap : lx;
        }
    }
}
