using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One zone of small things (meds and coins at the snow camp, lake
    // plants) in a scene that each capture and Quick load unloads: what it
    // is called, then where it stands, its seed and what was taken from it
    // as a GreebleRecord (T-2856; the game side is Game/StreamedZones).
    //
    //   Greeble_Meds:-15.00,250.01,-1663.50:47816:fffffdfdfd
    //
    // The zone is a new object once its scene is back, so it is known by
    // name and place. `GivenTo` is the object that has its marks: the scene
    // can go a second time, and one object gets them only once.
    // ------------------------------------------------------------------
    public sealed class ZoneMarks
    {
        public string Name = "";
        public GreebleRecord At = new GreebleRecord();
        public int GivenTo;   // instance id, 0 = none yet

        /// A name that fits the file's line.
        public static string Plain(string name)
        {
            return (name ?? "").Replace(':', '_').Replace(';', '_').Replace('\n', '_').Replace('\r', '_').Trim();
        }

        public string Format() { return Plain(Name) + ":" + At.Format(); }

        public static bool TryParse(string text, out ZoneMarks marks)
        {
            marks = null;
            int cut = text != null ? text.IndexOf(':') : -1;
            if (cut < 0) return false;
            GreebleRecord at;
            if (!GreebleRecord.TryParse(text.Substring(cut + 1), out at)) return false;
            marks = new ZoneMarks();
            marks.Name = Plain(text.Substring(0, cut));
            marks.At = at;
            return true;
        }

        /// What can't be read is left out. Null: none.
        public static List<ZoneMarks> ParseAll(IList<string> lines)
        {
            List<ZoneMarks> all = new List<ZoneMarks>();
            for (int i = 0; lines != null && i < lines.Count; i++)
            {
                ZoneMarks m;
                if (TryParse(lines[i], out m)) all.Add(m);
            }
            return all;
        }

        /// The one of this name at this place, or null.
        public static ZoneMarks Of(List<ZoneMarks> all, string name, float x, float y, float z)
        {
            string plain = null;
            for (int i = 0; i < all.Count; i++)
            {
                GreebleRecord a = all[i].At;
                if (System.Math.Abs(a.X - x) > GreebleRecord.Tolerance || System.Math.Abs(a.Y - y) > GreebleRecord.Tolerance || System.Math.Abs(a.Z - z) > GreebleRecord.Tolerance) continue;
                if (plain == null) plain = Plain(name);
                if (all[i].Name == plain) return all[i];
            }
            return null;
        }

        /// How many of its things are gone.
        public int Gone
        {
            get
            {
                int n = 0;
                for (int i = 0; i < At.States.Length; i++) if (At.States[i] == GreebleRecord.Taken) n++;
                return n;
            }
        }
    }
}
