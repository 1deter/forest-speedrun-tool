namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Runs tab's small island map beside the plane spawn list (T-0605):
    // where a world point lies on its picture (src/Assets/island-map.jpg,
    // scripts/bake-spawn-map.py - the site's relief of the terrain dump,
    // 3500 m square at (-1750, -1742.63)). The picture is drawn as the
    // practice Map tab shows the island (Data/MapView: +x to the right, +z
    // up), so (u, v) is 0..1 from its top-left corner. Pure: linked into
    // the tests.
    // ------------------------------------------------------------------
    public static class SpawnMap
    {
        public const float MinX = -1750f, MinZ = -1742.63f, Size = 3500f;

        public static void UV(float x, float z, out float u, out float v)
        {
            u = (x - MinX) / Size;
            v = (MinZ + Size - z) / Size;
        }

        /// The site nearest to (u, v) within `reach` (0..1 units), else -1:
        /// a dot the pointer is on.
        public static int Nearest(float u, float v, float reach)
        {
            int best = -1;
            float bestD = reach * reach;
            for (int i = 0; i < PlaneSites.All.Length; i++)
            {
                float su, sv;
                UV(PlaneSites.All[i].X, PlaneSites.All[i].Z, out su, out sv);
                float d = (su - u) * (su - u) + (sv - v) * (sv - v);
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }
    }
}
