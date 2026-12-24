using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A mesh that hangs turned under a stretched one is drawn slanted: its
    // axes no longer stand square to each other (a large raft's ropes). A
    // replay's copy has a turn and a size, so it can't be slanted: the line
    // through its middle along its longest side stays where it is, as long as
    // it is, and its thinnest side takes what is left over.
    // ------------------------------------------------------------------
    public static class SkewedPlace
    {
        private const float Square = 0.02f;   // about one degree

        /// x, y, z are the matrix's columns with their lengths `s`.
        public static bool Is(Vector3 x, Vector3 y, Vector3 z, Vector3 s)
        {
            return System.Math.Abs(Vector3.Dot(x, y)) > Square * s.x * s.y ||
                   System.Math.Abs(Vector3.Dot(y, z)) > Square * s.y * s.z ||
                   System.Math.Abs(Vector3.Dot(x, z)) > Square * s.x * s.z;
        }

        /// Its sides from the longest on, as one number above 0; `mesh` = the mesh's own size. Asked once for each
        /// mesh and kept: two sides as good as equal would change places from reading to reading, and the copy twitch.
        public static int Order(Vector3 s, Vector3 mesh)
        {
            float x = mesh.x * s.x, y = mesh.y * s.y, z = mesh.z * s.z;
            int first = z >= x && z >= y ? 2 : y >= x ? 1 : 0;
            int next = first == 2 ? (y >= x ? 1 : 0) : first == 1 ? (z >= x ? 2 : 0) : z >= y ? 2 : 1;
            return first * 3 + next + 1;
        }

        /// The copy's forward, up and size, and how far its pivot is from the game's; `middle` = the mesh's own.
        /// False when it is flat.
        public static bool Of(int order, Vector3 x, Vector3 y, Vector3 z, Vector3 middle, out Vector3 forward, out Vector3 up, out Vector3 size, out Vector3 shift)
        {
            forward = z;
            up = y;
            size = shift = Vector3.zero;
            int first = (order - 1) / 3, next = (order - 1) % 3, last = 3 - first - next;
            Vector3 a = Column(first, x, y, z), b = Column(next, x, y, z), c = Column(last, x, y, z);
            float la = a.magnitude;
            Vector3 da = a;
            da.Normalize();
            b = b - da * Vector3.Dot(b, da);
            float lb = b.magnitude;
            Vector3 db = b;
            db.Normalize();
            // Unity's axes: x cross y = z, and so on round. Mirrored: a size below nothing.
            Vector3 dc = next == (first + 1) % 3 ? Vector3.Cross(da, db) : Vector3.Cross(db, da);
            float lc = Vector3.Dot(c, dc);
            if (la < 0.0001f || lb < 0.0001f || System.Math.Abs(lc) < 0.0001f) return false;
            size = new Vector3(Pick(0, first, next, la, lb, lc), Pick(1, first, next, la, lb, lc), Pick(2, first, next, la, lb, lc));
            up = first == 1 ? da : next == 1 ? db : dc;
            forward = first == 2 ? da : next == 2 ? db : dc;
            Vector3 right = first == 0 ? da : next == 0 ? db : dc;
            shift = (x - right * size.x) * middle.x + (y - up * size.y) * middle.y + (z - forward * size.z) * middle.z;
            return true;
        }

        private static Vector3 Column(int i, Vector3 x, Vector3 y, Vector3 z) { return i == 0 ? x : i == 1 ? y : z; }

        private static float Pick(int i, int first, int next, float a, float b, float c) { return i == first ? a : i == next ? b : c; }
    }
}
