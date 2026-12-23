using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One mesh of what hangs on a thing, in the frame of the part that tells of it.
    public struct HungPiece
    {
        public string Mesh;
        public int Vertices;          // two meshes can share a name
        public string[] Materials;
        public Vector3 P, Euler, Scale;
    }

    // ------------------------------------------------------------------
    // What the game puts on a rack or into a garden is a copy it makes in
    // that moment (T-1583): nothing in another world is it. So the picture
    // itself is in the run, as one text: its meshes by name, each with its
    // materials and where it is. "" when there is nothing.
    //
    //   <mesh>,<vertices>,<material>+<material>,<x>,<y>,<z>,<ex>,<ey>,<ez>,<sx>,<sy>,<sz>;<the next>
    // ------------------------------------------------------------------
    public static class HungState
    {
        /// More than a full garden bed shows.
        public const int Max = 200;

        /// A name of the game's as it stands in the text; what looks it up again cleans its own the same way.
        public static string Name(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            // A script's own copy of a mesh or a material is named after it.
            for (int cut = 0; cut >= 0; )
            {
                cut = s.EndsWith(" (Instance)", System.StringComparison.Ordinal) ? 11 : s.EndsWith(" Instance", System.StringComparison.Ordinal) ? 9 : -1;
                if (cut > 0) s = s.Substring(0, s.Length - cut);
            }
            StringBuilder sb = null;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != ',' && s[i] != ';' && s[i] != '+' && s[i] != '|' && s[i] >= ' ') continue;
                if (sb == null) sb = new StringBuilder(s);
                sb[i] = ' ';
            }
            return (sb != null ? sb.ToString() : s).Trim();
        }

        public static string Write(List<HungPiece> pieces)
        {
            if (pieces.Count == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < pieces.Count && i < Max; i++)
            {
                HungPiece p = pieces[i];
                if (i > 0) sb.Append(';');
                sb.Append(Name(p.Mesh)).Append(',').Append(p.Vertices.ToString(CultureInfo.InvariantCulture)).Append(',');
                for (int k = 0; k < p.Materials.Length; k++) sb.Append(k > 0 ? "+" : "").Append(Name(p.Materials[k]));
                V(sb, p.P, "0.###");
                V(sb, p.Euler, "0.#");
                V(sb, p.Scale, "0.####");
            }
            return sb.ToString();
        }

        private static void V(StringBuilder sb, Vector3 v, string format)
        {
            sb.Append(',').Append(v.x.ToString(format, CultureInfo.InvariantCulture))
              .Append(',').Append(v.y.ToString(format, CultureInfo.InvariantCulture))
              .Append(',').Append(v.z.ToString(format, CultureInfo.InvariantCulture));
        }

        /// A piece that can't be read is left out.
        public static void Read(string state, List<HungPiece> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(state)) return;
            string[] all = state.Split(';');
            float[] v = new float[9];
            for (int i = 0; i < all.Length && into.Count < Max; i++)
            {
                string[] f = all[i].Split(',');
                HungPiece p = new HungPiece();
                if (f.Length < 12 || !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Vertices)) continue;
                bool ok = true;
                for (int k = 0; k < 9 && ok; k++)
                    ok = float.TryParse(f[3 + k], NumberStyles.Float, CultureInfo.InvariantCulture, out v[k]) && !float.IsNaN(v[k]) && !float.IsInfinity(v[k]);
                if (!ok) continue;
                p.Mesh = f[0];
                p.Materials = f[2].Split('+');
                p.P = new Vector3(v[0], v[1], v[2]);
                p.Euler = new Vector3(v[3], v[4], v[5]);
                p.Scale = new Vector3(v[6], v[7], v[8]);
                into.Add(p);
            }
        }
    }
}
