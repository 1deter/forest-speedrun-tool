using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// How far the drawn body was from the recorded position at T.
    public struct BodyLagKey
    {
        public float T;
        public Vector3 D;
    }

    // ------------------------------------------------------------------
    // Where the runner's body, with the camera on it, was drawn (T-1626):
    // the game eases it to the player's position over 0.06 s
    // (ForceLocalPosZero, game-notes *A copy of the player's body*), so it
    // trails by about 0.15 m walking and 0.8 m running, and by nothing on a
    // rope or a ride. The replay put its copy on the player's position: the
    // camera ran ahead of the run's by that much.
    //
    // Own line in the .run, with a position sample's time; skipped by older
    // readers and the site:
    //   bl|<t>|<x>|<y>|<z>     the body's place minus the position in "s"
    // Between two keys it moves evenly, as the position does; one is left
    // out while nothing changes. No line = a run from before: the body is
    // shown at the position, as it always was.
    // ------------------------------------------------------------------
    public sealed class BodyLagTrack
    {
        public const string Prefix = "bl";
        /// A change below this is not worth a key (the game itself leaves the body alone under 0.01 m).
        public const float Least = 0.005f;

        public readonly KeyList<BodyLagKey> Keys = new KeyList<BodyLagKey>();
        private float _seen;   // recording: the last reading's time

        /// Recording: read with the position sample of `t`.
        public void Add(float t, Vector3 d)
        {
            BodyLagKey k;
            int n = Keys.Count;
            if (n > 0)
            {
                BodyLagKey last = Keys[n - 1];
                if (t <= last.T) return;
                if ((d - last.D).sqrMagnitude < Least * Least) { _seen = t; return; }
                // It stood still until the reading before this one.
                if (_seen > last.T) { k.T = _seen; k.D = last.D; Keys.Add(k); }
            }
            k.T = t;
            k.D = d;
            Keys.Add(k);
            _seen = t;
        }

        /// At `t`; the first key before it, the last one after it.
        public Vector3 At(float t)
        {
            int lo = 0, hi = Keys.Count;
            if (hi == 0) return Vector3.zero;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Keys[mid].T < t) lo = mid + 1; else hi = mid;
            }
            if (lo == 0) return Keys[0].D;
            if (lo == Keys.Count) return Keys[lo - 1].D;
            BodyLagKey a = Keys[lo - 1], b = Keys[lo];
            float span = b.T - a.T;
            return span <= 0f ? b.D : a.D + (b.D - a.D) * ((t - a.T) / span);
        }

        /// One of its lines, split at '|'. A broken one, or one out of order, is skipped.
        public void Read(string[] p)
        {
            BodyLagKey k;
            if (p.Length < 5 || !N(p[1], out k.T) || !N(p[2], out k.D.x) || !N(p[3], out k.D.y) || !N(p[4], out k.D.z)) return;
            if (Keys.Count > 0 && k.T < Keys[Keys.Count - 1].T) return;
            Keys.Add(k);
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
