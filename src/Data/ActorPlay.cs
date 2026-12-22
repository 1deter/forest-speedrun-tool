using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What a replay needs to work out before it shows a run's actors
    // (Data/ActorTrack; T-1075), kept apart from Unity so it is tested:
    // an actor's recorded look taken apart, how many copies of a kind are
    // on stage at once, which copies get posed this frame, which breaks
    // are due, and which recorded material a copy's renderer takes.
    // ------------------------------------------------------------------

    /// An ActorTrack look, "<scale>;<hex>;<material>,..;<weight>,.." (Game/ActorReader.Look).
    public sealed class ActorLookParts
    {
        public const int MaxRenderers = 400;
        public const int MaxMaterials = 32;
        public const int MaxWeights = 128;

        public float Scale = 1f;
        public bool[] Shown = new bool[0];        // per renderer, in Unity's own order under the root
        public string[] Materials = new string[0];
        public float[] Weights = new float[0];    // blend shapes of the first shown skinned mesh that has any

        public bool AnyShown
        {
            get
            {
                for (int i = 0; i < Shown.Length; i++) if (Shown[i]) return true;
                return false;
            }
        }

        /// Null for an empty or unreadable look (an actor never seen with a
        /// renderer on has none): the copy then stays as its prefab is.
        public static ActorLookParts Parse(string look)
        {
            if (string.IsNullOrEmpty(look)) return null;
            string[] p = look.Split(';');
            if (p.Length < 2) return null;
            ActorLookParts r = new ActorLookParts();
            float scale;
            if (!float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out scale)) return null;
            if (float.IsNaN(scale) || scale < 0.05f || scale > 50f) return null;
            r.Scale = scale;

            string hex = p[1];
            int n = Math.Min(hex.Length * 4, MaxRenderers);
            r.Shown = new bool[n];
            for (int i = 0; i < hex.Length && i * 4 < n; i++)
            {
                char c = hex[i];
                int v = c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : -1;
                if (v < 0) return null;
                for (int b = 0; b < 4 && i * 4 + b < n; b++) r.Shown[i * 4 + b] = (v & (1 << b)) != 0;
            }

            if (p.Length > 2 && p[2].Length > 0)
            {
                string[] m = p[2].Split(',');
                int count = Math.Min(m.Length, MaxMaterials);
                r.Materials = new string[count];
                for (int i = 0; i < count; i++) r.Materials[i] = ActorPlay.MaterialName(m[i]);
            }
            if (p.Length > 3 && p[3].Length > 0)
            {
                string[] w = p[3].Split(',');
                int count = Math.Min(w.Length, MaxWeights);
                r.Weights = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float v;
                    if (!float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || float.IsNaN(v)) v = 0f;
                    r.Weights[i] = Math.Max(0f, Math.Min(1000f, v));
                }
            }
            return r;
        }
    }

    public static class ActorPlay
    {
        /// The most copies of one kind a replay builds: the recorder follows
        /// 16 actors and the boss at a time, whatever their kinds.
        public const int MaxCopiesPerKind = 17;

        /// Each kind in the run with the most of it on stage at one time
        /// (never over MaxCopiesPerKind). The most is reached when one of
        /// them comes on, so only those moments are counted.
        public static void Kinds(List<ActorTrack> actors, List<string> kinds, List<int> most)
        {
            kinds.Clear();
            most.Clear();
            int n = actors.Count;
            float[] gone = new float[n];
            for (int i = 0; i < n; i++) gone[i] = actors[i].GoneAt;
            for (int i = 0; i < n; i++)
            {
                ActorTrack a = actors[i];
                int at = kinds.IndexOf(a.Kind);
                if (at < 0) { at = kinds.Count; kinds.Add(a.Kind); most.Add(0); }
                if (most[at] >= MaxCopiesPerKind) continue;
                int on = 0;
                for (int k = 0; k < n; k++)
                {
                    ActorTrack o = actors[k];
                    if (o.From <= a.From && a.From < gone[k] && o.Kind == a.Kind) on++;
                }
                if (on > most[at]) most[at] = Math.Min(on, MaxCopiesPerKind);
            }
        }

        /// The `max` nearest of the shown ones, into `picked` (indexes into
        /// dist; nearest first). No allocation. Returns how many.
        public static int Nearest(float[] dist, bool[] shown, int n, int[] picked, int max)
        {
            int count = 0;
            max = Math.Min(max, picked.Length);
            for (int i = 0; i < n; i++)
            {
                if (!shown[i]) continue;
                int at = count;
                while (at > 0 && dist[picked[at - 1]] > dist[i]) at--;
                if (at >= max) continue;
                if (count < max) count++;
                for (int k = count - 1; k > at; k--) picked[k] = picked[k - 1];
                picked[at] = i;
            }
            return count;
        }

        /// How many of the run's breaks have happened by t (they are in
        /// time order).
        public static int BreaksUpTo(List<WorldBreak> breaks, float t)
        {
            int lo = 0, hi = breaks.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (breaks[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        /// A material's name without Unity's " (Instance)" tail.
        public static string MaterialName(string name)
        {
            if (name == null) return "";
            const string tail = " (Instance)";
            while (name.EndsWith(tail, StringComparison.Ordinal)) name = name.Substring(0, name.Length - tail.Length);
            return name.Trim();
        }

        /// The recorded material a copy's renderer takes in place of
        /// `current`, or null to keep it. The look names the materials that
        /// were on, not which renderer wore which: a renderer whose own
        /// material is in the list keeps it; another takes the recorded name
        /// that no renderer of the copy has (`onCopy`) and that shares the
        /// longest start with its own, at least MinShared characters
        /// ("EnemySkin_Male" -> "EnemySkin_MaleSkinny"). A guess by name
        /// where the recording holds no more: to be looked at in game.
        public static string MaterialFor(string current, string[] recorded, string[] onCopy)
        {
            current = MaterialName(current);
            if (current.Length == 0 || recorded == null) return null;
            for (int i = 0; i < recorded.Length; i++) if (recorded[i] == current) return null;
            string best = null;
            int bestShared = MinShared - 1;
            for (int i = 0; i < recorded.Length; i++)
            {
                string r = recorded[i];
                if (string.IsNullOrEmpty(r)) continue;
                bool worn = false;
                for (int k = 0; onCopy != null && k < onCopy.Length && !worn; k++) worn = onCopy[k] == r;
                if (worn) continue;
                int shared = 0;
                while (shared < r.Length && shared < current.Length && r[shared] == current[shared]) shared++;
                if (shared > bestShared) { bestShared = shared; best = r; }
            }
            return best;
        }

        public const int MinShared = 6;
    }
}
