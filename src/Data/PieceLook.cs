using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// What a piece that came off a building looks like (T-1624), in its part's key where another
    /// has its prefab: its number in the live building is not its number in the prefab.
    ///   =<mesh>,<look>,<sx>,<sy>,<sz>   of the run's own lists (SceneSet), at that size
    ///   =<mesh>,<look>                  drawn from bones
    ///   =                               no mesh at all: a flame, smoke
    public struct PieceLook
    {
        public int Mesh, Look;     // -1: none
        public bool Boned;
        public Vector3 Size;

        public static bool Is(string prefab) { return !string.IsNullOrEmpty(prefab) && prefab[0] == '='; }

        public static PieceLook None
        {
            get
            {
                PieceLook n = new PieceLook();
                n.Mesh = n.Look = -1;
                return n;
            }
        }

        public string Write()
        {
            if (Mesh < 0 || Look < 0) return "=";
            string s = "=" + Mesh.ToString(CultureInfo.InvariantCulture) + "," + Look.ToString(CultureInfo.InvariantCulture);
            return Boned ? s : s + "," + N(Size.x) + "," + N(Size.y) + "," + N(Size.z);
        }

        /// None of a broken one.
        public static PieceLook Parse(string prefab)
        {
            PieceLook l = None;
            if (!Is(prefab)) return l;
            string[] p = prefab.Substring(1).Split(',');
            int mesh, look;
            if (p.Length != 2 && p.Length != 5 || !I(p[0], out mesh) || !I(p[1], out look) || mesh < 0 || look < 0) return l;
            if (p.Length == 5 && (!F(p[2], out l.Size.x) || !F(p[3], out l.Size.y) || !F(p[4], out l.Size.z))) return None;
            l.Mesh = mesh;
            l.Look = look;
            l.Boned = p.Length == 2;
            return l;
        }

        private static string N(float v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
        private static bool I(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }

        private static bool F(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
