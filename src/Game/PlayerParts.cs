using System;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A component that lives under the player root (LocalPlayer.GameObject,
    // game-notes *Player*): the nature guide's TickOffSystem and the
    // survival book's to-do list sit there (game-notes *Loads and frame
    // time*: "the player's TickOff / TodoList"). A walk of the player's own
    // children instead of Resources.FindObjectsOfTypeAll, which walks every
    // loaded object, prefabs included: 18-22 ms in a loaded game, more in a
    // load (T-0796 / T-0839, tester 2026-12-17). Callers keep the full scan
    // as their fallback.
    // ------------------------------------------------------------------
    public static class PlayerParts
    {
        /// The first component of type t under the player, inactive ones
        /// included; null with no player or none there.
        public static Component Under(Type t)
        {
            if (t == null) return null;
            try
            {
                GameObject root = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "GameObject") as GameObject;
                if (root == null) return null;
                Component[] own = root.GetComponentsInChildren(t, true);
                for (int i = 0; i < own.Length; i++)
                    if (own[i] != null) return own[i];
            }
            catch (Exception) { }
            return null;
        }
    }
}
