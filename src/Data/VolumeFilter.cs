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
        public static bool NeedsPath(string[] frags)
        {
            if (frags == null) return false;
            for (int i = 0; i < frags.Length; i++)
                if (!IsShapeKey(frags[i]) && frags[i].IndexOf('/') >= 0) return true;
            return false;
        }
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
                if (f.Length == 0 || f[0] == '=') continue;   // one shape: ShapeKeys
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

        // --- T-1072: one shape (author, 2026-12-22: "Collision" is the name of the
        // cave rock's 35 colliders and of the lab's 13 boxes, so HIDE by name took
        // both) -----------------------------------------------------------
        //   =a/b/c@x y z  the collider on exactly that path (root first) whose
        //                 bounds centre is there, to 0.1 m. The place tells
        //                 siblings of one name apart ("Collision" x 35).
        // A + in front is not read for it: "only this one" is the screen's job.

        public static bool IsShapeKey(string frag) { return frag != null && frag.Length > 1 && frag[0] == '='; }

        /// The fragment for one shape, or null when the path cannot be a
        /// fragment (a comma would split it in the field, an @ end it early).
        public static string ShapeKey(string fullPath, float x, float y, float z)
        {
            if (string.IsNullOrEmpty(fullPath) || fullPath.IndexOf(',') >= 0 || fullPath.IndexOf('@') >= 0) return null;
            if (fullPath != fullPath.Trim()) return null;
            return "=" + fullPath + "@" + Num(x) + " " + Num(y) + " " + Num(z);
        }

        private static string Num(float v)
        {
            string s = ((float)Math.Round(v, 1)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            return s == "-0.0" ? "0.0" : s;
        }

        /// The field's newest one-shape fragment (the last in it), or -1: what UNDO takes out.
        public static int LastShapeKey(string text)
        {
            string[] current = ParseExclude(text);
            for (int i = current.Length - 1; i >= 0; i--) if (IsShapeKey(current[i])) return i;
            return -1;
        }

        /// How many one-shape fragments the field holds.
        public static int ShapeKeyCount(string text)
        {
            string[] current = ParseExclude(text);
            int n = 0;
            for (int i = 0; i < current.Length; i++) if (IsShapeKey(current[i])) n++;
            return n;
        }

        /// What a row shows for a fragment: "owner / name" for one shape, the
        /// fragment itself otherwise.
        public static string Label(string frag)
        {
            if (!IsShapeKey(frag)) return frag ?? "";
            int at = frag.LastIndexOf('@');
            return ShapeLabel(at > 1 ? frag.Substring(1, at - 1) : frag.Substring(1));
        }

        /// "owner / name" of a path: the name, and before it the nearest parent
        /// named differently (the game nests Collision/Collision), a copy's
        /// " (2)" not counted as a difference. A root object is its name alone.
        public static string ShapeLabel(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return "";
            string[] parts = fullPath.Split('/');
            string name = parts[parts.Length - 1];
            string plain = Plain(name);
            for (int i = parts.Length - 2; i >= 0; i--)
                if (!string.Equals(Plain(parts[i]), plain, StringComparison.OrdinalIgnoreCase))
                    return parts[i] + " / " + name;
            return name;
        }

        // "Collision (2)" -> "Collision"
        private static string Plain(string name)
        {
            int open = name.LastIndexOf(" (", StringComparison.Ordinal);
            if (open <= 0 || name[name.Length - 1] != ')') return name;
            for (int i = open + 2; i < name.Length - 1; i++) if (name[i] < '0' || name[i] > '9') return name;
            return name.Length - 1 > open + 2 ? name.Substring(0, open) : name;
        }

        /// Adds a fragment to the comma-separated field, unless an existing
        /// fragment already covers it.
        public static string AddToExclude(string text, string name)
        {
            if (string.IsNullOrEmpty(name)) return text ?? "";
            string[] current = ParseExclude(text);
            if (IsShapeKey(name))
            {
                // One shape: only the same key covers it. A name fragment that happens
                // to occur in its path ("Cave" in .../Cave_Final_Collision/...) does not.
                for (int i = 0; i < current.Length; i++)
                    if (string.Equals(current[i], name, StringComparison.Ordinal)) return text;
            }
            else if (IsExcluded(name, current)) return text;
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
    // The field's one-shape fragments (=path@x y z), read once when the text
    // changes so the gather compares numbers first and builds a collider's
    // path only when its place matches one.
    // ------------------------------------------------------------------
    public sealed class ShapeKeys
    {
        /// Half the step the place is written in, and a little for float noise.
        public const float Near = 0.06f;

        private readonly string[] _paths;
        private readonly float[] _x, _y, _z;

        private ShapeKeys(List<string> paths, List<float> xyz)
        {
            _paths = paths.ToArray();
            _x = new float[_paths.Length]; _y = new float[_paths.Length]; _z = new float[_paths.Length];
            for (int i = 0; i < _paths.Length; i++) { _x[i] = xyz[i * 3]; _y[i] = xyz[i * 3 + 1]; _z[i] = xyz[i * 3 + 2]; }
        }

        public int Count { get { return _paths.Length; } }

        /// Null when the field names no shape (the usual case: nothing to do).
        /// A fragment that does not read is left out.
        public static ShapeKeys Parse(string[] frags)
        {
            if (frags == null) return null;
            List<string> paths = null;
            List<float> xyz = null;
            for (int i = 0; i < frags.Length; i++)
            {
                string f = frags[i];
                if (!VolumeFilter.IsShapeKey(f)) continue;
                int at = f.LastIndexOf('@');
                if (at < 2) continue;
                string[] n = f.Substring(at + 1).Trim().Split(' ');
                float x, y, z;
                if (n.Length != 3 || !Read(n[0], out x) || !Read(n[1], out y) || !Read(n[2], out z)) continue;
                if (paths == null) { paths = new List<string>(); xyz = new List<float>(); }
                paths.Add(f.Substring(1, at - 1));
                xyz.Add(x); xyz.Add(y); xyz.Add(z);
            }
            return paths == null ? null : new ShapeKeys(paths, xyz);
        }

        private static bool Read(string s, out float v)
        {
            return float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);
        }

        /// A key at this place, or -1: the cheap half, before the path is built.
        /// `from`: continue after an earlier answer (two shapes can share a place).
        public int At(float x, float y, float z, int from)
        {
            for (int i = from < 0 ? 0 : from; i < _paths.Length; i++)
                if (Math.Abs(_x[i] - x) <= Near && Math.Abs(_y[i] - y) <= Near && Math.Abs(_z[i] - z) <= Near) return i;
            return -1;
        }

        public bool PathIs(int key, string fullPath)
        {
            return key >= 0 && key < _paths.Length && string.Equals(_paths[key], fullPath, StringComparison.Ordinal);
        }

        /// Whether a key names the shape on this path at this place.
        public bool Hides(string fullPath, float x, float y, float z)
        {
            for (int k = At(x, y, z, 0); k >= 0; k = At(x, y, z, k + 1))
                if (PathIs(k, fullPath)) return true;
            return false;
        }
    }

    /// The shapes a crosshair ray meets, nearest first, and the one NEXT has stepped to
    /// (T-1066: small shapes inside a big one). Pure; the caller's arrays are sorted in place.
    public static class ShapePick
    {
        /// Sorts the first `count` distances ascending, the ids with them (insertion: a ray meets few).
        public static void Sort(float[] distance, int[] id, int count)
        {
            for (int i = 1; i < count; i++)
            {
                float d = distance[i];
                int v = id[i], j = i - 1;
                while (j >= 0 && distance[j] > d) { distance[j + 1] = distance[j]; id[j + 1] = id[j]; j--; }
                distance[j + 1] = d;
                id[j + 1] = v;
            }
        }

        /// Which of `count` sorted hits is aimed at after `step` presses of NEXT: round to the first past the last; -1 with none.
        public static int At(int count, int step)
        {
            if (count <= 0) return -1;
            int at = step % count;
            return at < 0 ? at + count : at;
        }

        /// The step kept when the shapes under the crosshair changed: 0 unless the stepped-to shape is still there.
        public static int Keep(int[] id, int count, int steppedId, int step)
        {
            if (step == 0) return 0;
            for (int i = 0; i < count; i++) if (id[i] == steppedId) return i;
            return 0;
        }

        /// The step for this pick: where the lit shape is on the line now (Keep), and with a
        /// press of NEXT since the last pick, the one behind it (round to the first).
        public static int Step(int[] id, int count, int litId, int step, bool next)
        {
            if (count <= 0) return 0;
            // a press on the nearest (step 0) starts from it, whatever is lit
            int at = step == 0 ? 0 : Keep(id, count, litId, step);
            return next ? At(count, at + 1) : at;
        }
    }

    /// Shapes hidden as objects (T-1066, PC check 2026-12-22): a shape that moves (a creature's,
    /// anything on a rigidbody) cannot be remembered by its place, so it is remembered by its
    /// object for this session, newest last, with its row's label; and which kind each hide was,
    /// so UNDO walks both kinds back in order. Pure.
    public sealed class ObjectHides
    {
        public readonly System.Collections.Generic.List<int> Ids = new System.Collections.Generic.List<int>();
        public readonly System.Collections.Generic.List<string> Labels = new System.Collections.Generic.List<string>();
        // every hide of this session in order: an object's id, or 0 with the place's fragment
        private readonly System.Collections.Generic.List<int> _orderId = new System.Collections.Generic.List<int>();
        private readonly System.Collections.Generic.List<string> _orderKey = new System.Collections.Generic.List<string>();

        public int Count { get { return Ids.Count; } }

        /// False when it is hidden already.
        public bool Hide(int id, string label)
        {
            if (id == 0 || Ids.Contains(id)) return false;
            Ids.Add(id);
            Labels.Add(label ?? "");
            _orderId.Add(id);
            _orderKey.Add(null);
            return true;
        }

        /// A shape was hidden by its place (a saved fragment): kept for UNDO's order.
        public void HidPlace(string key) { if (key == null) return; PlaceShown(key); _orderId.Add(0); _orderKey.Add(key); }

        /// A place's row was taken away (its x): UNDO no longer stops at it.
        public void PlaceShown(string key)
        {
            for (int i = _orderKey.Count - 1; i >= 0; i--)
                if (_orderId[i] == 0 && string.Equals(_orderKey[i], key, StringComparison.OrdinalIgnoreCase)) { _orderId.RemoveAt(i); _orderKey.RemoveAt(i); }
        }

        /// An object's row goes (its x, UNDO, its object is gone), its place in the order with it.
        public void RemoveAt(int i)
        {
            if (i < 0 || i >= Ids.Count) return;
            int at = _orderId.LastIndexOf(Ids[i]);
            if (at >= 0) { _orderId.RemoveAt(at); _orderKey.RemoveAt(at); }
            Ids.RemoveAt(i);
            Labels.RemoveAt(i);
        }

        public void Clear() { Ids.Clear(); Labels.Clear(); _orderId.Clear(); _orderKey.Clear(); }

        /// What UNDO brings back, the newest hide of this session: 1 an object (`index` in Ids;
        /// the caller removes it with RemoveAt), 0 a place (`key` its fragment, taken out of the
        /// order here; null = the newest saved one, hidden in an earlier session, while `places`
        /// one-shape fragments are left), -1 nothing.
        public int Undo(int places, out int index, out string key)
        {
            index = -1;
            key = null;
            if (_orderId.Count > 0)
            {
                int last = _orderId.Count - 1;
                if (_orderId[last] != 0) { index = Ids.IndexOf(_orderId[last]); return 1; }
                key = _orderKey[last];
                _orderId.RemoveAt(last);
                _orderKey.RemoveAt(last);
                return 0;
            }
            return places > 0 ? 0 : -1;
        }
    }

    /// The largest drawn shapes, one row each (T-1066: LargestList keeps one row per name, and the
    /// game's collision objects share theirs). Slots index the caller's own list. Pure, no allocation.
    public sealed class LargestShapes
    {
        public readonly int[] Slots;
        public readonly float[] Sizes;
        public int Count { get; private set; }

        public LargestShapes(int capacity) { Slots = new int[capacity]; Sizes = new float[capacity]; }

        public void Clear() { Count = 0; }

        public void Add(int slot, float size)
        {
            int cap = Slots.Length, at = Count;
            while (at > 0 && Sizes[at - 1] < size) at--;
            if (at >= cap) return;
            int last = Count < cap ? Count : cap - 1;
            for (int j = last; j > at; j--) { Slots[j] = Slots[j - 1]; Sizes[j] = Sizes[j - 1]; }
            Slots[at] = slot;
            Sizes[at] = size;
            if (Count < cap) Count++;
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
