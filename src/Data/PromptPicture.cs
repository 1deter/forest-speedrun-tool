using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// The picture a key prompt stands at in the world (T-1520: the disk over a
    /// shelter): the small flat thing the game draws there itself, with its
    /// corners, because its mesh is made while the game runs and has no name.
    public sealed class PromptPicture
    {
        public const int MaxCorners = 64;
        /// Of a corner: place 3, normal 3, tangent 4, picture place 2, second picture place 2.
        public const int Per = 14;

        public string Material = "";
        public int Layer;
        public float[] Corners = new float[0];
        public uint[] Colors = new uint[0];      // rrggbbaa, one a corner
        public int[] Triangles = new int[0];

        public int Count { get { return Colors.Length; } }

        /// As it stands in the file, after its number.
        public string Write()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            sb.Append(AttemptFormat.Clean(Material)).Append('|').Append(Layer.ToString(inv)).Append('|');
            for (int i = 0; i < Count; i++)
            {
                if (i > 0) sb.Append(';');
                for (int k = 0; k < Per; k++) sb.Append(ActorSet.Q(Corners[i * Per + k], 10000f).ToString("0.####", inv)).Append(',');
                sb.Append(Colors[i].ToString("x8", inv));
            }
            sb.Append('|');
            for (int i = 0; i < Triangles.Length; i++) sb.Append(i > 0 ? "," : "").Append(Triangles[i].ToString(inv));
            return sb.ToString();
        }

        /// From field `at` on; null when it is broken.
        public static PromptPicture Read(string[] p, int at)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            PromptPicture to = new PromptPicture();
            if (p.Length < at + 4 || !int.TryParse(p[at + 1], NumberStyles.None, inv, out to.Layer) || to.Layer > 31) return null;
            to.Material = p[at];
            string[] corners = p[at + 2].Split(';'), three = p[at + 3].Split(',');
            if (corners.Length > MaxCorners || three.Length % 3 != 0 || three.Length > MaxCorners * 6) return null;
            to.Corners = new float[corners.Length * Per];
            to.Colors = new uint[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                string[] v = corners[i].Split(',');
                if (v.Length != Per + 1 || !uint.TryParse(v[Per], NumberStyles.AllowHexSpecifier, inv, out to.Colors[i])) return null;
                for (int k = 0; k < Per; k++) if (!UiState.N(v[k], out to.Corners[i * Per + k])) return null;
            }
            to.Triangles = new int[three.Length];
            for (int i = 0; i < three.Length; i++)
                if (!int.TryParse(three[i], NumberStyles.None, inv, out to.Triangles[i]) || to.Triangles[i] >= corners.Length) return null;
            return to;
        }
    }
}
