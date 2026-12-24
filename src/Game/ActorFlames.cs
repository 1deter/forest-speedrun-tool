using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The flames on a replay's copy of a burning cannibal or animal (the
    // practice file; the recorder's half and the game facts: Game/ActorFire).
    //
    // A copy's flame is an instance of the game's own flame prefab (the
    // `go` of the fire marker's spawner, read from the copy before its
    // scripts are stripped) at the place of the copy's own marker. It runs none of
    // the game's scripts: it is instantiated under an inactive holder (no
    // Awake) and stripped there like a copy (ArmsReplica.Strip: scripts,
    // colliders, bodies, sound sources go), then put under the copy's top
    // object and moved to the marker each frame. What is left is its
    // particles and its light. Its sound is not made here (the run's sounds are the sound
    // recorder's).
    // ------------------------------------------------------------------
    public static class ActorFlames
    {
        /// A fire marker of a copy: where a flame goes, which prefab, the one shown now.
        public sealed class Marker
        {
            public Transform At;
            public GameObject Prefab;
            public GameObject Flame;
        }

        private static GameObject _nursery;
        private static readonly List<Marker> Made = new List<Marker>();

        /// A copy's markers and their flame prefabs, read before its scripts are stripped; null = none.
        public static Marker[] Markers(GameObject body)
        {
            try
            {
                if (!ActorFire.Bind() || body == null) return null;
                ActorFire.MarkersOf(body, ActorFire.Found);
                Made.Clear();
                for (int i = 0; i < ActorFire.Found.Count; i++)
                {
                    GameObject prefab = ActorFire.Prefab.GetValue(ActorFire.Found[i]) as GameObject;
                    if (prefab == null) continue;
                    Marker m = new Marker();
                    m.At = ActorFire.Found[i].transform;
                    m.Prefab = prefab;
                    Made.Add(m);
                }
                return Made.Count > 0 ? Made.ToArray() : null;
            }
            catch (Exception) { return null; }
        }

        /// Flames that could not be made since the last look (the replay's end logs them), and the last reason.
        public static int Failures;
        public static string LastFailure = "";

        /// Each frame a copy burns: its flames go where the markers are (the game's follow the
        /// marker's place only, not the bone's turn).
        public static void Follow(Marker[] markers)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                Marker m = markers[i];
                if (m.Flame != null && m.At != null) m.Flame.transform.position = m.At.position;
            }
        }

        /// Flames on or off at a copy's markers; `holder` is the copy's own top object.
        public static void Set(Marker[] markers, bool on, Transform holder)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                Marker m = markers[i];
                GameObject flame = null;
                try
                {
                    if (!on)
                    {
                        if (m.Flame != null) UnityEngine.Object.Destroy(m.Flame);
                        m.Flame = null;
                        continue;
                    }
                    if (m.Flame != null || m.At == null || m.Prefab == null || holder == null) continue;
                    if (_nursery == null)
                    {
                        _nursery = new GameObject("ForestOverlay replay flames (off)");
                        _nursery.SetActive(false);
                        UnityEngine.Object.DontDestroyOnLoad(_nursery);
                    }
                    // Under the inactive holder nothing of it wakes, and everything that could
                    // is taken off there (a script that is only switched off still gets its Awake
                    // when its object goes active): the copies' own strip, which leaves
                    // transforms, renderers, particle systems and lights. A flame that keeps
                    // anything else is not shown.
                    flame = UnityEngine.Object.Instantiate(m.Prefab, _nursery.transform) as GameObject;
                    if (flame == null) continue;
                    ArmsReplica.Strip(flame);
                    int left = ArmsReplica.Remaining(flame);
                    if (left > 0)
                    {
                        Failures++;
                        LastFailure = m.Prefab.name + ": " + left + " component(s) could not be taken off";
                        UnityEngine.Object.Destroy(flame);
                        m.Prefab = null;   // not tried again on this copy
                        continue;
                    }
                    // As the game's flame: in the world beside the body, at the marker's place
                    // (Follow, each frame), with the prefab's own turn and size.
                    flame.transform.SetParent(holder, false);
                    flame.transform.position = m.At.position;
                    if (!flame.activeSelf) flame.SetActive(true);
                    m.Flame = flame;
                }
                catch (Exception e)
                {
                    Failures++;
                    LastFailure = e.GetType().Name + ": " + e.Message;
                    if (flame != null && m.Flame == null) UnityEngine.Object.Destroy(flame);   // none is left under the holder
                    m.Prefab = null;
                }
            }
        }
    }
}
