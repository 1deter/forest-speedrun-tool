using UnityEngine;

namespace ForestOverlay.Game
{
    /// The island terrain's height under a point (Terrain.activeTerrain is the
    /// game's MainTerrain; game-notes *Terrain, and the world from above*): NaN when there is none (the
    /// title screen, a load). The run lines read it once per kept point, when
    /// the line is built (T-1149: feet sunk in beach sand put the line under it).
    public static class TerrainGround
    {
        public static float At(Vector3 p)
        {
            Terrain t = Terrain.activeTerrain;
            if (t == null) return float.NaN;
            return t.SampleHeight(p) + t.GetPosition().y;
        }
    }
}
