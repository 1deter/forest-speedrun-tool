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
    // scripts are stripped) under the copy's own marker. It runs none of
    // the game's scripts: it is instantiated under an inactive holder (no
    // Awake), every MonoBehaviour and collider on it is switched off, then
    // it is put under the marker. What is left is its particles and its
    // light. Its sound is not made here (the run's sounds are the sound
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
            public bool Woke;   // the marker was off and is switched on for the flame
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

        /// Flames on or off at a copy's markers.
        public static void Set(Marker[] markers, bool on)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                Marker m = markers[i];
                try
                {
                    if (!on)
                    {
                        if (m.Flame != null) UnityEngine.Object.Destroy(m.Flame);
                        m.Flame = null;
                        if (m.Woke && m.At != null) m.At.gameObject.SetActive(false);
                        m.Woke = false;
                        continue;
                    }
                    if (m.Flame != null || m.At == null || m.Prefab == null) continue;
                    // The marker is off on a body that does not burn; on the copy it carries no script any more.
                    if (!m.At.gameObject.activeSelf) { m.At.gameObject.SetActive(true); m.Woke = true; }
                    if (_nursery == null)
                    {
                        _nursery = new GameObject("ForestOverlay replay flames (off)");
                        _nursery.SetActive(false);
                        UnityEngine.Object.DontDestroyOnLoad(_nursery);
                    }
                    // Under the inactive holder nothing of it wakes; its scripts go off before it does.
                    GameObject flame = UnityEngine.Object.Instantiate(m.Prefab, _nursery.transform) as GameObject;
                    if (flame == null) continue;
                    MonoBehaviour[] scripts = flame.GetComponentsInChildren<MonoBehaviour>(true);
                    for (int k = 0; k < scripts.Length; k++) if (scripts[k] != null) scripts[k].enabled = false;
                    Collider[] cols = flame.GetComponentsInChildren<Collider>(true);
                    for (int k = 0; k < cols.Length; k++) if (cols[k] != null) cols[k].enabled = false;
                    flame.transform.SetParent(m.At, false);
                    flame.transform.localPosition = Vector3.zero;
                    flame.transform.localRotation = Quaternion.identity;
                    if (!flame.activeSelf) flame.SetActive(true);
                    m.Flame = flame;
                }
                catch (Exception) { }
            }
        }
    }
}
