using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// How the runner's body and held things look now, filled by the game
    /// side into reusable buffers (Game/BodyLookReader). Per part: its name,
    /// shown or not, its mesh and its materials joined by commas. The strings
    /// are the reader's own and change only when the look does.
    public sealed class BodyLookSample
    {
        public int Count;
        public string[] Key = new string[128];
        public bool[] Shown = new bool[128];
        public string[] Mesh = new string[128];
        public string[] Materials = new string[128];
        /// Its wounds, `_Damage1` to `_Damage4`, and its colour (cold skin is paler;
        /// 0, 0, 0 = the material's own); null = it has neither.
        public float[][] Skin = new float[128][];

        public void Clear() { Count = 0; }

        public void Add(string key, bool shown, string mesh, string materials, float[] skin)
        {
            if (Count == Key.Length)
            {
                Array.Resize(ref Key, Count * 2);
                Array.Resize(ref Shown, Count * 2);
                Array.Resize(ref Mesh, Count * 2);
                Array.Resize(ref Materials, Count * 2);
                Array.Resize(ref Skin, Count * 2);
            }
            Key[Count] = key; Shown[Count] = shown; Mesh[Count] = mesh; Materials[Count] = materials; Skin[Count] = skin;
            Count++;
        }
    }

    /// A part's look from T on. Mesh and Materials are places in Names; Mesh -1 = hidden.
    public struct BodyLookKey
    {
        public float T;
        public int Part;
        public int Mesh;
        public int[] Materials;
    }

    /// A part's skin from T on (BodyLookSample.Skin).
    public struct SkinKey
    {
        public float T;
        public int Part;
        public float[] Values;
    }

    // ------------------------------------------------------------------
    // What the runner looked like in a run (T-1184, author 2026-12-22: "we
    // want to preserve all of the relevant sound, visual and animation
    // effects"): clothes, armour and the pieces that broke off, blood, mud
    // and paint. The game shows each of them by switching a mesh of the body
    // on or off or giving it another mesh or material, so the track is the
    // body's visible meshes by name, written when one changes. The replay's
    // copy is dressed from the same names (Game/BodyLookCopy): every install has
    // the same meshes and materials.
    //
    // A part is first written when it is first seen; what a run never names
    // was never seen in it. Held things (item id 0 and up) are here for their
    // materials (blood, paint) only: Data/HeldFxTrack says what of them shows.
    //
    // Own lines in the .run, after the held things', skipped by older readers
    // and the site:
    //   la|<index>|<name>                       a mesh's or a material's name
    //   lp|<index>|<item id>/<path>             a part's name (item id -1 = the body)
    //   lk|<t>|<part>=<mesh>,<material>,...|... its look from t on; "<part>=-" = hidden
    //   ls|<t>|<part>|<d1>|<d2>|<d3>|<d4>|<r>|<g>|<b>  a part's wounds and colour from t on
    // ------------------------------------------------------------------
    public sealed class BodyLookTrack
    {
        public const int BodyId = -1;
        public const int SkinValues = 7;
        /// A smaller change of a wound or a colour is not written.
        public const float SkinThreshold = 0.04f;
        /// Bounds, not plans.
        public const int MaxParts = 1024, MaxNames = 4096;

        public readonly List<string> Names = new List<string>();
        public readonly List<string> Parts = new List<string>();
        public readonly List<BodyLookKey> Keys = new List<BodyLookKey>();
        public readonly List<SkinKey> Skin = new List<SkinKey>();

        private readonly Dictionary<string, int> _nameIndex = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _partIndex = new Dictionary<string, int>();
        // What was last written for each part.
        private readonly List<bool> _shown = new List<bool>();
        private readonly List<string> _mesh = new List<string>();
        private readonly List<string> _materials = new List<string>();
        private readonly List<float[]> _skin = new List<float[]>();

        public bool HasAny { get { return Parts.Count > 0; } }

        /// A name as it can stand in a line.
        public static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            const string instance = " (Instance)";
            while (name.EndsWith(instance, StringComparison.Ordinal)) name = name.Substring(0, name.Length - instance.Length);
            return name.Replace('|', ' ').Replace(',', ' ').Replace('\r', ' ').Replace('\n', ' ');
        }

        // --- recording -------------------------------------------------------

        public void Add(float t, BodyLookSample s)
        {
            float at = (float)(Math.Floor(t * 1000.0 + 1e-4) / 1000.0);
            for (int i = 0; i < s.Count; i++)
            {
                int part;
                if (!_partIndex.TryGetValue(s.Key[i], out part))
                {
                    if (!s.Shown[i] || Parts.Count >= MaxParts) continue;   // never seen yet
                    part = AddPart(s.Key[i]);
                }
                if (s.Shown[i] && s.Skin[i] != null && SkinMoved(_skin[part], s.Skin[i])) AddSkin(at, part, s.Skin[i]);
                if (s.Shown[i] == _shown[part] &&
                    (!s.Shown[i] || (string.Equals(s.Mesh[i], _mesh[part]) && string.Equals(s.Materials[i], _materials[part])))) continue;
                BodyLookKey k;
                k.T = at; k.Part = part;
                k.Mesh = s.Shown[i] ? NameIndex(s.Mesh[i]) : -1;
                k.Materials = s.Shown[i] ? NameIndexes(s.Materials[i]) : null;
                Keys.Add(k);
                _shown[part] = s.Shown[i];
                _mesh[part] = s.Mesh[i];
                _materials[part] = s.Materials[i];
            }
        }

        private void AddSkin(float at, int part, float[] now)
        {
            SkinKey k;
            k.T = at; k.Part = part;
            k.Values = new float[SkinValues];
            for (int i = 0; i < SkinValues; i++) k.Values[i] = (float)(Math.Round(now[i] * 100.0) / 100.0);
            Skin.Add(k);
            _skin[part] = k.Values;
        }

        /// `last` null = nothing written: a part with no wound and its own colour needs no line.
        private static bool SkinMoved(float[] last, float[] now)
        {
            for (int i = 0; i < SkinValues; i++)
            {
                float before = last != null ? last[i] : 0f;
                if (Math.Abs(now[i] - before) > SkinThreshold) return true;
                if (now[i] <= 0f && before > 0f) return true;   // clean again: whatever the step
            }
            return false;
        }

        private int AddPart(string key)
        {
            int part = Parts.Count;
            Parts.Add(key);
            _partIndex[key] = part;
            _shown.Add(false);
            _mesh.Add(null);
            _materials.Add(null);
            _skin.Add(null);
            return part;
        }

        private int NameIndex(string name)
        {
            if (name == null) name = "";
            int i;
            if (_nameIndex.TryGetValue(name, out i)) return i;
            if (Names.Count >= MaxNames) return 0;
            i = Names.Count;
            Names.Add(name);
            _nameIndex[name] = i;
            return i;
        }

        private int[] NameIndexes(string joined)
        {
            string[] names = (joined ?? "").Split(',');
            int[] at = new int[names.Length];
            for (int i = 0; i < names.Length; i++) at[i] = NameIndex(names[i]);
            return at;
        }

        // --- the file ----------------------------------------------------------

        public void Write(StringBuilder sb, string nl)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < Names.Count; i++) sb.Append("la|").Append(i.ToString(inv)).Append('|').Append(CleanName(Names[i])).Append(nl);
            for (int i = 0; i < Parts.Count; i++)
                sb.Append("lp|").Append(i.ToString(inv)).Append('|').Append(Parts[i].Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' ')).Append(nl);
            for (int i = 0; i < Keys.Count; )
            {
                float t = Keys[i].T;
                sb.Append("lk|").Append(t.ToString("0.###", inv));
                for (; i < Keys.Count && Keys[i].T == t; i++)
                {
                    BodyLookKey k = Keys[i];
                    sb.Append('|').Append(k.Part.ToString(inv)).Append('=');
                    if (k.Mesh < 0) { sb.Append('-'); continue; }
                    sb.Append(k.Mesh.ToString(inv));
                    for (int m = 0; k.Materials != null && m < k.Materials.Length; m++) sb.Append(',').Append(k.Materials[m].ToString(inv));
                }
                sb.Append(nl);
            }
            for (int i = 0; i < Skin.Count; i++)
            {
                sb.Append("ls|").Append(Skin[i].T.ToString("0.###", inv)).Append('|').Append(Skin[i].Part.ToString(inv));
                for (int v = 0; v < SkinValues; v++) sb.Append('|').Append(Skin[i].Values[v].ToString("0.##", inv));
                sb.Append(nl);
            }
        }

        public static bool IsLine(string first) { return first == "la" || first == "lp" || first == "lk" || first == "ls"; }

        /// One of its lines, split at '|'. A broken one is skipped.
        public void Read(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            if (p[0] == "la" || p[0] == "lp")
            {
                int index;
                List<string> to = p[0] == "la" ? Names : Parts;
                // The index is the line's place; one that is not would shift every one after it.
                if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.Integer, inv, out index) || index != to.Count) return;
                if (p[0] == "lp") AddPart(p[2]);
                else { Names.Add(p[2]); _nameIndex[p[2]] = index; }
                return;
            }
            float t;
            if (p.Length < 3 || !float.TryParse(p[1], NumberStyles.Float, inv, out t)) return;
            if (p[0] == "ls")
            {
                SkinKey s;
                s.T = t;
                if (p.Length < 3 + SkinValues || !int.TryParse(p[2], NumberStyles.Integer, inv, out s.Part) || s.Part < 0 || s.Part >= Parts.Count) return;
                s.Values = new float[SkinValues];
                for (int i = 0; i < SkinValues; i++) if (!float.TryParse(p[3 + i], NumberStyles.Float, inv, out s.Values[i])) return;
                Skin.Add(s);
                return;
            }
            for (int i = 2; i < p.Length; i++)
            {
                int eq = p[i].IndexOf('=');
                BodyLookKey k;
                if (eq <= 0 || !int.TryParse(p[i].Substring(0, eq), NumberStyles.Integer, inv, out k.Part) || k.Part < 0 || k.Part >= Parts.Count) continue;
                k.T = t; k.Mesh = -1; k.Materials = null;
                string look = p[i].Substring(eq + 1);
                if (look != "-")
                {
                    string[] parts = look.Split(',');
                    int[] at = new int[parts.Length];
                    bool good = true;
                    for (int n = 0; n < parts.Length; n++)
                        good &= int.TryParse(parts[n], NumberStyles.Integer, inv, out at[n]) && at[n] >= 0 && at[n] < Names.Count;
                    if (!good) continue;
                    k.Mesh = at[0];
                    k.Materials = new int[at.Length - 1];
                    Array.Copy(at, 1, k.Materials, 0, k.Materials.Length);
                }
                Keys.Add(k);
            }
        }

        // --- playback ------------------------------------------------------------

        /// Per part the key that holds at a time, which mostly moves forward
        /// (a step back starts over); -1 = the part was not seen yet (Skin: no wound or colour yet).
        public sealed class Cursor
        {
            private readonly BodyLookTrack _track;
            private int _next, _nextSkin;
            private float _t = float.NegativeInfinity;
            public readonly int[] Key, Skin;

            public Cursor(BodyLookTrack track)
            {
                _track = track;
                Key = new int[track.Parts.Count];
                Skin = new int[track.Parts.Count];
                Reset();
            }

            private void Reset()
            {
                _next = 0; _nextSkin = 0;
                for (int i = 0; i < Key.Length; i++) { Key[i] = -1; Skin[i] = -1; }
            }

            /// True when something may differ from the last call's.
            public bool MoveTo(float t)
            {
                bool changed = float.IsNegativeInfinity(_t);
                if (t < _t) { Reset(); changed = true; }
                _t = t;
                for (; _next < _track.Keys.Count && _track.Keys[_next].T <= t; _next++)
                {
                    int part = _track.Keys[_next].Part;
                    if (part < Key.Length) Key[part] = _next;
                    changed = true;
                }
                for (; _nextSkin < _track.Skin.Count && _track.Skin[_nextSkin].T <= t; _nextSkin++)
                {
                    int part = _track.Skin[_nextSkin].Part;
                    if (part < Skin.Length) Skin[part] = _nextSkin;
                    changed = true;
                }
                return changed;
            }
        }
    }
}
