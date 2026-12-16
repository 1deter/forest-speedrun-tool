using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The zone editor's zone switch (T-0778; docs/ui-pass.md *The closing
    // review* rounds 6-12, mock docs/mocks/T-0712-modes.html NEXT ZONE /
    // MANY ZONES). Tab / Shift+Tab step through a spot's zones; a box under
    // the top strip stacks them, five rows at most, in their order, the
    // window moving with the pick; a slim strip above / below the rows holds
    // a chevron where more zones lie that way. The camera jumps to a zone
    // that is already drawn and faces it from outside. Pure and tested; the
    // module (Modules/ZoneEditorModule) only draws and moves the view.
    //
    // Rows are numbered in the editor's order: 0 the start, 1..n the
    // checkpoints, n + 1 a new checkpoint, n + 2 the end (the editor's
    // target is the row minus one).
    // ------------------------------------------------------------------
    public static class ZoneSwitch
    {
        /// The box's rows at most.
        public const int MaxRows = 5;

        /// Seconds the box shows after a switch (the mock: about a second).
        public const float ShowSeconds = 1.2f;

        /// Seconds the lit row takes to slide to the pick (a short slide).
        public const float SlideSeconds = 0.25f;

        /// The camera's angle above the zone's centre, degrees.
        public const float ElevationDeg = 30f;

        /// The rows for a spot with `checkpoints` checkpoints: start, each
        /// checkpoint, a new checkpoint, the end.
        public static int Count(int checkpoints) { return Math.Max(0, checkpoints) + 3; }

        /// The editor's target (-1 start .. n + 1 end) as a row.
        public static int Row(int target) { return target + 1; }

        /// The rows shown: as many as there are, five at most.
        public static int Shown(int count) { return Math.Min(Math.Max(count, 0), MaxRows); }

        /// The first row shown: the pick in the middle of the window, the
        /// window held inside the list (the ends do not centre).
        public static int First(int pick, int count)
        {
            if (count <= MaxRows) return 0;
            int first = pick - MaxRows / 2;
            if (first < 0) first = 0;
            if (first > count - MaxRows) first = count - MaxRows;
            return first;
        }

        /// More than five zones: the box has its slim strips above and below.
        public static bool HasStrips(int count) { return count > MaxRows; }

        /// A chevron in the top strip: zones lie above the window.
        public static bool MoreAbove(int first) { return first > 0; }

        /// A chevron in the bottom strip: zones lie below the window.
        public static bool MoreBelow(int first, int count) { return first + MaxRows < count; }

        /// Where the lit row slides from, in rows of the new window (0 its
        /// first row): the old pick, kept to just outside the window when
        /// it lies beyond it (a wrap from the end to the start).
        public static float SlideFrom(int oldPick, int newFirst, int count)
        {
            float r = oldPick - newFirst;
            float last = Shown(count) - 1;
            if (r < -1f) r = -1f;
            if (r > last + 1f) r = last + 1f;
            return r;
        }

        /// The lit row's place `t` seconds into a slide from `from` to `to`
        /// (rows): eased out, at `to` once the slide is over.
        public static float SlideAt(float from, float to, float t)
        {
            if (t <= 0f) return from;
            if (t >= SlideSeconds) return to;
            float k = t / SlideSeconds;
            k = 1f - (1f - k) * (1f - k);
            return from + (to - from) * k;
        }

        /// True when a target's trigger is a zone the camera can face (not an
        /// item or event one, not unset). The new checkpoint row has no
        /// trigger at all: the module never asks for it.
        public static bool Faceable(Trigger t) { return t.Kind == TriggerKind.Zone; }

        /// The radius of a sphere round the zone's centre that holds all of it.
        public static float Reach(Trigger t)
        {
            switch (t.Shape)
            {
                case ZoneShape.Box:
                    return t.Extents.magnitude;
                case ZoneShape.Polygon:
                    {
                        float flat = 0f;
                        if (t.Points != null)
                            for (int i = 0; i < t.Points.Length; i++)
                            {
                                float dx = t.Points[i].x - t.Position.x, dz = t.Points[i].y - t.Position.z;
                                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                                if (d > flat) flat = d;
                            }
                        return (float)Math.Sqrt(flat * flat + t.Extents.y * t.Extents.y);
                    }
                default:
                    return Math.Max(0f, t.Radius);
            }
        }

        /// How far the camera stands from the zone's centre: two and a half
        /// times its reach, and at least five metres clear of it.
        public static float Distance(float reach)
        {
            reach = Math.Max(0f, reach);
            return Math.Max(reach * 2.5f, reach + 5f);
        }

        /// The pose that faces `zone` from outside: back off from its centre
        /// against the current horizontal view direction (the view keeps its
        /// heading; looking straight up or down, from the centre towards the
        /// camera instead; with neither, from the south), up by
        /// <see cref="ElevationDeg"/>, at <see cref="Distance"/> - beyond the
        /// zone's reach, so never inside it - looking at the centre. Pitch is
        /// Unity's (positive looks down), yaw about +Y from +Z.
        public static void FacePose(Trigger zone, Vector3 camPos, Vector3 camForward,
                                    out Vector3 position, out float pitch, out float yaw)
        {
            Vector3 c = zone.Position;
            float hx = camForward.x, hz = camForward.z;
            float len = (float)Math.Sqrt(hx * hx + hz * hz);
            if (len < 0.05f)
            {
                hx = c.x - camPos.x;
                hz = c.z - camPos.z;
                len = (float)Math.Sqrt(hx * hx + hz * hz);
            }
            if (len < 1e-4f) { hx = 0f; hz = 1f; len = 1f; }
            hx /= len;
            hz /= len;

            float dist = Distance(Reach(zone));
            double el = ElevationDeg * Math.PI / 180.0;
            float back = dist * (float)Math.Cos(el), up = dist * (float)Math.Sin(el);
            position = new Vector3(c.x - hx * back, c.y + up, c.z - hz * back);
            yaw = (float)(Math.Atan2(hx, hz) * 180.0 / Math.PI);
            if (yaw < 0f) yaw += 360f;
            pitch = ElevationDeg;
        }
    }
}
