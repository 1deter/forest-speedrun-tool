using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Numbers and vectors written as text, invariant culture: "1.5",
    // "x,y,z" (spaces and parentheses allowed). The saved enemy and
    // family lines (EnemyRecord) and the bridge's commands read them; moved
    // out of BridgeCommand so the release build has them without the
    // bridge (T-0472).
    // ------------------------------------------------------------------
    public static class VectorText
    {
        public static bool TryParseFloat(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        /// "x,y,z" (spaces and parentheses allowed).
        public static bool TryParseVector3(string text, out Vector3 v)
        {
            v = Vector3.zero;
            float[] f;
            if (!TryParseFloats(text, 3, out f)) return false;
            v = new Vector3(f[0], f[1], f[2]);
            return true;
        }

        public static bool TryParseVector2(string text, out Vector2 v)
        {
            v = default(Vector2);
            float[] f;
            if (!TryParseFloats(text, 2, out f)) return false;
            v = new Vector2(f[0], f[1]);
            return true;
        }

        private static bool TryParseFloats(string text, int count, out float[] values)
        {
            values = null;
            if (text == null) return false;
            string[] parts = text.Trim().TrimStart('(').TrimEnd(')').Split(',');
            if (parts.Length != count) return false;

            float[] f = new float[count];
            for (int i = 0; i < count; i++)
                if (!TryParseFloat(parts[i].Trim(), out f[i])) return false;
            values = f;
            return true;
        }
    }
}
