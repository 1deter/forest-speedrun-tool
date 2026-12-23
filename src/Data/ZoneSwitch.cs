using System;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The zone editor's zone switch (T-0778, redrawn in T-0783 as the mock's
    // frame zD, docs/mocks/T-0712-modes.html; docs/ui-pass.md *For the
    // builders*: idea D, author 2026-12-16). Tab / Shift+Tab step through a
    // spot's zones, wrapping. For about a second the zone before and the one
    // after show grey beside the title and the row slides sideways to the
    // pick, with one mark per zone under the title: the picked one yellow,
    // the start green, the end red, the rest white. The camera jumps to a
    // zone that is already drawn and faces it from outside. Pure and tested;
    // the module (Modules/ZoneEditorModule) only draws and moves the view.
    //
    // Rows are numbered in the editor's order: 0 the start, 1..n the
    // checkpoints, n + 1 a new checkpoint, n + 2 the end (the editor's
    // target is the row minus one).
    // ------------------------------------------------------------------
    public static class ZoneSwitch
    {
        /// Seconds the neighbours and marks show after a switch (the mock: about a second).
        public const float ShowSeconds = 1.2f;

        /// Seconds the row takes to slide to the pick (a short slide).
        public const float SlideSeconds = 0.25f;

        /// The camera's angle above the zone's centre, degrees.
        public const float ElevationDeg = 30f;

        /// A mark's look: <see cref="Plain"/> white, <see cref="Picked"/> yellow (and taller),
        /// <see cref="Start"/> green, <see cref="End"/> red.
        public const int Plain = 0, Picked = 1, Start = 2, End = 3;

        /// The rows for a spot with `checkpoints` checkpoints: start, each
        /// checkpoint, a new checkpoint, the end.
        public static int Count(int checkpoints) { return Math.Max(0, checkpoints) + 3; }

        /// The editor's target (-1 start .. n + 1 end) as a row.
        public static int Row(int target) { return target + 1; }

        /// The row before (`step` -1) or after (+1) `row`, wrapping as Tab does.
        public static int Neighbour(int row, int count, int step)
        {
            if (count <= 0) return 0;
            return ((row + step) % count + count) % count;
        }

        /// Row `row`'s mark: the pick wins over the start and end colours.
        public static int Mark(int row, int pick, int count)
        {
            if (row == pick) return Picked;
            if (row == 0) return Start;
            if (row == count - 1) return End;
            return Plain;
        }

        /// The marks' width: `count` marks `markW` wide, `gap` apart.
        public static float MarksWidth(int count, float markW, float gap)
        {
            return count <= 0 ? 0f : count * markW + (count - 1) * gap;
        }

        /// The step a switch took (+1 on, -1 back), from the key pressed.
        public static int Step(bool back) { return back ? -1 : 1; }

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

        /// Whether the editor turns the view as it opens: only when a zone row
        /// opened it on its own zone (`fromRow`; the start's row too, T-1389),
        /// and that target has a zone. The plain entry leaves the view alone.
        public static bool FaceOnEnter(bool fromRow, bool has, Trigger t) { return fromRow && has && Faceable(t); }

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
