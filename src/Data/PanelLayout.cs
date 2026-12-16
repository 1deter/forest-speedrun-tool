using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Panels mode's places across sessions (T-0772, groundwork for
    // T-0713; docs/post-v1/panels-mode.md): config/ForestOverlay/panels.txt,
    // one line per window - the launcher ("@launcher") and each open panel
    // by its tab title - tab-separated: name, x, y, w, h in the overlay's
    // units, invariant numbers. A line that does not read is skipped; a
    // place that no longer fits the screen is placed afresh by the caller
    // (PanelPlace). Pure: the module reads and writes the file.
    // ------------------------------------------------------------------
    public static class PanelLayout
    {
        public const string Launcher = "@launcher";
        public const string FileName = "panels.txt";

        public sealed class Place
        {
            public readonly string Name;
            public readonly float X, Y, W, H;

            public Place(string name, float x, float y, float w, float h)
            {
                Name = name; X = x; Y = y; W = w; H = h;
            }
        }

        public static string Format(IList<Place> places)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < places.Count; i++)
            {
                Place p = places[i];
                if (p == null || string.IsNullOrEmpty(p.Name) || p.Name.IndexOf('\t') >= 0 || p.Name.IndexOf('\n') >= 0) continue;
                sb.Append(p.Name).Append('\t').Append(Num(p.X)).Append('\t').Append(Num(p.Y))
                  .Append('\t').Append(Num(p.W)).Append('\t').Append(Num(p.H)).Append('\n');
            }
            return sb.ToString();
        }

        public static List<Place> Parse(string text)
        {
            List<Place> outList = new List<Place>();
            if (string.IsNullOrEmpty(text)) return outList;
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] f = lines[i].Split('\t');
                if (f.Length != 5 || f[0].Trim().Length == 0) continue;
                float x, y, w, h;
                if (!Read(f[1], out x) || !Read(f[2], out y) || !Read(f[3], out w) || !Read(f[4], out h)) continue;
                if (w <= 0f || h <= 0f) continue;
                outList.Add(new Place(f[0].Trim(), x, y, w, h));
            }
            return outList;
        }

        /// The place by name (ordinal, case-insensitive: tab titles), or null.
        public static Place Find(IList<Place> places, string name)
        {
            for (int i = 0; i < places.Count; i++)
                if (string.Equals(places[i].Name, name, System.StringComparison.OrdinalIgnoreCase)) return places[i];
            return null;
        }

        /// Whether a saved place still lies wholly on a screen this size
        /// (another resolution, a smaller window): else it is placed afresh.
        public static bool Fits(Place p, float screenW, float screenH)
        {
            return p != null && p.X >= 0f && p.Y >= 0f && p.X + p.W <= screenW + 0.5f && p.Y + p.H <= screenH + 0.5f;
        }

        private static string Num(float v)
        {
            return v.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static bool Read(string s, out float v)
        {
            return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) &&
                   !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
