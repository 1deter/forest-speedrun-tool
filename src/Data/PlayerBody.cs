using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The space the runner's body takes, for the zones (T-1348; author,
    // 2026-12-22: "any touch of the character's playermodel or hitbox
    // should be enough to trigger it").
    //
    // An upright cylinder round the player object's position, feet to head
    // (lower when crouched), reaching as far as the visible body does in
    // front (GhostBody.TouchRadius). Why this and not:
    //  - one point (before): the middle of the body, so a runner stood half
    //    inside a zone that had not fired;
    //  - the game's collision capsule: it moves 0.4 m forward when the
    //    runner looks down (game-notes *Looking down moves the player's
    //    colliders*), so a time would depend on where he looks. Its height
    //    alone is read, for the crouch;
    //  - the animated model's bones: hands and feet swing with the step,
    //    the held item and the view, so two runners crossing a line at the
    //    same speed would split at different moments.
    // The model's root is this position, so the cylinder goes where the
    // visible body goes.
    //
    // A Vector3 is a body of no size (a point): the conversion is what the
    // callers with only a position use, and the old rule exactly.
    // ------------------------------------------------------------------
    public struct PlayerBody
    {
        /// The player object's position (the middle of the standing body).
        public Vector3 At;
        public float Radius;
        /// Feet under At, head over it (crouched: less).
        public float Below, Above;

        public static implicit operator PlayerBody(Vector3 at)
        {
            PlayerBody b = new PlayerBody();
            b.At = at;
            return b;
        }

        /// `top`: the body's top over `at` as the game's capsule has it now
        /// (its centre height + half its height); NaN when not known. The
        /// feet stay where they are in a crouch.
        public static PlayerBody Of(Vector3 at, float top)
        {
            PlayerBody b = new PlayerBody();
            b.At = at;
            b.Radius = GhostBody.TouchRadius;
            b.Below = GhostBody.FeetBelow;
            b.Above = float.IsNaN(top) ? GhostBody.FeetBelow
                    : Math.Max(GhostBody.CrouchedTop, Math.Min(GhostBody.FeetBelow, top));
            return b;
        }

        /// The body touches the zone (its edge counts). Allocates nothing.
        public bool Touches(ref Trigger zone)
        {
            float low = At.y - Below, high = At.y + Above;
            if (zone.Shape == ZoneShape.Sphere)
            {
                float up = Gap(zone.Position.y, low, high);
                float dx = At.x - zone.Position.x, dz = At.z - zone.Position.z;
                float flat = (float)Math.Sqrt(dx * dx + dz * dz) - Radius;
                if (flat < 0f) flat = 0f;
                return flat * flat + up * up <= zone.Radius * zone.Radius;
            }

            if (low > zone.Position.y + zone.Extents.y || high < zone.Position.y - zone.Extents.y) return false;
            if (zone.Shape == ZoneShape.Polygon)
                return ZonePolygon.Contains(zone.Points, At.x, At.z) ||
                       (Radius > 0f && NearEdge(zone.Points, At.x, At.z, Radius));

            float lx = At.x - zone.Position.x, lz = At.z - zone.Position.z;
            if (zone.Yaw != 0f)
            {
                // Into the box's frame: the inverse of a turn by Yaw about +Y
                // (Unity's Euler(0, yaw, 0)).
                double a = zone.Yaw * Math.PI / 180.0;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                float x = lx;
                lx = x * c - lz * s;
                lz = x * s + lz * c;
            }
            float ox = Math.Max(0f, Math.Abs(lx) - zone.Extents.x), oz = Math.Max(0f, Math.Abs(lz) - zone.Extents.z);
            return ox * ox + oz * oz <= Radius * Radius;
        }

        /// The middle of the body is in the zone; `flat`: over or under it
        /// counts too (its outline on the ground).
        public bool MiddleIn(ref Trigger zone, bool flat)
        {
            PlayerBody p = new PlayerBody();
            p.At = At;
            if (flat) p.Below = p.Above = 1e6f;
            return p.Touches(ref zone);
        }

        // How far `v` is outside low..high.
        private static float Gap(float v, float low, float high)
        {
            return v < low ? low - v : v > high ? v - high : 0f;
        }

        // The outline passes within `r` of the point.
        private static bool NearEdge(Vector2[] pts, float x, float z, float r)
        {
            if (pts == null || pts.Length < 3) return false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                float ex = pts[i].x - pts[j].x, ez = pts[i].y - pts[j].y;
                float px = x - pts[j].x, pz = z - pts[j].y;
                float len = ex * ex + ez * ez;
                float t = len > 0f ? (px * ex + pz * ez) / len : 0f;
                t = t < 0f ? 0f : t > 1f ? 1f : t;
                float dx = px - t * ex, dz = pz - t * ez;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }
    }
}
