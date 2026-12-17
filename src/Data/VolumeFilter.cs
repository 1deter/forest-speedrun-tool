using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Filtering for the collider / trigger debug views.
    //
    // The world is full of huge volumes - area bounds, cave load boxes,
    // terrain - that swamp the small hitboxes a runner is actually looking
    // for. Two filters: a size cap on a volume's largest side, and an
    // exclude list of name fragments matched against the GameObject name.
    //
    // Pure, so it is linked into the tests. Game/DebugDraw applies it.
    // ------------------------------------------------------------------
    public static class VolumeFilter
    {
        /// Splits the comma-separated exclude field into trimmed, non-empty
        /// fragments. Called when the text changes, not per frame.
        public static string[] ParseExclude(string text)
        {
            List<string> parts = new List<string>();
            if (string.IsNullOrEmpty(text)) return parts.ToArray();

            string[] raw = text.Split(',');
            for (int i = 0; i < raw.Length; i++)
            {
                string p = raw[i].Trim();
                if (p.Length > 0) parts.Add(p);
            }
            return parts.ToArray();
        }

        /// Case-insensitive substring match against any fragment.
        public static bool IsExcluded(string name, string[] exclude)
        {
            if (exclude == null || name == null) return false;
            for (int i = 0; i < exclude.Length; i++)
            {
                string e = exclude[i];
                if (e.Length > 0 && name.IndexOf(e, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        // --- v0.24.198: paths, layers, "only" (runners: items share generic
        // names - "Collision", "default" - so a name alone hid too much or
        // too little) ----------------------------------------------------
        //   frag          the object's name contains it
        //   a/b           its path (parents/name) contains it
        //   layer:Prop    its Unity layer is that one
        //   +frag         show ONLY volumes matching one of the + fragments
        //                 (any of the three forms after the +)

        /// Whether a fragment needs the object's path / layer read.
        public static bool NeedsPath(string[] frags) { return Any(frags, '/'); }
        public static bool NeedsLayer(string[] frags)
        {
            if (frags == null) return false;
            for (int i = 0; i < frags.Length; i++)
                if (Strip(frags[i]).StartsWith("layer:", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// Hidden by the field: an exclude matches, or there are + fragments
        /// and none matches. path / layer may be null when not needed.
        public static bool IsHidden(string name, string path, string layer, string[] frags)
        {
            if (frags == null || frags.Length == 0) return false;
            bool anyInclude = false, included = false;
            for (int i = 0; i < frags.Length; i++)
            {
                string f = frags[i];
                if (f.Length == 0) continue;
                bool include = f[0] == '+';
                string body = Strip(f);
                if (body.Length == 0) continue;
                bool hit = Matches(body, name, path, layer);
                if (include) { anyInclude = true; if (hit) included = true; }
                else if (hit) return true;
            }
            return anyInclude && !included;
        }

        private static bool Matches(string frag, string name, string path, string layer)
        {
            if (frag.StartsWith("layer:", StringComparison.OrdinalIgnoreCase))
                return layer != null && string.Equals(layer, frag.Substring(6).Trim(), StringComparison.OrdinalIgnoreCase);
            if (frag.IndexOf('/') >= 0)
                return path != null && path.IndexOf(frag, StringComparison.OrdinalIgnoreCase) >= 0;
            return name != null && name.IndexOf(frag, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Strip(string f)
        {
            return f.Length > 0 && f[0] == '+' ? f.Substring(1).Trim() : f;
        }

        private static bool Any(string[] frags, char c)
        {
            if (frags == null) return false;
            for (int i = 0; i < frags.Length; i++) if (frags[i].IndexOf(c) >= 0) return true;
            return false;
        }

        /// Adds a fragment to the comma-separated field, unless an existing
        /// fragment already covers it.
        public static string AddToExclude(string text, string name)
        {
            if (string.IsNullOrEmpty(name)) return text ?? "";
            string[] current = ParseExclude(text);
            if (IsExcluded(name, current)) return text;
            return current.Length == 0 ? name : string.Join(", ", current) + ", " + name;
        }

        /// The field without its `index`th fragment (Views' HIDDEN list, a row's x, T-0773);
        /// the text as it was for an index out of range.
        public static string RemoveAt(string text, int index)
        {
            string[] current = ParseExclude(text);
            if (index < 0 || index >= current.Length) return text ?? "";
            List<string> kept = new List<string>(current);
            kept.RemoveAt(index);
            return string.Join(", ", kept.ToArray());
        }
    }

    // ------------------------------------------------------------------
    // The N biggest volumes still drawn, largest first - the likely
    // candidates for the exclude list. Fixed arrays, no allocation per add.
    // A name already listed keeps only its biggest size, so one repeated
    // prefab cannot fill the whole list.
    // ------------------------------------------------------------------
    public sealed class LargestList
    {
        public readonly string[] Names;
        public readonly float[] Sizes;
        public int Count { get; private set; }

        public LargestList(int capacity)
        {
            Names = new string[capacity];
            Sizes = new float[capacity];
        }

        public int Capacity { get { return Names.Length; } }

        public void Clear()
        {
            for (int i = 0; i < Count; i++) Names[i] = null;
            Count = 0;
        }

        /// True if a volume this big could enter the list. Lets the caller
        /// skip reading a Unity object's name (which allocates) when not.
        public bool WouldRank(float size)
        {
            return Count < Capacity || size > Sizes[Count - 1];
        }

        public void Add(string name, float size)
        {
            for (int i = 0; i < Count; i++)
            {
                if (Names[i] != name) continue;
                if (size <= Sizes[i]) return;
                RemoveAt(i);
                break;
            }

            int at = Count;
            while (at > 0 && Sizes[at - 1] < size) at--;
            if (at >= Capacity) return;

            int last = Count < Capacity ? Count : Capacity - 1;
            for (int j = last; j > at; j--)
            {
                Names[j] = Names[j - 1];
                Sizes[j] = Sizes[j - 1];
            }
            Names[at] = name;
            Sizes[at] = size;
            if (Count < Capacity) Count++;
        }

        private void RemoveAt(int i)
        {
            for (int j = i; j < Count - 1; j++)
            {
                Names[j] = Names[j + 1];
                Sizes[j] = Sizes[j + 1];
            }
            Count--;
            Names[Count] = null;
        }
    }
}
