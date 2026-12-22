using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// One reading of the parts of what the hands hold, filled by the game
    /// side into reusable buffers (Game/HeldFxReader): Key names the part
    /// ("<item id>/<path under its model>"), State its HeldFxTrack bits, Level
    /// its light's brightness (-1 = not recorded).
    public sealed class HeldFxSample
    {
        public int Count;
        public string[] Key = new string[64];
        public int[] State = new int[64];
        public float[] Level = new float[64];

        public void Clear() { Count = 0; }

        public void Add(string key, int state, float level)
        {
            if (Count == Key.Length)
            {
                Array.Resize(ref Key, Count * 2);
                Array.Resize(ref State, Count * 2);
                Array.Resize(ref Level, Count * 2);
            }
            Key[Count] = key; State[Count] = state; Level[Count] = level;
            Count++;
        }
    }

    /// A part's state from T on.
    public struct HeldFxKey
    {
        public float T;
        public int Part;
        public int State;
        public float Level;
    }

    // ------------------------------------------------------------------
    // What the held things did in a run (T-1183, author 2026-12-22: "that it
    // accurately captures the lighter state"): the lighter's flame on or out,
    // the flashlight's light and brightness, a weapon on fire, a molotov or a
    // flare lit, the player on fire,
    // the logs on the shoulder. The game switches parts of the held
    // model on and off, so the track is just that: per part its switches,
    // written when they change. A copy of the model gets the same switches
    // (Game/HeldFx), whatever item it is.
    //
    // The lighter lights by chance (each strike 1 in 2) and goes out by
    // itself after 10 to 34 s, so it cannot be worked out: it is recorded.
    // A flame's flicker is smooth noise the copy makes by itself; nothing of
    // it is written.
    //
    // Own lines in the .run, after the arms' (AnimTrack.Fx), which older
    // readers and the site skip:
    //   hp|<index>|<item id>/<path>                       a part's name
    //   hs|<t>|<index>=<state>[:<level>]|...             its state from t on
    // ------------------------------------------------------------------
    public sealed class HeldFxTrack
    {
        /// The object is switched on / its mesh is drawn / its light shines / it burns.
        public const int Active = 1, Shown = 2, Lit = 4, Burning = 8;

        public const string PartPrefix = "hp", StatePrefix = "hs";

        /// Ids for what is on the player and in no hand slot.
        public const int PlayerFlamesId = -2, LighterFlameId = -3, FirstLogId = -4, SecondLogId = -5;
        /// Not a part: its State counts the lighter's strikes since it last lit.
        public const string Strikes = "-3/#strikes";

        /// Brightness moves less than this are not written (a weak battery
        /// draws a new one every frame).
        public const float LevelThreshold = 0.05f;
        /// More parts than any run needs: a bound, not a plan.
        public const int MaxParts = 512;

        public readonly List<string> Parts = new List<string>();
        public readonly List<HeldFxKey> Keys = new List<HeldFxKey>();

        private readonly Dictionary<string, int> _index = new Dictionary<string, int>();
        private readonly List<int> _state = new List<int>();
        private readonly List<float> _level = new List<float>();

        public bool HasAny { get { return Parts.Count > 0; } }

        /// The item a part's name belongs to; false for a name of another shape.
        public static bool Split(string key, out int id, out string path)
        {
            id = 0; path = "";
            int cut = key == null ? -1 : key.IndexOf('/');
            if (cut <= 0 || !int.TryParse(key.Substring(0, cut), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) return false;
            path = key.Substring(cut + 1);
            return true;
        }

        /// A flickering light's seed from its name: never a whole number, where noise is flat.
        public static float Seed(string name)
        {
            int h = 17;
            for (int i = 0; i < name.Length; i++) h = (h * 31 + name[i]) % 1000003;
            return h % 200 + 0.3f;
        }

        /// A value that jumps every `every` seconds, random to look at but the same at the same
        /// time of a run. `whole`: whole numbers without `max`, as Unity's Random.Range gives them.
        public static float Jump(float seed, float t, float every, float min, float max, bool whole)
        {
            double step = every > 0.001f ? Math.Floor(t / every + 1e-4) : Math.Floor(t * 60.0);
            double x = Math.Sin(step * 12.9898 + seed * 78.233) * 43758.5453;
            float v = min + (max - min) * (float)(x - Math.Floor(x));
            return whole ? (float)Math.Max(min, Math.Min(max - 1f, Math.Floor(v))) : v;
        }

        // --- recording -------------------------------------------------------

        /// The parts read at `t`. One not in the sample (its item is put away) keeps its last state.
        public void Add(float t, HeldFxSample s)
        {
            float at = (float)(Math.Floor(t * 1000.0 + 1e-4) / 1000.0);
            for (int i = 0; i < s.Count; i++)
            {
                int part;
                if (!_index.TryGetValue(s.Key[i], out part))
                {
                    part = AddPart(s.Key[i]);
                    if (part < 0) continue;
                }
                float level = s.Level[i] < 0f ? -1f : (float)(Math.Round(s.Level[i] * 100.0) / 100.0);
                bool levelMoved = (level < 0f) != (_level[part] < 0f) || Math.Abs(level - _level[part]) > LevelThreshold ||
                                  (level == 0f && _level[part] != 0f);   // gone out: whatever the step
                if (s.State[i] == _state[part] && !levelMoved) continue;
                HeldFxKey k;
                k.T = at; k.Part = part; k.State = s.State[i]; k.Level = level;
                Keys.Add(k);
                _state[part] = k.State;
                _level[part] = k.Level;
            }
        }

        private int AddPart(string key)
        {
            if (Parts.Count >= MaxParts) return -1;
            int part = Parts.Count;
            Parts.Add(key);
            _index[key] = part;
            _state.Add(-1);
            _level.Add(-1f);
            return part;
        }

        // --- the file ----------------------------------------------------------

        public void Write(StringBuilder sb, string nl)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < Parts.Count; i++)
                sb.Append(PartPrefix).Append('|').Append(i.ToString(inv)).Append('|')
                  .Append(Parts[i].Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' ')).Append(nl);
            for (int i = 0; i < Keys.Count; )
            {
                float t = Keys[i].T;
                sb.Append(StatePrefix).Append('|').Append(t.ToString("0.###", inv));
                for (; i < Keys.Count && Keys[i].T == t; i++)
                {
                    sb.Append('|').Append(Keys[i].Part.ToString(inv)).Append('=').Append(Keys[i].State.ToString(inv));
                    if (Keys[i].Level >= 0f) sb.Append(':').Append(Keys[i].Level.ToString("0.##", inv));
                }
                sb.Append(nl);
            }
        }

        public static bool IsLine(string first) { return first == PartPrefix || first == StatePrefix; }

        /// One of its lines, split at '|'. A broken one is skipped.
        public void Read(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            if (p[0] == PartPrefix)
            {
                int index;
                // The index is the line's place; one that is not would shift every state after it.
                if (p.Length >= 3 && int.TryParse(p[1], NumberStyles.Integer, inv, out index) && index == Parts.Count) AddPart(p[2]);
                return;
            }
            float t;
            if (p.Length < 3 || !float.TryParse(p[1], NumberStyles.Float, inv, out t)) return;
            for (int i = 2; i < p.Length; i++)
            {
                int eq = p[i].IndexOf('=');
                if (eq <= 0) continue;
                int colon = p[i].IndexOf(':', eq);
                string state = colon < 0 ? p[i].Substring(eq + 1) : p[i].Substring(eq + 1, colon - eq - 1);
                HeldFxKey k;
                k.T = t; k.Level = -1f;
                if (!int.TryParse(p[i].Substring(0, eq), NumberStyles.Integer, inv, out k.Part) || k.Part < 0 || k.Part >= Parts.Count) continue;
                if (!int.TryParse(state, NumberStyles.Integer, inv, out k.State)) continue;
                if (colon >= 0 && !float.TryParse(p[i].Substring(colon + 1), NumberStyles.Float, inv, out k.Level)) k.Level = -1f;
                Keys.Add(k);
            }
        }

        // --- playback ------------------------------------------------------------

        /// The states at a time that mostly moves forward: each step reads
        /// only the keys since the last one, a step back starts over.
        public sealed class Cursor
        {
            private readonly HeldFxTrack _track;
            private int _next;
            private float _t = float.NegativeInfinity;
            /// Per part; -1 = nothing recorded for it yet.
            public readonly int[] State;
            public readonly float[] Level;

            public Cursor(HeldFxTrack track)
            {
                _track = track;
                State = new int[track.Parts.Count];
                Level = new float[track.Parts.Count];
                Reset();
            }

            private void Reset()
            {
                _next = 0;
                for (int i = 0; i < State.Length; i++) { State[i] = -1; Level[i] = -1f; }
            }

            /// True when a state may differ from the last call's.
            public bool MoveTo(float t)
            {
                bool changed = float.IsNegativeInfinity(_t);
                if (t < _t) { Reset(); changed = true; }
                _t = t;
                while (_next < _track.Keys.Count && _track.Keys[_next].T <= t)
                {
                    HeldFxKey k = _track.Keys[_next++];
                    if (k.Part >= State.Length) continue;
                    State[k.Part] = k.State;
                    Level[k.Part] = k.Level;
                    changed = true;
                }
                return changed;
            }
        }
    }
}
