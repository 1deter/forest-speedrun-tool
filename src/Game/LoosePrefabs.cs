using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The prefab a loose thing was made from, by its recorded name, when no
    // item leads to it: an arrow, a log, a cut-off arm, the worm's blast
    // (T-1195). Every one of them can roll or blows up, so it is looked for
    // among the loaded objects with a Rigidbody or an Explode script; a
    // real prefab (in no scene) goes before a copy that lies in the world.
    // Looked up once a replay, and only when a kind is missing: it walks
    // every loaded one.
    // ------------------------------------------------------------------
    public static class LoosePrefabs
    {
        private static Dictionary<string, GameObject> _things, _blasts, _bombs;

        public static void Forget()
        {
            _things = null;
            _blasts = null;
            _bombs = null;
        }

        public static GameObject Thing(string kind)
        {
            if (_things == null) _things = Roots(typeof(Rigidbody), true);
            return Of(_things, kind) ?? Bomb(kind);
        }

        // A trap's bomb is a part of the trap and need not have a Rigidbody.
        private static GameObject Bomb(string kind)
        {
            if (_bombs == null) _bombs = Roots(GameBridge.FindGameType("Bomb"), false);
            return Of(_bombs, kind);
        }

        /// An explosion with no bomb around it.
        public static GameObject Blast(string kind)
        {
            if (_blasts == null) _blasts = Roots(GameBridge.FindGameType("Explode"), false);
            return Of(_blasts, kind);
        }

        private static GameObject Of(Dictionary<string, GameObject> from, string kind)
        {
            GameObject g;
            return from.TryGetValue(kind, out g) && g != null ? g : null;
        }

        /// By name, the object itself or the top of what it is in.
        private static Dictionary<string, GameObject> Roots(Type type, bool top)
        {
            Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
            if (type == null) return found;
            HashSet<int> seen = new HashSet<int>();
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(type);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                if (c == null) continue;
                GameObject own = c.gameObject;
                bool prefab = !own.scene.IsValid();
                // In the world the thing hangs on a pool, a hand or a camp: there it is what has the Rigidbody.
                GameObject g = top && prefab ? c.transform.root.gameObject : own;
                if (!seen.Add(g.GetInstanceID()) || g.name.StartsWith("ForestOverlay", StringComparison.Ordinal)) continue;
                string kind = PropSet.KindOf(g.name);
                GameObject had;
                if (!found.TryGetValue(kind, out had) || (prefab && had.scene.IsValid())) found[kind] = g;
            }
            return found;
        }
    }
}
