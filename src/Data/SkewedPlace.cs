using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A mesh that hangs turned under a stretched one is drawn slanted: its
    // axes no longer stand square to each other (a large raft's ropes). A
    // replay's copy has a turn and a size, so it can't be slanted; its longest
    // side keeps its place and length, its thinnest takes what is left over.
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

        /// The copy's forward, up and size; `mesh` = the mesh's own size. False when it is flat.
        public static bool Of(Vector3 x, Vector3 y, Vector3 z, Vector3 mesh, out Vector3 forward, out Vector3 up, out Vector3 size)
        {
            forward = z;
            up = y;
            size = Vector3.zero;
            float lx = mesh.x * x.magnitude, ly = mesh.y * y.magnitude, lz = mesh.z * z.magnitude;
            int first = lx >= ly && lx >= lz ? 0 : ly >= lz ? 1 : 2;
            int next = (first + 1) % 3, last = (first + 2) % 3;
            float ln = next == 0 ? lx : next == 1 ? ly : lz, ll = last == 0 ? lx : last == 1 ? ly : lz;
            bool turned = ll > ln;
            if (turned) { int o = next; next = last; last = o; }
            Vector3 a = Column(first, x, y, z), b = Column(next, x, y, z), c = Column(last, x, y, z);
            float la = a.magnitude;
            Vector3 da = a;
            da.Normalize();
            b = b - da * Vector3.Dot(b, da);
            float lb = b.magnitude;
            Vector3 db = b;
            db.Normalize();
            // Unity's axes: x cross y = z, and so on round. Mirrored: a size below nothing.
            Vector3 dc = turned ? Vector3.Cross(db, da) : Vector3.Cross(da, db);
            float lc = Vector3.Dot(c, dc);
            if (la < 0.0001f || lb < 0.0001f || System.Math.Abs(lc) < 0.0001f) return false;
            size = new Vector3(Pick(0, first, next, la, lb, lc), Pick(1, first, next, la, lb, lc), Pick(2, first, next, la, lb, lc));
            up = first == 1 ? da : next == 1 ? db : dc;
            forward = first == 2 ? da : next == 2 ? db : dc;
            return true;
        }

        private static Vector3 Column(int i, Vector3 x, Vector3 y, Vector3 z) { return i == 0 ? x : i == 1 ? y : z; }

        private static float Pick(int i, int first, int next, float a, float b, float c) { return i == first ? a : i == next ? b : c; }
    }
}
