using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where the rafts and log sleds stood at capture (Game/DriftKeeper), as a
    // savestate's `rafts` header: "<id>|x,y,z|qx,qy,qz,qw;...". The id is the
    // game's own of the building, the one its save finds it by.
    // ------------------------------------------------------------------
    public struct DriftState
    {
        public string Id;
        public Vector3 P;
        public Turn R;

        /// It stands within two centimetres and half a degree of this.
        public bool Near(Vector3 p, Turn r)
        {
            float dot = R.X * r.X + R.Y * r.Y + R.Z * r.Z + R.W * r.W;
            return (p - P).sqrMagnitude < 0.0004f && Math.Abs(dot) > 0.99999f;
        }

        public static string Write(IList<DriftState> all)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < all.Count; i++)
            {
                DriftState s = all[i];
                if (string.IsNullOrEmpty(s.Id) || s.Id.IndexOfAny(Marks) >= 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(s.Id).Append('|').Append(F(s.P.x)).Append(',').Append(F(s.P.y)).Append(',').Append(F(s.P.z)).Append('|')
                  .Append(F(s.R.X)).Append(',').Append(F(s.R.Y)).Append(',').Append(F(s.R.Z)).Append(',').Append(F(s.R.W));
            }
            return sb.ToString();
        }

        /// The entries that read well; a broken one is left out.
        public static List<DriftState> Parse(string text)
        {
            List<DriftState> all = new List<DriftState>();
            if (string.IsNullOrEmpty(text)) return all;
            string[] entries = text.Split(';');
            float[] p = new float[3], r = new float[4];
            for (int i = 0; i < entries.Length; i++)
            {
                string[] e = entries[i].Split('|');
                if (e.Length < 3 || e[0].Length == 0 || !Numbers(e[1], p) || !Numbers(e[2], r)) continue;
                DriftState s = new DriftState();
                s.Id = e[0];
                s.P = new Vector3(p[0], p[1], p[2]);
                s.R = new Turn(r[0], r[1], r[2], r[3]);
                all.Add(s);
            }
            return all;
        }

        private static readonly char[] Marks = { '|', ';', '\n', '\r' };

        private static bool Numbers(string text, float[] into)
        {
            string[] n = text.Split(',');
            if (n.Length != into.Length) return false;
            for (int i = 0; i < n.Length; i++)
                if (!float.TryParse(n[i], NumberStyles.Float, CultureInfo.InvariantCulture, out into[i])) return false;
            return true;
        }

        private static string F(float v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }
    }
}
