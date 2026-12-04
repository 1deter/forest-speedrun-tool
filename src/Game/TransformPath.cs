using System.Text;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // An object's scene path, "Root/Child/Name" - how the keepers name a
    // door, an elevator or an area in a savestate. Moved out of the bridge's
    // ObjectProbe (T-0472: the dev tooling is not in the release build) with
    // its text unchanged: saved files hold these paths.
    // ------------------------------------------------------------------
    public static class TransformPath
    {
        public static string Of(Transform t)
        {
            StringBuilder sb = new StringBuilder(t.name);
            int guard = 0;
            for (Transform p = t.parent; p != null && guard < 40; p = p.parent, guard++) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }
    }
}
