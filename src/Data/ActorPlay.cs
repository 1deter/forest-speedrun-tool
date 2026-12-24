using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What a replay needs to work out before it shows a run's actors
    // (Data/ActorTrack; T-1075), kept apart from Unity so it is tested:
    // an actor's recorded look taken apart, how many copies of a kind are
    // on stage at once, which copies get posed this frame and which breaks
    // are due.
    // ------------------------------------------------------------------

    /// An ActorTrack look taken apart:
    /// "2;<scale>;<renderer>=<material>[@rrggbb][@d1d2d3d4],..;<n>:<weight>,.."
    /// (Game/ActorReader.Look). The first format, numbered renderers, was
    /// never released and reads as no look.
    public sealed class ActorLookParts
    {
        public const int MaxShown = 64;
        public const int MaxWeights = 128;

        public float Scale = 1f;
        public string[] Renderers = new string[0];   // the shown ones, by key (ActorSet.RendererKeys)
        public string[] Materials = new string[0];   // each one's material name ("" = none read)
        public bool[] Tinted = new bool[0];
        public float[] R = new float[0], G = new float[0], B = new float[0];   // its tint, where Tinted
        /// The live renderer had a property block of its own ("@" after the material, with or
        /// without a tint). A cannibal's skin material is bloody by itself (_Damage1-4 0.4 /
        /// 0.6 / 1 / 0) and a clean one's block sets the four to 0: a copy without them came
        /// out red (PC 2026-12-22). Damage holds four values a renderer, 0 where none was written.
        public bool[] Blocked = new bool[0];
        public float[] Damage = new float[0];
        public int Shaped = -1;                      // which of them the weights are for
        public float[] Weights = new float[0];

        public bool AnyShown { get { return Renderers.Length > 0; } }

        /// Null for an empty or unreadable look (an actor never seen with a
        /// renderer on has none): the copy then stays as its prefab is.
        public static ActorLookParts Parse(string look)
        {
            if (string.IsNullOrEmpty(look)) return null;
            string[] p = look.Split(';');
            if (p.Length < 3 || p[0] != "2") return null;
            ActorLookParts r = new ActorLookParts();
            float scale;
            if (!float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out scale)) return null;
            if (float.IsNaN(scale) || scale < 0.05f || scale > 50f) return null;
            r.Scale = scale;
            if (p[2].Length == 0) return null;

            string[] e = p[2].Split(',');
            int n = Math.Min(e.Length, MaxShown);
            r.Renderers = new string[n];
            r.Materials = new string[n];
            r.Tinted = new bool[n];
            r.R = new float[n];
            r.G = new float[n];
            r.B = new float[n];
            r.Blocked = new bool[n];
            r.Damage = new float[n * 4];
            for (int i = 0; i < n; i++)
            {
                string entry = e[i];
                int eq = entry.IndexOf('=');
                if (eq <= 0) return null;
                r.Renderers[i] = entry.Substring(0, eq);
                string mat = entry.Substring(eq + 1);
                int at = mat.IndexOf('@');
                if (at >= 0)
                {
                    // material[@rrggbb][@d1d2d3d4]: "@" alone = a block with neither.
                    string hex = mat.Substring(at + 1);
                    mat = mat.Substring(0, at);
                    r.Blocked[i] = true;
                    int at2 = hex.IndexOf('@');
                    if (at2 >= 0)
                    {
                        string dmg = hex.Substring(at2 + 1);
                        hex = hex.Substring(0, at2);
                        uint d;
                        if (dmg.Length == 8 && uint.TryParse(dmg, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out d))
                        {
                            r.Damage[i * 4] = ((d >> 24) & 255) / 255f;
                            r.Damage[i * 4 + 1] = ((d >> 16) & 255) / 255f;
                            r.Damage[i * 4 + 2] = ((d >> 8) & 255) / 255f;
                            r.Damage[i * 4 + 3] = (d & 255) / 255f;
                        }
                    }
                    int rgb;
                    if (hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb))
                    {
                        r.Tinted[i] = true;
                        r.R[i] = ((rgb >> 16) & 255) / 255f;
                        r.G[i] = ((rgb >> 8) & 255) / 255f;
                        r.B[i] = (rgb & 255) / 255f;
                    }
                }
                r.Materials[i] = mat;
            }

            if (p.Length > 3 && p[3].Length > 0)
            {
                int colon = p[3].IndexOf(':');
                int which;
                if (colon > 0 && int.TryParse(p[3].Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out which) && which < n)
                {
                    string[] w = p[3].Substring(colon + 1).Split(',');
                    int count = Math.Min(w.Length, MaxWeights);
                    r.Shaped = which;
                    r.Weights = new float[count];
                    for (int i = 0; i < count; i++)
                    {
                        float v;
                        if (!float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || float.IsNaN(v)) v = 0f;
                        r.Weights[i] = Math.Max(0f, Math.Min(1000f, v));
                    }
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
            // A two hour run has thousands of actors, so not each against each: a kind's comings and
            // goings in order of time, and at each coming those come so far less those gone by then.
            List<List<float>> come = new List<List<float>>(), gone = new List<List<float>>();
            for (int i = 0; i < actors.Count; i++)
            {
                ActorTrack a = actors[i];
                int at = kinds.IndexOf(a.Kind);
                if (at < 0)
                {
                    at = kinds.Count;
                    kinds.Add(a.Kind);
                    most.Add(0);
                    come.Add(new List<float>());
                    gone.Add(new List<float>());
                }
                float off = a.GoneAt;
                if (off <= a.From) continue;   // never on stage
                come[at].Add(a.From);
                gone[at].Add(off);
            }
            for (int k = 0; k < kinds.Count; k++)
            {
                List<float> c = come[k], g = gone[k];
                c.Sort();
                g.Sort();
                int left = 0;
                for (int i = 0; i < c.Count; i++)
                {
                    while (left < g.Count && g[left] <= c[i]) left++;
                    most[k] = Math.Max(most[k], Math.Min(i + 1 - left, MaxCopiesPerKind));
                }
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

        /// The run recorded a cannibal, a baby or the boss (an animal is not
        /// an enemy): a replay then hides the live ones (T-1152).
        public static bool HasEnemies(List<ActorTrack> actors)
        {
            if (actors == null) return false;
            for (int i = 0; i < actors.Count; i++)
            {
                string k = actors[i] != null ? actors[i].Kind : null;
                if (!string.IsNullOrEmpty(k) && !k.StartsWith(ActorTrack.AnimalPrefix, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// The run recorded animals (fish, birds and geese too): its copies take the place of
        /// the watcher's own, which are then not drawn (T-2331).
        public static bool HasAnimals(List<ActorTrack> actors)
        {
            if (actors == null) return false;
            for (int i = 0; i < actors.Count; i++)
            {
                string k = actors[i] != null ? actors[i].Kind : null;
                if (!string.IsNullOrEmpty(k) && k.StartsWith(ActorTrack.AnimalPrefix, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// How many of the run's breaks have happened by t (they are in
        /// time order).
        public static int BreaksUpTo(IList<WorldBreak> breaks, float t)
        {
            int lo = 0, hi = breaks.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (breaks[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }
    }
}
