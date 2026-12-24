using UnityEngine;

namespace ForestOverlay.Data
{
    /// Which log of a building a recorded one is, by where and how it lay: its
    /// number in the live building is not its number in the prefab (T-1589).
    public static class LogMatch
    {
        // Two at one place: the one that lies the same way.
        private const float TurnCounts = 0.01f;

        /// The nearest within reach that no other has taken; -1 for none.
        public static int Nearest(Vector3[] places, Turn[] turns, bool[] taken, Vector3 p, Turn r, float reach)
        {
            int best = -1;
            float at = float.MaxValue;
            for (int i = 0; i < places.Length; i++)
            {
                float d = (places[i] - p).sqrMagnitude;
                if (taken != null && taken[i] || d > reach * reach) continue;
                d += TurnCounts * (1f - Mathf.Abs(Turn.Dot(turns[i], r)));
                if (d < at) { at = d; best = i; }
            }
            return best;
        }
    }
}
