using System;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's bottom-left lines (the build mission tally "GATHER LOGS
    // 0/4", pickups, tutorials) are all children of one grid, HudGui.Grid
    // (game-notes *The bottom-left HUD messages*). They are the
    // watcher's, so a replay moves the grid off screen (T-1130) and shows the
    // runner's in its place (T-1603, Game/UiWatch, Game/UiStage). Moved,
    // not switched off: the game reads the grid's active state before it
    // adds a line, and the inventory switches it itself.
    // ------------------------------------------------------------------
    public static class GameHudLines
    {
        private static readonly Parked _parked = new Parked();
        private static Transform _grid;
        private static FieldInfo _gridField;

        /// Call every frame while the lines are to be away. True the frame they first go.
        public static bool Hide()
        {
            Transform t = Grid();
            if (t == null) return false;
            if (!ReferenceEquals(t, _grid)) { _parked.Forget(); _grid = t; }
            bool first = !_parked.On;
            Vector3 p = t.localPosition;
            p.x = _parked.Park(p.x);
            t.localPosition = p;
            return first;
        }

        public static void Show()
        {
            if (_grid != null)
            {
                Vector3 p = _grid.localPosition;
                p.x = _parked.Back(p.x);
                _grid.localPosition = p;
            }
            _parked.Forget();
            _grid = null;
        }

        /// Where the grid stands when it is not away, in the world.
        public static Vector3 Home(Transform grid)
        {
            if (!ReferenceEquals(grid, _grid) || grid.parent == null) return grid.position;
            Vector3 p = grid.localPosition;
            p.x = _parked.Home(p.x);
            return grid.parent.TransformPoint(p);
        }

        private static Transform Grid()
        {
            object hud = GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui");
            if ((hud as UnityEngine.Object) == null) return null;
            try
            {
                if (_gridField == null) _gridField = hud.GetType().GetField("Grid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Component grid = _gridField != null ? _gridField.GetValue(hud) as Component : null;
                return grid != null ? grid.transform : null;
            }
            catch (Exception) { return null; }
        }
    }
}
