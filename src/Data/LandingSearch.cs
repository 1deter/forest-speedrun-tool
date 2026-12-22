using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where to look for a free place when noclip ends inside something solid
    // (T-0451): places on growing shells around the player, up first, so he
    // comes out on top of a rock rather than under it. Pure, tested; the
    // physics is Game/Noclip's.
    // ------------------------------------------------------------------
    public static class LandingSearch
    {
        private static readonly float[] Shells = { 0.5f, 1f, 2f, 4f, 8f };

        private const float E = 0.70710678f, C = 0.57735027f;   // an edge's and a corner's unit parts
        private static readonly Vector3[] Directions =
        {
            new Vector3(0f, 1f, 0f),
            new Vector3(C, C, C), new Vector3(-C, C, C), new Vector3(C, C, -C), new Vector3(-C, C, -C),
            new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f),
            new Vector3(E, 0f, E), new Vector3(-E, 0f, E), new Vector3(E, 0f, -E), new Vector3(-E, 0f, -E),
            new Vector3(0f, -1f, 0f),
        };

        public static int Count { get { return Shells.Length * Directions.Length; } }

        /// The i-th place to try, from the player: the near shell first.
        public static Vector3 Offset(int i)
        {
            Vector3 d = Directions[i % Directions.Length];
            float r = Shells[i / Directions.Length];
            return new Vector3(d.x * r, d.y * r, d.z * r);
        }

        /// The ways looked in to tell whether a place is inside something solid.
        public static readonly Vector3[] Ways =
        {
            new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 0f), new Vector3(1f, 0f, 0f),
            new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f),
        };

        /// One way's vote: is the nearest surface that way seen from behind? `front` = the distance
        /// to the nearest face looking at the place, `back` = to the nearest looking away (infinity:
        /// none). From inside a closed body every surface looks away.
        public static bool Behind(float front, float back) { return back < front; }

        /// Inside something solid: most ways see a surface from behind. Not all six, because rocks
        /// are often open underneath and overlap one another; not one, because a roof or a floor
        /// is often a single sheet.
        public static bool Inside(int behind) { return behind >= 4; }
    }
}
